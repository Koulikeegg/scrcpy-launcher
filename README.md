# ScrcpyLauncher · scrcpy 控制台

一个给 Windows 用的 [scrcpy](https://github.com/Genymobile/scrcpy) 图形启动器：不用面对黑框命令行，点几下就能连接手机、投屏、换主题。

![界面截图](screenshot.png)

> 截图中的局域网 IP 已打码。

![主题编辑器](theme-editor.png)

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
| `PhoneOps.cs` | ADB 调用、设备解析、无线端口扫描 |
| `app.manifest` / `app.ico` | DPI 感知清单、程序图标 |

## 已知限制

- 自动探测会对手机 30000–61000 端口做并发 TCP 探测，首次探测约 5–20 秒；若手机防火墙或路由器 AP 隔离阻止连接，会提示失败，此时请手动填新端口
- 需要手机已解锁并授权过本机的 USB/无线调试
- 本启动器只负责界面和启停 scrcpy；若手机是 Android 12 等旧版本，scrcpy 的音频转发可能受系统限制，需要声音请用手机自带投屏/办公套件等替代方案
- 若手机开着锁屏密码且界面要求防截屏，投屏可能黑屏，属 Android 系统限制

## 许可

[MIT](LICENSE)

> 本项目为免费开源项目，禁止任何形式的收费传播、倒卖或商业转售。
