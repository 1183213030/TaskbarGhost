# TaskbarGhost

> 免费、开源、轻量级的 Windows 10 (x64) 任务栏图标与窗口显示管理工具。

**项目代号：** TG-001  
**版本：** v1.4.0  
**技术栈：** C# / WinForms / .NET 10 LTS (`net10.0-windows`) / x64 / Win32 P/Invoke & `ITaskbarList` COM（零第三方运行时依赖）  
**当前阶段：** Phase 6（打包发布完成）

---

## 核心原则

TaskbarGhost 仅管理窗口显示状态与任务栏呈现状态，不干涉其他软件的运行生命周期：

- 不使用 DLL 注入、驱动加载或挂钩第三方进程
- 不修改第三方软件文件或 Windows 系统文件
- 不终止或暂停第三方进程（严禁 `Process.Kill()` 或通过关闭窗口实现隐藏）
- 默认以普通用户权限运行，不声明 `requireAdministrator`，不主动提权
- 所有受控窗口可随时恢复，正常退出自动全量恢复，异常崩溃后下次启动自动尝试恢复

---

## 核心功能

1. **模式一：正常显示（Normal）**：窗口与任务栏按钮正常显示。
2. **模式二：仅隐藏任务栏按钮（TaskbarOnly）**：通过 `ITaskbarList` COM (`DeleteTab` / `AddTab`) 仅移除任务栏按钮，**不修改 `WS_EX_TOOLWINDOW`**，窗口保持可见且默认保留 `Alt+Tab` 切换。
3. **模式三：隐藏窗口到后台（HideWindow）**：保存完整 `WINDOWPLACEMENT` 后调用 `ShowWindow(SW_HIDE)`，目标进程继续运行，可通过主界面、托盘菜单或全局快捷键随时恢复原始位置与最大化状态。
4. **浏览器多配置与独立标签页识别（v1.2.0 新增）**：
   - 通过 Windows `SHGetPropertyStoreForWindow` (`AppUserModelID`) 与 UI Automation（跳过网页 DOM，零第三方依赖），自动分辨同一浏览器进程（Chrome / Edge / Firefox / Brave 等）下不同用户配置文件（如 `xi`、`lin (用户1)`）、当前地址栏 URL 以及窗口内所有独立标签页；
   - 支持按标签页/配置/URL 搜索筛选、点击行查看窗口全部标签页并一键“定位窗口”、右键按浏览器配置分组批量隐藏/恢复，以及在自动规则中按配置名或标签页/URL 关键词精细匹配。
5. **按软件完整路径自动规则**：支持新建、编辑、删除、启用/禁用、手动应用与每 1 秒非阻塞自动扫描；自动应用强制校验完整可执行文件路径，防止误操作同名程序；手动恢复后内置防回弹覆盖机制。
6. **无任务栏窗口快速切换、系统托盘与快捷方式（v1.4.0 升级）**：
   - **默认“窗口继续显示、仅隐藏任务栏图标”体验**：按 `Ctrl+Alt+H` 默认仅隐藏当前窗口的任务栏图标（窗口保持显示与可操作，亦可在设置页切换为隐藏整个窗口）；
   - **切回无任务栏窗口时不恢复任务栏图标**：按 `Ctrl+Alt+R` 呼出快速切换浮窗、或在托盘右键 **“无任务栏窗口（点击置前）”**、或在主界面双击条目，均可立即将目标窗口置前打开（若已最小化则还原）且**继续保持任务栏图标隐藏**；仅在主动点击“恢复任务栏图标”时才恢复图标；
   - **TaskbarGhost 自身仅隐藏任务栏**：顶栏提供一键 **“隐藏自身任务栏”** 按钮（基于 `ITaskbarList.DeleteTab` 实现，主窗口保持可见、保留 `Alt+Tab` 且不丢失全局快捷键），同时保留“隐藏到托盘”与 `Ctrl+Alt+T` 一键显隐主界面；
   - **桌面与开始菜单快捷方式**：支持在设置页一键创建/移除桌面与开始菜单快捷方式（含原生 `.ico` 图标），发布包内亦附带 `create-shortcut.ps1` 一键脚本。
