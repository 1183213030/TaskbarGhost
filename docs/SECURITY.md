# 安全边界与回滚方案

## 1. 权限与安全边界
- 默认以普通用户权限运行，不声明 `requireAdministrator`，不主动提权。
- 遇到高权限（管理员）目标窗口时，在窗口发现中保留进程名、路径留空；操作返回 `AccessDenied` 并记录日志提示用户，不尝试绕过 UIPI。
- 不进行 DLL 注入、驱动加载、系统文件修改或第三方程序文件修改。
- 严禁调用 `Process.Kill()` 或通过 `WM_CLOSE` 关闭目标窗口来实现隐藏；目标进程始终保持正常运行。
- 自动规则严格校验完整可执行文件路径，防止仅凭进程名误操作同名程序。
- 开机自启动默认关闭，启用时仅写入当前用户 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`，不修改 `HKLM` 或系统核心注册表。

## 2. 持久化恢复与安全退出机制
- **实时持久化（`RecoveryService`）**：`WindowStateStore` 每次发生受控状态变更时，通过临时文件原子替换写入 `%LocalAppData%\TaskbarGhost\recovery-state.json`，保存 `HWND`、`PID`、完整进程路径、标题、类名、原始 `WINDOWPLACEMENT`、任务栏/窗口隐藏标志与时间戳。
- **启动崩溃恢复**：程序启动时自动读取 `recovery-state.json`，逐项校验 `IsWindow(HWND)` 与当前 `PID` 一致后优先恢复遗留隐藏窗口与任务栏按钮；若句柄已关闭或被新进程复用则清理失效记录且绝不操作无关窗口；若恢复失败则保留磁盘记录待重试。
- **正常退出流程**：停止定时扫描 → 保存用户配置 → 停用自动规则 → 注销全部全局快捷键 → 全量恢复隐藏窗口与任务栏按钮（失败项写错误日志、弹窗告警并保留恢复记录）→ 隐藏并释放托盘图标 → 写入退出日志并结束进程。
- **Explorer 重启与休眠恢复**：监听 `TaskbarCreated` 与 `SystemEvents.PowerModeChanged`，自动重建 `ITaskbarList` 并重新应用模式二状态，重挂托盘图标。

## 3. 配置与代码回滚
- **程序层回滚**：界面顶栏、主表格、已隐藏页、托盘菜单与快捷键 `Ctrl+Alt+Shift+R` 均提供“恢复全部窗口”；设置页提供“重置默认配置”，重置前自动创建时间戳备份（`config.json.backup.<timestamp>`），损坏配置自动备份（`config.json.corrupt.<timestamp>`）。
- **代码层回滚**：Phase 0–6 每个阶段均采用独立功能分支开发、通过全量验证后合并至 `main`，可随时按阶段 Commit SHA 精确回退。
