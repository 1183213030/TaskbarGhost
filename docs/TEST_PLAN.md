# 测试与验收报告 (v1.0.0)

## 分阶段验收汇总

### Phase 0（项目初始化）
- [x] `.NET 10` (`net10.0-windows`, `x64`) 编译通过。
- [x] 空白主窗口可正常启动与关闭。
- [x] `xUnit` 测试项目正常运行并通过。

### Phase 1（窗口发现）
- [x] 使用 `EnumWindows` 发现可见、有标题的顶层应用窗口，过滤 Shell (`Progman`/`WorkerW`/`Shell_TrayWnd`)、DWM Cloaked (`DWMWA_CLOAKED`)、非 `WS_EX_APPWINDOW` 工具/附属窗口及自身进程。
- [x] 列表显示窗口标题、进程名、可执行文件路径、十六进制 HWND、PID 与窗口类名；优先使用 `QueryFullProcessImageName` 读取路径，权限不足时保留进程名且路径留空。
- [x] 实机确认 Chrome（多窗口独立 HWND）、微信 (`Weixin.exe`)、Windows 文件资源管理器 (`CabinetWClass`)、VS Code、WinForms 等运行应用的窗口识别准确。

### Phase 2（任务栏按钮管理）
- [x] `ITaskbarList` COM (`HrInit` / `DeleteTab` / `AddTab`) 封装完成，全程不修改 `WS_EX_TOOLWINDOW`。
- [x] `TaskbarManager` 与 `WindowStateStore` 实现状态跟踪、重复隐藏/恢复保护、HWND 复用（PID 校验）拦截与失败状态保留。
- [x] Windows 10 22H2 实机 MSAA 验证 Chrome 单窗口与记事本：`DeleteTab` 后任务栏按钮消失且窗口保持可见、`ExStyle` 不变、`AltTabEligible=True`；`AddTab` 后任务栏按钮恢复。

### Phase 3（窗口隐藏与恢复）
- [x] 封装 `GetWindowPlacement` / `SetWindowPlacement` / `ShowWindow(SW_HIDE / SW_SHOW)` / `SetForegroundWindow`，不调用 `Process.Kill()` 或关闭窗口。
- [x] 实现 `WindowVisibilityManager`、`WindowManager` 与系统托盘 `TrayContextMenu`。
- [x] Windows 10 22H2 实机验证记事本（普通态 `ShowCmd=1`）与 Chrome（最大化态 `ShowCmd=3`）：隐藏后窗口与任务栏按钮消失且进程保活；恢复后可见性、`ShowCmd` 与 `NormalPosition` 坐标完全一致（`MatchRect=True`）。

### Phase 4（主界面与规则系统）
- [x] 完成 Fluent 轻亮卡片式主界面（左侧导航、4 概览卡片、胶囊筛选与搜索、双缓冲防闪烁表格、右键菜单、同进程批量操作、已隐藏页与设置页，全程纯矢量线条图标无 Emoji）。
- [x] 实现 `RuleEngine`、`RuleEditorForm`、`ConfigurationService`（原子写入与备份）及每 1 秒后台非阻塞定时扫描。
- [x] 实机视觉截图核查修复了顶栏右侧布局、PID 列宽与退出配置保存顺序问题。

### Phase 5（稳定性与安全）
- [x] 实现 `RecoveryService`、`LoggingService`、`StartupService`、`HotKeyManager`、`TaskbarCreated` 与休眠恢复监听、安全退出告警与全局异常日志。
- [x] 自动化实机验证模拟崩溃启动恢复、Win32 全局快捷键冲突拦截（`1409`）与 Explorer 重启重建。

### Phase 6（打包发布）
- [x] Release x64 编译通过（0 警告、0 错误），`28 / 28` 项 xUnit 测试全部通过。
- [x] 完成 `framework-dependent-win-x64`（0.30 MB / 0.13 MB ZIP / 启动 652 ms）、`self-contained-win-x64`（117.43 MB / 47.63 MB ZIP / 启动 3131 ms）与 `self-contained-singlefile-win-x64`（110.88 MB / 43.79 MB ZIP / 启动 1387 ms）三种发布模式打包对比，确定 **`self-contained-singlefile-win-x64`** 为普通 Windows 10 用户推荐包。
- [x] 三份 Release 发布版 `TaskbarGhost.exe` 全部在 Windows 10 22H2 实机启动并正常 `WM_CLOSE` 退出（`ExitCode=0`），已生成 `releases/SHA256SUMS.txt`；依赖检查确认零第三方 NuGet 运行时依赖。

