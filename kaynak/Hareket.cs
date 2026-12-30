// Yılanın aklı ve gidişi. Ekran pikseliyle çalışır, y aşağı bakar; pencere ve çizimden habersizdir.
using System;

class Hareket
{
    public const float Aralik = 7, Boy = 44; // iz noktaları arası piksel; gövde boyu (yarıçap)
    public const int Iz = 190;
    public const float SerbestSure = 25, TikSonrasi = 8, YaziSonrasi = 8;

    public readonly float S, R;                // ekran ölçeği, gövde yarıçapı (piksel)
    public readonly float[] X = new float[Iz], Y = new float[Iz]; // 0: baş, sonrası bıraktığı iz
    public float Vx, Vy;
    public bool Yutmus, Donuyor, Bitti;
    public float YutmaSn, Tur, Agiz, Bekle, Cikan, Giren; // Cikan/Giren: yuvadan çıkan ve yuvaya giren boy (yarıçap)
    float gecen, durgun, acik, fx, fy, yuvaX, yuvaY, hedefX, hedefY, hedefSn, sure;
    float sol, ust, sag, alt;
    readonly Random rast;

    public Hareket(float olcek, float x, float y, float sol, float ust, float sag, float alt, int tohum)
    {
        S = olcek; R = 17 * olcek; yuvaX = x; yuvaY = y; rast = new Random(tohum); fx = float.NaN;
        Alan(sol, ust, sag, alt);
        for (int i = 0; i < Iz; i++) { X[i] = x; Y[i] = y; }
        Vx = 40 * S; Vy = 90 * S; Bekle = 4; acik = 1.2f; YeniHedef();
    }
    public void Alan(float a, float b, float c, float d) { sol = a; ust = b; sag = c; alt = d; }
    void YeniHedef() { float k = 90 * S; hedefX = sol + k + (float)rast.NextDouble() * Math.Max(sag - sol - 2 * k, 1); hedefY = ust + k + (float)rast.NextDouble() * Math.Max(alt - ust - 2 * k, 1); hedefSn = 25; }
    public void Don(float x, float y) { Donuyor = true; yuvaX = x; yuvaY = y; if (Yutmus) Cikar(99); acik = 0; }
    void Cikar(float bekle) { Yutmus = false; Bekle = bekle; acik = 1.3f; YeniHedef(); }

    /// tik: sol tuşa yeni basıldı. yazi: klavye kullanılıyor. gorunur: imlecin olduğu yerde yılan görünüyor.
    public void Adim(float dt, float ix, float iy, bool tik, bool yazi, bool gorunur)
    {
        dt = Math.Min(dt, 0.1f); sure += dt;
        durgun = Math.Abs(ix - fx) + Math.Abs(iy - fy) > 1 || float.IsNaN(fx) ? 0 : durgun + dt; fx = ix; fy = iy;
        Bekle = Math.Max(Bekle - dt, 0); acik = Math.Max(acik - dt, 0);
        if (Yutmus)
        {
            YutmaSn += dt;
            if (tik) Cikar(TikSonrasi);
            else if (yazi) Cikar(YaziSonrasi);
            else if (!gorunur) Cikar(1);
            else if (Tur >= 4) Cikar(SerbestSure);
        }
        else if (tik || yazi) Bekle = Math.Max(Bekle, 3);
        bool av = !Donuyor && !Yutmus && Bekle <= 0 && gorunur;
        float uzak = Uzunluk(ix - X[0], iy - Y[0]);
        if (av && uzak < 24 * S) { Yutmus = true; YutmaSn = 0; Tur = 0; av = false; }
        float hedefAgiz = acik > 0 ? Ort.Yumusak(0, 0.5f, acik) : av ? Ort.Yumusak(190 * S, 80 * S, uzak) : 0;
        Agiz += (hedefAgiz - Agiz) * (1 - (float)Math.Exp(-dt * 12));

        if (Donuyor && Giren > 0) { Giren += dt * 1100 * S / R; if (Giren > Boy) Bitti = true; return; }
        int n = Math.Max(1, (int)Math.Ceiling(dt / 0.004f)); for (int i = 0; i < n; i++) Kucuk(dt / n, ix, iy, av);
    }

