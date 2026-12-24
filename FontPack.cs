using System;
using System.IO;
using System.Resources;
class FontPack
{
    static void Main()
    {
        using(var writer=new ResourceWriter("bin/Fonts.resources"))
        {
            foreach(var name in new[]{"ZhiMangXing","MaShanZheng"})
            {
                string path="Art/"+name+".ttf";
                writer.AddResource(path.ToLowerInvariant(),File.OpenRead(path),true);
                string license="Art/"+name+"-OFL.txt";
                writer.AddResource(license.ToLowerInvariant(),File.OpenRead(license),true);
            }
        }
    }
}
