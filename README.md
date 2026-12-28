# ScrcpyLauncher · scrcpy 控制台

简体中文 | [English](#en)

<a id="zh"></a>

一个**面向老旧 Android / 厂商自带投屏不好用的 Windows 轻量 [scrcpy](https://github.com/Genymobile/scrcpy) 启动器**：不用面对黑框命令行，点几下就能连接手机、投屏、换主题、传文件。

![界面截图](screenshot.png)

> 截图为干净示例配置（未填写地址、未连接设备）。

![主题编辑器](theme-editor.png)

![文件传输](file-transfer.png)

> 文件传输截图为示意图，文件名、文件夹名和大小为示例数据。

## 版本

- 仓库根目录：**完整版**，带主题编辑器、逐部件 60 色自定义、自定义背景图、文件传输和无线网络自检。
- `lite/` 目录（桌面压缩包里的 `scrcpy-launcher-lite/`）：**Lite 精简版**，只有 5 个 C# 源文件和 11 个基础色，适合想自己改代码加功能的人二次开发。

## 功能

- **无线调试 / USB 直连** 一键切换
- **自动探测无线端口**：Android 无线调试端口会随重启/开关随机变化，点「探测」自动扫描手机的 30000–61000 端口并连接（约 5–20 秒）
- **手动地址输入**：粘贴手机上「无线调试」页面的 `IP:端口` 即可连接并自动记住
- **投屏选项**：息屏投屏（`--turn-screen-off`）、保持唤醒（`--stay-awake`）、窗口置顶（`--always-on-top`）、只读模式（`--no-control`）
- **电脑键盘直输**：开启「电脑键盘直输」后使用 `--keyboard=uhid`，电脑键盘作为实体 HID 键盘输入；配合手机 `settings put secure show_ime_with_hard_keyboard 0`，点输入框不再弹手机软键盘（首次需在手机「语言和输入法 → 实体键盘」配置布局）
- **四档画质**：流畅 720p/30fps/2M、均衡 1080p/60fps/8M、高清 1600p/60fps/12M、原画 20M
- **四套预设主题**：蓝夜、极光青、落日橙、绯樱粉
- **逐部件自定义配色**：点右上角调色盘打开「主题与背景」编辑器，60 个部件项（窗口背景、Logo、标题、分段条、输入框、各类按钮、芯片、开关、画质条、状态栏等）各自显示 `#RRGGBB` 输入框 + 色块；可直接改十六进制色码，或点色块弹 Windows 调色盘，实时预览，保存写进 `config.ini` 的 `[parts]`；没写的项自动回落预设
- **自定义背景图片**：主题编辑器里可选本地 PNG / JPG / BMP 铺满窗口（保持圆角），可调图片蒙版深浅和卡片不透明度，让图片透出来又保证文字可读；路径存进 `config.ini`，图片不存在自动回退渐变
- **文件传输**：点顶栏文件夹图标打开独立的「文件传输」窗口；可多选电脑文件发送到手机 `/sdcard/Download/`；支持浏览手机 Download 里的子文件夹（点文件夹名进入，「上一级」返回），勾选文件或整个文件夹取回电脑，文件夹会递归取回并保留子目录与空文件夹；显示百分比进度、支持取消，重名覆盖前会先确认
- **无线网络自检**：无线连接或端口探测失败时，自动读取电脑 Wi-Fi 的 IPv4/掩码，并在手机插着 USB 时通过 ADB 读取手机当前 Wi-Fi 的 IP/掩码，对比网段并 ping 目标地址；跨子网或同网段 ping 不通时，状态栏直接提示「跨子网/AP 隔离 · 建议开热点或 USB 直连」，手动点连接或探测失败还会弹出详细自检结果与处理建议
- **单实例**：再次打开会激活已有窗口，不会开出第二个启动器
- **关闭启动器不杀投屏**：投屏窗口独立运行；重新打开启动器会通过 `mirror.pid` 接管，按钮仍显示为「停止投屏」
- 深色圆角自绘 UI，无控制台黑框；Windows 自带 .NET Framework 4.8 即可运行

## 运行环境

- Windows 10 / 11 x64
- [scrcpy](https://github.com/Genymobile/scrcpy/releases)（已验证 5.1，含 `adb.exe` 和 `scrcpy-server`）
- 手机开启 USB 调试；无线调试需 Android 11+ 且与电脑在同一局域网
- 编译只需要 Windows 自带的 `.NET Framework 4.x` 的 `csc.exe`，无需安装 Visual Studio

## 使用

1. 把 scrcpy 解压到 `%USERPROFILE%\Tools\scrcpy`（或设置环境变量 `SCRCPY_DIR`，或在 `config.ini` 里写 `scrcpy_dir=`）
2. 运行 `ScrcpyLauncher.exe`（或双击 `build.ps1` 同目录构建出的 exe）
3. 无线调试：手机打开「开发者选项 → 无线调试」，把页面上的 `IP:端口` 粘进地址框点「连接」；端口变了就点「探测」
4. 选好投屏选项和画质，点「开始投屏」；再点变成红色的「停止投屏」即可结束
5. 右上角调色盘打开主题编辑器：上面选预设/改各部件十六进制色码，下面选背景图片和蒙版；保存后生效。右上角 `×` 退出启动器（已启动的 scrcpy 投屏窗口会保留）
6. 点右上角文件夹图标打开「文件传输」：点「选择文件发送…」可多选电脑文件传到手机 `Download/`；点文件夹名进入子目录、「上一级」返回；勾选文件或文件夹后点「取回所选到电脑…」选择保存文件夹（文件夹会连同子目录递归取回）；传输中可点「取消传输」

## 配置

首次运行会在 exe 同目录生成 `config.ini`，修改后重启生效：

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
background_image=
background_dim=45
surface_opacity=76

[parts]
; 例：window.bg1=#3A1C71（界面里改过某个部件后会自动写入这里）
```

`config.example.ini` 是完整示例。在主题编辑器里切换/恢复预设会清空 `[parts]` 的逐部件覆盖并重新写入 `[theme]` 基础色；手改 `[theme]` 的基础色后，没有在 `[parts]` 单独覆盖的部件会跟着变。

## 从源码构建

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

源文件：

| 文件 | 作用 |
|---|---|
| `Program.cs` | 入口、DPI 初始化、单实例互斥 |
| `LauncherForm.cs` | 主窗口布局、绘制、交互、ADB/scrcpy 启停 |
| `Controls.cs` | 自绘控件：开关芯片、分段选择、按钮、图标按钮 |
| `Theme.cs` | 主题预设、颜色工具、INI 配置读写 |
| `ThemeEditorForm.cs` | 主题编辑器：逐部件色码/取色器、背景图与蒙版设置 |
| `FileTransferForm.cs` | 文件传输窗口：手机 Download 目录浏览、文件夹进入/返回、多选发送/取回、进度与取消 |
| `NetworkDiagForm.cs` | 无线网络自检详情窗口：电脑/手机 IP、掩码、网段、ping 结果与建议 |
| `PhoneOps.cs` | ADB 调用、设备解析、无线端口扫描 |
| `app.manifest` / `app.ico` | DPI 感知清单、程序图标 |

## 已知限制

- 自动探测会对手机 30000–61000 端口做并发 TCP 探测，首次探测约 5–20 秒；若手机防火墙或路由器 AP 隔离阻止连接，会提示失败，此时请手动填新端口
- 需要手机已解锁并授权过本机的 USB/无线调试
- 本启动器只负责界面和启停 scrcpy；若手机是 Android 12 等旧版本，scrcpy 的音频转发可能受系统限制，需要声音请用手机自带投屏/办公套件等替代方案
- 若手机开着锁屏密码且界面要求防截屏，投屏可能黑屏，属 Android 系统限制
- 文件传输复用当前连接的无线/USB ADB：浏览范围限定在手机 `/sdcard/Download` 及其子文件夹，隐藏项（名字以 `.` 开头）和符号链接不显示；取回文件夹会递归拉取全部内容，本地已有同名文件夹时合并并覆盖同名文件（保留本地其他文件）；大文件走无线较慢建议 USB 直连；取消或失败会清理临时文件
- 网络自检在手机插着 USB 时能读到手机真实 IP/掩码；没有 USB 时只能按地址栏里的目标 IP 和电脑掩码推断网段，读不到手机掩码。ping 不通也可能由手机休眠或防火墙导致，自检给出的是排查建议，不是绝对结论

## 作者

- **Koulikeegg**：项目作者、维护者
- **克劳德**（AI 编程助手）：共同作者，负责启动器代码的编写与维护

## 许可

[MIT](LICENSE)

> 本项目为免费开源项目，采用 MIT 许可；倡导免费传播，不支持收费传播、倒卖或商业转售。

---

<a id="en"></a>

# ScrcpyLauncher · scrcpy Console

[简体中文](#zh) | English

A **lightweight Windows [scrcpy](https://github.com/Genymobile/scrcpy) launcher for older Android phones and devices whose built-in screen casting is unreliable**: no black command-line window to deal with — just a few clicks to connect your phone, mirror its screen, change themes and transfer files.

![Screenshot](screenshot.png)

> Screenshot uses a clean sample configuration (no address entered, no device connected).

![Theme editor](theme-editor.png)

![File transfer](file-transfer.png)

> The file transfer screenshot uses example file/folder names and sizes.

## Editions

- Repository root: **Full edition**, with the theme editor, 60 per-part custom colors, custom background image, file transfer and wireless network self-check.
- `lite/` folder (the `scrcpy-launcher-lite/` folder in the desktop zip): **Lite edition**, with only 5 C# source files and 11 base colors — a clean starting point for developers who want to modify the code and add their own features.

## Features

- **Wireless debugging / direct USB** — switch with one click
- **Automatic wireless port discovery**: Android wireless debugging ports change randomly after reboots or toggling; click "Detect" to scan ports 30000–61000 on the phone and connect automatically (about 5–20 seconds)
- **Manual address input**: paste the `IP:port` shown on the phone's "Wireless debugging" page to connect; the address is remembered
- **Mirroring options**: turn screen off (`--turn-screen-off`), stay awake (`--stay-awake`), always on top (`--always-on-top`), read-only (`--no-control`)
- **Direct typing with the PC keyboard**: enable "Direct keyboard input" to use `--keyboard=uhid`, making the PC keyboard act as a physical HID keyboard; together with the phone setting `settings put secure show_ime_with_hard_keyboard 0`, tapping an input field no longer pops up the on-screen keyboard (configure the physical keyboard layout once under Settings → System → Languages & input → Physical keyboard)
- **Four quality presets**: Smooth 720p/30fps/2M, Balanced 1080p/60fps/8M, HD 1600p/60fps/12M, Original 20M
- **Four preset themes**: Midnight, Aurora, Sunset, Sakura
- **Per-part custom colors**: click the palette icon in the top-right corner to open the "Theme & Background" editor. It lists 60 part items (window background, logo, title, segmented bar, input field, buttons, chips, switches, quality bar, status bar, etc.), each with a `#RRGGBB` input box and a color swatch. Type a hex code directly or click the swatch to open the Windows color picker; changes preview live and are saved to `[parts]` in `config.ini`. Items without an override fall back to the current preset
- **Custom background image**: the theme editor lets you pick a local PNG / JPG / BMP to fill the window (rounded corners kept), with adjustable dim overlay and card opacity so the image shows through while text stays readable. The path is stored in `config.ini`; if the file is missing the launcher falls back to the gradient background
- **File transfer**: the folder icon in the top bar opens a separate "File transfer" window. Send multiple computer files to `/sdcard/Download/` on the phone; browse subfolders inside Download (click a folder name to enter, "Up" to go back), then tick files or whole folders to pull them to the PC. Folders are pulled recursively with subdirectories and empty folders preserved; shows percentage progress, supports cancel, and asks before overwriting same-name items
- **Wireless network self-check**: when a wireless connection or port scan fails, the launcher reads the PC Wi-Fi IPv4/mask and, when the phone is connected over USB, reads the phone's current Wi-Fi IP/mask via ADB; it compares the subnets and pings the target. If they are on different subnets or ping fails on the same subnet, the status bar directly suggests using a phone hotspot or USB; manual connect/scan failures also open a detailed diagnosis dialog with advice
- **Single instance**: opening the launcher again activates the existing window instead of starting a second one
- **Closing the launcher does not stop mirroring**: the scrcpy window keeps running; reopening the launcher takes it over via `mirror.pid` and the button still shows "Stop mirroring"
- Dark, rounded, custom-drawn UI with no console window; runs on the built-in .NET Framework 4.8

## Requirements

- Windows 10 / 11 x64
- [scrcpy](https://github.com/Genymobile/scrcpy/releases) (tested with 5.1, including `adb.exe` and `scrcpy-server`)
- USB debugging enabled on the phone; wireless debugging requires Android 11+ and the phone and PC on the same LAN
- Building needs only `csc.exe` from the `.NET Framework 4.x` that ships with Windows — no Visual Studio required

## Usage

1. Extract scrcpy to `%USERPROFILE%\Tools\scrcpy` (or set the `SCRCPY_DIR` environment variable, or write `scrcpy_dir=` in `config.ini`)
2. Run `ScrcpyLauncher.exe` (or the exe produced by `build.ps1`)
3. Wireless debugging: on the phone open Developer options → Wireless debugging, paste the `IP:port` shown there into the address box and click "Connect"; if the port has changed, click "Detect"
4. Choose your mirroring options and quality, then click "Start mirroring"; click the red "Stop mirroring" button to stop
5. The palette icon in the top-right corner opens the theme editor: pick a preset / edit per-part hex colors at the top, choose the background image and dim level below, then save to apply. The top-right `×` exits the launcher (an already running scrcpy window stays open)
6. Click the folder icon in the top-right corner to open "File transfer": click "Choose files to send…" to send multiple computer files to the phone's `Download/`; click a folder name to enter it and "Up" to go back; tick files or folders and click "Pull selected to PC…" to choose a destination folder (folders are pulled recursively with their contents); click "Cancel transfer" while a transfer is running

## Configuration

On first run a `config.ini` is created next to the exe; restart to apply changes:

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
background_image=
background_dim=45
surface_opacity=76

[parts]
; e.g. window.bg1=#3A1C71 (written automatically after you change a part in the UI)
```

`config.example.ini` is the complete example. Switching or restoring a preset in the theme editor clears the per-part overrides in `[parts]` and rewrites the base colors in `[theme]`; after you edit the base colors in `[theme]` by hand, parts without their own override in `[parts]` follow them.

## Building from source

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Source files:

| File | Purpose |
|---|---|
| `Program.cs` | Entry point, DPI initialization, single-instance mutex |
| `LauncherForm.cs` | Main window layout, drawing, interaction, ADB/scrcpy start & stop |
| `Controls.cs` | Custom-drawn controls: toggle chips, segmented selector, buttons, icon buttons |
| `Theme.cs` | Theme presets, color utilities, INI config read/write |
| `ThemeEditorForm.cs` | Theme editor: per-part hex colors / color picker, background image and dim settings |
| `FileTransferForm.cs` | File transfer window: Download folder browser (enter/up), multi-file send/pull including recursive folders, progress and cancel |
| `NetworkDiagForm.cs` | Wireless self-check dialog: PC/phone IP, mask, subnet, ping result and advice |
| `PhoneOps.cs` | ADB calls, device resolution, wireless port scanning |
| `app.manifest` / `app.ico` | DPI awareness manifest, application icon |

## Known limitations

- Auto discovery performs concurrent TCP probes on phone ports 30000–61000; the first scan takes about 5–20 seconds. If the phone firewall or router AP isolation blocks connections, it reports failure — enter the new port manually in that case
- The phone must be unlocked and must have authorized USB/wireless debugging for this computer
- The launcher only provides the UI and starts/stops scrcpy; on older Android versions such as Android 12, audio forwarding in scrcpy may be restricted by the system — use the phone's built-in screen casting or office suite if you need sound
- If the phone has a lock-screen password and an app blocks screenshots, mirroring may show a black screen — this is an Android system limitation
- File transfer reuses the currently connected wireless/USB ADB device: browsing is limited to `/sdcard/Download` and its subfolders; hidden entries (names starting with `.`) and symlinks are not listed. Pulling a folder recurses through all contents; if a same-name local folder already exists it is merged, overwriting same-name files while keeping other local files. Large files are slower over wireless, so USB is recommended; temporary files are cleaned up on cancel or failure
- Network self-check can read the phone's real IP/mask only while USB ADB is available; without USB it infers the subnet from the target IP in the address box and the PC mask, and cannot read the phone mask. A failed ping may also be caused by phone sleep or a firewall, so the result is troubleshooting advice rather than an absolute conclusion

## Authors

- **Koulikeegg** — project author and maintainer
- **克劳德 (Claude)**, AI coding assistant — co-author, implementation and maintenance of the launcher code

## License

[MIT](LICENSE)

> This is a free and open-source project under the MIT License. We advocate free sharing and do not support charging for redistribution, resale, or commercial resale.
