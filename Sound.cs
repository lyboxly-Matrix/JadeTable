using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Runtime.InteropServices;

namespace JadeTable
{
    // 音乐为双声道、报牌与音效为单声道。这里只播放和混合预先录好的 PCM。
    public sealed class SoundBus : IDisposable
    {
        const int Rate=24000, MaxEffects=6, ReleaseFrames=Rate/200;
        const double FadeStep=1.0/(Rate*.65);
        readonly Dictionary<string,short[]> clips=new Dictionary<string,short[]>();
        readonly short[][] tracks=new short[2][];
        readonly int[] position=new int[2];
        volatile int requestedTrack;
        double blend,bed,duck,limiter=1;
        bool playedMusic;
        public bool HasSecondTrack {get{return tracks[1]!=null;}}
        public int Track
        {
            get{return requestedTrack;}
            set{requestedTrack=value==1 && HasSecondTrack?1:0;}
        }

        sealed class Playing
        {
            public short[] Samples;
            public int Pos,Release;
            public bool Speech;
            public double Left,Right;
        }
        readonly List<Playing> active=new List<Playing>(MaxEffects+2);
        string previousVoice,previousFollow;
        int previousSeat;
        public bool HasVoice {get{lock(active)return previousVoice!=null;}}
        public readonly int[] Level={32,69,82};
        public volatile bool Muted,Paused,Working;
        public volatile string Problem="";
        readonly object workerGate=new object();
        volatile bool stop,reconnect;
        Thread worker;

