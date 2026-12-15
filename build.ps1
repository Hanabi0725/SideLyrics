$f='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
& "$f\csc.exe" /optimize+ /nologo /r:System.Xaml.dll /r:System.Runtime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll /target:winexe /win32icon:Quote.ico /out:SideLyrics.exe /r:$f\WPF\PresentationCore.dll /r:$f\WPF\PresentationFramework.dll /r:$f\WPF\WindowsBase.dll /r:System.Runtime.WindowsRuntime.dll /r:System.Net.Http.dll /r:System.Web.Extensions.dll /r:C:\Windows\System32\WinMetadata\Windows.Media.winmd /r:C:\Windows\System32\WinMetadata\Windows.Foundation.winmd SideLyrics.cs
if ($LASTEXITCODE) {throw "Build failed"}
