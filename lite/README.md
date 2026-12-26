# ScrcpyLauncher Lite · scrcpy 控制台（精简版）

一个给 Windows 用的 [scrcpy](https://github.com/Genymobile/scrcpy) 图形启动器，**精简版**面向想自己改代码加功能的用户：只有 5 个 C# 源文件，主题系统只有 11 个基础色，点右上角调色盘循环切换四套预设主题。

![界面截图](screenshot.png)

> 截图中的局域网 IP 已打码。

## 和完整版的区别

- 没有「主题与背景」编辑器、没有逐部件 60 色自定义、没有自定义背景图/蒙版/卡片透明度
- 保留四套预设主题（蓝夜 / 极光青 / 落日橙 / 绯樱粉），可直接改 `config.ini` 的 11 个十六进制色值
- 其余功能与完整版一致：无线/USB、端口探测、UHID 键盘直输、画质四档、息屏/唤醒/置顶/只读、单实例、启停/接管投屏

## 功能

- **无线调试 / USB 直连** 一键切换
- **自动探测无线端口**：扫描手机 30000–61000 端口自动找回变化的无线调试端口（约 5–20 秒）
- **手动地址输入**：粘贴手机上「无线调试」页面的 `IP:端口`
- **投屏选项**：息屏（`--turn-screen-off`）、保持唤醒（`--stay-awake`）、置顶（`--always-on-top`）、只读（`--no-control`）
- **电脑键盘直输**：开启后使用 `--keyboard=uhid`；配合手机 `settings put secure show_ime_with_hard_keyboard 0`，点输入框不弹手机软键盘
- **四档画质**：流畅 720p/30fps/2M、均衡 1080p/60fps/8M、高清 1600p/60fps/12M、原画 20M
- **四套主题预设** + 11 个十六进制色值可手改
- **单实例**、关闭启动器不杀投屏、重新打开可接管 `mirror.pid`

## 运行环境

- Windows 10 / 11 x64，.NET Framework 4.x（Windows 自带）
- [scrcpy](https://github.com/Genymobile/scrcpy/releases) 5.1（含 `adb.exe` 和 `scrcpy-server`）
- 手机开启 USB 调试；无线调试需 Android 11+ 且与电脑在同一局域网

## 使用

1. 把 scrcpy 解压到 `%USERPROFILE%\Tools\scrcpy`（或设置环境变量 `SCRCPY_DIR`，或在 `config.ini` 里写 `scrcpy_dir=`）
2. 打开 `ScrcpyLauncher.exe`
3. 无线调试：手机打开「开发者选项 → 无线调试」，把 `IP:端口` 粘进地址框点「连接」；端口变了点「探测」
4. 选好投屏选项和画质，点「开始投屏」；运行中再点一次「停止投屏」
5. 右上角调色盘循环切换预设主题；右上角 `×` 退出（已启动的投屏窗口保留）

## 配置

首次运行会在 exe 同目录生成 `config.ini`：

```ini
[general]
mode=wifi
scrcpy_dir=
address=192.168.1.100:5555
turn_screen_off=1
stay_awake=1
always_on_top=0
no_control=0
keyboard_uhid=0
quality=1

[theme]
preset=midnight
accent1=#5B8CFF
accent2=#8B5CF6
bg1=#111629
bg2=#080B14
panel=#171E31
panel_hover=#1F2942
border=#2A3552
text=#F3F6FF
subtext=#8E9BB8
field=#0E1322
track=#2A3350
```

`config.example.ini` 是完整示例。改颜色后重启生效；点调色盘会覆盖手改色值为对应预设。

## 从源码构建

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

源文件（5 个）：

| 文件 | 作用 |
|---|---|
| `Program.cs` | 入口、DPI 初始化、单实例互斥 |
| `LauncherForm.cs` | 主窗口布局、绘制、交互、ADB/scrcpy 启停 |
| `Controls.cs` | 自绘控件：开关芯片、分段选择、按钮、图标按钮 |
| `Theme.cs` | 四套预设、11 个基础色、颜色 token 推导、INI 配置读写 |
| `PhoneOps.cs` | ADB 调用、设备解析、无线端口扫描 |
| `app.manifest` / `app.ico` | DPI 感知清单、程序图标 |

## 已知限制

- 自动探测需要手机已解锁并授权过本机调试；路由器跨 AP 隔离时请用同一热点或 USB 直连
- 本启动器只负责界面和启停 scrcpy；Android 12 等旧系统的音频转发限制与完整版相同

## 许可

[MIT](LICENSE)

> 本项目为免费开源项目，禁止任何形式的收费传播、倒卖或商业转售。
