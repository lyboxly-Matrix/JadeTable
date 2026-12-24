@echo off
setlocal
cd /d "%~dp0"
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" set "FX=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
if not exist bin mkdir bin
"%FX%\csc.exe" /nologo /out:bin\FontPack.exe FontPack.cs
if errorlevel 1 exit /b 1
bin\FontPack.exe
if errorlevel 1 exit /b 1
"%FX%\csc.exe" /nologo /codepage:65001 /optimize+ /target:winexe /out:bin\JadeTable.exe /win32icon:Art\Table.ico /lib:"%FX%\WPF" /r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll /resource:Sound\TableSound.bank,TableSound.bank /resource:bin\Fonts.resources,JadeTable.g.resources /resource:Art\Harbour3D.png,Harbour.png /resource:Art\Coach3D.png,Coach.png Program.cs Table.cs Finish.cs Replay.cs Analysis.cs Practice.cs Courses.cs Training.cs Sound.cs Dictionary.cs Tiles.cs Guide.cs Lessons.cs Game.cs Rules.cs
if errorlevel 1 exit /b 1
echo Built bin\JadeTable.exe
if /I not "%~1"=="test" exit /b 0
"%FX%\csc.exe" /nologo /codepage:65001 /optimize+ /out:bin\GameTests.exe Rules.cs Game.cs Courses.cs GameTests.cs
if errorlevel 1 exit /b 1
bin\GameTests.exe
if errorlevel 1 exit /b 1
"%FX%\csc.exe" /nologo /codepage:65001 /optimize+ /out:bin\Preview.exe /lib:"%FX%\WPF" /r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll,bin\JadeTable.exe Preview.cs
if errorlevel 1 exit /b 1
cd bin
Preview.exe
exit /b %errorlevel%

