# TaskbarGhost 架构设计

## 分层架构

```text
UI (MainForm / RuleEditorForm / TrayContextMenu / FluentControls / VectorIconPainter / UiTheme)
    │
    ▼
Core (WindowManager / WindowDiscoveryService / TaskbarManager / WindowVisibilityManager / WindowStateStore / RuleEngine / WindowInspector)
    │
    ├──► Native (NativeMethods / NativeConstants / TaskbarList / WindowPlacement / HotKeyManager / NativeIconHelper)
    ├──► Models (WindowInfo / WindowState / WindowDisplayMode / WindowPlacementSnapshot / WindowOperationResult / WindowListItem / WindowRule / AppSettings)
    └──► Services (ConfigurationService / RecoveryService / LoggingService / StartupService)
```

## 模块职责与隔离原则

- **`UI/`**：负责 Fluent 轻亮卡片式交互界面、规则编辑弹窗、托盘菜单与消息路由（`WM_HOTKEY` / `TaskbarCreated`），不直接编写 Win32 `DllImport`。
- **`Core/`**：
  - `WindowDiscoveryService`：基于 `EnumWindows`、`DWMWA_CLOAKED`、`GetShellWindow` 与 `QueryFullProcessImageName` 精准发现桌面顶层窗口并过滤系统噪声。
  - `TaskbarManager`：通过 `ITaskbarListClient` 管理模式二任务栏按钮隐藏/恢复、重复操作保护与 Explorer 重启后状态重放。
  - `WindowVisibilityManager`：通过 `IWindowVisibilityClient` 管理模式三 `SW_HIDE` / `SW_SHOW` 及 `WINDOWPLACEMENT` 保存与精确还原。
  - `WindowStateStore`：线程安全维护当前受控窗口状态并触发 `StateChanged` 持久化回调。
  - `RuleEngine`：基于规范化完整可执行文件路径执行自动规则匹配，内置人工恢复防回弹覆盖机制。
  - `WindowManager`：统一编排发现、模式切换、同进程批量操作、自动规则应用、启动崩溃恢复与 Explorer 重启处理。
- **`Native/`**：集中封装全部 P/Invoke、常量、结构体、`ITaskbarList` COM 互操作、`HotKeyManager` 与图标句柄安全释放。
- **`Models/`**：纯不可变数据契约与配置模型，直接支持 `System.Text.Json` 序列化和单元测试。
- **`Services/`**：
  - `ConfigurationService`：原子读写 `%LocalAppData%\TaskbarGhost\config.json`，损坏或重置自动保留备份。
  - `RecoveryService`：原子读写 `%LocalAppData%\TaskbarGhost\recovery-state.json`，异常重启时校验 `HWND + PID` 优先恢复遗留窗口。
  - `LoggingService`：按天写入 `%LocalAppData%\TaskbarGhost\logs\taskbarghost-yyyyMMdd.log`。
  - `StartupService`：可选管理当前用户 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 自启动项。
