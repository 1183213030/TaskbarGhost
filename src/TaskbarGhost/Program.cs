using TaskbarGhost.Services;
using TaskbarGhost.UI;

namespace TaskbarGhost;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var logger = new LoggingService();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            logger.Error("UI 线程发生未处理异常。", e.Exception);
            MessageBox.Show(
                $"TaskbarGhost 遇到未预期的错误：{e.Exception.Message}\n\n若存在隐藏窗口，下次启动时将自动尝试恢复。详细日志位于：{logger.CurrentLogFilePath}",
                "TaskbarGhost 异常提示",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            logger.Error("应用程序域发生致命异常。", e.ExceptionObject as Exception);
        };

        logger.Info("TaskbarGhost 启动。");
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(
            new ConfigurationService(),
            new RecoveryService(logger: logger),
            logger,
            new StartupService(),
            new ShortcutService()));
        logger.Info("TaskbarGhost 已正常退出。");
    }
}
