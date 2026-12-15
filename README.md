# SideLyrics

Windows 上的 Spotify 桌面竖排歌词。歌词靠屏幕右侧显示，从上到下阅读，长句从右向左换列。透明置顶窗口支持鼠标穿透。

## 使用

从 [Releases](https://github.com/Hanabi0725/SideLyrics/releases/latest) 下载 SideLyrics.exe，放到可写目录后运行。打开 Spotify 桌面客户端播放歌曲。程序未经代码签名。

右键系统托盘的黑白引号图标可以隐藏歌词、调整字号、重新匹配或退出。歌词偏慢时选「提前 100 ms」，偏快时选「延后 100 ms」。默认提前 300 ms，手动调整后写入程序目录的 offset.txt。

## 数据与限制

程序读取 Windows 媒体会话中的 Spotify 播放进度，将歌名和歌手名发送给 [LRCLIB](https://lrclib.net/) 查询同步歌词。无需 Spotify 账号密钥。缺少同步歌词时显示歌名，部分录音版本可能存在时间差。

## 从源码构建

使用带 .NET Framework 4.8 的 64 位 Windows 10 或 11。在项目目录运行 Windows PowerShell 命令：

```powershell
.\build.ps1
```

生成的 SideLyrics.exe 已内嵌 Quote.ico，运行时无需脚本或单独的图标文件。
