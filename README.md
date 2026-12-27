<h1 align="center">墨屏 · MoPing</h1>

<p align="center">在 Windows 上保留微信聊天，自动遮住视频号并静音。</p>

<p align="center">
  <a href="https://github.com/HuiiiiiiFly/MoPing/releases/download/v1.1.1/MoPing-1.1.1-x64.msi"><strong>下载安装版</strong></a>　·　
  <a href="https://github.com/HuiiiiiiFly/MoPing/releases/download/v1.1.1/MoPing-1.1.1-win-x64.zip"><strong>下载免安装版</strong></a>　·　
  <a href="https://github.com/HuiiiiiiFly/MoPing/releases/latest">版本说明与校验值</a>
</p>

<p align="center">
  <img src="docs/images/home.png" width="45%" alt="墨屏主面板，显示拦截状态、同步静音、纯黑模式和托盘设置">
  &nbsp;
  <img src="docs/images/schedule.png" width="45%" alt="按星期和时段设置自动拦截">
</p>

## 开始使用

1. **任选一个版本。** 安装版安装完成后，从开始菜单打开「墨屏」。免安装版解压后，双击「墨屏.exe」。
2. **启动后默认全天拦截。** 打开微信「发现 → 视频号」，墨屏会遮住播放区，保留左侧导航。点左侧聊天图标返回，遮罩消失，墨屏恢复它更改的静音状态。
3. **关闭面板后继续运行。** 点任务栏托盘里的月亮图标重新打开面板，右键可以暂停或退出。首次使用可点「预览黑屏」查看效果，无需打开视频号。

## 按自己的节奏设置

| 选项 | 用法 |
| --- | --- |
| 同步静音 | 默认开启。关闭后只遮挡画面，不改声音。 |
| 纯黑模式 | 隐藏黑屏提示与按钮，让播放区保持全黑。 |
| 定时拦截 | 按星期选择工作时段，支持跨午夜。例如只选周五、设置 22:00 至 02:00，拦截会持续到周六凌晨两点。 |
| 临时暂停 | 暂停 5、15、30 或 60 分钟，到时自动恢复。 |
| 登录时启动 | 登录 Windows 后在托盘运行，默认关闭。 |

## 兼容性与隐私

- 面向 **Windows 10 22H2 / Windows 11 x64**，需要 .NET Framework 4.8 或更高版本。已在 Windows 11 x64 和微信 4.2.1.57 中文版验证。安装包与程序尚未进行数字签名。
- 墨屏在本机识别微信窗口、内嵌页面标题和播放区域。无需联网，不保存聊天内容、截图、声音或观看记录。
- 遮挡不会停止播放。页面加载时，画面或声音可能短暂出现。微信升级、直播、悬浮小窗或独立播放器可能影响识别。手机端和普通浏览器不在适用范围内。
- 静音只作用于识别到的微信网页音频会话，系统主音量保持不变。共用该会话的小程序可能同时静音。需要保留声音时，可关闭「同步静音」。

[完整使用说明](使用说明.md) · [编译与测试](BUILDING.md) · [反馈问题](https://github.com/HuiiiiiiFly/MoPing/issues)

墨屏是独立开发的桌面工具，与微信官方无隶属关系。
