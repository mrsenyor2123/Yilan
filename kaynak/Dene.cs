// Pencere açmadan sınama: davranış denetimi, örnek resimler ve hız ölçümü.
using System;
using System.Diagnostics;

static unsafe class Dene
{
    static int kaldi;
    static void Bak(string ad, bool iyi, string ek) { Console.WriteLine((iyi ? "GECTI  " : "KALDI  ") + ad + "  " + ek); if (!iyi) kaldi++; }
    static float Uzak(Hareket h, float x, float y) { return Hareket.Uzunluk(h.X[0] - x, h.Y[0] - y); }
    delegate void Fare(int kare, out float x, out float y, out bool tik, out bool yazi);
    static Hareket Yeni() { return new Hareket(1.25f, 900, 500, 0, 0, 1920, 1080, 5); }
    static void Git(Hareket h, float sn, Func<int, float[]> f, Action<int> bak) { int n = (int)(sn * 60); for (int i = 0; i < n; i++) { var m = f(i); h.Adim(1 / 60f, m[0], m[1], m.Length > 2 && m[2] == 1, m.Length > 2 && m[2] == 2, !(m.Length > 2 && m[2] == 3)); if (bak != null) bak(i); } }
    static float YutanaKadar(Hareket h, float x, float y, float enCok) { for (int i = 0; i < enCok * 60; i++) { h.Adim(1 / 60f, x, y, false, false, true); if (h.Yutmus) return i / 60f; } return -1; }

