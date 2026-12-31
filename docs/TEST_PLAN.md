# 测试与验收计划

## Phase 0 验收项
- [x] `.NET 10` (`net10.0-windows`, `x64`) 编译通过。
- [x] 空白主窗口可正常启动与关闭。
- [x] `xUnit` 测试项目正常运行并通过。

## 核心功能验收矩阵（Phase 1–5 逐步验证）

## Phase 1 验证结果
- [x] 使用 `EnumWindows` 发现可见、有标题的顶层应用窗口，过滤 Shell (`Progman`/`WorkerW`/`Shell_TrayWnd`)、DWM Cloaked (`DWMWA_CLOAKED`)、非 `WS_EX_APPWINDOW` 工具/附属窗口及自身进程。
- [x] 列表显示窗口标题、进程名、可执行文件路径、十六进制 HWND、PID 与窗口类名；优先使用 `QueryFullProcessImageName` 读取路径，权限不足时保留进程名且路径留空。
- [x] 自动化测试验证过滤规则、路径降级行为及实机窗口发现（6/6 xUnit 测试通过）。
- [x] 实机确认 Chrome（多窗口独立 HWND）、微信 (`Weixin.exe`)、Windows 文件资源管理器 (`CabinetWClass`)、VS Code、WinForms 等正在运行应用的窗口识别准确；Edge 当前未运行，可在需要时补充启动确认。

## Phase 2 验证结果
- [x] `ITaskbarList` COM (`HrInit` / `DeleteTab` / `AddTab`) 封装完成，全程不修改 `WS_EX_TOOLWINDOW`。
- [x] `TaskbarManager` 与 `WindowStateStore` 实现状态跟踪、重复隐藏/恢复保护、HWND 复用（PID 校验）拦截与失败状态保留。
- [x] T003 / T004 / T008 实机验证（Windows 10 22H2）：对实机 Chrome 多窗口中的单个 HWND 及记事本执行 `DeleteTab` 后，通过任务栏 MSAA 确认对应任务栏按钮消失且同进程其余 Chrome 窗口不受影响、窗口保持可见；执行 `AddTab` 后任务栏按钮恢复。
- [x] T005 Alt+Tab 验证：实机确认 `DeleteTab` 前后 `ExStyle` 不变（无 `WS_EX_TOOLWINDOW` 写入）、窗口可见、非 Cloaked 且满足 Windows Alt+Tab 根拥有者弹出资格（可配合人工按 `Alt+Tab` 直观复核）。
- [x] 自动化测试：`13 / 13` 项 xUnit 测试通过（含 `TaskbarManager` 单元测试与实机 WinForms STA 窗口 `ITaskbarList` 集成测试）；主程序实机启动并正常退出。

## Phase 3 验证结果
- [x] 封装 `GetWindowPlacement` / `SetWindowPlacement` / `ShowWindow(SW_HIDE / SW_SHOW)` / `SetForegroundWindow`，严禁调用 `Process.Kill()` 或关闭窗口。
- [x] 实现 `WindowVisibilityManager`、`WindowManager` 与系统托盘 `TrayContextMenu`（支持打开主界面、已隐藏窗口子菜单逐个恢复、恢复全部窗口、安全退出）。
- [x] T006 / T007 实机验证（Windows 10 22H2）：实机记事本（普通态 `ShowCmd=1`）与 Chrome（最大化态 `ShowCmd=3`）执行 `SW_HIDE` 后均从桌面和任务栏消失且进程持续运行（`ProcessAlive=True`）；恢复后 `IsWindowVisible=True`，原始 `ShowCmd` 与 `NormalPosition` 坐标完全一致（`MatchRect=True`），任务栏按钮同步复原。
- [x] 回归测试（T003 / T004 / T005 / T010 / T011）：实机复测 Chrome `DeleteTab` / `AddTab` 及 `ExStyle` 零改动通过；托盘菜单动态子菜单重建与点击恢复测试通过；`TaskbarGhost.exe` 启动并安全退出（`ExitCode=0`）。
- [x] 自动化测试：`19 / 19` 项 xUnit 测试全部通过（0 警告、0 错误）。

## Phase 4 验证结果
- [x] 完成 Fluent 轻亮卡片式主界面（左侧导航栏、顶部 4 卡片概览与自动规则开关、胶囊筛选与搜索栏、双缓冲防闪烁窗口表格、右键菜单、同进程批量操作、已隐藏窗口恢复页及设置页，全程纯矢量线条图标无 Emoji）。
- [x] 实现规则引擎 `RuleEngine` 与 `RuleEditorForm`：支持规则新建/编辑/删除/启用禁用/手动应用/自动应用，严格校验完整可执行文件路径以防误操作同名程序，并加入人工恢复防回弹覆盖保护。
- [x] 实现 `ConfigurationService` JSON 配置原子读写、损坏备份与重置备份，以及每 1 秒后台非阻塞定时扫描新窗口（T009）。
- [x] 托盘菜单补齐“暂停/启用自动规则”与“设置”入口（T010）。
- [x] 实机截图视觉审查与回归验证：修复了顶栏右侧徽章布局、PID 列宽与退出时误覆盖 `AutoRulesEnabled` 配置的缺陷；`24 / 24` 项 xUnit 测试全部通过（0 警告、0 错误），主程序实机启动、渲染与安全退出通过。

