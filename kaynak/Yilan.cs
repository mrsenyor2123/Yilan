// Yılan: Aç/Kapat paneli ve yılanın ekranda gezdiği, tıklamaları geçiren saydam pencere.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Yılan")]
[assembly: AssemblyProduct("Yılan")]

static class Win
{
    [StructLayout(LayoutKind.Sequential)] public struct Nokta { public int X, Y; public Nokta(int x, int y) { X = x; Y = y; } }
    [StructLayout(LayoutKind.Sequential)] public struct Karisim { public byte Op, Bayrak, Alfa, Bicim; }
    [StructLayout(LayoutKind.Sequential)] public struct SonGirdi { public uint Boy, An; }
    [StructLayout(LayoutKind.Sequential)] public struct Baslik { public int Boy, En, Yuk; public short Duz, Bit; public int S, B, x, y, k, o; }
    [DllImport("user32")] public static extern bool UpdateLayeredWindow(IntPtr p, IntPtr ekran, ref Nokta yer, ref Nokta boy, IntPtr dc, ref Nokta kaynak, int renk, ref Karisim k, int b);
    [DllImport("user32")] public static extern IntPtr GetDC(IntPtr p);
    [DllImport("user32")] public static extern int ReleaseDC(IntPtr p, IntPtr dc);
    [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref Baslik b, int k, out IntPtr bit, IntPtr s, int o);
    [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr n);
    [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr n);
    [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr n);
    [DllImport("user32")] public static extern bool SetWindowPos(IntPtr p, IntPtr ust, int x, int y, int w, int h, uint b);
    [DllImport("user32")] public static extern bool GetCursorPos(out Nokta n);
    [DllImport("user32")] public static extern short GetAsyncKeyState(int t);
    [DllImport("user32")] public static extern bool GetLastInputInfo(ref SonGirdi g);
    [DllImport("user32")] public static extern IntPtr CreateCursor(IntPtr o, int x, int y, int w, int h, byte[] ve, byte[] ya);
    [DllImport("user32")] public static extern bool SetSystemCursor(IntPtr c, uint no);
    [DllImport("user32")] public static extern bool SystemParametersInfo(uint i, uint a, IntPtr b, uint c);
    [DllImport("user32")] public static extern bool RegisterHotKey(IntPtr p, int no, uint d, uint t);
    [DllImport("user32")] public static extern IntPtr WindowFromPoint(Nokta n);
    [DllImport("user32")] public static extern IntPtr GetAncestor(IntPtr p, uint b);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr p, System.Text.StringBuilder s, int n);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string s, string b);
    [DllImport("user32")] public static extern bool ShowWindow(IntPtr p, int k);
    [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr p);
    [DllImport("user32")] public static extern bool SetProcessDPIAware();
    [DllImport("dwmapi")] public static extern int DwmFlush();
    [DllImport("dwmapi")] public static extern int DwmSetWindowAttribute(IntPtr p, int a, ref int d, int b);

    static readonly uint[] Imlecler = { 32512, 32513, 32514, 32515, 32516, 32642, 32643, 32644, 32645, 32646, 32648, 32649, 32650 };
    /// Windows'un kendi imleç ayarını yeniden yükler.
    public static void OkuGoster() { SystemParametersInfo(0x57, 0, IntPtr.Zero, 0); }
    public static void OkuGizle()
    {
        var ve = new byte[128]; for (int i = 0; i < 128; i++) ve[i] = 255;
        foreach (uint no in Imlecler) SetSystemCursor(CreateCursor(IntPtr.Zero, 0, 0, 32, 32, ve, new byte[128]), no);
    }
}