    public static int Calis(string[] a)
    {
        if (a[0] == "--dene") Davranis(); else Resim(a[1]);
        return kaldi;
    }
    static void Davranis()
    {
        var h = Yeni(); Git(h, 5, i => new float[] { 1700, 900 }, null); Bak("yuvadan tamamen cikar", h.Cikan >= Hareket.Boy - 1, h.Cikan.ToString("0"));
        float s = YutanaKadar(h, 1500, 300, 20); Bak("imlece gelip yutar", s > 0, s.ToString("0.0") + " sn");
        float enAz = 1e9f, enCok = 0, t0 = 0; bool cikti = false; int son = 0; Git(h, 60, i => new float[] { 1500, 300 }, i => { if (cikti) return; if (h.Yutmus) { t0 = h.Tur; if (h.Tur > 1) { enAz = Math.Min(enAz, Uzak(h, 1500, 300)); enCok = Math.Max(enCok, Uzak(h, 1500, 300)); } } else { cikti = true; son = i; } });
        Bak("halka duzgun", enCok - enAz < 12, enAz.ToString("0") + "-" + enCok.ToString("0")); Bak("4 tur sonra birakir", cikti && t0 > 3.9f && t0 < 4.1f, t0.ToString("0.00") + " tur, " + (son / 60f).ToString("0.0") + " sn");
        h = Yeni(); Git(h, 5, i => new float[] { 1700, 900 }, null); YutanaKadar(h, 1000, 400, 20); float gz = 0; bool hep = true; Git(h, 20, i => new float[] { 1000 + 300 * (float)Math.Sin(i / 25.0), 400 }, i => { hep &= h.Yutmus; if (i > 30) gz = Math.Max(gz, Uzak(h, 1000 + 300 * (float)Math.Sin(i / 25.0), 400)); }); Bak("kafa imlecle gider", hep && gz < 110, "en cok " + gz.ToString("0") + " px geride");
        Git(h, 2, i => new float[] { i / 6 % 2 == 0 ? 200 : 1700, 500 }, i => hep &= h.Yutmus); Bak("cok hizli cekmek cikarmaz", hep, "");
        DurunceKivrilma();
        Git(h, 0.1f, i => new float[] { 900, 500, i == 2 ? 1 : 0 }, null); Bak("sol tik cikarir", !h.Yutmus, ""); enAz = 1e9f; Git(h, 7, i => new float[] { h.X[0] + 200, h.Y[0] }, i => hep &= !h.Yutmus); Bak("tik sonrasi 7 sn serbest", !h.Yutmus, "");
        s = YutanaKadar(h, 700, 700, 25); Bak("sonra yine gelir", s > 0, s.ToString("0.0") + " sn"); Git(h, 0.1f, i => new float[] { 700, 700, 2 }, null); Bak("yazi yazinca birakir", !h.Yutmus, "");
        s = YutanaKadar(h, 700, 700, 25); Git(h, 0.1f, i => new float[] { 700, 700, 3 }, null); Bak("yilan orada gorunmuyorsa birakir", !h.Yutmus, "");
        float x0 = 1e9f, x1 = 0, y0 = 1e9f, y1 = 0; h = Yeni(); float kir = 0; Git(h, 240, i => new float[] { 10, 10, 3 }, i => { x0 = Math.Min(x0, h.X[0]); x1 = Math.Max(x1, h.X[0]); y0 = Math.Min(y0, h.Y[0]); y1 = Math.Max(y1, h.Y[0]); if (i > 600 && i % 10 == 0) for (int k = 6; k < 120; k += 3) kir = Math.Max(kir, Math.Abs((float)Math.Atan2((h.X[k] - h.X[k - 3]) * (h.Y[k + 3] - h.Y[k]) - (h.Y[k] - h.Y[k - 3]) * (h.X[k + 3] - h.X[k]), (h.X[k] - h.X[k - 3]) * (h.X[k + 3] - h.X[k]) + (h.Y[k] - h.Y[k - 3]) * (h.Y[k + 3] - h.Y[k])))); });
        Bak("serbestken ekrani gezer, tasmaz", x1 - x0 > 1000 && y1 - y0 > 500 && x0 > -120 && y0 > -120 && x1 < 2040 && y1 < 1200, string.Format("x {0:0}-{1:0} y {2:0}-{3:0}", x0, x1, y0, y1)); Bak("govde sert kirilmaz", kir < 0.6f, (kir * 57.3f).ToString("0") + " derece");
        h.Don(300, 900); int kare = 0; while (!h.Bitti && kare < 900) { h.Adim(1 / 60f, 10, 10, false, false, false); kare++; } Bak("kapatinca yuvaya girer", h.Bitti, (kare / 60f).ToString("0.0") + " sn");
    }
    /// İmleç hızla gezdirilip aniden durdurulur; yılan sonrasında topaç gibi dönmemeli.
    static void DurunceKivrilma()
    {
        float enHizli = 0, enDar = 1e9f, enTur = 0;
        for (int d = 0; d < 12; d++)
        {
            var h = Yeni(); Git(h, 5, i => new float[] { 1700, 900 }, null); YutanaKadar(h, 960, 540, 20); float a = d * 0.52f, tur = 0, once = 0; bool ilk = true;
            Func<int, float[]> salla = i => new float[] { 960 + 600 * (float)Math.Sin(i * 0.16 + a), 540 + 330 * (float)Math.Cos(i * 0.23 + a * 2) }; Git(h, 1.5f, salla, null); var son = salla(89);
            Git(h, 2, i => son, i => { float y = (float)Math.Atan2(h.Vy, h.Vx), hiz = Hareket.Uzunluk(h.Vx, h.Vy); if (!ilk) { float f = y - once; if (f > 3.1416f) f -= 6.2832f; if (f < -3.1416f) f += 6.2832f; f = Math.Abs(f); if (i > 12) { enHizli = Math.Max(enHizli, f * 60); if (f > 0.02f) enDar = Math.Min(enDar, hiz / (f * 60)); } tur += f / 6.2832f; } once = y; ilk = false; });
            enTur = Math.Max(enTur, tur);
        }
        Bak("aniden durunca topac gibi donmez", enHizli < 4 && enDar > 50 && enTur < 1.1f, string.Format("en hizli {0:0.0} rad/sn, en dar yay {1:0} px, 2 sn'de {2:0.0} tur", enHizli, enDar, enTur));
    }
    static void Resim(string yol)
    {
        int en = 1500; var bellek = System.Runtime.InteropServices.Marshal.AllocHGlobal(en * en * 4); var c = new Cizim(en, (uint*)bellek); var h = Yeni(); int no = 0;
        Action kaydet = () => { c.Ciz(h, 1.0f); var t = new byte[c.W * c.H * 4]; for (int y = 0; y < c.H; y++) System.Runtime.InteropServices.Marshal.Copy(bellek + y * en * 4, t, y * c.W * 4, c.W * 4); using (var b = new System.Drawing.Bitmap(c.W, c.H, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) { var k = b.LockBits(new System.Drawing.Rectangle(0, 0, c.W, c.H), System.Drawing.Imaging.ImageLockMode.WriteOnly, b.PixelFormat); System.Runtime.InteropServices.Marshal.Copy(t, 0, k.Scan0, t.Length); b.UnlockBits(k); b.Save(yol + no++ + ".png"); } };
        Git(h, 1.6f, i => new float[] { 10, 10, 3 }, null); kaydet(); Git(h, 9, i => new float[] { 10, 10, 3 }, null); kaydet(); Git(h, 8, i => new float[] { 10, 10, 3 }, null); kaydet();
        for (int i = 0; i < 1500 && h.Agiz < 0.9f; i++) h.Adim(1 / 60f, 500, 760, false, false, true); kaydet(); YutanaKadar(h, 500, 760, 20); Git(h, 7, i => new float[] { 500, 760 }, null); kaydet();
        var z = Stopwatch.StartNew(); for (int i = 0; i < 200; i++) { h.Adim(1 / 60f, 500, 760, false, false, true); c.Ciz(h, i / 60f); } Console.WriteLine("kare basina " + (z.Elapsed.TotalMilliseconds / 200).ToString("0.00") + " ms, tuval " + c.W + "x" + c.H);
    }
}
