using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace BenLiTie
{
    [DataContract]
    public class NoteData
    {
        [DataMember] public string Id = Guid.NewGuid().ToString("N");
        [DataMember] public string Text = "";
        [DataMember] public string Color = "yellow";
        [DataMember] public int X = 80;
        [DataMember] public int Y = 80;
        [DataMember] public int Width = 260;
        [DataMember] public int Height = 220;
        [DataMember] public bool Done;
        [DataMember] public bool TopMost;
        [DataMember] public double Opacity = 1.0;
        [DataMember] public double FontSize = 16.0;
        [DataMember] public long UpdatedUtc = DateTime.UtcNow.Ticks;
    }

    [DataContract]
    public class AppData
    {
        [DataMember] public List<NoteData> Notes = new List<NoteData>();
        [DataMember] public bool AllHidden;
        [DataMember] public bool GlobalTopMost;
        [DataMember] public bool? ShowZhibai = true;
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (var mutex = new Mutex(true, "BenLiTie.SingleInstance", out created))
            {
                if (!created) { MessageBox.Show("笨利贴已经在运行啦，请看看任务栏右下角。", "笨利贴"); return; }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new StickyContext());
            }
        }
    }

    public sealed class StickyContext : ApplicationContext
    {
        readonly string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BenLiTie");
        readonly string dataFile;
        readonly List<NoteForm> forms = new List<NoteForm>();
        readonly NotifyIcon tray;
        AppData data;
        bool exiting;

        public StickyContext()
        {
            dataFile = Path.Combine(dataDir, "notes.json");
            data = Load();
            if (data.Notes.Count == 0)
                data.Notes.Add(new NoteData { Text = "欢迎来到笨利贴！\r\n\r\n拖动顶部可跨屏移动。\r\n右键托盘图标可以新建、隐藏或退出。", Color = "yellow" });

            var menu = new ContextMenuStrip();
            AddNewItems(menu);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("隐藏 / 显示全部", null, delegate { ToggleAll(); });
            menu.Items.Add("全部置顶：切换", null, delegate { ToggleGlobalTopMost(); });
            var artItem = new ToolStripMenuItem("显示知白小图") { Checked = data.ShowZhibai != false, CheckOnClick = true };
            artItem.CheckedChanged += delegate
            {
                data.ShowZhibai = artItem.Checked;
                foreach (var form in forms) form.SetIllustrationVisible(artItem.Checked);
                Save();
            };
            menu.Items.Add(artItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出笨利贴", null, delegate { ExitApp(); });

            tray = new NotifyIcon
            {
                Icon = CreateTrayIcon(),
                Text = "笨利贴",
                Visible = true,
                ContextMenuStrip = menu
            };
            tray.MouseClick += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ToggleAll(); };

            foreach (var note in data.Notes.ToArray()) CreateForm(note);
            ApplyVisibility();
            Save();
        }

        void AddNewItems(ContextMenuStrip menu)
        {
            var parent = new ToolStripMenuItem("新建便利贴");
            foreach (var pair in new[] { new[] { "白色 · 知白款", "white" }, new[] { "红色 · 警告款", "red" }, new[] { "黄色 · 待处理款", "yellow" }, new[] { "蓝色 · 研究款", "blue" }, new[] { "绿色 · 确认款", "green" } })
            {
                string color = pair[1];
                parent.DropDownItems.Add(pair[0], null, delegate { AddNote(color); });
            }
            menu.Items.Add(parent);
        }

        public void AddNote(string color)
        {
            var cursor = Cursor.Position;
            var note = new NoteData { Color = color, X = cursor.X - 30, Y = cursor.Y - 20, TopMost = data.GlobalTopMost };
            data.Notes.Add(note);
            var form = CreateForm(note);
            EnsureVisible(form);
            data.AllHidden = false;
            form.Show();
            form.Activate();
            Save();
        }

        NoteForm CreateForm(NoteData note)
        {
            var form = new NoteForm(this, note);
            forms.Add(form);
            EnsureVisible(form);
            return form;
        }

        public void Delete(NoteForm form)
        {
            if (MessageBox.Show("删除这张便利贴？", "笨利贴", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            forms.Remove(form);
            data.Notes.Remove(form.Note);
            form.AllowClose = true;
            form.Close();
            Save();
        }

        public void Save()
        {
            if (exiting) return;
            foreach (var form in forms) form.CopyBoundsToData();
            Directory.CreateDirectory(dataDir);
            var serializer = new DataContractJsonSerializer(typeof(AppData));
            string temp = dataFile + ".tmp";
            using (var stream = File.Create(temp)) serializer.WriteObject(stream, data);
            if (File.Exists(dataFile)) File.Delete(dataFile);
            File.Move(temp, dataFile);
        }

        public bool IsZhibaiVisible { get { return data.ShowZhibai != false; } }

        AppData Load()
        {
            try
            {
                if (!File.Exists(dataFile)) return new AppData();
                var serializer = new DataContractJsonSerializer(typeof(AppData));
                using (var stream = File.OpenRead(dataFile)) return (AppData)serializer.ReadObject(stream);
            }
            catch { return new AppData(); }
        }

        void ToggleAll() { data.AllHidden = !data.AllHidden; ApplyVisibility(); Save(); }
        void ApplyVisibility()
        {
            foreach (var form in forms)
            {
                if (data.AllHidden) form.Hide();
                else form.Show();
            }
        }

        void ToggleGlobalTopMost()
        {
            data.GlobalTopMost = !data.GlobalTopMost;
            foreach (var form in forms) form.TopMost = data.GlobalTopMost || form.Note.TopMost;
            Save();
            tray.ShowBalloonTip(1200, "笨利贴", data.GlobalTopMost ? "全部贴纸已置顶" : "已恢复各贴纸自己的层级", ToolTipIcon.Info);
        }

        void EnsureVisible(Form form)
        {
            var rect = new Rectangle(form.Left, form.Top, Math.Max(80, form.Width), Math.Max(50, form.Height));
            bool visible = Screen.AllScreens.Any(s => Rectangle.Intersect(s.WorkingArea, rect).Width >= 50 && Rectangle.Intersect(s.WorkingArea, rect).Height >= 40);
            if (!visible)
            {
                var area = Screen.PrimaryScreen.WorkingArea;
                form.Location = new Point(area.Left + 40, area.Top + 40);
            }
        }

        void ExitApp()
        {
            exiting = false;
            Save();
            exiting = true;
            tray.Visible = false;
            foreach (var form in forms.ToArray()) { form.AllowClose = true; form.Close(); }
            tray.Dispose();
            ExitThread();
        }

        static Icon CreateTrayIcon()
        {
            var bitmap = new Bitmap(32, 32);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var b = new SolidBrush(Color.FromArgb(255, 224, 92))) g.FillRectangle(b, 3, 3, 25, 25);
                using (var b = new SolidBrush(Color.FromArgb(230, 181, 56))) g.FillPolygon(b, new[] { new Point(20, 28), new Point(28, 20), new Point(28, 28) });
                using (var p = new Pen(Color.FromArgb(90, 70, 40), 2)) { g.DrawLine(p, 9, 12, 22, 12); g.DrawLine(p, 9, 18, 19, 18); }
            }
            return Icon.FromHandle(bitmap.GetHicon());
        }
    }

    public sealed class NoteForm : Form
    {
        readonly StickyContext app;
        readonly Panel header;
        readonly IllustratedTextBox editor;
        readonly CheckBox done;
        readonly Label ageLabel;
        readonly System.Windows.Forms.Timer saveTimer;
        readonly System.Windows.Forms.Timer hoverTimer;
        Point dragStart;
        bool dragging;
        public NoteData Note { get; private set; }
        public bool AllowClose { get; set; }

        public NoteForm(StickyContext app, NoteData note)
        {
            this.app = app; Note = note;
            if (Note.FontSize < 8 || Note.FontSize > 72) Note.FontSize = 16;
            FormBorderStyle = FormBorderStyle.None;
#if VISUAL_TEST
            ShowInTaskbar = true;
#else
            ShowInTaskbar = false;
#endif
            StartPosition = FormStartPosition.Manual;
            MinimumSize = new Size(180, 140);
            Bounds = new Rectangle(note.X, note.Y, Math.Max(180, note.Width), Math.Max(140, note.Height));
            TopMost = note.TopMost;
            Opacity = EffectiveOpacity();
            Padding = new Padding(2, 2, 2, 4);

            header = new Panel { Height = 31, Cursor = Cursors.SizeAll, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Visible = false };
            var close = new Label { Text = "×", Dock = DockStyle.Right, Width = 34, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 13), Cursor = Cursors.Hand, ForeColor = Color.FromArgb(80, 72, 67) };
            ageLabel = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0), Font = new Font("Microsoft YaHei UI", 8), ForeColor = Color.FromArgb(95, 84, 77) };
            header.Controls.Add(ageLabel); header.Controls.Add(close);

            done = new CheckBox { Text = "  完成", Height = 34, Padding = new Padding(9, 0, 0, 0), Checked = note.Done, Font = new Font("Microsoft YaHei UI", 9), FlatStyle = FlatStyle.Flat, Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom, Visible = false };
            editor = new IllustratedTextBox { Multiline = true, BorderStyle = BorderStyle.None, Dock = DockStyle.Fill, Text = note.Text ?? "", Font = MakeWritingFont((float)Note.FontSize), ForeColor = Color.FromArgb(54, 50, 47), AcceptsReturn = true, ScrollBars = ScrollBars.None, Margin = new Padding(12) };
            Controls.Add(editor); Controls.Add(done); Controls.Add(header);
            header.SetBounds(2, 2, ClientSize.Width - 4, 31);
            done.SetBounds(2, ClientSize.Height - 36, ClientSize.Width - 4, 34);

            ApplyColor(); UpdateAgeText();
            editor.ShowIllustration = app.IsZhibaiVisible;
            close.Click += delegate { app.Delete(this); };
            header.MouseDown += DragDown; ageLabel.MouseDown += DragDown;
            header.MouseMove += DragMove; ageLabel.MouseMove += DragMove;
            header.MouseUp += DragUp; ageLabel.MouseUp += DragUp;
            editor.TextChanged += delegate { Note.Text = editor.Text; Touch(); QueueSave(); };
            done.CheckedChanged += delegate { Note.Done = done.Checked; editor.Font = new Font(editor.Font, done.Checked ? FontStyle.Strikeout : FontStyle.Regular); Touch(); QueueSave(); };
            ResizeEnd += delegate { Touch(); app.Save(); };
            FormClosing += OnClosing;

            saveTimer = new System.Windows.Forms.Timer { Interval = 450 };
            saveTimer.Tick += delegate { saveTimer.Stop(); app.Save(); };
            hoverTimer = new System.Windows.Forms.Timer { Interval = 350 };
            hoverTimer.Tick += delegate
            {
                hoverTimer.Stop();
                if (!ClientRectangle.Contains(PointToClient(Cursor.Position))) ShowChrome(false);
            };
            foreach (Control control in new Control[] { this, editor, header, ageLabel, close, done })
            {
                control.MouseEnter += delegate { ShowChrome(true); };
                control.MouseLeave += delegate { hoverTimer.Stop(); hoverTimer.Start(); };
            }
            ContextMenuStrip = BuildMenu();
            editor.ContextMenuStrip = ContextMenuStrip;
            done.ContextMenuStrip = ContextMenuStrip;
            if (done.Checked) editor.Font = new Font(editor.Font, FontStyle.Strikeout);
        }

        ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();
            var colors = new ToolStripMenuItem("更换颜色");
            foreach (var pair in new[] { new[] { "白色 · 知白款", "white" }, new[] { "红色 · 警告款", "red" }, new[] { "黄色 · 待处理款", "yellow" }, new[] { "蓝色 · 研究款", "blue" }, new[] { "绿色 · 确认款", "green" } })
            {
                string color = pair[1];
                colors.DropDownItems.Add(pair[0], null, delegate { Note.Color = color; ApplyColor(); Touch(); app.Save(); });
            }
            menu.Items.Add(colors);
            var fontSize = new ToolStripMenuItem("字体大小");
            foreach (double value in new[] { 12.0, 16.0, 20.0, 24.0, 32.0 })
            {
                double captured = value;
                fontSize.DropDownItems.Add(((int)value) + " 磅", null, delegate { SetFontSize(captured); });
            }
            fontSize.DropDownItems.Add(new ToolStripSeparator());
            fontSize.DropDownItems.Add("输入字号…", null, delegate { ShowFontSizeInput(); });
            menu.Items.Add(fontSize);
            var opacity = new ToolStripMenuItem("透明度");
            foreach (double value in new[] { 1.0, .9, .75, .6 })
            {
                double captured = value;
                opacity.DropDownItems.Add(((int)(value * 100)) + "%", null, delegate { Note.Opacity = captured; Opacity = EffectiveOpacity(); app.Save(); });
            }
            menu.Items.Add(opacity);
            menu.Items.Add("切换置顶", null, delegate { Note.TopMost = !Note.TopMost; TopMost = Note.TopMost; app.Save(); });
            menu.Items.Add("移到桌面层", null, delegate { Note.TopMost = false; TopMost = false; SendToBack(); app.Save(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("删除", null, delegate { app.Delete(this); });
            return menu;
        }

        double EffectiveOpacity()
        {
            var days = TimeSpan.FromTicks(Math.Max(0, DateTime.UtcNow.Ticks - Note.UpdatedUtc)).TotalDays;
            double aging = days >= 30 ? .65 : days >= 14 ? .78 : days >= 7 ? .9 : 1.0;
            return Math.Max(.35, Math.Min(1.0, Note.Opacity * aging));
        }

        void UpdateAgeText()
        {
            var days = (int)TimeSpan.FromTicks(Math.Max(0, DateTime.UtcNow.Ticks - Note.UpdatedUtc)).TotalDays;
            ageLabel.Text = days == 0 ? "笨利贴 · 今天" : "笨利贴 · " + days + " 天前";
        }

        void ApplyColor()
        {
            Color baseColor;
            switch (Note.Color)
            {
                case "white": baseColor = Color.FromArgb(250, 247, 239); break;
                case "red":
                case "pink": baseColor = Color.FromArgb(246, 151, 148); break;
                case "blue": baseColor = Color.FromArgb(183, 215, 239); break;
                case "green": baseColor = Color.FromArgb(200, 225, 174); break;
                default: baseColor = Color.FromArgb(252, 222, 121); break;
            }
            BackColor = ControlPaint.Dark(baseColor, .12f);
            header.BackColor = ControlPaint.Light(baseColor, .04f);
            editor.BackColor = baseColor;
            done.BackColor = baseColor;
            string artColor = Note.Color == "pink" ? "red" : Note.Color;
            editor.SetIllustration(LoadZhibai(artColor, .28f));
        }

        void ShowChrome(bool show)
        {
            header.Visible = show;
            done.Visible = show;
            editor.ScrollBars = show ? ScrollBars.Vertical : ScrollBars.None;
            if (show) { header.BringToFront(); done.BringToFront(); }
        }

        public void SetIllustrationVisible(bool visible)
        {
            editor.ShowIllustration = visible;
            editor.Invalidate();
        }

        static Image LoadZhibai(string color, float alpha)
        {
            try
            {
                string resource;
                switch (color)
                {
                    case "white": resource = "Zhibai.White.png"; break;
                    case "red": resource = "Zhibai.Red.png"; break;
                    case "blue": resource = "Zhibai.Blue.png"; break;
                    case "green": resource = "Zhibai.Green.png"; break;
                    default: resource = "Zhibai.Yellow.png"; break;
                }
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
                using (var source = Image.FromStream(stream))
                {
                    var faded = new Bitmap(source.Width, source.Height);
                    using (var g = Graphics.FromImage(faded))
                    using (var attributes = new ImageAttributes())
                    {
                        var matrix = new ColorMatrix();
                        matrix.Matrix33 = alpha;
                        attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                        g.DrawImage(source, new Rectangle(0, 0, faded.Width, faded.Height), 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
                    }
                    return faded;
                }
            }
            catch { return null; }
        }

        static Font MakeWritingFont(float size)
        {
            string[] preferred = { "LXGW WenKai GB", "霞鹜文楷 GB", "STKaiti", "KaiTi", "Microsoft YaHei UI" };
            try
            {
                using (var fonts = new InstalledFontCollection())
                    foreach (var wanted in preferred)
                        if (fonts.Families.Any(f => string.Equals(f.Name, wanted, StringComparison.OrdinalIgnoreCase)))
                            return new Font(wanted, size, FontStyle.Regular, GraphicsUnit.Point);
            }
            catch { }
            return new Font("Microsoft YaHei UI", size, FontStyle.Regular, GraphicsUnit.Point);
        }

        void SetFontSize(double value)
        {
            Note.FontSize = Math.Max(8, Math.Min(72, value));
            var old = editor.Font;
            editor.Font = MakeWritingFont((float)Note.FontSize);
            old.Dispose();
            if (Note.Done) editor.Font = new Font(editor.Font, FontStyle.Strikeout);
            Touch(); app.Save();
        }

        void ShowFontSizeInput()
        {
            using (var dialog = new Form())
            using (var input = new NumericUpDown())
            using (var ok = new Button())
            using (var cancel = new Button())
            {
                dialog.Text = "输入字体大小";
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.ClientSize = new Size(250, 92);
                dialog.MaximizeBox = false; dialog.MinimizeBox = false;
                input.Minimum = 8; input.Maximum = 72; input.DecimalPlaces = 0; input.Value = (decimal)Note.FontSize;
                input.SetBounds(18, 17, 214, 27);
                ok.Text = "确定"; ok.DialogResult = DialogResult.OK; ok.SetBounds(76, 55, 74, 27);
                cancel.Text = "取消"; cancel.DialogResult = DialogResult.Cancel; cancel.SetBounds(158, 55, 74, 27);
                dialog.Controls.AddRange(new Control[] { input, ok, cancel });
                dialog.AcceptButton = ok; dialog.CancelButton = cancel;
                if (dialog.ShowDialog(this) == DialogResult.OK) SetFontSize((double)input.Value);
            }
        }

        void DragDown(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { dragging = true; dragStart = Cursor.Position; } }
        void DragMove(object sender, MouseEventArgs e)
        {
            if (!dragging) return;
            Point now = Cursor.Position;
            Location = new Point(Left + now.X - dragStart.X, Top + now.Y - dragStart.Y);
            dragStart = now;
        }
        void DragUp(object sender, MouseEventArgs e) { if (!dragging) return; dragging = false; Touch(); app.Save(); }
        void Touch() { Note.UpdatedUtc = DateTime.UtcNow.Ticks; UpdateAgeText(); Opacity = EffectiveOpacity(); }
        void QueueSave() { saveTimer.Stop(); saveTimer.Start(); }

        public void CopyBoundsToData()
        {
            if (WindowState != FormWindowState.Normal) return;
            Note.X = Left; Note.Y = Top; Note.Width = Width; Note.Height = Height;
        }

        void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (AllowClose) return;
            e.Cancel = true; Hide(); app.Save();
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_NCHITTEST = 0x84, HTCLIENT = 1, HTBOTTOMRIGHT = 17;
            base.WndProc(ref m);
            if (m.Msg == WM_NCHITTEST && (int)m.Result == HTCLIENT)
            {
                Point p = PointToClient(Cursor.Position);
                if (p.X >= ClientSize.Width - 14 && p.Y >= ClientSize.Height - 14) m.Result = (IntPtr)HTBOTTOMRIGHT;
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                const int CS_DROPSHADOW = 0x00020000;
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }
    }

    public sealed class IllustratedTextBox : TextBox
    {
        Image illustration;
        public bool ShowIllustration { get; set; }

        public void SetIllustration(Image image)
        {
            if (illustration != null) illustration.Dispose();
            illustration = image;
            Invalidate();
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_PAINT = 0x000F;
            base.WndProc(ref m);
            if (m.Msg != WM_PAINT || !ShowIllustration || illustration == null || ClientSize.Width < 40 || ClientSize.Height < 40) return;

            using (var g = Graphics.FromHwnd(Handle))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float scale = Math.Min(Math.Min(150f / illustration.Width, 100f / illustration.Height),
                    Math.Min(ClientSize.Width * .55f / illustration.Width, ClientSize.Height * .48f / illustration.Height));
                int width = Math.Max(1, (int)(illustration.Width * scale));
                int height = Math.Max(1, (int)(illustration.Height * scale));
                int x = Math.Max(4, ClientSize.Width - width - 8);
                int y = Math.Max(4, ClientSize.Height - height - 8);
                g.DrawImage(illustration, new Rectangle(x, y, width, height));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && illustration != null) { illustration.Dispose(); illustration = null; }
            base.Dispose(disposing);
        }
    }
}