class Ayar
{
    // Her yerde mi, yalnız masaüstünde mi; görünürlük yüzde.
    public volatile bool Ustte = true; public volatile int Gorunurluk = 100;
    static string Yol { get { return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "ayar.txt"); } }
    public Ayar() { try { var s = File.ReadAllLines(Yol); Ustte = s[0] != "altta"; Gorunurluk = Math.Max(30, Math.Min(100, int.Parse(s[1]))); } catch { } } // dosya yoksa ya da bozuksa varsayılan kalır
    public void Yaz() { try { File.WriteAllLines(Yol, new[] { Ustte ? "ustte" : "altta", Gorunurluk.ToString() }); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
}

/// Yılanın kendisi: tıklamalar içinden geçer, kendi iş parçacığında çizilir.
unsafe class Perde : Form
{
    readonly Ayar ayar; readonly Point yuva; readonly Action bitti; volatile bool don; Point donus; public volatile bool Kes;
    Perde(Ayar a, Point y, Action b) { ayar = a; yuva = y; bitti = b; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Text = "Yılan perdesi"; Size = new Size(1, 1); }
    protected override bool ShowWithoutActivation { get { return true; } }
    // katmanlı, tıklama geçirgen, etkinleşmez, Alt+Tab'da görünmez
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80000 | 0x20 | 0x08000000 | 0x80; if (ayar == null || ayar.Ustte) c.ExStyle |= 8; return c; } }

    public static Perde Ac(Ayar a, Point yuva, Action bitti)
    {
        Perde p = null; var hazir = new ManualResetEvent(false);
        var t = new Thread(() => { p = new Perde(a, yuva, bitti); var h = p.Handle; hazir.Set(); try { p.Calis(); } finally { Win.OkuGoster(); p.Dispose(); bitti(); } });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); hazir.WaitOne(); return p;
    }
    public void Don(Point p) { donus = p; don = true; }

    void Calis()
    {
        float olcek; using (var g = Graphics.FromHwnd(IntPtr.Zero)) olcek = g.DpiX / 96;
        int en = (int)(1180 * olcek); IntPtr ekran = Win.GetDC(IntPtr.Zero), dc = Win.CreateCompatibleDC(ekran), bit; var b = new Win.Baslik { Boy = 40, En = en, Yuk = -en, Duz = 1, Bit = 32 };
        IntPtr resim = Win.CreateDIBSection(ekran, ref b, 0, out bit, IntPtr.Zero, 0), eski = Win.SelectObject(dc, resim);
        var c = new Cizim(en, (uint*)bit); var alan = SystemInformation.VirtualScreen; var h = new Hareket(olcek, yuva.X, yuva.Y, alan.Left, alan.Top, alan.Right, alan.Bottom, Environment.TickCount);
        var s = Stopwatch.StartNew(); double once = 0, sira = -9; bool basili = true, gizli = false, donuyor = false; uint sonGirdi = 0; double[] yazi = new double[3]; Win.Nokta sonFare = new Win.Nokta(); bool ilk = true;
        try
        {
            while (!Kes && !h.Bitti)
            {
                Application.DoEvents(); double an = s.Elapsed.TotalSeconds; float dt = (float)(an - once); once = an;
                Win.Nokta f; if (!Win.GetCursorPos(out f)) f = sonFare; // kilit ekranında okunamaz
                bool simdi = (Win.GetAsyncKeyState(1) & 0x8000) != 0, tik = simdi && !basili; basili = simdi;
                // Tuşların ne olduğuna bakmaz: fare kıpırdamadan üç kez girdi geldiyse yazı yazılıyordur.
                var g = new Win.SonGirdi { Boy = 8 }; Win.GetLastInputInfo(ref g); bool yaziyor = false;
                if (g.An != sonGirdi && f.X == sonFare.X && f.Y == sonFare.Y && !simdi && !tik) { yazi[0] = yazi[1]; yazi[1] = yazi[2]; yazi[2] = an; yaziyor = yazi[0] > 0 && an - yazi[0] < 1.5; }
                sonGirdi = g.An; sonFare = f;
                if (don && !donuyor) { donuyor = true; h.Don(donus.X, donus.Y); }
                if (an - sira > 1)
                {
                    sira = an; alan = SystemInformation.VirtualScreen; h.Alan(alan.Left, alan.Top, alan.Right, alan.Bottom);
                }
                Sirala(an);
                h.Adim(dt, f.X, f.Y, tik, yaziyor, ayar.Ustte || Masaustu(f));
                if (h.Yutmus != gizli) { gizli = h.Yutmus; if (gizli) Win.OkuGizle(); else Win.OkuGoster(); }
                c.Ciz(h, (float)an);
                var yer = new Win.Nokta(c.Ox, c.Oy); var boy = new Win.Nokta(c.W, c.H); var k0 = new Win.Nokta(); var kar = new Win.Karisim { Alfa = (byte)(ayar.Gorunurluk * 255 / 100), Bicim = 1 };
                Win.UpdateLayeredWindow(Handle, ekran, ref yer, ref boy, dc, ref k0, 0, ref kar, 2);
                if (ilk) { ilk = false; Win.ShowWindow(Handle, 8); }
                if (Win.DwmFlush() != 0) Thread.Sleep(15); double gec = s.Elapsed.TotalSeconds - an; if (gec < 0.012) Thread.Sleep((int)(14 - gec * 1000));
            }
        }
        finally { Win.SelectObject(dc, eski); Win.DeleteObject(resim); Win.DeleteDC(dc); Win.ReleaseDC(IntPtr.Zero, ekran); }
    }
    bool? durum; double sonSira;
    void Sirala(double an)
    {
        // Başka "hep üstte" pencereler araya girebilir, saniyede bir yerini yeniler.
        if (durum == ayar.Ustte && an - sonSira < 1) return;
        if (durum != ayar.Ustte && !ayar.Ustte) Win.SetWindowPos(Handle, new IntPtr(-2), 0, 0, 0, 0, 0x13);
        durum = ayar.Ustte; sonSira = an; Win.SetWindowPos(Handle, new IntPtr(ayar.Ustte ? -1 : 1), 0, 0, 0, 0, 0x13);
    }
    static bool Masaustu(Win.Nokta f) { var s = new System.Text.StringBuilder(64); Win.GetClassName(Win.GetAncestor(Win.WindowFromPoint(f), 2), s, 64); string a = s.ToString(); return a == "Progman" || a == "WorkerW"; }
}

