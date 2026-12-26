# ScrcpyLauncher Lite · scrcpy 控制台（精简版）

简体中文 | [English](#en)

<a id="zh"></a>

一个**面向老旧 Android / 厂商自带投屏不好用的 Windows 轻量 [scrcpy](https://github.com/Genymobile/scrcpy) 启动器**。当前是 **Lite 精简版**，面向想自己改代码加功能的用户：只有 5 个 C# 源文件，主题系统只有 11 个基础色，点右上角调色盘循环切换四套预设主题。

![界面截图](screenshot.png)

> 截图为干净示例配置（未填写地址、未连接设备）。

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

## 作者

- **Koulikeegg**：项目作者、维护者
- **克劳德**（AI 编程助手）：共同作者，负责启动器代码的编写与维护

## 许可

[MIT](LICENSE)

> 本项目为免费开源项目，采用 MIT 许可；倡导免费传播，不支持收费传播、倒卖或商业转售。

---

<a id="en"></a>

# ScrcpyLauncher Lite · scrcpy Console (Lite Edition)

[简体中文](#zh) | English

A **lightweight Windows [scrcpy](https://github.com/Genymobile/scrcpy) launcher for older Android phones and devices whose built-in screen casting is unreliable**. This is the **Lite edition**, aimed at users who want to read and modify the code themselves: it has only 5 C# source files, a theme system of just 11 base colors, and the palette icon in the top-right corner cycles through four preset themes.

![Screenshot](screenshot.png)

> Screenshot uses a clean sample configuration (no address entered, no device connected).

## Differences from the Full Edition

- No "Theme & Background" editor, no 60 per-part custom colors, no custom background image / dim / card opacity
- Keeps the four preset themes (Midnight / Aurora / Sunset / Sakura); the 11 hex color values in `config.ini` can be edited by hand
- Everything else matches the Full edition: wireless/USB, port auto-detection, UHID direct keyboard input, four quality presets, turn screen off / stay awake / always on top / read-only, single instance, start/stop/take over mirroring

## Features

- **Wireless debugging / direct USB** — switch with one click
- **Automatic wireless port discovery**: scans phone ports 30000–61000 to find the changing wireless debugging port automatically (about 5–20 seconds)
- **Manual address input**: paste the `IP:port` shown on the phone's "Wireless debugging" page
- **Mirroring options**: turn screen off (`--turn-screen-off`), stay awake (`--stay-awake`), always on top (`--always-on-top`), read-only (`--no-control`)
- **Direct typing with the PC keyboard**: enable it to use `--keyboard=uhid`; together with the phone setting `settings put secure show_ime_with_hard_keyboard 0`, tapping an input field does not pop up the on-screen keyboard
- **Four quality presets**: Smooth 720p/30fps/2M, Balanced 1080p/60fps/8M, HD 1600p/60fps/12M, Original 20M
- **Four preset themes** + 11 hex colors that can be edited by hand
- **Single instance**, closing the launcher does not stop mirroring, reopening takes it over via `mirror.pid`

## Requirements

- Windows 10 / 11 x64, .NET Framework 4.x (built into Windows)
- [scrcpy](https://github.com/Genymobile/scrcpy/releases) 5.1 (including `adb.exe` and `scrcpy-server`)
- USB debugging enabled on the phone; wireless debugging requires Android 11+ and the phone and PC on the same LAN

## Usage

1. Extract scrcpy to `%USERPROFILE%\Tools\scrcpy` (or set the `SCRCPY_DIR` environment variable, or write `scrcpy_dir=` in `config.ini`)
2. Run `ScrcpyLauncher.exe`
3. Wireless debugging: on the phone open Developer options → Wireless debugging, paste the `IP:port` into the address box and click "Connect"; if the port changes, click "Detect"
4. Pick your mirroring options and quality, then click "Start mirroring"; click "Stop mirroring" again while it is running
5. The palette icon in the top-right corner cycles through the preset themes; the top-right `×` exits (a running mirroring window stays open)

## Configuration

On first run a `config.ini` is created next to the exe:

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

`config.example.ini` is the complete example. Color changes take effect after a restart; clicking the palette overwrites hand-edited colors with the selected preset.

## Building from source

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Source files (5):

| File | Purpose |
|---|---|
| `Program.cs` | Entry point, DPI initialization, single-instance mutex |
| `LauncherForm.cs` | Main window layout, drawing, interaction, ADB/scrcpy start & stop |
| `Controls.cs` | Custom-drawn controls: toggle chips, segmented selector, buttons, icon buttons |
| `Theme.cs` | Four presets, 11 base colors, color token derivation, INI config read/write |
| `PhoneOps.cs` | ADB calls, device resolution, wireless port scanning |
| `app.manifest` / `app.ico` | DPI awareness manifest, application icon |

## Known limitations

- Auto discovery requires the phone to be unlocked and to have authorized debugging for this computer; if the router isolates clients across APs, use the same hotspot or a direct USB connection
- The launcher only provides the UI and starts/stops scrcpy; audio forwarding limits on older systems such as Android 12 are the same as in the Full edition

## Authors

- **Koulikeegg** — project author and maintainer
- **克劳德 (Claude)**, AI coding assistant — co-author, implementation and maintenance of the launcher code

## License

[MIT](LICENSE)

> This is a free and open-source project under the MIT License. We advocate free sharing and do not support charging for redistribution, resale, or commercial resale.
