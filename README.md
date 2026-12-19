# LunaShell XP：在 Windows 11 上运行的 Windows XP Luna 桌面

这是一个用 C# / WinForms 从零编写的 Windows XP 风格桌面壳。它不需要虚拟机，直接运行在 Windows 11 桌面上：覆盖并接管任务栏与桌面，提供开始菜单、资源管理器、记事本、计算器、图片查看器、显示属性等一套可实际操作的 XP 界面。

**GitHub 仓库**：[HHY320411/LunaShellXP](https://github.com/HHY320411/LunaShellXP) · **下载**：[最新 Release](https://github.com/HHY320411/LunaShellXP/releases/latest)（也可直接使用仓库中的 `dist/LunaShellXP.exe`）

> **v1.1.1 原生分辨率修正（对应本机 2560×1600 / 175%）**：此前 exe manifest 声明 DPI 不感知，Windows 把 1463×914 的逻辑画面整体拉伸成 2560×1600，导致字体、边线和图标发糊，画面比例也与原版 100% 像素不一致。现已启用 Windows GDI Scaling，系统按原生 168 DPI 直接光栅化 GDI/GDI+ 文字与图形；布局仍用 96 DPI 逻辑尺寸，由 Windows 按 175% 显示，笔画清晰度和像素密度与原版 100% 缩放一致。`--render-preview` 输出的 30 张预览也改为真实 **2560×1600** 原生像素。

> **v1.1.2 桌面交互修正**：移除桌面图标上不属于 XP 的圆角半透明蓝块/白色悬停块，改为 Windows XP Luna 的实心选区蓝 `#316AC5` 标签高亮与虚线焦点框；新增拖动空白桌面时的经典半透明蓝色选框（`#316AC5` 填充与边框）；右键菜单高亮改为整行实心 `#316AC5`（不再使用渐变和只覆盖文字区的蓝色条），外框改为 `#ACA899`。

> **v1.1.3 图标与外部窗口审计**：修复桌面“网上邻居”等仍在用自绘近似图标的问题，`IconKind.Network` 现与 `NetworkPlaces` 一样加载原版 XP shell32 图标。拖选时若在桌面外松开左键，选框会立即取消，不会残留。实机通过 XP“运行”打开 Windows 11 画图（`mspaint`）确认：外部 Win11 窗口保持前台、位于 XP 桌面之上、不会被 XP 窗口遮挡，并出现在 XP 任务栏；XP 任务栏仍按设计保持在最上层。

> **v1.1.4 “我的电脑”原版布局修正**：Windows XP 中文版称“我的电脑”（不是“此电脑”）。本次补齐原版 Tiles（平铺）视图的关键细节：驱动器上方新增蓝色“硬盘”分组标题及分隔线；每个驱动器图标右侧现在显示两行信息（卷标/盘符 + “本地磁盘”类型）；左侧“其他位置”补回“我的电脑”入口。窗口标题栏图标、磁盘图标来自原版 shell32 素材。

> **v1.1.5 原版化精修**：桌面右键菜单扩充为“查看（大图标/小图标/平铺/刷新）”“排列图标（名称/大小/类型/修改日期/自动排列）”“刷新”“粘贴”“新建（文件夹/文本文档）”“显示桌面文件”“属性”“返回 Windows 11”；大/小图标模式会真正改变桌面图标尺寸。安全中心改为原版 XP 的白色面板 + 蓝色标题 + 彩色状态文字 + 扁平分隔线，不再使用现代蓝色圆角卡片。日期和时间改为黑色小号数字时钟、红圈标出今天（去掉蓝色胶囊）；声音“音量”页移除大段现代说明文字，恢复“设备音量 / 扬声器设置”分组布局。“我的电脑”驱动器现在严格按盘符 C:、D: 排序，不再按卷标排序。

> **v1.1.6 参照原版截图的布局重做**：对照项目内 `reference/pics_gui_settings_timedate_winxppro-1-1.png` 重写了“日期和时间 属性”：404×348 原始尺寸、三选项卡（日期和时间 / 时区 / Internet 时间）、白底页面、左侧月份下拉与年份微调框、蓝底星期栏与日期表、右侧白底青色刻度模拟时钟与时间微调框、底部当前时区、确定 / 取消 / 应用按钮；三个选项卡均可点击切换。对照 `reference/pics_gui_system_managers_filemanager_winxppro.png` 重做“我的电脑”分组：新增“此计算机上存储的文件”组（共享文档、我的文档），硬盘组按 C:、D: 排序，并支持可移动存储设备分组；状态/详细信息只统计驱动器数量。桌面右键菜单新增“粘贴快捷方式”“新建 → 快捷方式”“图标菜单 → 创建快捷方式”（通过 WScript.Shell 建立真实 .lnk）。

> **v1.1.7 安全中心与声音继续原版化**：查证 2004 年微软 XP SP2 官方资料与中文技术报道（[Microsoft Source SP2 截图](https://news.microsoft.com/source/2004/08/06/microsoft-windows-xp-sp2-screenshots/)、[PChome《深入认识 XP SP2 的安全中心》](https://article.pchome.net/content-20660-all.html)）后，把安全中心改成原版的三部分结构：左侧 **资源**（了解安全详细信息 / 获取最新安全更新 / 获取安全问题答案），右侧 **安全基础**（防火墙 / 自动更新 / 病毒防护及状态、说明），底部 **管理安全设置**（Internet 选项 / 自动更新 / Windows 防火墙）；窗口加大到 704×600。声音“音量”页去掉现代蓝色进度条，改为 XP 标准凹槽轨道与蓝色玻璃滑块，保留刻度、“设备音量”和“扬声器设置”分组。实查说明：XP SP2 时代没有 Defender 界面，原版提供的是 Security Center；因此 Defender 作为“病毒防护”入口保留并回到 Win11 真实安全中心。

> **非微软官方软件。** “Windows XP”“Windows”及原版壁纸、图标、开始按钮等素材的知识产权属于 Microsoft。本项目是个人怀旧 / 界面研究性质的 fan project，不是 XP 内核，也不包含或模拟 XP 系统二进制。素材来源与版权说明见下文。

![LunaShell XP 桌面与开始菜单](docs/screenshots/01-desktop-start-menu.png)

## 这一版按原版 XP 重做了什么

这一版不再使用“自己画一个像 XP 的界面”的近似方案，而是对照微软 *Windows XP Visual Guidelines*、GUIdebook 的 XP 专业版实机截图与原版尺寸逐项校正：

- **桌面**：使用公开归档的原版 *Bliss* 扫描图（4510×3627）按屏幕比例裁剪作为默认壁纸；桌面“我的电脑 / 我的文档 / 网上邻居 / 回收站 / Internet Explorer”图标换成原版 XP 图标。可在“显示属性”里切回内置绘制的“绿丘晴空 / 碧海银沙 / 枫林晚照”，也可选择自己的图片。
- **任务栏**：去掉了非原版的快速启动栏，背景改为由原版任务栏采样得到的蓝色竖向渐变；开始按钮使用原版三态按钮贴图 + 原版 Windows 旗标；托盘为原版青蓝渐变。
- **不再露出 Windows 11 任务栏**：XP 任务栏窗口实际高度为 48px——底部 30px 是 XP 任务栏，上方 18px 是一层绘制真实壁纸的“衣领”，鼠标点击可穿透。这样即使 Windows 11 的 48px 任务栏临时变成 topmost（窗口置顶），它露出的顶部 18px 也会被衣领遮住。启动最早阶段会先临时隐藏 Win11 任务栏，并立即显示一条同为 48px 的蓝色“LunaShell XP 正在启动桌面…”提示条；真正的 XP 任务栏画好后替换提示条，再把 Win11 任务栏显示在遮罩下方。另有 120ms 的轻量 Z-order 看门狗，在 Win11 任务栏偶然跑到遮罩上方时立刻将遮罩重新置顶。
- **窗口标题栏**：原版 30px 高的蓝色渐变（从参考图逐段取色），左侧图标、白色加粗标题、右侧圆角的最小化 / 最大化 / 关闭按钮；非活动窗口为浅蓝渐变。
- **开始菜单**：按照原版 382×478 布局重写——64px 账户头部、白色左列、浅蓝渐变右列、两行带副标题的固定程序、最近使用的程序、底部绿色箭头的“所有程序”，以及位于右下蓝色页脚的“注销 / 关闭计算机”。
- **资源管理器**：工具栏改为原版横排布局（图标在左、文字在右；后退/前进/视图带下拉三角；向上和视图为纯图标按钮）；左侧任务窗格采用原版的蓝底、白色渐变标题条和淡紫卡片；文件列表默认改为 XP **平铺（Tiles）** 视图：48px 大图标 + 右侧换行文件名。
- **计算器**：按照原版“标准型”重做：编辑 / 查看 / 帮助菜单、白色凹陷显示框、`Backspace / CE / C` 行、内存指示格、六列五行蓝框米白按键；内存与清除键为红字、数字与运算键为蓝字，整数结果带 XP 的小数点显示（例如 `56.`）。支持内存、百分比、平方根、倒数、正负号和键盘输入。
- **显示属性**：五个选项卡、带真实壁纸的 CRT 预览、原版缩略图列表、位置与外观按钮；之前“关闭一个窗口后，共享字体被 WinForms 释放，导致后续按钮文字绘制失败”的问题已修复（所有控件现在拥有私有字体副本）。
- **对话框**：打开 / 另存为、运行、搜索、帮助、关于、日期时间、系统属性、文件属性、关机、消息框和输入框统一为 XP Luna 外框与按钮。记事本支持 UTF-8 / GBK 读取、查找、自动换行、字体和状态栏。

更多截图：

| 资源管理器（平铺视图 + 任务窗格） | 计算器 |
| --- | --- |
| ![资源管理器](docs/screenshots/02-explorer-files.png) | ![计算器](docs/screenshots/04-calculator.png) |

| 记事本 | 显示属性 |
| --- | --- |
| ![记事本](docs/screenshots/03-notepad.png) | ![显示属性](docs/screenshots/05-display-properties.png) |

控制面板（v1.1.0：系统图标已替换为原版 shell32 资源，并新增 Windows 安全中心入口）：

![控制面板](docs/screenshots/07-control-panel.png)

v1.1.0 新增的安全接管与注销界面：

| Windows 安全中心（安全只读入口） | 声音和音频设备 属性（真实音量/静音） |
| --- | --- |
| ![Windows 安全中心](docs/screenshots/08-security-center.png) | ![声音和音频设备](docs/screenshots/09-sound-audio-devices.png) |

| 注销 Windows（切换用户 / 注销） | 正在注销（交给 Windows 标准注销前的过渡） |
| --- | --- |
| ![注销 Windows](docs/screenshots/10-logoff.png) | ![正在注销](docs/screenshots/11-logoff-screen.png) |

资源管理器显示在桌面上的效果，以及“另存为”对话框：

![资源管理器在桌面上](docs/screenshots/02b-explorer-on-desktop.png)

![另存为对话框](docs/screenshots/06-save-dialog.png)

> 以上截图由程序内置的离屏预览渲染器（`--render-preview`）使用真实绘制代码生成，全套 30 张离屏预览可复现，不会移动鼠标或打扰当前桌面。预览器不模拟任务栏按钮，所以预览里的任务栏只显示开始按钮与托盘时钟。

## 运行

1. 系统要求：Windows 11 x64，已自带 .NET Framework 4.x（Windows 11 默认包含）。本项目在 Windows 11 家庭中文版、2560×1600 @175% 缩放的实机上开发与测试。
2. 双击 [启动LunaShellXP.cmd](启动LunaShellXP.cmd)，或直接运行 [dist/LunaShellXP.exe](dist/LunaShellXP.exe)。
3. 首次启动会出现一个 XP 风格欢迎气泡；也可以命令行加 `--no-welcome` 跳过。
4. 程序是**运行时 XP 接管**式桌面壳：激活时把当前 Windows 11 可见窗口最小化，显示自己的桌面与置顶任务栏，并在激活期间隐藏 Windows 11 任务栏、屏蔽 Windows 11“设置”与主要现代外壳 UI。Windows 11 的 explorer.exe 没有被关闭，也不会卸载系统组件或写入系统策略；失活或退出后立即恢复 Windows 11 的任务栏、窗口、桌面图标与工作区。

设置保存在 `%APPDATA%\LunaShell\settings.ini`（壁纸、自定义图片路径、壁纸样式、是否显示真实桌面文件、托盘时钟秒数等）。删除该文件可恢复默认设置。

## 快捷键

| 快捷键 | 作用 |
| --- | --- |
| `Ctrl+Alt+Q` | 在 LunaShell XP 与 Windows 11 之间切换（系统全局；激活时也可按） |
| `Ctrl+Alt+Shift+Q` | 备用切换键。如果 `Ctrl+Alt+Q` 已被输入法或游戏覆盖层占用，程序会自动注册这一组合 |
| `Win` | 打开 / 关闭开始菜单 |
| `Win+E` | 打开“我的电脑” |
| `Win+D` | 显示桌面（最小化 / 恢复窗口） |
| `Win+R` | 打开“运行”对话框 |
| `Win+F` | 打开搜索 |
| `Win+I` | 打开 XP“显示 属性”——屏蔽 Windows 11 设置 |
| `Win+S` / `Win+Q` | 打开 XP 搜索——屏蔽 Windows 搜索 |
| `Win+A` | 打开 XP 控制面板——屏蔽 Windows 11 快速设置 |
| `Win+X` | 打开 XP“系统 属性”——屏蔽 Win11 的 Win+X 快捷菜单 |
| `Win+P` | 打开 XP“显示 属性”——屏蔽 Windows 11 投影面板 |
| `Win+Tab` | 在 XP 窗口间循环切换——屏蔽 Windows 11 任务视图 |
| `Alt+Tab` / `Shift+Alt+Tab` | 在 LunaShell XP 的窗口间正向 / 反向切换——替代 Windows 11 任务切换器 |

激活期间，其他未列出的 `Win+…` 组合（如 `Win+V`、`Win+.`、`Win+L` 等）会被吞掉，不再交给 Windows 11。安全注意：`Ctrl+Alt+Del`、UAC 提权、锁屏后的登录界面不由本程序接管；需要锁屏时请按 `Ctrl+Alt+Del` 后选择锁定。

在资源管理器中：`Backspace` 后退，`Alt+←/→` 后退 / 前进，`Alt+↑` 上一级，`F5` 刷新，`Delete` 删除到回收站，`F2` 重命名，`Ctrl+C/X/V` 复制 / 剪切 / 粘贴，`Ctrl+A` 全选，`Ctrl+L` 或 `Ctrl+D` 聚焦地址栏，`Ctrl+N` 新开窗口，`F1` 帮助。

在记事本中：`Ctrl+N / O / S` 新建 / 打开 / 保存，`Ctrl+Shift+S` 另存为，`Ctrl+F` 查找，`F3` 查找下一个，`F5` 插入日期时间，`Ctrl+A` 全选。

## 包含的功能

- **桌面**：显示真实桌面文件和五个 XP 系统图标；单击 / 双击 / 框选 / 右键菜单；新建文件夹、文本文档；重命名、删除到回收站、属性、排列图标、刷新；可在右键菜单里隐藏真实文件，只保留经典系统图标。
- **任务栏与开始菜单**：开始菜单两列全部可点；“所有程序”子菜单、最近使用程序列表、时钟与音量图标、通知气泡；打开的每个窗口都会出现在任务栏上，可点击切换、最小化 / 还原。
- **资源管理器**：我的电脑 / 我的文档 / 我的图片 / 我的音乐 / 桌面 / 控制面板 / 回收站 / 网上邻居；真实磁盘与文件夹浏览；后退 / 前进 / 向上、地址栏、搜索链接、视图切换（平铺 / 图标 / 列表 / 详细信息）、排序、新建、重命名、删除、复制剪切粘贴；详细信息视图带可排序表头；状态栏和 XP 任务窗格。
- **内置程序**：记事本、计算器、图片查看器（缩放 / 旋转 / 上一张下一张 / 另存为）、搜索、资源管理器。
- **系统工具入口**：“画图”“命令提示符”“Internet Explorer”“Windows Media Player”以及开始菜单里的“返回 Windows 11”调用 Windows 自带或默认关联程序；这些外部程序的窗口属于 Windows，不是本项目重绘的 XP 界面。
- **设置与对话框**：显示属性五个选项卡；系统属性；日期和时间；文件和文件夹属性；运行；搜索；帮助和支持；关于；关机对话框；打开 / 另存为；消息框。
- **托盘图标**：右键托盘图标可以“启用 LunaShell XP 桌面 / 返回 Windows 11 桌面 / 退出 LunaShell XP”。

## 恢复 Windows 11 / 退出

- **暂时回到 Windows 11（外壳仍驻留托盘）**：按 `Ctrl+Alt+Q`（被占用时为备用 `Ctrl+Alt+Shift+Q`），或单击开始菜单右下角“注销”后在“注销 Windows”中选择“切换用户”，或选择“关闭计算机”中的“切换用户”。程序会隐藏自己的桌面与任务栏、恢复被它最小化的外部窗口，并恢复 Windows 11 任务栏/图标/工作区。再次按热键即可回到 XP。
- **真正注销 Windows**：开始菜单右下角“注销”→ 选择“注销”→ 阅读并确认警告（先保存所有工作）→ 选择是否保存本外壳记事本中的内容 → 显示短暂的 XP“正在注销...”过渡画面 → 过渡画面**关闭之后**才调用 Windows 标准 `ExitWindowsEx(EWX_LOGOFF)`，不强制结束其他程序。Windows 11 的注销/登录界面、账户和权限不会被替换或修改。若其他程序取消注销，LunaShell XP 会恢复并告知。
- **完全退出（推荐）**：Windows 11 托盘里的 LunaShell XP 图标 →“退出 LunaShell XP”；或在 XP 桌面右键托盘图标退出；或在开始菜单“关闭计算机”中选择“关闭计算机”（第二项，实际含义是退出外壳）。退出时**不会为了退出而重新显示 XP 桌面**；若有未保存的记事本，只会询问一次，选“取消”可中止退出。
- **无热键、无托盘时的安全退出入口**：运行 [恢复Windows11.cmd](恢复Windows11.cmd)，或执行 `dist\LunaShellXP.exe --restore-windows11`。它通过程序内部命名事件请求正在运行的外壳**正常退出**：关闭内置窗口、恢复外部窗口、卸载键盘钩子、注销热键、恢复工作区并释放单实例锁。最多等待 5 秒；如果界面线程卡死或事件无响应，才强制结束 `LunaShellXP.exe` 并按真实任务栏重新恢复 Windows 11（紧急情况下未保存的记事本内容可能丢失）。
- **没有外壳在运行也能修复**：`--restore-windows11` 在没有找到运行中外壳时，会直接重新显示 Windows 11 任务栏/桌面图标并按 `Shell_TrayWnd` 的真实位置重设工作区，适合外壳崩溃或被任务管理器结束后的补救。恢复脚本最后还会调用一份独立的 PowerShell 兜底，即使 exe 无法运行也能结束进程并修复工作区。
- **工作区恢复不依赖可能过期的保存值**：每次返回都会读取真实 Windows 11 任务栏矩形来计算工作区；没有任务栏（例如 explorer 正在重启）时恢复到全屏。独立恢复进程与程序内路径使用同一套恢复函数。旧版 PowerShell 兜底中误用的 `SPI_GETWORKAREA` 已更正为 `SPI_SETWORKAREA`。
- **退出清理是逐项隔离的**：隐藏窗口、恢复外部窗口、恢复工作区、卸载钩子、注销热键、销毁托盘图标各自独立执行；任何一步异常都不会阻断后面的 Windows 11 恢复。程序还处理 Windows 关机/注销消息，并在 `ApplicationExit` / 进程退出时再次恢复工作区作为最后防线。
- 键盘钩子只用于实现 `Win` 系快捷键与 `Ctrl+Alt+Q` 兜底；程序每约 9 秒重新安装钩子，防止 Windows 静默回收低层钩子，并在主热键被占用时启用 `Ctrl+Alt+Shift+Q` 备用组合。退出时会卸载钩子并注销热键。

### 安全退出实机验证（2560×1600 @175%）

- 运行中从真实 Windows 11 桌面执行 `LunaShellXP.exe --restore-windows11`：约 **0.30 秒**完成正常退出，`LunaShellXP` 进程数 1 → 0，工作区保持 `0,0,1463,866`，Win11 任务栏 `Shell_TrayWnd` 可见（`0,866–914`），原窗口恢复。
- 先按 `Ctrl+Alt+Q`：确认回到 Windows 11，进程仍在托盘（1 个）；随后执行 `--restore-windows11`：约 **0.20 秒**从隐藏状态完全退出，进程数 0，工作区与任务栏状态同上。从托盘退出不会闪回 XP 桌面。
- 隔离测试桌面里的隐藏状态正常退出：约 **0.26 秒**完成，进程数 0，日志无异常。
- 无运行实例时执行 `--restore-windows11`、通过 `cmd` 实际运行 `恢复Windows11.cmd`、以及独立 PowerShell 兜底脚本均返回成功；测试结束后确认 `LunaShellXP` 未残留、Win11 任务栏可见、工作区为 1463×866（虚拟坐标）。

### 任务栏闪现 / 残留修复验证（2560×1600 @175%）

- 以 40ms 间隔采样启动过程：启动提示条出现前 Win11 任务栏已隐藏；到约 0.96 秒时，XP 遮罩（窗口矩形 `0,866–914`，topmost）已位于 Win11 任务栏（同为 `0,866–914`，topmost）之上，采样期间没有出现“Win11 可见而 XP 遮罩未覆盖”的状态。
- 在 Win11 任务栏处于 topmost 且位于 XP 任务栏正下方的实测状态下截图：底部仅有 30px XP 任务栏和上方自然衔接的 18px 草地壁纸，没有 Win11 搜索框或任务栏图标渗出。
- 强制把 XP 遮罩从 topmost 降级以模拟被 Win11 任务栏压住：立即可见 `WIN11-ABOVE-XP`；约 120ms 一次的看门狗在 500ms 内将遮罩恢复为 topmost 并回到 Win11 任务栏上方（`XP-ABOVE`）。
- 修改后仍可正常用鼠标点击“开始”按钮并打开重制后的开始菜单；最终版以 `--restore-windows11` 退出耗时约 0.37 秒，进程数 1 → 0，Win11 任务栏可见，工作区 `0,0,1463,866` 不变。`--render-preview` 仍能无错误生成 21 张预览图。

## 深度 XP 接管（强屏蔽模式）

从这一版开始，激活 LunaShell XP 时不再只是“盖住”Windows 11，而是进入可逆的强接管：

- **Windows 11 任务栏真正隐藏**：激活期间 `Shell_TrayWnd` / 副任务栏保持 `SW_HIDE`，每 120ms 的看门狗会重新隐藏 Explorer 误显示的现代任务栏；48px 的 XP 任务栏遮罩和壁纸衣领仍在，用于启动过渡以及 Explorer 重启时的遮挡。失活、正常退出、UI 异常、Windows 关机/注销、`ProcessExit`/`finally` 以及 `--restore-windows11` 都会重新显示真实任务栏。
- **Windows 11“设置”被屏蔽**：`SystemSettings.exe` 以及标题为“设置 / Settings”的 `ApplicationFrameWindow` 一旦出现，会立刻隐藏并通过 `WM_CLOSE` 关闭；随后自动打开 XP“控制面板”（如已经打开则激活现有窗口）。外部程序发起的 `ms-settings:` 请求也会被转到 XP 界面。
- **现代 Win11 外壳 UI 被屏蔽**：`StartMenuExperienceHost`（开始菜单）、`SearchHost` / `SearchApp`（搜索）、`ShellExperienceHost`（快速设置 / 操作中心等）、`Widgets` / `WidgetsBoard`（小组件）以及 Explorer 的 `XamlExplorerHostIslandWindow_WASDK` 宿主窗口，只要出现可见窗口就会被隐藏。安全界面（UAC、锁屏登录、任务管理器）不在此列。
- **用 XP 方式替代**：

| 用户操作 | 强接管下的结果 |
| --- | --- |
| `Win+I` | XP“显示 属性”（主题 / 桌面 / 屏幕保护程序 / 外观 / 设置） |
| `Win+S` / `Win+Q` / `Win+F` | XP“搜索”窗口 |
| `Win+A` | XP“控制面板” |
| `Win+X` | XP“系统 属性” |
| `Win+P` | XP“显示 属性” |
| `Win+Tab`、`Alt+Tab`、`Shift+Alt+Tab` | 在 XP 自身窗口间循环切换，Win11 任务视图/Alt+Tab 不会出现 |
| 其他 `Win+…` | 被吞掉，不会弹出 Win11 界面；Win 键单独按下仍打开 XP 开始菜单 |

- **设置入口重定向**：通过“运行”、资源管理器或外部调用传入的 `ms-settings:*`、`control.exe …`、`*.cpl` 命令不再打开 Win11 设置：`ms-settings:sound` / `audio` / `volume` / `speech` / `voice`、`mmsys.cpl`、`sndvol(.exe)` → XP“声音和音频设备 属性”；`windowsdefender:`、`ms-settings:windowsdefender`、`wscui.cpl` → XP“Windows 安全中心”；`ms-settings:display` / 投影 → XP 显示属性；`dateandtime` / `region` / 语言 → XP 日期和时间；`about` / `system` / `windowsupdate` / `recovery` → XP 系统属性；其余 → XP 控制面板。`control.exe` / `control` 单独输入仍打开 XP 控制面板。
- **外部启动的安全/声音界面也会被接管**：Win11 的 UWP“Windows Security / Windows 安全中心”窗口、旧版 `mmsys.cpl` 的“声音 / Sound”对话框被检测到时只用 `WM_CLOSE` 请求关闭并转到 XP 窗口；不结束 `SecurityHealthService`、Defender、防火墙、音频服务或其后台托盘进程。
- **仍以提示页说明的项目**：Internet 选项、添加或删除程序、用户账户、Windows Update 入口（在“我的电脑”任务窗格中改为打开 XP 安全中心）、打印机和传真、网络连接、屏幕保护程序、高级显示设置等没有完整 XP 替代品的项目，仍以 XP 风格信息框说明“现代设置已被屏蔽，返回 Windows 11 后可修改”，不会打开 Windows 11 的 `ms-settings` 或 legacy `.cpl` 对话框。XP 显示属性中的“屏幕保护程序设置 / Windows 11 显示设置”入口已隐藏；XP 日期和时间里的按钮改为“打开 XP 控制面板”。

> 这是一种**运行时、可逆的 UI 接管**：不修改注册表策略、不卸载 AppX/UWP 包、不停止 Windows 服务、不删除系统文件。退出 LunaShell XP 后所有 Windows 11 功能原样可用。极端情况下如果在强接管期间从任务管理器强杀进程，Win11 任务栏可能仍保持隐藏，运行 [恢复Windows11.cmd](恢复Windows11.cmd) 即可重新显示任务栏并修复工作区。

### 强屏蔽模式实测

- 激活后 `Shell_TrayWnd` 的 `visible=False`，XP 任务栏为唯一可见任务栏；Win11 任务栏背景完全消失，屏幕底部只显示 XP 任务栏与壁纸。
- 从外部执行 `ms-settings:display`：`SystemSettings.exe` 被结束，没有 Settings 窗口残留；XP 控制面板成为前台替代界面。
- 按 `Win+I`：打开 XP“显示 属性”窗口（可见 504×604 XP 属性页），没有打开 Windows 11 设置。设置被屏蔽后自动调出的 XP 控制面板会被复用，不重复叠加同一窗口。
- 修复了打开 XP 设置窗口时共享主题字体被 GDI+ 释放、导致任务栏文字绘制 `ArgumentException` 的问题：`Theme.ConfigureGraphics` 在每次绘制前自愈重建失效字体，并记录诊断；`EmergencyExit` 会先停止定时器并恢复 Win11 任务栏，错误对话框期间不会再被看门狗重新屏蔽。
- 强接管下用 `--restore-windows11` 退出：正常退出并显示 Win11 任务栏、恢复外部窗口和工作区 `0,0,1463,866`，进程数归零。

### v1.0.1：修复所有窗口闪动（高频定时器导致的重绘/视频抖动）

- **根因**：强屏蔽加入后，UI 线程的两个看门狗过于昂贵：120ms 的 Z-order 检查每次在任务栏隐藏后仍遍历约 400 个顶层窗口；每 360ms 的 `Win11Shield` 扫描又会对每个可见窗口调用 `Process.GetProcessById`。实测空闲时 UI 线程 4 秒消耗约 **1.70 秒 CPU**（约一个核心的 43%），造成所有打开窗口的持续重绘/视频掉帧闪动。
- **修复**：任务栏已隐藏时 Z-order 检查直接返回，不再遍历窗口链（只有 Explorer 重新显示任务栏时才做置顶校正）；`Win11Shield` 缓存 PID→进程名（每 30 秒或超过 512 个 PID 才清理），并在读取进程名之前跳过零尺寸的 UWP/Explorer 宿主窗口。
- **实测**：同一台机器、优化后版本空闲 4 秒仅消耗约 **0.047 秒 CPU**（约一个核心的 1.2%，下降约 36 倍）。打开 XP“我的电脑”窗口后连续抓取 8 帧（约 160ms 间隔），相邻帧仅约 0.005%–0.007% 像素变化（来自后台 DSH 页面文字/光标），XP 窗口内容与标题栏没有闪动或消失。
- 安全退出、Win+I → XP 显示属性、外部 `ms-settings:display` 屏蔽等强接管行为保持不变。修复版本为 **v1.0.1**。

### v1.0.2：任务栏色调、托盘与系统软件图标全面复查

- **任务栏色调逐行校准**：主任务栏和通知区域都改为按原版 XP Luna 参考图逐行取色的 30 段渐变（原来主栏只有 9 段近似，顶部偏亮、底部偏浅）。主栏中段保持 `#245EDC`，顶缘 `#3888E9`、底缘 `#1941A5` 与参考图一致；通知区域还原“亮顶缘 → 深中段 → 下缘提亮”的原版青蓝层次。
- **任务按钮色调**：未选中按钮由过亮的蓝→深渐变改为原版实测的亮蓝 `#4D8BF1 → #3A80F4`；已选中/按下按钮改为原版较沉静的 `#1E64D3 → #1A50B8 → #1F55B8`。按钮由 y=3 调整到原版 y=4、保持 24px 高。
- **通知区域重做**：宽度由约 114px 缩到约 92px（原版约 90px），不再是一大块过亮的青色。移除原版托盘中不存在的 Windows 旗标；改为原版样式的蓝色圆形“展开隐藏图标”按钮 + 原版 shell32 扬声器图标 + 右对齐时钟。点击圆形按钮显示通知区域说明，点击扬声器显示声音说明，点击时钟打开 XP“日期和时间 属性”。
- **系统图标替换为原版 shell32 资源**：我的图片、我的音乐、最近的文档、帮助、搜索、运行、打印机、显示/外观、日期和时间、字体、音量、用户账户、添加或删除程序、文件夹、向上一级、资源管理器工具栏搜索/文件夹/视图、属性、删除、网络等，共 22 组图标从原版 `shell32.dll` ICO 资源导出（新增 66 个 PNG 帧，22 组 × 3 个尺寸）；仍保留原版与重绘应用图标的区分。`ASSET_SOURCES.md` 已登记资源编号与来源。
- **其他 UI 复查修复**：关机对话框过长的副标题不再换行重叠；关于对话框中的快捷键与版权声明不再截断；“日期和时间 属性”的两行说明不再溢出卡片；预览渲染器补上控制面板页面和托盘时钟。
- **验证**：22 张离屏预览全部渲染成功（新增控制面板页）。实机激活后 Win11 任务栏保持隐藏；打开“我的电脑”和“显示 属性”正常；点击托盘圆形按钮弹出通知区域说明、点击扬声器弹出声音说明、点击时钟打开“日期和时间 属性”；Win+I 正常打开 XP“显示 属性”，`SystemSettings.exe` 未运行；`--restore-windows11` 正常退出（进程 0，Win11 任务栏与工作区恢复）。v1.0.2 实机空闲 4 秒 CPU 约 0.11 秒（约一个核心的 2.7%），仍远低于 v1.0.0 的 1.70 秒/4 秒。

### v1.1.0：原版微软标志 + 安全接管安全中心 / 声音设备 / 注销

- **所有原版微软标志修正**：之前 About、帮助、系统属性、托盘通知、输入框和启动过渡条使用的是手绘/方块近似旗帜，现已全部改为同一枚高分辨率原版 Windows XP 旗帜素材（`assets/xp/icons/windows-flag.png`，500×442 透明原图）。启动过渡条不再手绘四色方块；通知图标、气泡图标、窗口标题图标一并更新。Internet Explorer 桌面与开始菜单图标直接改用原版 `shell32.dll` 资源 512 的 16/32/48 帧，旧的 480px 红绘 IE 图标已从素材中移除。开始按钮继续使用原版 XP 开始的 25×20 旗帜贴图（与参考截图一致）。
- **XP“Windows 安全中心”**：控制面板新增“Windows 安全中心”入口；采用 XP Luna 蓝底/盾牌样式展示“防火墙 / 自动更新 / 病毒防护”三项，状态统一如实写为“由 Windows 11 管理”，并明确说明不读取或伪造保护等级。安全接管**只改变界面**：不停止任何服务、不改 Defender/防火墙/更新/账户/UAC 设置。点“返回 Windows 11 并打开安全中心…”会先恢复 Windows 11，再用系统自己的 `windowsdefender:` 打开真正的 Windows Security。外部启动的 UWP Windows Security 窗口会被优雅关闭并转到该 XP 页面。
- **XP“声音和音频设备 属性”**：五个选项卡（音量 / 声音 / 音频 / 语音 / 硬件）。音量页通过 Windows Core Audio API 读取并调整**当前默认播放设备**的音量和静音（真实功能）；点击“确定”保留修改，点击“取消”或关闭窗口恢复到打开前的音量和静音，点击“应用”只更新基线。其余选项卡只读显示当前默认播放/录音设备名、声音事件列表和硬件说明；不更改声音方案、驱动、服务或设备分配。控制面板、任务栏扬声器、运行 `mmsys.cpl` / `sndvol(.exe)` 或相关 `ms-settings:` 都会进入这个 XP 对话框；外部启动的旧版 `mmsys.cpl` “声音/Sound”窗口会被优雅关闭并重定向。
- **安全的 Windows 注销**：开始菜单页脚“注销”现在打开 XP 风格“注销 Windows”选择框——选择“切换用户”仅返回 Windows 11 桌面；“注销”会显示带警告的确认框，检查本外壳记事本未保存内容，显示约 0.9 秒 XP“正在注销...”过渡画面；过渡画面在调用系统注销前**先关闭**，避免遮挡其他程序的保存/阻止提权提示。最后只启用本进程的 `SeShutdownPrivilege` 并调用 `ExitWindowsEx(EWX_LOGOFF)`，**不使用任何强制标志**，也不改账户、登录界面、UAC、锁屏或服务。如果其他应用取消了注销，程序收到 `WM_ENDSESSION(wParam=0)` 后会恢复并提示。
- **实测**：30 张离屏预览全部成功。实机运行 `windowsdefender:` 后，原生 UWP“Windows Security”窗口在出现后约 3 秒内消失并打开 XP“Windows 安全中心”；外部 `mmsys.cpl` 同样被转为 XP 声音属性（无残留 rundll32/sndvol 窗口）；实机点击静音复选框成功切换静音、启用“应用(A)”。独立 Core Audio 自测：默认设备“头戴式耳机（AB17X USB Audio）”，读取音量 11%/未静音 → 设为 77%/静音并读回成功 → 恢复 11%/未静音并读回成功。实机从开始菜单点“注销”成功打开 XP 注销选择框。**为避免结束当前工作会话，没有在自动测试中触发最终的真实注销。** 测试前后安全基线一致：`WinDefend`、`mpssvc`、`SecurityHealthService` 仍在运行，三个防火墙配置仍启用；`--restore-windows11` 退出后进程为 0。

## 构建

需要 Windows 自带的 .NET Framework 4.x C# 编译器（`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`），不需要 Visual Studio。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

构建脚本会编译 `src\*.cs`（C# 5、x64、WinExe），并把 `assets\xp\` 下的原版素材作为嵌入资源打进 `dist\LunaShellXP.exe`。输出不依赖工作区里的素材文件，单独复制 exe 即可运行。

开发 / 文档辅助参数：

```powershell
.\dist\LunaShellXP.exe --render-preview D:\some\output\dir
```

使用真实绘制代码离屏生成整套 UI PNG（桌面、开始菜单、资源管理器、计算器、各对话框），不会显示窗口或接管桌面。`--test-no-popup-autohide` 仅供隔离测试桌面上的弹出菜单冒烟测试，普通使用无需加。

目录概览：

- `src\`：全部 C# 源码（29 个文件）。`XpAssets.cs` 读取嵌入原版素材，`Icons.cs` 与 `Theme.cs` 为基础视觉，`ShellController.cs` 为外壳核心，`Recovery.cs` 为安全退出 / Windows 11 恢复，`BootCover.cs` 为启动阶段的临时遮罩，`Win11Shield.cs` 为设置 / Win11 现代外壳窗口屏蔽层，`StartMenu.cs`、`Explorer*.cs`、`Notepad.cs`、`Calculator.cs`、`DisplayProperties.cs` 等为各界面。
- `assets\xp\`：原版 Bliss、开始按钮三态贴图、开始徽标、XP 系统 / 应用图标；来源与版权见 [assets/xp/ASSET_SOURCES.md](assets/xp/ASSET_SOURCES.md)。
- `dist\LunaShellXP.exe`：最终可执行文件。
- `docs\screenshots\`：README 使用的最终截图。
- `reference\` 与 `tests\` 只存在于开发机（参考截图、测试脚本），已在公开仓库的 `.gitignore` 中排除，不是运行或构建依赖。

## 与原版 XP 的差异和已知限制

- 这是以原版 XP 为视觉标尺重写的 **Luna 主题桌面壳**，不是 Windows XP 的完整复刻：没有 XP 的登录界面、完整安全中心管理、驱动模型、DirectX 9、系统还原等，也不能直接安装运行 XP 的程序和驱动。随附的内置程序是为本外壳编写的 WinForms 程序。v1.1.0 的“Windows 安全中心”是只读 XP 风格入口；真正的防火墙/更新/Defender 开关仍必须回到 Windows 11 安全中心。
- 运行时接管依赖 Win32 低级键盘钩子、窗口枚举与置顶遮罩；`Ctrl+Alt+Del`、UAC 提权与锁屏/登录/注销后的 Windows 11 界面仍属于 Windows，不会被拦截或替换。Windows Update、驱动、音频/网络等后台系统服务也继续由 Windows 11 运行；“声音和音频设备 属性”只能调整当前默认播放设备的音量与静音，不能更改驱动/设备分配；“注销”调用 Windows 标准注销 API，最终登录界面为 Windows 11。任务栏通知区域只绘制音量 / 时钟等简化图标，不包含网络、输入法、后台程序等完整系统托盘。
- 图标位置、控件间距、字体渲染来自实际截图测量和本机可用的宋体 / Tahoma；不同 DPI、分辨率和系统字体下会有细微差异。标题栏渐变、开始菜单分区、工具栏、任务窗格、计算器布局已是按原版比例重做，但菜单动画、渐变光泽、Aero 之外的某些微动效仍为近似实现。
- 原版壁纸和图标是位图素材，在大幅放大、极端分辨率下可能看出扫描或缩放痕迹。
- 搜索、图片查看器、文件操作等是实用简化版；它们可以完成主要操作，但不等同于原版功能完整度。画图、命令提示符、浏览器和媒体播放器只是系统程序入口，并未内置 XP 版本的这些程序。
- 没有代码签名；Windows SmartScreen 可能在首次运行下载的 exe 时提示，请自行判断。

## 素材来源与版权

本项目**源代码**为原创，以 MIT License 发布，详见 [LICENSE](LICENSE)（仅适用于源代码，不授予任何商标或原版美术素材的权利）。下列原版素材归 Microsoft 及相关权利人所有，仅用于个人怀旧、学习与界面研究，不包含在 MIT 许可内，请勿将其用于商业再分发：

- 原版 **Bliss** 扫描图、开始按钮三态贴图、开始旗标与 XP 系统 / 应用图标：来自 GitHub 项目 [wieslawsoltes/WinXp](https://github.com/wieslawsoltes/WinXp) 的公开素材归档（`dist/assets` 等目录）。更详细记录见 [assets/xp/ASSET_SOURCES.md](assets/xp/ASSET_SOURCES.md) 与 [NOTICE.md](NOTICE.md)。
- 开始菜单与任务栏原版采样参考：Microsoft *Windows XP Visual Guidelines* 的 `whn_startmenu.jpg`、`cto_Taskbar.jpg`，经 [Retrospace 的公开归档](https://www.retrospace.net/download/WebApplications/WindowsXPDesignGuidelines/Content/Media/content_media/whn_startmenu.jpg) 获取。
- 窗口、资源管理器、记事本、计算器、运行、搜索、显示属性等实机截图参考：[GUIdebook 的 Windows XP Professional 截图页](https://guidebookgallery.org/screenshots/winxppro)。
- XP.css 仅作为样式参考查阅，未被打包进程序。

`LunaShell XP` 不是 Microsoft 官方产品，也不是 Microsoft 认可或赞助的项目。原版 Windows XP 的商标、界面设计与美术资产均属于其各自权利人。