    void Kucuk(float dt, float ix, float iy, bool av)
    {
        bool onder = Yutmus && durgun < 0.12f, halka = Yutmus && !onder; float yaricap = 106 * S;
        float gx, gy;
        if (Donuyor) { gx = yuvaX; gy = yuvaY; } else if (Yutmus || av) { gx = ix; gy = iy; }
        else { hedefSn -= dt; if (hedefSn < 0 || Uzunluk(hedefX - X[0], hedefY - Y[0]) < 90 * S) YeniHedef(); gx = hedefX; gy = hedefY; }
        gx -= X[0]; gy -= Y[0]; float uzak = Math.Max(Uzunluk(gx, gy), 0.001f);
        if (Donuyor && uzak < 14 * S) { Giren = 0.01f; return; }
        float hiz = Math.Max(Uzunluk(Vx, Vy), 1);
        // Halkada içeri/dışarı düzeltir, hangi yönden geldiyse o yana döner.
        float ic = halka ? Ort.Sinirla((uzak - yaricap) / (yaricap * 0.8f), -1, 1) : 1, yon = gx * Vy - gy * Vx > 0 ? -1 : 1, cev = (float)Math.Sqrt(Math.Max(1 - ic * ic, 0));
        float sal = (float)Math.Sin(sure * 1.7f) * (Yutmus || av || Donuyor ? 0.1f : 0.5f) * Ort.Yumusak(100 * S, 270 * S, uzak), cs = (float)Math.Cos(sal), sn = (float)Math.Sin(sal);
        float ax = (gx * ic + gy * cev * yon) / uzak, ay = (gy * ic - gx * cev * yon) / uzak, wx = ax * cs - ay * sn, wy = ax * sn + ay * cs;
        float fark = (float)Math.Atan2(Vx * wy - Vy * wx, Vx * wx + Vy * wy);
        // Dönüş, kalan yolun yarısından geniş olmaz; yoksa hedefin çevresinde döner, hiç varamaz.
        float dar = halka ? 74 * S : Ort.Sinirla(uzak * 0.45f, (onder ? 24 : 22) * S, (onder ? 28 : av || Donuyor ? 46 : 64) * S), enCok = Math.Min(hiz / dar, onder ? 22 : halka ? 3 : 16) * dt;
        float egri = halka ? yon * cev * hiz / Math.Max(uzak, 74 * S) * dt : 0;
        float don = Ort.Sinirla(egri + fark * (1 - (float)Math.Exp(-dt * (onder ? 30 : halka ? 7 : 11))), -enCok, enCok);
        float yavas = 1 - 0.5f * Ort.Yumusak(0.6f, 2.4f, Math.Abs(fark));
        float istek = Donuyor ? 900 * S * yavas : onder ? Math.Min(9000 * S, uzak * 24) * Math.Max((float)Math.Cos(fark), 0.35f) : (halka ? 165 * S : av ? Math.Min(260 * S, 120 * S + uzak * 0.5f) : 70 * S) * yavas;
        // Yuvadan çıkarken acele eder.
        if (Cikan < Boy && !Yutmus) istek = Math.Max(istek, 260 * S);
        float yeni = Math.Max(hiz + (istek - hiz) * (1 - (float)Math.Exp(-dt * (onder ? 45 : halka ? 25 : Donuyor ? 6 : 2.5f))), 1);
        float c = (float)Math.Cos(don), s = (float)Math.Sin(don), vx = (Vx * c - Vy * s) / hiz * yeni, vy = (Vx * s + Vy * c) / hiz * yeni, ex = X[0], ey = Y[0];
        Vx = vx; Vy = vy; X[0] += vx * dt; Y[0] += vy * dt;
        if (Yutmus && halka) Tur += Math.Abs(Donme(ex - ix, ey - iy, X[0] - ix, Y[0] - iy)) / 6.2832f;
        float yol = yeni * dt; Cikan = Math.Min(Cikan + Boyut(vx, vy) * dt / R, Boy + 1);
        // Baş her Aralik pikselde bir iz bırakır; gövde o izin üstünde durur.
        float bas = gecen; gecen += yol; int adet = (int)(gecen / Aralik);
        if (adet > 0)
        {
            int k = Math.Min(adet, Iz - 1); Array.Copy(X, 1, X, 1 + k, Iz - 1 - k); Array.Copy(Y, 1, Y, 1 + k, Iz - 1 - k);
            gecen -= adet * Aralik; for (int i = 0; i < k; i++) { float t = (gecen + i * Aralik) / yol; X[1 + i] = X[0] + (ex - X[0]) * t; Y[1 + i] = Y[0] + (ey - Y[0]) * t; }
        }
    }
    static float Donme(float ax, float ay, float bx, float by) { return (float)Math.Atan2(ax * by - ay * bx, ax * bx + ay * by); }
    public static float Uzunluk(float x, float y) { return (float)Math.Sqrt(x * x + y * y); }
    /// Ekrandaki yolun yerdeki gerçek boyu: kamera eğik baktığı için dikey yol kısalmış görünür.
    public static float Boyut(float x, float y) { y /= Ort.SinE; return (float)Math.Sqrt(x * x + y * y); }
}
