# TaskbarGhost

> 免费、开源、轻量级的 Windows 任务栏图标与窗口显示管理工具。

**项目代号：** TG-001  
**技术栈：** C# / WinForms / .NET 10 LTS (`net10.0-windows`) / x64 / Win32 P/Invoke & `ITaskbarList` COM  
**当前阶段：** Phase 4（主界面与规则系统）

---

## 核心原则

TaskbarGhost 仅管理窗口显示状态与任务栏呈现状态，不干涉其他软件的运行生命周期：

- 不使用 DLL 注入
- 不修改第三方软件文件或 Windows 系统文件
- 不终止或暂停第三方进程
- 默认以普通用户权限运行，不主动提权
- 所有受控窗口可随时恢复，退出时自动尝试全量恢复

## 目录结构

```text
TaskbarGhost/
├── README.md
├── LICENSE
├── CHANGELOG.md
├── .gitignore
├── TaskbarGhost.sln
├── docs/                        # 规格、架构、API、安全与测试文档
├── src/
│   └── TaskbarGhost/
│       ├── Program.cs
│       ├── UI/                  # WinForms 界面与托盘菜单
│       ├── Core/                # 窗口发现、任务栏控制、规则引擎等核心逻辑
│       ├── Native/              # Win32 P/Invoke 与 ITaskbarList COM 封装
│       ├── Models/              # 数据模型与配置模型
│       ├── Services/            # 配置、日志、自启动与异常恢复服务
│       └── Resources/           # 图标与静态资源
├── tests/
│   └── TaskbarGhost.Tests/      # xUnit 自动化测试项目
├── scripts/
│   ├── build.ps1                # 编译脚本
│   ├── verify.ps1               # 编译与测试验证脚本
│   └── publish.ps1              # 发布打包脚本
└── releases/                    # 发布产物输出目录
```

## 开发与验证环境

- 操作系统：Windows 10 22H2 (x64)
- SDK：.NET 10 SDK (`net10.0-windows`)

### 快速命令

```powershell
# 构建（Debug x64）
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1

# 构建并运行全部自动化测试
powershell -ExecutionPolicy Bypass -File .\scripts\verify.ps1
```

## 开发路线图

- [x] **Phase 0**：项目初始化（目录结构、.NET 10 WinForms 空白主窗口、xUnit 测试框架、构建脚本与文档）
- [x] **Phase 1**：窗口发现（`EnumWindows`、进程识别与窗口过滤）
- [x] **Phase 2**：任务栏按钮管理（`ITaskbarList` COM `DeleteTab` / `AddTab`）
- [x] **Phase 3**：窗口隐藏与恢复（`SW_HIDE` / `SW_SHOW`、位置保存与托盘恢复）
- [x] **Phase 4**：主界面与规则系统（Fluent 极简轻亮卡片 UI、规则编辑与 JSON 持久化）
- [ ] **Phase 5**：稳定性与安全（异常恢复、Explorer 重启检测、快捷键与兼容性测试）
- [ ] **Phase 6**：打包发布（Release 产物、安装/卸载说明与 SHA256 校验值）

## 许可证

本项目基于 [MIT License](LICENSE) 开源。
