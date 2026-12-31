# TaskbarGhost 项目规格说明 (TG-001)

## 1. 目标与边界

- **目标**：轻量、免费、开源的 Windows 10 (x64) 任务栏图标与窗口显示管理工具。
- **核心场景**：
  1. **模式一（Normal）**：窗口与任务栏按钮正常显示。
  2. **模式二（TaskbarOnly）**：窗口保持可见且保留 Alt+Tab，仅隐藏任务栏按钮（通过 `ITaskbarList` COM）。
  3. **模式三（HideWindow）**：隐藏窗口到后台（`ShowWindow(SW_HIDE)`），保留进程运行，通过 TaskbarGhost 托盘菜单、主界面与快捷键随时恢复。
  4. **按软件自动规则**：基于完整可执行文件路径（而非仅进程名）自动或手动应用规则。
- **非目标**：不进行 DLL 注入、不修改第三方软件或系统文件、不终止目标进程、不强行移除第三方通知区域托盘图标、不主动提权。

## 2. 技术选型

- 语言与框架：C# / WinForms / `.NET 10 LTS` (`net10.0-windows`) / `x64`（零第三方运行时依赖）
- 系统接口：Win32 P/Invoke、`ITaskbarList` COM、`RegisterHotKey`、`RegisterWindowMessage("TaskbarCreated")`、`NotifyIcon`
- 配置与测试：`System.Text.Json`、按天文件日志、`xUnit`

## 3. 分阶段交付状态（v1.0.0）

- [x] **Phase 0**：项目初始化
- [x] **Phase 1**：窗口发现
- [x] **Phase 2**：任务栏按钮管理
- [x] **Phase 3**：窗口隐藏与恢复
- [x] **Phase 4**：主界面与规则系统
- [x] **Phase 5**：稳定性与安全
- [x] **Phase 6**：打包发布（已完成）
