# Windows API 使用规范

## 1. 窗口枚举（Phase 1）
- `EnumWindows`, `IsWindow`, `IsWindowVisible`, `GetWindowThreadProcessId`, `GetWindowText`, `GetClassName`
- 过滤自身进程窗口、无效 HWND、子窗口、不可见/无关系统窗口及已退出进程。
- 必须结合进程 ID 与完整进程路径识别软件，不得仅依赖窗口标题。

## 2. 任务栏按钮控制（Phase 2）
- 使用 `ITaskbarList` COM 接口：`HrInit()`, `DeleteTab(HWND)`, `AddTab(HWND)`。
- **禁止**使用修改 `WS_EX_TOOLWINDOW` 作为默认隐藏方案，避免破坏 Alt+Tab 行为。
- 必须在 Windows 10 22H2 上实际验证 `DeleteTab` / `AddTab` 效果与 Alt+Tab 行为。

## 3. 窗口隐藏与恢复（Phase 3）
- 使用 `GetWindowPlacement`, `SetWindowPlacement`, `ShowWindow(SW_HIDE / SW_SHOW)`, `SetForegroundWindow`。
- 禁止调用 `Process.Kill()` 或通过关闭窗口实现隐藏。
- 恢复前必须校验 `IsWindow(hwnd)` 且 PID 匹配，防止 HWND 复用导致误操作。

## 4. 全局快捷键与 Explorer 重启（Phase 5）
- 使用 `RegisterHotKey` / `UnregisterHotKey`，妥善处理快捷键冲突。
- 监听 `TaskbarCreated` 窗口消息以检测 `explorer.exe` 重启并重新初始化 `ITaskbarList`。