6. **稳定性与异常恢复**：
   - 持久化恢复状态（`%LocalAppData%\TaskbarGhost\recovery-state.json`），异常崩溃重启后按 `HWND + PID` 校验自动恢复；
   - 监听 `TaskbarCreated` 消息与系统休眠恢复事件，在 `explorer.exe` 重启后自动重建 `ITaskbarList` 并恢复受控状态；
   - 按天记录轻量文件日志（`%LocalAppData%\TaskbarGhost\logs\`）。

---

## 安装与使用说明

### 1. 发布方式对比（Windows 10 22H2 x64 实测）

| 发布模式 | 文件数 | 目录体积 | ZIP 体积 | 实测冷启动 | 运行前置条件 | 适用场景 |
|---|---|---|---|---|---|---|
| `self-contained-singlefile-win-x64`（**推荐**） | 3 | 110.88 MB | 43.79 MB | ~1.39 s | 零外部运行时依赖，开箱即用 | **推荐给普通 Windows 10 用户**：免装 .NET 10 Desktop Runtime，单 EXE 便于分发与校验 |
| `framework-dependent-win-x64` | 6 | 0.30 MB | 0.13 MB | ~0.65 s | 需已安装 .NET 10 Windows Desktop Runtime (x64) | 极简超轻量，适合已安装 .NET 10 运行时的用户或开发者 |
| `self-contained-win-x64` | 272 | 117.43 MB | 47.63 MB | ~3.13 s | 零外部运行时依赖 | 独立目录展开版，无需单文件自解压 |

### 2. 安装与运行

1. 下载并解压对应版本的发布压缩包（推荐使用 `TaskbarGhost-self-contained-singlefile-win-x64.zip`）至任意普通用户可写目录（如 `D:\Tools\TaskbarGhost\`）。
2. 可选：使用 `SHA256SUMS.txt` 校验 `TaskbarGhost.exe` 或 `.zip` 完整性。
3. 直接双击运行 `TaskbarGhost.exe`（无需管理员权限）。
4. 在“窗口管理”中选择目标窗口进行单窗口或同进程批量操作，或在“自动规则”中按完整路径配置软件规则。

### 3. 卸载与数据清理

1. 正常退出 TaskbarGhost（退出时会自动恢复全部已隐藏窗口与任务栏按钮）。
2. 如曾开启“开机自动启动”，先在设置页关闭该开关（或清理注册表 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 中的 `TaskbarGhost` 项）。
3. 删除程序解压目录即可完成卸载；如需一并清除个人配置、日志与备份，可删除 `%LocalAppData%\TaskbarGhost` 目录。

---

## 可重复构建、测试与发布

### 环境要求

- 操作系统：Windows 10 22H2 (x64)
- SDK：.NET 10 SDK (`net10.0-windows`, `x64`)

### 常用命令

```powershell
# 编译（Debug x64）
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1

# 编译并运行全部自动化测试（Debug / Release x64）
powershell -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -Configuration Release

# 发布推荐的单文件独立版（自动生成 ZIP 与 SHA256SUMS.txt）
powershell -ExecutionPolicy Bypass -File .\scripts\publish.ps1 -Mode self-contained -SingleFile

# 发布极简框架依赖版（0.30 MB，需 .NET 10 Desktop Runtime）
powershell -ExecutionPolicy Bypass -File .\scripts\publish.ps1 -Mode framework-dependent
```

---

## 目录结构

```text
TaskbarGhost/
├── README.md
├── LICENSE
├── CHANGELOG.md
├── .gitignore
├── TaskbarGhost.sln
├── docs/                        # 规格、架构、API、UI、安全与测试报告文档
├── src/
│   └── TaskbarGhost/
│       ├── Program.cs
│       ├── UI/                  # Fluent 轻亮卡片主界面、规则编辑器、托盘菜单与自绘矢量控件
│       ├── Core/                # 窗口发现、任务栏管理、窗口隐藏/恢复、状态仓库、规则引擎与调度器
│       ├── Native/              # Win32 P/Invoke、WINDOWPLACEMENT、ITaskbarList COM 与 HotKeyManager
│       ├── Models/              # 窗口信息、状态、规则、配置与操作结果模型
│       └── Services/            # ConfigurationService、RecoveryService、LoggingService、StartupService
├── tests/
│   └── TaskbarGhost.Tests/      # xUnit 单元测试与实机 STA 集成测试
├── scripts/
│   ├── build.ps1                # 编译脚本
│   ├── verify.ps1               # 编译与测试验证脚本
│   └── publish.ps1              # 多模式发布、ZIP 打包与 SHA256 生成脚本
└── releases/                    # 本地发布产物与 SHA256SUMS.txt 输出目录（Git 忽略大体积二进制）
```

## 开发路线图

- [x] **Phase 0**：项目初始化（目录结构、.NET 10 WinForms 空白主窗口、xUnit 测试框架、构建脚本与文档）
- [x] **Phase 1**：窗口发现（`EnumWindows`、DWM Cloaked/Shell/工具窗口过滤、完整路径进程识别）
- [x] **Phase 2**：任务栏按钮管理（`ITaskbarList` COM `DeleteTab` / `AddTab`、状态跟踪与防重保护）
- [x] **Phase 3**：窗口隐藏与恢复（`SW_HIDE` / `SW_SHOW`、`WINDOWPLACEMENT` 保存还原与托盘恢复）
- [x] **Phase 4**：主界面与规则系统（Fluent 极简轻亮卡片 UI、路径规则引擎、1s 非阻塞扫描与 JSON 持久化）
- [x] **Phase 5**：稳定性与安全（崩溃恢复、Explorer 重启检测、全局快捷键冲突处理、文件日志与兼容性测试）
- [x] **Phase 6**：打包发布（Release 编译、发布方式对比、独立发布包、安装/卸载说明与 SHA256 校验值）

## 许可证

本项目基于 [MIT License](LICENSE) 开源。
