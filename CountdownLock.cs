using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Media;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Security.Cryptography;

namespace CountdownLock
{
    // ---------- 圆角绘制 ----------
    static class R
    {
        public static GraphicsPath Path(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (radius <= 0) { p.AddRectangle(r); return p; }
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseAllFigures();
            return p;
        }
        public static void Fill(Graphics g, Rectangle r, int radius, Color c)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Path(r, radius))
            using (SolidBrush b = new SolidBrush(c))
                g.FillPath(b, p);
        }
        public static void Stroke(Graphics g, Rectangle r, int radius, Color c, float w)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Path(r, radius))
            using (Pen pen = new Pen(c, w))
                g.DrawPath(pen, p);
        }
        public static void SetRegion(Form f, int radius)
        {
            using (GraphicsPath p = Path(new Rectangle(0, 0, f.Width, f.Height), radius))
            {
                Region old = f.Region;
                f.Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }
    }

    // ---------- 配置 / 密码 ----------
    static class Config
    {
        private static readonly string Dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CountdownLock");
        private static readonly string ConfigFile = Path.Combine(Dir, "config.dat");

        public const string DefaultPassword = "1234";

        public static string Hash(string plain)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes("cdlock::" + plain));
                StringBuilder sb = new StringBuilder();
                foreach (byte b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static string LoadHash()
        {
            try
            {
                if (System.IO.File.Exists(ConfigFile))
                {
                    string s = System.IO.File.ReadAllText(ConfigFile).Trim();
                    if (s.Length == 64) return s;
                }
            }
            catch { }
            return Hash(DefaultPassword);
        }

        public static void SaveHash(string hash)
        {
            try
            {
                if (!Directory.Exists(Dir)) Directory.CreateDirectory(Dir);
                System.IO.File.WriteAllText(ConfigFile, hash);
            }
            catch { }
        }

        public static bool IsDefault()
        {
            return LoadHash() == Hash(DefaultPassword);
        }

        public static bool Check(string plain)
        {
            return Hash(plain) == LoadHash();
        }
    }

    // ---------- 卡片 ----------
    public class CardPanel : Panel
    {
        public int Radius = 16;
        public Color CardColor = Color.White;
        public bool UseShadow = true;
        public Color BorderColor = Color.FromArgb(34, 68, 70, 92);
        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // 嵌套在另一张卡片里时，父控件 BackColor 是 Transparent；
            // 直接 Clear(Transparent) 会留下黑边，必须取父卡片的实际填充色。
            Color bg = Color.White;
            Control parent = Parent;
            while (parent != null)
            {
                CardPanel cp = parent as CardPanel;
                if (cp != null) { bg = cp.CardColor; break; }
                if (parent.BackColor.A > 0) { bg = parent.BackColor; break; }
                parent = parent.Parent;
            }
            g.Clear(bg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            R.Fill(g, r, Radius, CardColor);
            R.Stroke(g, r, Radius, BorderColor, 1f);
            if (UseShadow)
            {
                for (int i = 1; i <= 3; i++)
                {
                    Rectangle rr = new Rectangle(4, Height - 2 + i, Width - 9, 3);
                    using (GraphicsPath p = R.Path(rr, 2))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(10 - i * 2, 40, 44, 80)))
                        g.FillPath(b, p);
                }
            }
        }
    }

    // ---------- 胶囊按钮 ----------
    public class PillButton : Button
    {
        public int Radius = 20;
        public Color Fill = Color.FromArgb(0, 122, 255);
        public Color FillHover = Color.FromArgb(0, 110, 235);
        public Color FillDown = Color.FromArgb(0, 96, 210);
        public Color TextColor = Color.White;
        private bool hover = false, down = false;

        public PillButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);
            Rectangle r = new Rectangle(0, 0, Width, Height);
            Color c = Fill;
            if (!Enabled) c = Color.FromArgb(212, 213, 222);
            else if (down) c = FillDown;
            else if (hover) c = FillHover;
            R.Fill(g, r, Radius, c);
            TextRenderer.DrawText(g, Text, Font, r, Enabled ? TextColor : Color.FromArgb(150, 152, 165),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    // ---------- 窗口按钮（关闭/最小化） ----------
    public class WindowButton : Button
    {
        public bool IsClose = true;
        private bool hover = false;
        public Color HoverBack = Color.FromArgb(228, 228, 235);
        public Color Glyph = Color.FromArgb(170, 173, 185);

        public WindowButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            TabStop = false;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);
            if (hover) R.Fill(g, new Rectangle(0, 0, Width, Height), Width / 2, HoverBack);
            using (Pen p = new Pen(hover ? Color.FromArgb(70, 72, 88) : Glyph, 1.8f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                if (IsClose)
                {
                    int pad = 9;
                    g.DrawLine(p, pad, pad, Width - pad, Height - pad);
                    g.DrawLine(p, Width - pad, pad, pad, Height - pad);
                }
                else
                {
                    int y = Height / 2;
                    g.DrawLine(p, 8, y, Width - 8, y);
                }
            }
        }
    }

    // ---------- 字间距标题 ----------
    public class SpacedTitle : Label
    {
        public int Spacing = 6;
        public SpacedTitle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            string s = Text;
            if (string.IsNullOrEmpty(s)) return;
            StringFormat sf = (StringFormat)StringFormat.GenericTypographic.Clone();
            sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            SizeF[] ws = new SizeF[s.Length];
            float total = 0f, maxH = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                ws[i] = g.MeasureString(s[i].ToString(), Font, PointF.Empty, sf);
                total += ws[i].Width;
                if (ws[i].Height > maxH) maxH = ws[i].Height;
            }
            total += Spacing * (s.Length - 1);
            float x = (Width - total) / 2f;
            float y = (Height - maxH) / 2f;
            using (SolidBrush b = new SolidBrush(ForeColor))
            {
                for (int i = 0; i < s.Length; i++)
                {
                    g.DrawString(s[i].ToString(), Font, b, x, y, sf);
                    x += ws[i].Width + Spacing;
                }
            }
            sf.Dispose();
        }
    }

    // ---------- 七段数码管 ----------
    public class SevenSegmentDisplay : Control
    {
        public int DigitWidth = 38;
        public int DigitHeight = 78;
        public int DigitGap = 12;
        public int ColonWidth = 10;
        public float SegmentWidth = 8.5f;
        public Color OffColor = Color.FromArgb(245, 245, 251);

        private string val = "00:00:00";

        public SevenSegmentDisplay()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            ForeColor = Color.FromArgb(18, 18, 22);
            BackColor = Color.White;
        }

        public override string Text
        {
            get { return val; }
            set
            {
                if (value == null) value = "";
                if (val == value) return;
                val = value;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            string s = val;
            int n = s.Length;
            float total = 0f;
            for (int i = 0; i < n; i++)
                total += (s[i] == ':' ? ColonWidth : DigitWidth) + (i < n - 1 ? DigitGap : 0);

            float x = (Width - total) / 2f;
            float y = (Height - DigitHeight) / 2f;

            using (SolidBrush on = new SolidBrush(ForeColor))
            using (SolidBrush off = new SolidBrush(OffColor))
            {
                for (int i = 0; i < n; i++)
                {
                    if (s[i] == ':')
                    {
                        DrawColon(g, x, y, on);
                        x += ColonWidth + (i < n - 1 ? DigitGap : 0);
                    }
                    else
                    {
                        DrawDigit(g, x, y, s[i], on, off);
                        x += DigitWidth + (i < n - 1 ? DigitGap : 0);
                    }
                }
            }
        }

        public Rectangle GetHourBounds() { return GetGroupBounds(0); }
        public Rectangle GetMinuteBounds() { return GetGroupBounds(3); }

        private Rectangle GetGroupBounds(int startChar)
        {
            string s = val;
            float total = 0f;
            for (int i = 0; i < s.Length; i++)
                total += (s[i] == ':' ? ColonWidth : DigitWidth) + (i < s.Length - 1 ? DigitGap : 0);

            float x = (Width - total) / 2f;
            float y = (Height - DigitHeight) / 2f;
            float groupX = x;
            for (int i = 0; i < startChar && i < s.Length; i++)
                x += (s[i] == ':' ? ColonWidth : DigitWidth) + DigitGap;
            groupX = x;
            return new Rectangle((int)groupX - 3, (int)y - 3,
                DigitWidth * 2 + DigitGap + 6, DigitHeight + 6);
        }

        private void DrawColon(Graphics g, float ox, float oy, Brush b)
        {
            float d = SegmentWidth * 1.15f;
            float cx = ox + ColonWidth / 2f - d / 2f;
            g.FillEllipse(b, cx, oy + DigitHeight * 0.30f, d, d);
            g.FillEllipse(b, cx, oy + DigitHeight * 0.64f, d, d);
        }

        private void DrawDigit(Graphics g, float ox, float oy, char c, Brush on, Brush off)
        {
            bool[] seg = Mask(c);
            RectangleF[] rects = SegmentRects(ox, oy);
            float rad = SegmentWidth / 2f;
            for (int i = 0; i < 7; i++)
            {
                RectangleF rc = rects[i];
                float rr = Math.Min(rad, Math.Min(rc.Width, rc.Height) / 2f);
                using (GraphicsPath p = RoundRect(rc.X, rc.Y, rc.Width, rc.Height, rr))
                    g.FillPath(seg[i] ? on : off, p);
            }
        }

        private static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
        {
            GraphicsPath p = new GraphicsPath();
            float d = r * 2f;
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private RectangleF[] SegmentRects(float ox, float oy)
        {
            float W = DigitWidth, H = DigitHeight, S = SegmentWidth;
            float hx = S * 0.55f;                 // 横段左右缩进
            float hw = W - S * 1.1f;              // 横段长度
            float vy = S * 0.6f;                  // 竖段上下缩进
            float vh = H / 2f - S * 0.5f - vy;    // 竖段长度（上下对称收口）
            float gTop = oy + H / 2f - S / 2f;
            return new RectangleF[] {
                new RectangleF(ox + hx, oy, hw, S),                        // a 上横
                new RectangleF(ox + W - S, oy + vy, S, vh),                // b 右上竖
                new RectangleF(ox + W - S, oy + H / 2f + S * 0.5f, S, vh), // c 右下竖
                new RectangleF(ox + hx, oy + H - S, hw, S),                // d 下横
                new RectangleF(ox, oy + H / 2f + S * 0.5f, S, vh),         // e 左下竖
                new RectangleF(ox, oy + vy, S, vh),                        // f 左上竖
                new RectangleF(ox + hx, gTop, hw, S)                       // g 中横
            };
        }

        private static bool[] Mask(char c)
        {
            // 顺序 a b c d e f g
            switch (c)
            {
                case '0': return new bool[] { true, true, true, true, true, true, false };
                case '1': return new bool[] { false, true, true, false, false, false, false };
                case '2': return new bool[] { true, true, false, true, true, false, true };
                case '3': return new bool[] { true, true, true, true, false, false, true };
                case '4': return new bool[] { false, true, true, false, false, true, true };
                case '5': return new bool[] { true, false, true, true, false, true, true };
                case '6': return new bool[] { true, false, true, true, true, true, true };
                case '7': return new bool[] { true, true, true, false, false, false, false };
                case '8': return new bool[] { true, true, true, true, true, true, true };
                case '9': return new bool[] { true, true, true, true, false, true, true };
                default: return new bool[7];
            }
        }
    }

    // ---------- 灵动岛 ----------
    public class IslandForm : Form
    {
        private Label lbl;
        private Timer dotTimer;
        private bool dotOn = true;

        public IslandForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(189, 51);
            BackColor = Color.FromArgb(28, 28, 30);
            DoubleBuffered = true;

            lbl = new Label();
            lbl.Text = "00:00";
            lbl.Font = new Font("Segoe UI", 18f, FontStyle.Bold);
            lbl.ForeColor = Color.White;
            lbl.BackColor = Color.Transparent;
            lbl.TextAlign = ContentAlignment.MiddleCenter;
            lbl.SetBounds(35, 0, 144, 51);
            Controls.Add(lbl);

            dotTimer = new Timer();
            dotTimer.Interval = 900;
            dotTimer.Tick += delegate { dotOn = !dotOn; Invalidate(); };

            ApplyRegion();
            MoveToTopCenter();
        }

        private void ApplyRegion()
        {
            using (GraphicsPath p = R.Path(new Rectangle(0, 0, Width, Height), Height / 2))
            {
                Region old = Region;
                Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }

        public void MoveToTopCenter()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + 8);
        }

        public void SetTime(string text)
        {
            if (lbl.Text != text)
            {
                lbl.Text = text;
                int w = TextRenderer.MeasureText(text, lbl.Font).Width + 69;
                if (w < 160) w = 160;
                if (w > 307) w = 307;
                if (w != Width)
                {
                    Width = w;
                    lbl.SetBounds(35, 0, w - 51, 51);
                    ApplyRegion();
                    MoveToTopCenter();
                }
            }
        }

        public void StartDot() { dotTimer.Start(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Color dot = dotOn ? Color.FromArgb(48, 209, 88) : Color.FromArgb(26, 104, 62);
            using (SolidBrush b = new SolidBrush(dot))
                g.FillEllipse(b, 19, Height / 2 - 5, 11, 11);
            base.OnPaint(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            dotTimer.Stop();
            base.OnFormClosed(e);
        }
    }

    // ---------- 密码对话框 ----------
    public class PasswordDialog : Form
    {
        public enum Mode { Verify, Change }

        private Mode mode;
        private TextBox tOld, tNew, tConfirm;
        private Label lblErr;
        public bool Passed = false;

        private readonly Color pageBg = Color.FromArgb(245, 245, 248);
        private readonly Color ink = Color.FromArgb(18, 18, 22);
        private readonly Color grayTxt = Color.FromArgb(104, 104, 114);
        private readonly Color fieldBg = Color.FromArgb(232, 232, 239);
        private readonly Color appleBlue = Color.FromArgb(0, 122, 255);

        public PasswordDialog(Mode m, string title, string hint)
        {
            mode = m;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = pageBg;
            DoubleBuffered = true;
            Font = new Font("Microsoft YaHei UI", 9f);
            KeyPreview = true;
            ShowInTaskbar = false;

            bool change = (m == Mode.Change);
            ClientSize = new Size(348, change ? 392 : 262);

            Label t = new Label();
            t.Text = title;
            t.Font = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold);
            t.ForeColor = ink;
            t.BackColor = Color.Transparent;
            t.TextAlign = ContentAlignment.MiddleCenter;
            t.SetBounds(0, 24, 348, 28);
            Controls.Add(t);

            Label h = new Label();
            h.Text = hint;
            h.Font = new Font("Microsoft YaHei UI", 8.5f);
            h.ForeColor = grayTxt;
            h.BackColor = Color.Transparent;
            h.TextAlign = ContentAlignment.MiddleCenter;
            h.SetBounds(0, 54, 348, 18);
            Controls.Add(h);

            WindowButton close = new WindowButton();
            close.IsClose = true;
            close.AccessibleName = "关闭对话框";
            close.SetBounds(310, 18, 24, 24);
            close.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(close);

            int y = change ? 74 : 84;
            if (change)
            {
                tOld = AddField("当前密码", y); y += 64;
                tNew = AddField("新密码", y); y += 64;
                tConfirm = AddField("再次输入新密码", y); y += 64;
            }
            else
            {
                tOld = AddField("请输入密码", y); y += 76;
            }

            lblErr = new Label();
            lblErr.Text = "";
            lblErr.Font = new Font("Microsoft YaHei UI", 8.5f);
            lblErr.ForeColor = Color.FromArgb(255, 59, 48);
            lblErr.BackColor = Color.Transparent;
            lblErr.TextAlign = ContentAlignment.MiddleCenter;
            lblErr.SetBounds(0, y - 2, 348, 18);
            Controls.Add(lblErr);

            int btnY = ClientSize.Height - 66;
            PillButton cancel = new PillButton();
            cancel.Text = "取消";
            cancel.Font = new Font("Microsoft YaHei UI", 10f);
            cancel.Radius = 12;
            cancel.Fill = Color.FromArgb(232, 232, 238);
            cancel.FillHover = Color.FromArgb(222, 222, 230);
            cancel.FillDown = Color.FromArgb(212, 212, 222);
            cancel.TextColor = Color.FromArgb(60, 62, 76);
            cancel.SetBounds(24, btnY, 140, 44);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);

            PillButton ok = new PillButton();
            ok.Text = change ? "确认修改" : "确认";
            ok.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
            ok.Radius = 12;
            ok.Fill = appleBlue;
            ok.SetBounds(184, btnY, 140, 44);
            ok.Click += delegate { Submit(); };
            Controls.Add(ok);

            MouseDown += DragStart;
            MouseMove += DragMove;
            MouseUp += delegate { dragging = false; };
            t.MouseDown += DragStart; t.MouseMove += DragMove; t.MouseUp += delegate { dragging = false; };
            h.MouseDown += DragStart; h.MouseMove += DragMove; h.MouseUp += delegate { dragging = false; };

            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) Submit();
                if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            };

            Shown += delegate
            {
                R.SetRegion(this, 14);
                tOld.Focus();
            };
        }

        private bool dragging = false;
        private Point dragOffset;
        private void DragStart(object s, MouseEventArgs e) { dragging = true; dragOffset = e.Location; }
        private void DragMove(object s, MouseEventArgs e)
        {
            if (!dragging) return;
            Control c = (Control)s;
            Point screen = c.PointToScreen(e.Location);
            Location = new Point(screen.X - dragOffset.X, screen.Y - dragOffset.Y);
        }

        private TextBox AddField(string label, int y)
        {
            Label lb = new Label();
            lb.Text = label;
            lb.Font = new Font("Microsoft YaHei UI", 8.5f);
            lb.ForeColor = grayTxt;
            lb.BackColor = Color.Transparent;
            lb.SetBounds(24, y, 300, 18);
            Controls.Add(lb);

            CardPanel holder = new CardPanel();
            holder.Radius = 12;
            holder.UseShadow = false;
            holder.CardColor = fieldBg;
            holder.BorderColor = Color.FromArgb(58, 120, 124, 150);
            holder.SetBounds(24, y + 20, 300, 42);
            Controls.Add(holder);

            TextBox tb = new TextBox();
            tb.Font = new Font("Segoe UI", 12f);
            tb.BackColor = fieldBg;
            tb.ForeColor = ink;
            tb.BorderStyle = BorderStyle.None;
            tb.UseSystemPasswordChar = true;
            tb.SetBounds(12, 8, 276, 26);
            tb.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { Submit(); e.Handled = true; }
            };
            holder.Controls.Add(tb);
            return tb;
        }

        private void Submit()
        {
            lblErr.Text = "";

            if (mode == Mode.Verify)
            {
                if (tOld.Text.Length == 0)
                {
                    lblErr.Text = "请输入密码";
                    return;
                }
                if (!Config.Check(tOld.Text))
                {
                    lblErr.Text = "密码错误";
                    tOld.Clear();
                    tOld.Focus();
                    return;
                }
                Passed = true;
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                if (!Config.Check(tOld.Text))
                {
                    lblErr.Text = "当前密码不正确";
                    tOld.Clear();
                    tOld.Focus();
                    return;
                }
                if (tNew.Text.Length == 0)
                {
                    lblErr.Text = "新密码不能为空";
                    tNew.Focus();
                    return;
                }
                if (tNew.Text != tConfirm.Text)
                {
                    lblErr.Text = "两次输入的新密码不一致";
                    tConfirm.Clear();
                    tConfirm.Focus();
                    return;
                }
                Config.SaveHash(Config.Hash(tNew.Text));
                Passed = true;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(Color.FromArgb(228, 228, 235), 1))
            using (GraphicsPath gp = R.Path(new Rectangle(0, 0, Width - 1, Height - 1), 14))
                e.Graphics.DrawPath(p, gp);
        }
    }

    // ---------- 主窗口 ----------
    public class SettingsForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool LockWorkStation();

        [DllImport("wtsapi32.dll", SetLastError = true)]
        private static extern bool WTSRegisterSessionNotification(IntPtr hWnd, int dwFlags);

        [DllImport("wtsapi32.dll", SetLastError = true)]
        private static extern bool WTSUnRegisterSessionNotification(IntPtr hWnd);

        private const int NOTIFY_FOR_THIS_SESSION = 0;
        private const int WM_WTSSESSION_CHANGE = 0x02B1;
        private const int WTS_SESSION_UNLOCK = 0x8;

        private TextBox numHour;
        private TextBox numMin;
        private TextBox timeEditor;
        private int editingPart = -1;
        private SevenSegmentDisplay lblTime;
        private Label lblStatus;
        private Label lblPreview;
        private PillButton btnStart;
        private PillButton[] presets;
        private CardPanel card;
        private IslandForm island;
        private NotifyIcon tray;
        private Timer timer;
        private DateTime target;
        private bool running = false;
        private bool testMode = false;
        private bool forceExit = false;
        private int activePreset = -1;
        private bool dragging = false;
        private Point dragOffset;

        private readonly Color pageBg    = Color.FromArgb(245, 245, 248);
        private readonly Color ink       = Color.FromArgb(18, 18, 22);
        private readonly Color grayTxt   = Color.FromArgb(104, 104, 114);
        private readonly Color fieldBg   = Color.FromArgb(232, 232, 239);
        private readonly Color appleBlue = Color.FromArgb(0, 122, 255);
        private readonly Color chipGray  = Color.FromArgb(226, 226, 234);

        public SettingsForm(bool test)
        {
            testMode = test;
            Text = "倒计时锁定";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(420, 482);
            BackColor = pageBg;
            DoubleBuffered = true;
            Font = new Font("Microsoft YaHei UI", 9f);
            KeyPreview = true;

            // 标题（居中、拉开字距）
            SpacedTitle title = new SpacedTitle();
            title.Text = "倒计时锁定";
            title.Font = new Font("Microsoft YaHei UI", 17f, FontStyle.Bold);
            title.Spacing = 8;
            title.ForeColor = ink;
            title.BackColor = Color.Transparent;
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.SetBounds(0, 20, ClientSize.Width, 36);
            Controls.Add(title);

            Label subTitle = new Label();
            subTitle.Text = "到点自动锁定这台电脑";
            subTitle.Font = new Font("Microsoft YaHei UI", 9f);
            subTitle.ForeColor = grayTxt;
            subTitle.BackColor = Color.Transparent;
            subTitle.TextAlign = ContentAlignment.MiddleCenter;
            subTitle.SetBounds(0, 58, ClientSize.Width, 20);
            Controls.Add(subTitle);
            lblPreview = subTitle;

            WindowButton btnMin = new WindowButton();
            btnMin.IsClose = false;
            btnMin.AccessibleName = "最小化";
            btnMin.SetBounds(340, 24, 24, 24);
            btnMin.Click += delegate { HideToTray(); };
            Controls.Add(btnMin);

            WindowButton btnClose = new WindowButton();
            btnClose.IsClose = true;
            btnClose.AccessibleName = "关闭";
            btnClose.SetBounds(370, 24, 24, 24);
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);
            btnMin.BringToFront();
            btnClose.BringToFront();

            // 大时间卡片：点击小时或分钟，直接在大数字上输入
            card = new CardPanel();
            card.Radius = 18;
            card.SetBounds(24, 92, 372, 136);
            Controls.Add(card);

            lblTime = new SevenSegmentDisplay();
            lblTime.Text = "00:20:00";
            lblTime.ForeColor = ink;
            lblTime.BackColor = Color.White;
            lblTime.Cursor = Cursors.IBeam;
            lblTime.SetBounds(10, 8, 352, 120);
            card.Controls.Add(lblTime);

            // 仅保存数值，不在界面显示额外输入框
            numHour = new TextBox();
            numHour.Text = "0";
            numMin = new TextBox();
            numMin.Text = "20";
            numHour.TextChanged += delegate { ClearPreset(); SyncPreview(); };
            numMin.TextChanged += delegate { ClearPreset(); SyncPreview(); };
            lblTime.Click += delegate
            {
                if (running) return;
                Point pt = lblTime.PointToClient(MousePosition);
                if (lblTime.GetHourBounds().Contains(pt)) BeginTimeEdit(0);
                else if (lblTime.GetMinuteBounds().Contains(pt)) BeginTimeEdit(1);
            };

            int[] mins = new int[] { 15, 20, 30, 40 };
            presets = new PillButton[mins.Length];
            for (int i = 0; i < mins.Length; i++)
            {
                int idx = i; int m = mins[i];
                PillButton b = new PillButton();
                b.Text = m + " 分钟";
                b.Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
                b.Radius = 19;
                b.SetBounds(24 + i * 96, 252, 84, 58);
                b.Click += delegate(object s, EventArgs e)
                {
                    if (running) return;
                    EndTimeEdit(true);
                    numHour.Text = (m / 60).ToString();
                    numMin.Text = (m % 60).ToString();
                    SetPreset(idx);
                    SyncPreview();
                };
                Controls.Add(b);
                presets[i] = b;
            }
            SetPreset(1); // 默认 20 分钟，启动时高亮第二颗胶囊

            btnStart = new PillButton();
            btnStart.Text = "开始计时";
            btnStart.Font = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold);
            btnStart.Radius = 16;
            btnStart.Fill = appleBlue;
            btnStart.SetBounds(90, 350, 240, 48);
            btnStart.Click += delegate { StartCountdown(); };
            Controls.Add(btnStart);

            lblStatus = new Label();
            lblStatus.Text = "点击大数字的小时或分钟，直接输入";
            lblStatus.Font = new Font("Microsoft YaHei UI", 8.5f);
            lblStatus.ForeColor = grayTxt;
            lblStatus.BackColor = Color.Transparent;
            lblStatus.TextAlign = ContentAlignment.MiddleCenter;
            lblStatus.SetBounds(0, 452, ClientSize.Width, 20);
            Controls.Add(lblStatus);

            timer = new Timer();
            timer.Interval = 200;
            timer.Tick += delegate { OnTick(); };

            // 拖动
            MouseDown += delegate(object s, MouseEventArgs e) { dragging = true; dragOffset = e.Location; };
            MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (dragging) Location = new Point(Left + e.X - dragOffset.X, Top + e.Y - dragOffset.Y);
            };
            MouseUp += delegate { dragging = false; };
            AttachDrag(title);
            AttachDrag(subTitle);

            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (timeEditor != null) return;
                if (e.KeyCode == Keys.Enter && !running) StartCountdown();
                if (e.KeyCode == Keys.Escape && !running) Close();
            };

            Shown += delegate
            {
                R.SetRegion(this, 14);
                ActiveControl = btnStart;
            };

            FormClosing += OnFormClosing;
            FormClosed += delegate
            {
                if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
            };

            BuildTray();
            SyncPreview();
        }

        private void AttachDrag(Control c)
        {
            c.MouseDown += delegate(object s, MouseEventArgs e)
            { dragging = true; dragOffset = new Point(e.X + c.Left, e.Y + c.Top); };
            c.MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (dragging) Location = new Point(Left + e.X + c.Left - dragOffset.X, Top + e.Y + c.Top - dragOffset.Y);
            };
            c.MouseUp += delegate { dragging = false; };
        }

        // ---------- 会话解锁 ----------
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { WTSRegisterSessionNotification(Handle, NOTIFY_FOR_THIS_SESSION); }
            catch { }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            try { WTSUnRegisterSessionNotification(Handle); }
            catch { }
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_WTSSESSION_CHANGE && m.WParam.ToInt32() == WTS_SESSION_UNLOCK)
            {
                // 远程解锁后把界面带回前台，方便直接在手机端操作
                if (!IsHandleCreated) return;
                BeginInvoke(new MethodInvoker(delegate
                {
                    if (IsDisposed) return;
                    ShowPanel();
                }));
            }
        }

        // ---------- 托盘 ----------
        private void BuildTray()
        {
            tray = new NotifyIcon();
            try { tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { tray.Icon = SystemIcons.Application; }
            tray.Text = "倒计时锁定";
            tray.Visible = true;

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = new Font("Microsoft YaHei UI", 9f);
            menu.ShowImageMargin = false;

            ToolStripMenuItem miShow = new ToolStripMenuItem("显示界面");
            miShow.Click += delegate { ShowPanel(); };
            menu.Items.Add(miShow);

            ToolStripMenuItem miPwd = new ToolStripMenuItem("设置密码");
            miPwd.Click += delegate { OpenChangePassword(); };
            menu.Items.Add(miPwd);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem miExit = new ToolStripMenuItem("退出");
            miExit.Click += delegate { TryExit(); };
            menu.Items.Add(miExit);

            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowPanel(); };
        }

        private void HideToTray()
        {
            Hide();
        }

        private void ShowPanel()
        {
            Show();
            WindowState = FormWindowState.Normal;
            // 解锁后前台权限受限，用置顶切换抢一次前台焦点
            TopMost = true;
            TopMost = false;
            Activate();
            BringToFront();
        }

        private void OpenChangePassword()
        {
            using (PasswordDialog dlg = new PasswordDialog(PasswordDialog.Mode.Change, "修改密码",
                Config.IsDefault() ? "当前为初始密码 1234，建议尽快修改" : "请输入当前密码后设置新密码"))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    lblStatus.Text = "密码已更新";
                    lblStatus.ForeColor = appleBlue;
                }
            }
        }

        public void TestOpenChangePassword() { OpenChangePassword(); }

        private bool RequirePassword()
        {
            return RequirePassword("退出确认", "计时进行中，输入密码才能退出");
        }

        private bool RequirePassword(string title, string hint)
        {
            using (PasswordDialog dlg = new PasswordDialog(PasswordDialog.Mode.Verify, title, hint))
            {
                // 主窗口可能已经隐藏（灵动岛结束时），此时以屏幕居中独立弹出
                if (Visible)
                    return dlg.ShowDialog(this) == DialogResult.OK && dlg.Passed;
                dlg.StartPosition = FormStartPosition.CenterScreen;
                dlg.TopMost = true;
                return dlg.ShowDialog() == DialogResult.OK && dlg.Passed;
            }
        }

        private void TryExit()
        {
            if (running)
            {
                if (!RequirePassword()) return;
            }
            forceExit = true;
            if (island != null) { try { island.Close(); } catch { } island = null; }
            if (timer != null) timer.Stop();
            Close();
        }

        private void OnFormClosing(object s, FormClosingEventArgs e)
        {
            if (forceExit) return;
            if (running)
            {
                e.Cancel = true;
                // 不能在 FormClosing 里直接弹模态框（窗口正在关闭，对话框会被立刻销毁）
                BeginInvoke(new MethodInvoker(delegate
                {
                    if (!running) return;
                    if (RequirePassword())
                    {
                        running = false;
                        if (timer != null) timer.Stop();
                        if (island != null) { try { island.Close(); } catch { } island = null; }
                        forceExit = true;
                        Close();
                    }
                }));
            }
        }

        // ---------- 直接在大数字上编辑 ----------
        private void BeginTimeEdit(int part)
        {
            if (running) return;
            EndTimeEdit(true);
            editingPart = part;

            Rectangle b = part == 0 ? lblTime.GetHourBounds() : lblTime.GetMinuteBounds();
            timeEditor = new TextBox();
            timeEditor.Font = new Font("Segoe UI", 38f, FontStyle.Bold);
            timeEditor.BackColor = Color.FromArgb(232, 242, 255);
            timeEditor.ForeColor = appleBlue;
            timeEditor.BorderStyle = BorderStyle.None;
            timeEditor.TextAlign = HorizontalAlignment.Center;
            timeEditor.MaxLength = 2;
            timeEditor.AutoSize = false;
            timeEditor.Text = (part == 0 ? HourValue() : MinValue()).ToString("00");
            timeEditor.SetBounds(b.X, b.Y, b.Width, b.Height);
            lblTime.Controls.Add(timeEditor);
            timeEditor.BringToFront();

            timeEditor.KeyPress += delegate(object s, KeyPressEventArgs e)
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
            };
            timeEditor.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    EndTimeEdit(true);
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    EndTimeEdit(false);
                }
            };
            timeEditor.KeyUp += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };
            timeEditor.Leave += delegate { EndTimeEdit(true); };
            timeEditor.Focus();
            timeEditor.SelectAll();
            lblStatus.Text = part == 0 ? "输入小时后按 Enter，Esc 取消" : "输入分钟后按 Enter，Esc 取消";
            lblStatus.ForeColor = grayTxt;
        }

        private void EndTimeEdit(bool commit)
        {
            if (timeEditor == null) return;
            TextBox ed = timeEditor;
            int part = editingPart;
            timeEditor = null; // 防止 Dispose / Leave 重入
            editingPart = -1;

            if (commit)
            {
                int v;
                if (!int.TryParse(ed.Text.Trim(), out v)) v = 0;
                int max = part == 0 ? 23 : 59;
                if (v > max) v = max;
                if (v < 0) v = 0;
                if (part == 0) numHour.Text = v.ToString();
                else numMin.Text = v.ToString();
            }

            lblTime.Controls.Remove(ed);
            ed.Dispose();
            SyncPreview();
            if (!running)
            {
                lblStatus.Text = "点击大数字的小时或分钟，直接输入";
                lblStatus.ForeColor = grayTxt;
            }
        }

        private int HourValue()
        {
            int v;
            if (!int.TryParse(numHour.Text.Trim(), out v)) v = 0;
            return v > 23 ? 23 : (v < 0 ? 0 : v);
        }

        private int MinValue()
        {
            int v;
            if (!int.TryParse(numMin.Text.Trim(), out v)) v = 0;
            return v > 59 ? 59 : (v < 0 ? 0 : v);
        }

        private int TotalSeconds() { return HourValue() * 3600 + MinValue() * 60; }

        private string FormatFull(int s)
        {
            if (s < 0) s = 0;
            return string.Format("{0:00}:{1:00}:{2:00}", s / 3600, (s % 3600) / 60, s % 60);
        }

        private string FormatShort(int s)
        {
            if (s < 0) s = 0;
            if (s >= 3600) return string.Format("{0}:{1:00}:{2:00}", s / 3600, (s % 3600) / 60, s % 60);
            return string.Format("{0:00}:{1:00}", s / 60, s % 60);
        }

        private void SetPreset(int idx)
        {
            activePreset = idx;
            for (int i = 0; i < presets.Length; i++)
            {
                bool on = (i == idx);
                presets[i].Fill = on ? appleBlue : chipGray;
                presets[i].FillHover = on ? Color.FromArgb(0, 110, 235) : Color.FromArgb(222, 222, 230);
                presets[i].FillDown = on ? Color.FromArgb(0, 96, 212) : Color.FromArgb(212, 212, 222);
                presets[i].TextColor = on ? Color.White : Color.FromArgb(60, 62, 76);
                presets[i].Invalidate();
            }
        }

        private void ClearPreset()
        {
            if (activePreset >= 0) SetPreset(-1);
        }

        private void SyncPreview()
        {
            if (running) return;
            int total = TotalSeconds();
            lblTime.Text = FormatFull(total);
            lblTime.ForeColor = ink;
            if (total > 0)
            {
                lblPreview.Text = testMode
                    ? "测试模式：到点不会锁定"
                    : "预计 " + DateTime.Now.AddSeconds(total).ToString("HH:mm") + " 锁定";
                lblPreview.ForeColor = grayTxt;
                lblStatus.Text = "";
            }
            else
            {
                lblPreview.Text = "请先设置时长";
                lblPreview.ForeColor = Color.FromArgb(255, 59, 48);
            }
        }

        // ---------- 计时 ----------
        private void StartCountdown()
        {
            if (running) return;
            EndTimeEdit(true);
            int total = TotalSeconds();
            if (total <= 0)
            {
                lblStatus.Text = "时长不能为 0";
                lblStatus.ForeColor = Color.FromArgb(255, 59, 48);
                return;
            }

            target = DateTime.Now.AddSeconds(total);
            running = true;

            island = new IslandForm();
            island.SetTime(FormatShort(total));
            island.StartDot();
            island.Show();

            ContextMenuStrip im = new ContextMenuStrip();
            im.Font = new Font("Microsoft YaHei UI", 9f);
            im.ShowImageMargin = false;
            ToolStripMenuItem miShowPanel = new ToolStripMenuItem("显示界面");
            miShowPanel.Click += delegate { ShowPanel(); };
            im.Items.Add(miShowPanel);
            ToolStripMenuItem miStop = new ToolStripMenuItem("结束计时");
            miStop.Click += delegate { EndEarly(); };
            im.Items.Add(miStop);
            island.ContextMenuStrip = im;

            SetInputEnabled(false);
            btnStart.Enabled = false;
            btnStart.Text = "计时中";
            btnStart.Fill = Color.FromArgb(0, 122, 96);

            timer.Start();
            OnTick();
            Hide();
        }

        private void SetInputEnabled(bool on)
        {
            numHour.Enabled = on;
            numMin.Enabled = on;
            foreach (PillButton b in presets) b.Enabled = on;
        }

        private void EndEarly()
        {
            if (running && !RequirePassword("结束计时", "输入密码才能结束本次计时")) return;
            running = false;
            timer.Stop();
            if (island != null) { try { island.Close(); } catch { } island = null; }
            ResetUi();
            ShowPanel();
            lblStatus.Text = "已结束计时";
            lblStatus.ForeColor = grayTxt;
        }

        private void ResetUi()
        {
            SetInputEnabled(true);
            btnStart.Enabled = true;
            btnStart.Text = "开始计时";
            btnStart.Fill = appleBlue;
            lblTime.ForeColor = ink;
            SyncPreview();
        }

        private void OnTick()
        {
            if (!running) return;
            double left = (target - DateTime.Now).TotalSeconds;

            if (left > 0)
            {
                int sec = (int)Math.Ceiling(left);
                if (island != null) island.SetTime(FormatShort(sec));
                if (Visible) lblTime.Text = FormatFull(sec);
                return;
            }

            // 到点
            running = false;
            timer.Stop();
            if (island != null) { try { island.Hide(); island.Close(); } catch { } island = null; }
            try { SystemSounds.Hand.Play(); } catch { }

            ResetUi();
            ShowPanel();

            if (testMode)
            {
                lblStatus.Text = "测试模式：到点触发正常（未锁定）";
                lblStatus.ForeColor = appleBlue;
            }
            else
            {
                Refresh();
                Application.DoEvents();
                LockWorkStation();
                lblStatus.Text = "已锁定，登录后可再次使用";
                lblStatus.ForeColor = grayTxt;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(Color.FromArgb(228, 228, 235), 1))
            using (GraphicsPath gp = R.Path(new Rectangle(0, 0, Width - 1, Height - 1), 14))
                e.Graphics.DrawPath(p, gp);
        }
    }

    static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);

        private delegate bool EnumProc(IntPtr h, IntPtr l);
        // 保持委托引用，防止被回收
        private static EnumProc enumProc;

        private static void WakeExisting(int pid)
        {
            enumProc = delegate(IntPtr h, IntPtr l)
            {
                uint wp;
                GetWindowThreadProcessId(h, out wp);
                if (wp == (uint)pid)
                {
                    StringBuilder sb = new StringBuilder(256);
                    GetWindowTextW(h, sb, 256);
                    if (sb.ToString().Length > 0)
                    {
                        ShowWindow(h, 9); // SW_RESTORE
                        SetForegroundWindow(h);
                        return false;
                    }
                }
                return true;
            };
            EnumWindows(enumProc, IntPtr.Zero);
        }

        [STAThread]
        public static void Main(string[] args)
        {
            bool test = false;
            bool pwd = false;
            foreach (string a in args)
            {
                if (a == "--test" || a == "/test") test = true;
                if (a == "--pwd" || a == "/pwd") pwd = true;
            }

            Process cur = Process.GetCurrentProcess();
            foreach (Process p in Process.GetProcessesByName(cur.ProcessName))
            {
                if (p.Id == cur.Id) continue;
                try { WakeExisting(p.Id); }
                catch { }
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            SettingsForm f = new SettingsForm(test);
            if (pwd) f.Shown += delegate { f.TestOpenChangePassword(); };
            Application.Run(f);
        }
    }
}