class Dugme : Button
{
    bool ust; public Color Renk = Color.FromArgb(214, 96, 28);
    public Dugme() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); Cursor = Cursors.Hand; }
    protected override void OnMouseEnter(EventArgs e) { ust = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { ust = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Parent.BackColor); var r = new Rectangle(1, 1, Width - 3, Height - 3); int k = Height / 3;
        using (var y = new GraphicsPath())
        {
            y.AddArc(r.X, r.Y, k, k, 180, 90); y.AddArc(r.Right - k, r.Y, k, k, 270, 90); y.AddArc(r.Right - k, r.Bottom - k, k, k, 0, 90); y.AddArc(r.X, r.Bottom - k, k, k, 90, 90); y.CloseFigure();
            using (var f = new LinearGradientBrush(r, ust ? ControlPaint.Light(Renk, 0.25f) : Renk, ControlPaint.Dark(Renk, 0.12f), 90)) g.FillPath(f, y); using (var p = new Pen(Focused ? Color.White : Color.FromArgb(90, 255, 255, 255))) g.DrawPath(p, y);
        }
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

class Panel1 : Form
{
    public const string Ad = "Yılan"; readonly Ayar ayar = new Ayar(); Perde perde; bool kapaniyor; Rectangle sonYer;
    readonly Dugme dugme = new Dugme(); readonly Label bilgi = new Label(); readonly PictureBox resim = new PictureBox();
    public Panel1()
    {
        AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96, 96); Text = Ad; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); BackColor = Color.FromArgb(15, 17, 24); ForeColor = Color.FromArgb(214, 220, 234); Font = new Font("Segoe UI", 10); ClientSize = new Size(560, 512); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        resim.Image = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("kapak.jpg")); resim.SizeMode = PictureBoxSizeMode.StretchImage; resim.SetBounds(0, 0, 560, 276);
        dugme.SetBounds(24, 292, 512, 58); dugme.Font = new Font("Segoe UI Semibold", 16); dugme.Click += (s, e) => { if (perde == null) Baslat(); else Bitir(); };
        var yer = new Label { Text = "Yılan nerede görünsün?", AutoSize = true, Location = new Point(24, 364) };
        var ustte = new RadioButton { Text = "Her yerde, yazıların ve pencerelerin üstünde", AutoSize = true, Location = new Point(28, 388), Checked = ayar.Ustte }; var altta = new RadioButton { Text = "Yalnızca masaüstünde, pencerelerin arkasında", AutoSize = true, Location = new Point(28, 413), Checked = !ayar.Ustte };
        ustte.CheckedChanged += (s, e) => { ayar.Ustte = ustte.Checked; ayar.Yaz(); };
        var gor = new Label { Text = "Görünürlük", AutoSize = true, Location = new Point(24, 448) }; var cubuk = new TrackBar { Minimum = 30, Maximum = 100, Value = ayar.Gorunurluk, TickStyle = TickStyle.None, AutoSize = false, AccessibleName = "Görünürlük" }; cubuk.SetBounds(116, 446, 424, 28);
        cubuk.ValueChanged += (s, e) => { ayar.Gorunurluk = cubuk.Value; ayar.Yaz(); };
        bilgi.SetBounds(24, 480, 520, 24); bilgi.ForeColor = Color.FromArgb(140, 150, 172); bilgi.Font = new Font("Segoe UI", 9);
        Controls.AddRange(new Control[] { resim, dugme, yer, ustte, altta, gor, cubuk, bilgi }); Goster();
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int d = 1; Win.DwmSetWindowAttribute(Handle, 20, ref d, 4); Win.RegisterHotKey(Handle, 1, 0x4003, 0x77); }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x312 && perde != null) perde.Kes = true; base.WndProc(ref m); }
    protected override void OnMove(EventArgs e) { base.OnMove(e); if (WindowState == FormWindowState.Normal) sonYer = resim.RectangleToScreen(resim.ClientRectangle); }
    protected override void OnShown(EventArgs e) { base.OnShown(e); sonYer = resim.RectangleToScreen(resim.ClientRectangle); if (Array.IndexOf(Environment.GetCommandLineArgs(), "--ac") > 0) Baslat(); }
    // Resimdeki yılanın ağzı
    Point Yuva() { return new Point(sonYer.X + (int)(sonYer.Width * 0.745), sonYer.Y + (int)(sonYer.Height * 0.63)); }
    void Baslat() { perde = Perde.Ac(ayar, Yuva(), () => { try { BeginInvoke((Action)(() => { perde = null; kapaniyor = false; Goster(); })); } catch (InvalidOperationException) { } }); Goster(); }
    void Bitir() { if (kapaniyor) return; kapaniyor = true; perde.Don(Yuva()); Goster(); }
    void Goster()
    {
        dugme.Text = perde == null ? "AÇ" : kapaniyor ? "Yuvasına dönüyor…" : "KAPAT"; dugme.Renk = perde == null ? Color.FromArgb(214, 96, 28) : Color.FromArgb(66, 76, 112); dugme.Invalidate();
        bilgi.Text = perde == null ? "Aç'a basınca yılan resimdeki yılanın ağzından çıkar." : "Bu pencereyi küçültebilirsin; çarpıya basarsan yılan da kapanır.";
    }
    protected override void OnFormClosing(FormClosingEventArgs e) { if (perde != null) perde.Kes = true; Win.OkuGoster(); base.OnFormClosing(e); }
}

static class Baslangic
{
    [STAThread] static int Main(string[] a)
    {
        Win.SetProcessDPIAware();
        if (a.Length == 2 && a[0] == "--bekci") { try { Process.GetProcessById(int.Parse(a[1])).WaitForExit(); } catch (ArgumentException) { } Win.OkuGoster(); return 0; } // program çökse bile oku geri getirir
        if (a.Length > 0 && a[0] == "--geri") { Win.OkuGoster(); return 0; }
        bool yeni; using (var tek = new Mutex(true, "YilanMasaustu", out yeni))
        {
            if (!yeni) { IntPtr p = Win.FindWindow(null, Panel1.Ad); if (p != IntPtr.Zero) { Win.ShowWindow(p, 9); Win.SetForegroundWindow(p); } return 0; }
            Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--bekci " + Process.GetCurrentProcess().Id) { UseShellExecute = false });
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new Panel1()); GC.KeepAlive(tek);
        }
        return 0;
    }
}