## 实机兼容性测试矩阵（Windows 10 22H2 x64，普通用户权限）

| 应用类型 | 实测目标 | 窗口发现 | 模式二（仅隐藏任务栏） | 模式三（隐藏与恢复） | 备注 |
|---|---|---|---|---|---|
| 浏览器（Chromium） | Google Chrome（多窗口） | 通过（按 HWND 独立识别） | 通过（单窗口独立隐藏与恢复，ExStyle 不变） | 通过（保留最大化状态与坐标，进程保活） | 实机 MSAA 与 `WINDOWPLACEMENT` 验证 |
| 即时通讯（Qt） | 微信 (`Weixin.exe`) | 通过 | 通过（`DeleteTab`/`AddTab` 正常，ExStyle 不变） | 机制一致（未强行中断用户聊天窗口） | 实机验证 |
| 系统文件管理器 | Windows 文件资源管理器 (`CabinetWClass`) | 通过（已排除 `Progman`） | 通过（`DeleteTab`/`AddTab` 正常，ExStyle 不变） | 机制一致 | 实机验证 |
| 普通 Win32 应用 | 记事本 (`notepad.exe`) | 通过 | 通过（任务栏按钮消失与复原） | 通过（`ShowCmd=1` 坐标完全还原，进程保活） | 实机 MSAA 验证 |
| WinForms 应用 | 独立 WinForms STA 窗体 / `WebView2Host` | 通过 | 通过（实时集成测试） | 通过（含模拟崩溃启动恢复） | 自动化实机验证 |
| 微软浏览器 / WPF | Microsoft Edge / 独立 WPF 应用 | 未运行（待按需启动复核） | 未运行 | 未运行 | 当前测试环境未启动，如实记录不虚构 |
| 高权限 / UWP Cloaked | 管理员窗口 / `TextInputHost` | UWP Cloaked 已过滤；高权限保留进程名 | 权限不足时不提权并返回提示 | 权限不足时返回 `AccessDenied` | 符合安全边界 |

## 核心功能验收矩阵（T001–T012）

| 编号 | 测试项目 | 验收标准 | 阶段 | 状态 |
|---|---|---|---|---|
| T001 | 枚举运行窗口 | 正确发现普通桌面窗口 | Phase 1 | 通过 |
| T002 | 识别进程 | 正确显示进程名称和完整路径 | Phase 1 | 通过 |
| T003 | 隐藏任务栏按钮 | 窗口仍可见，任务栏按钮消失 | Phase 2 | 通过（实机 Chrome & 记事本） |
| T004 | 恢复任务栏按钮 | 任务栏按钮重新出现 | Phase 2 | 通过（实机 Chrome & 记事本） |
| T005 | Alt+Tab | 模式二下仍可通过 Alt+Tab 切换 | Phase 2 | 通过（ExStyle 不变 + AltTab 资格验证） |
| T006 | 隐藏窗口 | 窗口消失，进程继续运行 | Phase 3 | 通过（实机 Chrome & 记事本） |
| T007 | 恢复窗口 | 窗口状态与位置正常恢复 | Phase 3 | 通过（普通态 & 最大化态坐标一致） |
| T008 | 多窗口 | 同进程多窗口独立管理 | Phase 2/3/4 | 通过（实机 Chrome 多窗口 + 单元测试） |
| T009 | 自动规则 | 新窗口按路径规则自动处理 | Phase 4 | 通过（严格完整路径匹配 + 单元测试） |
| T010 | 托盘菜单 | 托盘菜单可恢复单个/全部隐藏窗口 | Phase 3/4 | 通过（STA 托盘子菜单测试 + 实机挂载） |
| T011 | 退出程序 | 正常退出时恢复所有受控窗口 | Phase 5 | 通过（含失败告警与 Release EXE 实测） |
| T012 | Explorer 重启 | 重新初始化 `ITaskbarList` 并恢复状态 | Phase 5 | 通过（`TaskbarCreated` + 重建测试） |
