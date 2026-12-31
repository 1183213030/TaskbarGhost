# TaskbarGhost 架构设计

## 分层架构

```text
UI (WinForms / TrayContextMenu / SettingsForm)
    │
    ▼
Core (WindowManager / TaskbarManager / WindowVisibilityManager / RuleEngine / WindowDiscoveryService)
    │
    ├──► Native (Win32 P/Invoke / ITaskbarList COM / HotKeyManager)
    ├──► Models (WindowInfo / ProcessInfo / WindowRule / WindowState / AppSettings)
    └──► Services (ConfigurationService / LoggingService / StartupService / RecoveryService)
```

## 模块职责

- **`UI/`**：仅负责展示、用户交互、托盘菜单与快捷键消息路由，不直接调用底层 Win32 API。
- **`Core/`**：窗口发现、任务栏按钮控制、窗口隐藏/恢复、状态存储与规则匹配引擎。
- **`Native/`**：集中封装所有 `DllImport` / `LibraryImport`、常量、结构体和 `ITaskbarList` COM 互操作。
- **`Models/`**：纯数据结构与配置契约，便于 JSON 序列化与单元测试。
- **`Services/`**：配置持久化、文件日志、开机自启与异常状态恢复持久化。
