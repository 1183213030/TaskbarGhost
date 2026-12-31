#nullable enable

namespace TaskbarGhost.UI;

partial class MainForm
{
    private readonly System.ComponentModel.IContainer? components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        // Phase 0: Minimal runnable blank main window with light Fluent-inspired canvas tone.
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(245, 246, 248);
        ClientSize = new Size(1040, 680);
        MinimumSize = new Size(800, 520);
        Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "TaskbarGhost";

        ResumeLayout(false);
    }
}