## Phase 5 验证结果
- [x] 持久化异常恢复（`RecoveryService`）：每次隐藏/恢复操作自动同步 `recovery-state.json`，启动时按 `HWND + PID` 校验并自动恢复上次异常退出遗留窗口；恢复失败时保留记录不静默丢弃；实机 STA 模拟崩溃恢复测试通过（位置与可见性完全还原）。
- [x] Explorer 重启与休眠恢复（T012）：监听 `TaskbarCreated` 与 `SystemEvents.PowerModeChanged`，触发后重建 `ITaskbarList` COM 并重新应用受控窗口任务栏状态，同时重挂托盘图标。
- [x] 全局快捷键与冲突处理（`HotKeyManager`）：默认支持 `Ctrl+Alt+H` / `Ctrl+Alt+R` / `Ctrl+Alt+Shift+R` 且支持在设置页自定义；实机 Win32 快捷键注册与 `ERROR_HOTKEY_ALREADY_REGISTERED (1409)` 冲突拦截测试通过。
- [x] 安全退出与文件日志（T011 / `LoggingService`）：按顺序停止扫描、保存配置、注销快捷键、全量恢复受控窗口（失败时记录错误日志并弹窗告警且保留恢复记录）、释放托盘图标并写入 `%LocalAppData%\TaskbarGhost\logs\taskbarghost-yyyyMMdd.log`。
- [x] 自动化测试：`28 / 28` 项 xUnit 测试全部通过（0 警告、0 错误）。

## 实机兼容性测试记录（Windows 10 22H2 x64，普通用户权限）

| 应用类型 | 实测目标 | 窗口发现 | 模式二（仅隐藏任务栏） | 模式三（隐藏与恢复） | 备注 |
|---|---|---|---|---|---|
| 浏览器（Chromium） | Google Chrome（多窗口） | 通过（按 HWND 独立识别） | 通过（单窗口独立隐藏与恢复，ExStyle 不变） | 通过（保留最大化状态与坐标，进程保活） | 实机 MSAA 与 `WINDOWPLACEMENT` 验证 |
| 即时通讯（Qt） | 微信 (`Weixin.exe`) | 通过 | 通过（`DeleteTab`/`AddTab` 正常，ExStyle 不变） | 机制一致（未强行中断用户聊天窗口） | 实机验证 |
| 系统文件管理器 | Windows 文件资源管理器 (`CabinetWClass`) | 通过（已排除 `Progman`） | 通过（`DeleteTab`/`AddTab` 正常，ExStyle 不变） | 机制一致 | 实机验证 |
| 普通 Win32 应用 | 记事本 (`notepad.exe`) | 通过 | 通过（任务栏按钮消失与复原） | 通过（`ShowCmd=1` 坐标完全还原，进程保活） | 实机 MSAA 验证 |
| WinForms 应用 | 独立 WinForms STA 测试窗体 / `WebView2Host` | 通过 | 通过（实时集成测试） | 通过（含模拟崩溃启动恢复） | 自动化实机验证 |
| 微软浏览器 / WPF | Microsoft Edge / 独立 WPF 应用 | 待按需启动验证 | 待按需启动验证 | 待按需启动验证 | 当前测试环境未运行，未虚构结果 |
| 高权限 / UWP Cloaked | 管理员窗口 / `TextInputHost` | UWP Cloaked 已过滤；高权限保留进程名 | 权限不足时不提权并返回提示 | 权限不足时返回 `AccessDenied` 并保留安全边界 | 符合 `docs/SECURITY.md` |

| 编号 | 测试项目 | 验收标准 | 阶段 |
|---|---|---|---|
| T001 | 枚举运行窗口 | 正确发现普通桌面窗口 | Phase 1 |
| T002 | 识别进程 | 正确显示进程名称和完整路径 | Phase 1 |
| T003 | 隐藏任务栏按钮 | 窗口仍可见，任务栏按钮消失 | Phase 2 |
| T004 | 恢复任务栏按钮 | 任务栏按钮重新出现 | Phase 2 |
| T005 | Alt+Tab | 模式二下仍可通过 Alt+Tab 切换 | Phase 2 |
| T006 | 隐藏窗口 | 窗口消失，进程继续运行 | Phase 3 |
| T007 | 恢复窗口 | 窗口状态与位置正常恢复 | Phase 3 |
| T008 | 多窗口 | 同进程多窗口独立管理 | Phase 2/3 |
| T009 | 自动规则 | 新窗口按路径规则自动处理 | Phase 4 |
| T010 | 托盘菜单 | 托盘菜单可恢复单个/全部隐藏窗口 | Phase 3/4 |
| T011 | 退出程序 | 正常退出时恢复所有受控窗口 | Phase 5 |
| T012 | Explorer 重启 | 重新初始化 `ITaskbarList` 并恢复状态 | Phase 5 |
