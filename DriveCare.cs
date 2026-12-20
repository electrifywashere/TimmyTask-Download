using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DriveCare
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--self-test")
                return Rules.ValidDrive("C:") && !Rules.ValidDrive("C: & calc") &&
                    !Rules.ValidDrive(@"\\server\share") &&
                    Rules.Arguments("D:", true) == "D: /O /U /V" &&
                    Rules.Arguments("D:", false) == "D: /A /U /V" ? 0 : 1;
            string selected = args.Length == 2 && args[0] == "--drive" && Rules.ValidDrive(args[1]) ? args[1] : null;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainWindow(selected));
            return 0;
        }
    }

    static class Rules
    {
        public static bool ValidDrive(string s) { return s != null && s.Length == 2 && Regex.IsMatch(s, "^[A-Z]:$"); }
        public static string Arguments(string drive, bool optimize)
        {
            if (!ValidDrive(drive)) throw new ArgumentException("Invalid drive.");
            return drive + (optimize ? " /O /U /V" : " /A /U /V");
        }
        public static bool IsAdmin()
        {
            using (var identity = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
        public static string Size(long bytes)
        {
            if (bytes >= 1099511627776L) return (bytes / 1099511627776.0).ToString("0.0") + " TB";
            return (bytes / 1073741824.0).ToString("0.0") + " GB";
        }
    }

    static class Theme
    {
        public static readonly Color Background = Color.FromArgb(15, 22, 28);
        public static readonly Color Panel = Color.FromArgb(24, 34, 42);
        public static readonly Color Raised = Color.FromArgb(32, 45, 54);
        public static readonly Color Line = Color.FromArgb(52, 68, 78);
        public static readonly Color Text = Color.FromArgb(238, 245, 246);
        public static readonly Color Muted = Color.FromArgb(163, 184, 192);
        public static readonly Color Accent = Color.FromArgb(91, 226, 191);
        public static Font Font(float size, FontStyle style = FontStyle.Regular)
        { return new Font("Segoe UI", size, style, GraphicsUnit.Point); }
    }

    sealed class Mark : Control
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(Theme.Accent)) g.FillEllipse(bg, 2, 2, 48, 48);
            using (var pen = new Pen(Theme.Background, 2.4f))
            {
                g.DrawEllipse(pen, 13, 13, 26, 26);
                g.DrawEllipse(pen, 21, 21, 10, 10);
                g.DrawLine(pen, 31, 22, 37, 16);
            }
        }
    }

    sealed class DriveRow
    {
        public readonly string Letter, Label, Format;
        public readonly long Total, Free;
        public DriveRow(DriveInfo drive)
        {
            Letter = drive.Name.Substring(0, 2);
            Label = String.IsNullOrWhiteSpace(drive.VolumeLabel) ? "Local drive" : drive.VolumeLabel;
            Format = drive.DriveFormat; Total = drive.TotalSize; Free = drive.AvailableFreeSpace;
        }
        public override string ToString() { return Letter + "  " + Label; }
    }

    sealed class MainWindow : Form
    {
        readonly ListBox drives = new ListBox();
        readonly Label title = new Label(), detail = new Label(), space = new Label();
        readonly Label status = new Label(), admin = new Label();
        readonly TextBox log = new TextBox();
        readonly ProgressBar activity = new ProgressBar();
        readonly Button analyze = new Button(), optimize = new Button(), refresh = new Button();
        bool busy;
        string preferred;

        public MainWindow(string selected)
        {
            preferred = selected;
            Text = "DriveCare"; StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(790, 550); Size = new Size(970, 650);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Theme.Background; ForeColor = Theme.Text; Font = Theme.Font(10);

            var header = new Panel { Dock = DockStyle.Top, Height = 90, BackColor = Theme.Panel };
            var mark = new Mark { Location = new Point(22, 18), Size = new Size(52, 52) };
            header.Controls.Add(mark);
            header.Controls.Add(LabelAt("DriveCare", 20, Theme.Text, 88, 12, 260, 36, FontStyle.Bold));
            header.Controls.Add(LabelAt("Windows storage analysis and optimisation", 10, Theme.Muted, 90, 48, 410, 25));
            admin.Text = Rules.IsAdmin() ? "Administrator session" : "Standard session";
            admin.ForeColor = Theme.Muted; admin.TextAlign = ContentAlignment.MiddleRight;
            admin.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            admin.SetBounds(620, 29, 240, 27); header.Controls.Add(admin);
            header.Resize += delegate { admin.Left = header.ClientSize.Width - admin.Width - 24; };
            Controls.Add(header);

            var body = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20),
                ColumnCount = 2, RowCount = 1, BackColor = Theme.Background };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 248));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var left = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Panel, Padding = new Padding(14) };
            var right = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Panel, Padding = new Padding(18) };
            body.Controls.Add(left, 0, 0); body.Controls.Add(right, 1, 0);
            left.Margin = new Padding(0, 0, 10, 0); right.Margin = new Padding(0);
            left.Controls.Add(LabelAt("LOCAL DRIVES", 10, Theme.Accent, 14, 14, 190, 24, FontStyle.Bold));
            drives.SetBounds(14, 49, 218, 330);
            drives.BorderStyle = BorderStyle.None; drives.BackColor = Theme.Raised; drives.ForeColor = Theme.Text;
            drives.Font = Theme.Font(11); drives.ItemHeight = 36; drives.DrawMode = DrawMode.OwnerDrawFixed;
            drives.DrawItem += DrawDrive;
            drives.SelectedIndexChanged += delegate { ShowDrive(); };
            left.Controls.Add(drives);
            StyleButton(refresh, "Refresh drives", false); refresh.SetBounds(14, 393, 218, 39);
            refresh.Click += delegate { LoadDrives(); }; left.Controls.Add(refresh);
            left.Resize += delegate
            {
                int w = Math.Max(80, left.ClientSize.Width - 28);
                drives.SetBounds(14, 49, w, Math.Max(40, left.ClientSize.Height - 115));
                refresh.SetBounds(14, Math.Max(91, left.ClientSize.Height - 53), w, 39);
            };
            BuildDetails(right);
            Controls.Add(body); body.BringToFront(); header.SendToBack();
            LoadDrives();
        }

        static Label LabelAt(string text, float size, Color color, int x, int y, int w, int h, FontStyle style = FontStyle.Regular)
        {
            return new Label { Text = text, Font = Theme.Font(size, style), ForeColor = color,
                Location = new Point(x, y), Size = new Size(w, h), TextAlign = ContentAlignment.MiddleLeft };
        }

        static void StyleButton(Button b, string label, bool primary)
        {
            b.Text = label; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = primary ? Theme.Accent : Theme.Line;
            b.FlatAppearance.BorderSize = 1; b.BackColor = primary ? Theme.Accent : Theme.Raised;
            b.ForeColor = primary ? Theme.Background : Theme.Text; b.Font = Theme.Font(10, FontStyle.Bold);
            b.Cursor = Cursors.Hand; b.UseVisualStyleBackColor = false;
        }

        void BuildDetails(Panel right)
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, BackColor = Theme.Panel };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 29));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            title.Font = Theme.Font(19, FontStyle.Bold); title.ForeColor = Theme.Text; title.Dock = DockStyle.Fill;
            detail.Font = Theme.Font(10); detail.ForeColor = Theme.Muted; detail.Dock = DockStyle.Fill;
            space.Font = Theme.Font(10, FontStyle.Bold); space.ForeColor = Theme.Accent; space.Dock = DockStyle.Fill;
            layout.Controls.Add(title, 0, 0); layout.Controls.Add(detail, 0, 1); layout.Controls.Add(space, 0, 2);
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Theme.Panel };
            StyleButton(analyze, "Analyze", false); StyleButton(optimize, "Optimize drive", true);
            analyze.Size = new Size(115, 37); optimize.Size = new Size(155, 37);
            analyze.Click += delegate { Run(false); }; optimize.Click += delegate { Run(true); };
            actions.Controls.Add(analyze); actions.Controls.Add(optimize); layout.Controls.Add(actions, 0, 3);
            status.Dock = DockStyle.Fill; status.ForeColor = Theme.Muted; status.Text = "Choose a drive to begin.";
            layout.Controls.Add(status, 0, 4);
            activity.Dock = DockStyle.Fill; activity.Style = ProgressBarStyle.Blocks; activity.Value = 0;
            layout.Controls.Add(activity, 0, 5);
            log.Dock = DockStyle.Fill; log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical;
            log.BackColor = Theme.Background; log.ForeColor = Theme.Muted; log.BorderStyle = BorderStyle.FixedSingle;
            log.Font = new Font("Consolas", 9); log.Text = "Windows reports will appear here.\r\n";
            layout.Controls.Add(log, 0, 6); right.Controls.Add(layout);
        }

        void DrawDrive(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var brush = new SolidBrush(selected ? Theme.Line : Theme.Raised)) e.Graphics.FillRectangle(brush, e.Bounds);
            if (selected) using (var brush = new SolidBrush(Theme.Accent)) e.Graphics.FillRectangle(brush, e.Bounds.X, e.Bounds.Y, 3, e.Bounds.Height);
            using (var font = Theme.Font(10, selected ? FontStyle.Bold : FontStyle.Regular))
                TextRenderer.DrawText(e.Graphics, drives.Items[e.Index].ToString(), font,
                    new Rectangle(e.Bounds.X + 10, e.Bounds.Y, e.Bounds.Width - 14, e.Bounds.Height), Theme.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }

        void LoadDrives()
        {
            if (busy) return;
            string old = (drives.SelectedItem as DriveRow) != null ? ((DriveRow)drives.SelectedItem).Letter : preferred;
            drives.Items.Clear();
            foreach (var drive in DriveInfo.GetDrives().OrderBy(d => d.Name))
            {
                try { if (drive.DriveType == DriveType.Fixed && drive.IsReady) drives.Items.Add(new DriveRow(drive)); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            if (drives.Items.Count > 0)
            {
                int index = -1;
                for (int i = 0; i < drives.Items.Count; i++) if (((DriveRow)drives.Items[i]).Letter == old) index = i;
                drives.SelectedIndex = index >= 0 ? index : 0;
            }
            else { title.Text = "No fixed drives found"; detail.Text = ""; space.Text = ""; }
            ShowDrive();
        }

        void ShowDrive()
        {
            var d = drives.SelectedItem as DriveRow;
            analyze.Enabled = optimize.Enabled = d != null && !busy;
            if (d == null) return;
            title.Text = d.Letter + "  " + d.Label;
            detail.Text = d.Format + " · Fixed local volume";
            space.Text = Rules.Size(d.Free) + " free of " + Rules.Size(d.Total);
        }

        void Run(bool doOptimize)
        {
            var d = drives.SelectedItem as DriveRow;
            if (busy || d == null || !Rules.ValidDrive(d.Letter)) return;
            if (!Rules.IsAdmin())
            {
                if (MessageBox.Show(this, "Windows requires administrator permission for drive operations. Reopen DriveCare with permission?",
                    "Administrator permission", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes) return;
                try
                {
                    Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--drive " + d.Letter) { UseShellExecute = true, Verb = "runas" });
                    Close();
                }
                catch (Exception ex) { status.Text = "Permission was not granted."; log.Text = ex.Message; }
                return;
            }
            string action = doOptimize ? "Optimize" : "Analyze";
            if (MessageBox.Show(this, action + " " + d.Letter + "? " +
                (doOptimize ? "Windows will choose the appropriate optimisation for this drive. This may take some time." : "Windows will analyse this drive without optimising it."),
                action + " drive", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string arguments = Rules.Arguments(d.Letter, doOptimize);
            busy = true; drives.Enabled = refresh.Enabled = analyze.Enabled = optimize.Enabled = false;
            activity.Style = ProgressBarStyle.Marquee; activity.MarqueeAnimationSpeed = 30;
            status.Text = action + " in progress…"; log.Text = "Running Windows storage utility…\r\n";
            Task.Run(delegate
            {
                string output = ""; int code = -1;
                try
                {
                    using (var p = new Process())
                    {
                        p.StartInfo = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "defrag.exe"), arguments)
                        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                        p.Start(); var stdout = p.StandardOutput.ReadToEndAsync(); var stderr = p.StandardError.ReadToEndAsync();
                        p.WaitForExit(); Task.WaitAll(stdout, stderr); output = stdout.Result + "\r\n" + stderr.Result; code = p.ExitCode;
                    }
                }
                catch (Exception ex) { output = ex.Message; }
                if (!IsDisposed) BeginInvoke((Action)delegate
                {
                    busy = false; drives.Enabled = refresh.Enabled = true; activity.Style = ProgressBarStyle.Blocks;
                    activity.Value = code == 0 ? 100 : 0; status.Text = code == 0 ? action + " complete." : action + " failed (exit " + code + ").";
                    log.Text = output.Trim(); ShowDrive();
                });
            });
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (busy) { e.Cancel = true; MessageBox.Show(this, "Please wait for the Windows drive operation to finish.", "Operation in progress"); }
            base.OnFormClosing(e);
        }
    }
}