        public SoundBus():this(Assembly.GetExecutingAssembly().GetManifestResourceStream("TableSound.bank")){}
        internal SoundBus(Stream bank)
        {
            if(bank!=null)
            {
                try
                {
                    using(var r=new BinaryReader(bank))
                    while(bank.Position<bank.Length)
                    {
                        string key=r.ReadString();
                        int length=r.ReadInt32();
                        if(length<0 || length>bank.Length-bank.Position)break;
                        bool music=key=="theme" || key=="tea";
                        if(length==0 || length%(music?4:2)!=0){bank.Position+=length;continue;}
                        var pcm=new short[length/2];
                        Buffer.BlockCopy(r.ReadBytes(length),0,pcm,0,length);
                        if(music)tracks[key=="theme"?0:1]=pcm;
                        else clips[key]=pcm;
                    }
                }
                catch(IOException){}
                catch(FormatException){}
            }
            if(tracks[0]==null){tracks[0]=tracks[1];tracks[1]=null;}
            if(tracks[0]==null && clips.Count==0)Problem="找不到声音资源。请使用完整的游戏程序。";
        }
        public void Start(){StartWorker(false);}
        public void Reconnect(){StartWorker(true);}
        void StartWorker(bool force)
        {
            lock(workerGate)
            {
                if(stop || (tracks[0]==null && clips.Count==0))return;
                if(worker!=null)
                {
                    if(force || Problem!=""){reconnect=true;Problem="";}
                    return;
                }
                Problem="";reconnect=false;
                worker=new Thread(Output){IsBackground=true,Name="JadeTable audio"};
                worker.Start();
            }
        }
        public void Play(string name,int delay=0){PlayAt(name,0,delay);}
        public void PlayAt(string name,int seat,int delay=0)
        {
            short[] samples;
            if(String.IsNullOrEmpty(name) || !clips.TryGetValue(name,out samples))return;
            bool speech=name[0]=='v' || (name.Length>1 && (name[0]=='t'||name[0]=='c') && Char.IsDigit(name[1]));
            lock(active)
            {
                if(stop || Muted || Paused || Level[speech?2:1]==0)return;
                if(speech)
                {
                    // 新播报优先。旧话音短暂淡出，正在等待的旧播报直接取消。
                    CutSpeech();
                    previousVoice=name;previousSeat=seat;previousFollow=null;
                }
                else
                {
                    int effects=0,first=-1;
                    for(int i=0;i<active.Count;i++)
                    {
                        var item=active[i];
                        if(item.Speech)continue;
                        if(item.Samples==samples && item.Pos>=0 && item.Pos<Rate/32 && delay==0)return;
                        if(first<0)first=i;
                        effects++;
                    }
                    if(effects>=MaxEffects)active.RemoveAt(first);
                }
                double near=speech?1.06:1.10,far=speech?.80:.68;
                int offset=Math.Min(Math.Max(0,delay),Int32.MaxValue/(Rate/1000))*(Rate/1000);
                active.Add(new Playing{Samples=samples,Pos=-offset,Speech=speech,
                    Left=seat==3?near:seat==1?far:1,Right=seat==1?near:seat==3?far:1});
            }
        }
        // 报牌之后接一句提示。两段按采样长度排队，下一次点牌会一起取消。
        public void Say(string call,int seat,int delay,string follow)
        {
            lock(active)
            {
                PlayAt(call,seat,delay);
                short[] clip;
                if(String.IsNullOrEmpty(follow) || Muted || Paused || stop || Level[2]==0 ||
                    active.Count==0 || !clips.TryGetValue(follow,out clip))return;
                var first=active[active.Count-1];
                if(!first.Speech || previousVoice!=call)return;
                previousFollow=follow;
                active.Add(new Playing{Samples=clip,Speech=true,Left=1,Right=1,
                    Pos=first.Pos-first.Samples.Length-Rate/7});
            }
        }
        public void RepeatVoice()
        {
            lock(active){if(previousVoice!=null)Say(previousVoice,previousSeat,0,previousFollow);}
        }
        void CutSpeech()
        {
            for(int i=active.Count-1;i>=0;i--)
            {
                var a=active[i];
                if(!a.Speech)continue;
                if(a.Pos<=0 || a.Release>0)active.RemoveAt(i);
                else a.Release=ReleaseFrames;
            }
        }
        public void StopVoice(){lock(active)CutSpeech();}
        public void Silence(){lock(active){active.Clear();duck=0;}}
        void AddTrack(int index,double gain,ref double left,ref double right)
        {
            var data=tracks[index];
            if(data==null || gain<=0)return;
            int pos=position[index];
            left+=data[pos]*gain;right+=data[pos+1]*gain;
            position[index]=pos+2==data.Length?0:pos+2;
        }
        public void Mix(short[] dest)
        {
            lock(active)
            {
                if(Paused || Muted){Array.Clear(dest,0,dest.Length);active.Clear();bed=duck=0;limiter=1;return;}
                int track=requestedTrack;
                if(!playedMusic){blend=track;playedMusic=true;}
                double music=Level[0]*.01,fx=Level[1]*.01,voice=Level[2]*.01;
                for(int i=0;i+1<dest.Length;i+=2)
                {
                    double left=0,right=0,fxL=0,fxR=0;
                    bool speak=false;
                    for(int j=active.Count-1;j>=0;j--)
                    {
                        var a=active[j];int n=a.Pos++;
                        if(a.Speech && n>=-Rate/25 && voice>0)speak=true;
                        if(n<0)continue;
                        double sample=a.Samples[n];
                        bool done=a.Pos>=a.Samples.Length;
                        if(a.Release>0)
                        {
                            sample*=a.Release/(double)ReleaseFrames;
                            if(--a.Release==0)done=true;
                        }
                        if(a.Speech){left+=sample*a.Left*voice;right+=sample*a.Right*voice;}
                        else {fxL+=sample*a.Left;fxR+=sample*a.Right;}
                        if(done)active.RemoveAt(j);
                    }
                    // 播报前压低牌声和音乐，结束后平缓恢复。增益按帧调节，与缓冲区大小无关。
                    duck=speak?Math.Min(1,duck+.0035):Math.Max(0,duck-.00015);
                    double effects=fx*(1-.46*duck);
                    left+=fxL*effects;right+=fxR*effects;
                    double target=music*(1-.64*duck);
                    bed+=(target-bed)*(bed>target?.003:.00048);
                    if(blend<track)blend=Math.Min(1,blend+FadeStep);
                    else if(blend>track)blend=Math.Max(0,blend-FadeStep);
                    // 两首各自记住播放位置。切换途中可以反向切回，不从头重播。
                    if(blend<=0)AddTrack(0,bed,ref left,ref right);
                    else if(blend>=1)AddTrack(1,bed,ref left,ref right);
                    else
                    {
                        double u=blend*blend*(3-2*blend);
                        AddTrack(0,bed*Math.Sqrt(1-u),ref left,ref right);
                        AddTrack(1,bed*Math.Sqrt(u),ref left,ref right);
                    }
                    // 两边使用同一限幅增益，避免密集碰撞产生削波或声像漂移。
                    double peak=Math.Max(Math.Abs(left),Math.Abs(right));
                    limiter=Math.Min(1,limiter+.0004);
                    if(peak*limiter>30600)limiter=30600/peak;
                    dest[i]=(short)(left*limiter);dest[i+1]=(short)(right*limiter);
                }
                if(dest.Length%2!=0)dest[dest.Length-1]=0;
            }
        }
        [StructLayout(LayoutKind.Sequential,Pack=2)]
        struct Format {public ushort Tag,Channels;public int Frequency,Bytes;public ushort Align,Bits,Extra;}
        [StructLayout(LayoutKind.Sequential)]
        struct Header {public IntPtr Data;public uint Size,Used;public IntPtr User;public uint Flags,Loops;public IntPtr Next,Reserved;}
        [DllImport("winmm.dll")]static extern int waveOutOpen(out IntPtr h,uint id,ref Format format,IntPtr cb,IntPtr user,int flags);
        [DllImport("winmm.dll")]static extern int waveOutPrepareHeader(IntPtr h,IntPtr p,int size);
        [DllImport("winmm.dll")]static extern int waveOutWrite(IntPtr h,IntPtr p,int size);
        [DllImport("winmm.dll")]static extern int waveOutUnprepareHeader(IntPtr h,IntPtr p,int size);
        [DllImport("winmm.dll")]static extern int waveOutReset(IntPtr h);
        [DllImport("winmm.dll")]static extern int waveOutClose(IntPtr h);
        public int Completed;
        void Output()
        {
            while(true)
            {
                try{Pump();}
                catch(Exception){Problem="声音输出中断。请检查设备，再点重新连接。";}
                lock(workerGate)
                {
                    Working=false;
                    if(stop || !reconnect){worker=null;return;}
                    reconnect=false;Problem="";
                    lock(active){bed=0;limiter=1;}
                }
            }
        }
        void Pump()
        {
            var f=new Format{Tag=1,Channels=2,Frequency=Rate,Bytes=Rate*4,Align=4,Bits=16};
            IntPtr device=IntPtr.Zero;
            const int count=3;
            int len=Marshal.SizeOf(typeof(Header)),off=Marshal.OffsetOf(typeof(Header),"Flags").ToInt32();
            var ptr=new IntPtr[count]; var buf=new IntPtr[count];var sent=new bool[count];var prepared=new bool[count];
            var data=new short[Rate*2/50];
            if(waveOutOpen(out device,UInt32.MaxValue,ref f,IntPtr.Zero,IntPtr.Zero,0)!=0)
            {Problem="未找到可用输出设备，请连接耳机或扬声器后重试。";return;}
            try
            {
                for(int i=0;i<count;i++)
                {
                    ptr[i]=Marshal.AllocHGlobal(len);buf[i]=Marshal.AllocHGlobal(data.Length*2);
                    var h=new Header{Data=buf[i],Size=(uint)(data.Length*2)};
                    Marshal.StructureToPtr(h,ptr[i],false);
                    if(waveOutPrepareHeader(device,ptr[i],len)!=0)throw new IOException();
                    prepared[i]=true;
                }
                Working=true;
                int next=0,stalled=0;
                while(!stop && !reconnect)
                {
                    if(sent[next] && (Marshal.ReadInt32(ptr[next],off)&1)==0)
                    {
                        Thread.Sleep(4);
                        if(++stalled>600)throw new IOException();
                        continue;
                    }
                    stalled=0;
                    if(sent[next])Interlocked.Increment(ref Completed);
                    Mix(data);
                    Marshal.Copy(data,0,buf[next],data.Length);
                    if(waveOutWrite(device,ptr[next],len)!=0)throw new IOException();
                    sent[next]=true;next=(next+1)%count;
                }
            }
            finally
            {
                Working=false;
                waveOutReset(device);
                for(int i=0;i<count;i++)
                {
                    if(prepared[i])
                    {
                        int code=waveOutUnprepareHeader(device,ptr[i],len);
                        for(int k=0;code==33 && k<12;k++)
                        {
                            Thread.Sleep(4);code=waveOutUnprepareHeader(device,ptr[i],len);
                        }
                        if(code==33)continue; // 驱动仍在使用这块内存，不能释放。
                    }
                    if(ptr[i]!=IntPtr.Zero)Marshal.FreeHGlobal(ptr[i]);
                    if(buf[i]!=IntPtr.Zero)Marshal.FreeHGlobal(buf[i]);
                }
                waveOutClose(device);
            }
        }
        public void Dispose()
        {
            Thread current;
            lock(workerGate){stop=true;current=worker;}
            if(current!=null && current!=Thread.CurrentThread)current.Join(800);
        }
    }
}
