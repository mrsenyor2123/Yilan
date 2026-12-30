// Yılanı saydam bir tuvale çizer: gölge, pullu gövde, sırt yelesi, baş.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

unsafe class Cizim
{
    public readonly int En; public readonly uint* T; // tuval: önçarpılmış ARGB
    public int Ox, Oy, W, H;                          // tuvalin ekrandaki yeri ve kullanılan kısmı
    readonly float[] uz; readonly byte[] gol; readonly int gEn;
    readonly float[] derR = new float[512 * 256 * 3], derE = new float[512 * 256 * 3];
    readonly uint[] bas; readonly int basEn;
    static readonly byte[] Kok = new byte[4097];
    const int N = Hareket.Iz; const int F = 24;
    readonly float[] cx = new float[N], cy = new float[N], tx = new float[N], ty = new float[N], u = new float[N], w = new float[N];
    readonly V3[] A = new V3[N], P = new V3[N], Q = new V3[N]; readonly float[,] fi = new float[N, F + 1]; readonly float[] isr = new float[N];
    static readonly V3 hAy = (Ort.Ay + Ort.Bakis).Birim(), hKor = (Ort.Kor + Ort.Bakis).Birim(), hOn = (Ort.On + Ort.Bakis).Birim();

    public Cizim(int en, uint* tuval)
    {
        En = en; T = tuval; uz = new float[en * en]; gEn = en / 2 + 1; gol = new byte[gEn * gEn];
        for (int i = 0; i <= 4096; i++) Kok[i] = Ort.Bayt(i / 4096f);
        int g; uint[] d = Oku("deri.png", out g);
        for (int i = 0; i < 512 * 256; i++)
        {
            uint a = d[i], b = d[i + 512 * 256];
            for (int k = 0; k < 3; k++) { float r = ((a >> (16 - 8 * k)) & 255) / 255f; derR[i * 3 + k] = r * r * (k == 0 ? 0.20f : k == 1 ? 0.21f : 0.18f); }
            derE[i * 3] = ((int)((b >> 16) & 255) - 128) / 127f; derE[i * 3 + 1] = ((int)((b >> 8) & 255) - 128) / 127f; derE[i * 3 + 2] = (b & 255) / 255f;
        }
        bas = Oku("bas.png", out basEn);
    }
    static uint[] Oku(string ad, out int en)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(ad)) using (var b = new Bitmap(s))
        {
            en = b.Width; var v = new int[b.Width * b.Height]; var k = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            Marshal.Copy(k.Scan0, v, 0, v.Length); b.UnlockBits(k); return (uint[])(object)v;
        }
    }

    static float Kalinlik(float u, float yutma)
    {
        float k = 0.8f + 0.36f * Ort.Yumusak(2, 13, u); float s = Math.Max(1 - u / Hareket.Boy, 0);
        k *= (float)Math.Sqrt(Ort.Sinirla(s * 1.75f, 0, 1)) * Ort.Kar(0.45f, 1, Ort.Yumusak(0, 0.55f, s));
        float d = (u - yutma * 9) / 1.7f; return k * (1 + 0.5f * (float)Math.Exp(-d * d) * Ort.Yumusak(0.5f, 3, u)) + 0.03f;
    }
    /// Sırt yelesinin yüksekliği: boyunda gür, gövdenin ortasında ve kuyrukta yine çıkar.
    static float Yele(float u)
    {
        return 1.75f * Ort.Yumusak(1.2f, 2.5f, u) * Ort.Yumusak(10.5f, 6, u) + 1.4f * Ort.Yumusak(17, 19, u) * Ort.Yumusak(26, 22, u) + 1.05f * Ort.Yumusak(31, 33, u) * Ort.Yumusak(40.5f, 37, u);
    }

    public void Ciz(Hareket h, float zaman)
    {
        float R = h.R; int n = 0; float top = h.Giren;
        // İzi yumuşat ve her kesitin 3B çatısını kur
        for (int i = 0; i < N; i++)
        {
            int a = Math.Max(i - 1, 0), b = Math.Min(i + 1, N - 1), a2 = Math.Max(i - 2, 0), b2 = Math.Min(i + 2, N - 1);
            if (i == 0) { cx[i] = h.X[0]; cy[i] = h.Y[0]; } else { cx[i] = (h.X[a2] + 2 * h.X[a] + 3 * h.X[i] + 2 * h.X[b] + h.X[b2]) / 9; cy[i] = (h.Y[a2] + 2 * h.Y[a] + 3 * h.Y[i] + 2 * h.Y[b] + h.Y[b2]) / 9; }
        }
        float son = Math.Min(Hareket.Boy, h.Cikan + h.Giren), sx = -h.Vx, sy = -h.Vy, minX = 1e9f, minY = 1e9f, maxX = -1e9f, maxY = -1e9f;
        for (int i = 0; i < N; i++)
        {
            if (i > 0) { top += Hareket.Boyut(cx[i] - cx[i - 1], cy[i] - cy[i - 1]) / R; }
            float dx = i == 0 ? -h.Vx : cx[Math.Min(i + 1, N - 1)] - cx[i - 1], dy = i == 0 ? -h.Vy : cy[Math.Min(i + 1, N - 1)] - cy[i - 1], l = Hareket.Uzunluk(dx, dy);
            if (l > 0.01f) { sx = dx / l; sy = dy / l; } else if (i == 0) { l = Hareket.Uzunluk(sx, sy); sx /= l; sy /= l; }
            if (top >= son) break;
            tx[i] = sx; ty[i] = sy; u[i] = top; w[i] = Kalinlik(top, h.Yutmus ? h.YutmaSn : 99) * R;
            V3 e = new V3(sx, -sy / Ort.SinE, 0).Birim(), p = V3.Capraz(e, Ort.Bakis).Birim(), yan = new V3(-e.y, e.x, 0); A[i] = e; P[i] = p; Q[i] = V3.Capraz(p, e); if (V3.Nokta(Q[i], Ort.Bakis) < 0) Q[i] = Q[i] * -1;
            float ps = V3.Nokta(p, yan), qs = V3.Nokta(Q[i], yan); isr[i] = ps >= 0 ? 1 : -1;
            for (int k = 0; k <= F; k++) { float s = k * 2f / F - 1, c = (float)Math.Sqrt(Math.Max(1 - s * s, 0)); fi[i, k] = (float)Math.Atan2(s * ps + c * qs, s * p.z + c * Q[i].z); }
            minX = Math.Min(minX, cx[i]); maxX = Math.Max(maxX, cx[i]); minY = Math.Min(minY, cy[i]); maxY = Math.Max(maxY, cy[i]); n = i + 1;
        }
        minX = Math.Min(minX, h.X[0]); maxX = Math.Max(maxX, h.X[0]); minY = Math.Min(minY, h.Y[0]); maxY = Math.Max(maxY, h.Y[0]);
        int pay = (int)(4.4f * R); Ox = (int)minX - pay; Oy = (int)minY - pay; W = Math.Min((int)(maxX - minX) + 2 * pay, En); H = Math.Min((int)(maxY - minY) + 2 * pay, En);
        for (int y = 0; y < H; y++) { uint* t = T + y * En; for (int x = 0; x < W; x++) t[x] = 0; }
        for (int y = 0; y < H / 2 + 1; y++) Array.Clear(gol, y * gEn, W / 2 + 1);

        float basGor = Ort.Yumusak(0, 2.5f, h.Cikan) * Ort.Yumusak(2, 0, h.Giren);
        for (int i = n - 1; i > 0; i--) Golge(cx[i], cy[i], w[i], R, (son - u[i]) * 0.5f);
        if (basGor > 0) for (int i = 0; i < 4; i++) Golge(cx[0] - tx[0] * i * 0.7f * R, cy[0] - ty[0] * i * 0.7f * R, R * (1 - i * 0.16f), R, basGor);
        // Satır kuşakları birbirinden bağımsızdır, birkaç çekirdeğe bölünür.
        int bolum = 4; Parallel.For(0, bolum, new ParallelOptions { MaxDegreeOfParallelism = 4 }, b => Kusak(h, n, son, zaman, basGor, H * b / bolum, H * (b + 1) / bolum - 1));
    }
    void Kusak(Hareket h, int n, float son, float zaman, float basGor, int ya, int yb)
    {
        float R = h.R;
        for (int i = n - 2; i >= 0; i--)
        {
            float y = cy[i] - Oy; if (y < ya - 4 * R || y > yb + 4 * R) continue;
            KuyrukYuzgeci(i, R, ya, yb); Kesit(i, R, son, ya, yb); if (Yele(u[i]) > 0.03f) YeleCiz(i, R, zaman, ya, yb);
        }
        if (basGor > 0) BasCiz(h, basGor, zaman, ya, yb);
        // Gölgeyi en alta koy
        for (int y = ya; y <= yb; y++)
        {
            uint* t = T + y * En; int gy = (y >> 1) * gEn;
            for (int x = 0; x < W; x++) { int g = gol[gy + (x >> 1)]; if (g == 0) continue; uint a = t[x] >> 24; if (a < 255) t[x] += (uint)(g * (255 - a) / 255) << 24; }
        }
    }

    void Golge(float x, float y, float r, float R, float guc)
    {
        x = (x - Ox + 0.28f * R) / 2; y = (y - Oy + 0.62f * R) / 2; float d = (r + 0.75f * R) / 2; guc = Ort.Sinirla(guc, 0, 1) * 120;
        int x0 = Math.Max((int)(x - d), 0), x1 = Math.Min((int)(x + d) + 1, W / 2), y0 = Math.Max((int)(y - d), 0), y1 = Math.Min((int)(y + d) + 1, H / 2); float ic = Math.Max(r - 0.55f * R, 0) / 2, b = 1 / (d - ic);
        for (int j = y0; j <= y1; j++) for (int i = x0; i <= x1; i++)
        {
            float q = (i - x) * (i - x) + (j - y) * (j - y); if (q > d * d) continue; float k = Math.Min((d - (float)Math.Sqrt(q)) * b, 1); byte v = (byte)(k * k * (3 - 2 * k) * guc); int o = j * gEn + i; if (gol[o] < v) gol[o] = v;
        }
    }

    void Kesit(int i, float R, float son, int ya, int yb)
    {
        int j = i + 1; float ax = cx[i] - Ox, ay = cy[i] - Oy, bx = cx[j] - Ox, by = cy[j] - Oy, g = Math.Max(w[i], w[j]) * 1.45f + 1;
        int x0 = Math.Max((int)(Math.Min(ax, bx) - g), 0), x1 = Math.Min((int)(Math.Max(ax, bx) + g) + 1, W - 1), y0 = Math.Max((int)(Math.Min(ay, by) - g), ya), y1 = Math.Min((int)(Math.Max(ay, by) + g) + 1, yb); if (y0 > y1) return;
        V3 e = A[i], p = P[i], q = Q[i]; float uc = Ort.Sinirla((son - u[i]) / 0.8f, 0, 1);
        for (int y = y0; y <= y1; y++)
        {
            // Satırın iki kesit çizgisi arasında kalan parçası; kalanına hiç bakılmaz.
            float py = y + 0.5f, sa0 = x0, sb0 = x1; Kirp(ref sa0, ref sb0, tx[i], (py - ay) * ty[i] - ax * tx[i]); Kirp(ref sa0, ref sb0, -tx[j], -((py - by) * ty[j] - bx * tx[j]));
            float gx = (py - ay) * tx[i] + ax * ty[i]; Kirp(ref sa0, ref sb0, -ty[i], gx + g); Kirp(ref sa0, ref sb0, ty[i], g - gx);
            int xa = Math.Max((int)sa0 - 1, x0), xb = Math.Min((int)sb0 + 1, x1);
          for (int x = xa; x <= xb; x++)
          {
            float px = x + 0.5f, d0 = (px - ax) * tx[i] + (py - ay) * ty[i]; if (d0 < 0) continue;
            float d1 = (px - bx) * tx[j] + (py - by) * ty[j]; if (d1 >= 0) continue;
            float t = d0 / (d0 - d1), mx = ax + (bx - ax) * t, my = ay + (by - ay) * t, nx = -ty[i], ny = tx[i], gen = w[i] + (w[j] - w[i]) * t;
            // Ekranda sağ, yukarı: P ekseninin izdüşümü
            float s = ((px - mx) * p.x - (py - my) * (p.y * Ort.SinE + p.z * Ort.CosE)) / gen, as_ = Math.Abs(s); int o = y * En + x;
            if (as_ > 1.02f) { if (as_ < 1.45f && T[o] >> 24 != 0 && uz[o] - u[i] > 4) T[o] = Karart(T[o], 0.45f + 0.55f * (as_ - 1) / 0.45f); continue; }
            float al = Ort.Sinirla((1 - as_) * gen + 0.5f, 0, 1) * uc; if (al <= 0) continue; if (as_ > 1) { as_ = 1; s = s > 0 ? 1 : -1; }
            float c = (float)Math.Sqrt(1 - s * s), f = (s + 1) * (F * 0.5f); int k = Math.Min((int)f, F - 1); f -= k; float f0 = fi[i, k], f1 = fi[i, k + 1]; if (f1 - f0 > 3) f1 -= 6.2832f; else if (f0 - f1 > 3) f1 += 6.2832f;
            float aci = f0 + (f1 - f0) * f, uu = u[i] + (u[j] - u[i]) * t;
            float U = uu * 32, V = (aci / 6.2832f + 0.5f) * 256; int ui = (int)Math.Floor(U), vi = (int)Math.Floor(V); float uf = U - ui, vf = V - vi;
            int a00 = ((vi & 255) * 512 + (ui & 511)) * 3, a10 = ((vi & 255) * 512 + ((ui + 1) & 511)) * 3, a01 = (((vi + 1) & 255) * 512 + (ui & 511)) * 3, a11 = (((vi + 1) & 255) * 512 + ((ui + 1) & 511)) * 3;
            float w00 = (1 - uf) * (1 - vf), w10 = uf * (1 - vf), w01 = (1 - uf) * vf, w11 = uf * vf;
            float r = derR[a00] * w00 + derR[a10] * w10 + derR[a01] * w01 + derR[a11] * w11, ye = derR[a00 + 1] * w00 + derR[a10 + 1] * w10 + derR[a01 + 1] * w01 + derR[a11 + 1] * w11, m = derR[a00 + 2] * w00 + derR[a10 + 2] * w10 + derR[a01 + 2] * w01 + derR[a11 + 2] * w11;
            float eu = derE[a00] * w00 + derE[a10] * w10 + derE[a01] * w01 + derE[a11] * w11, ev = (derE[a00 + 1] * w00 + derE[a10 + 1] * w10 + derE[a01 + 1] * w01 + derE[a11 + 1] * w11) * isr[i], par = derE[a00 + 2] * w00 + derE[a10 + 2] * w10 + derE[a01 + 2] * w01 + derE[a11 + 2] * w11;
            float X = p.x * (s + ev * c) + q.x * (c - ev * s) + e.x * eu, Y = p.y * (s + ev * c) + q.y * (c - ev * s) + e.y * eu, Z = p.z * (s + ev * c) + q.z * (c - ev * s), b = 1 / (float)Math.Sqrt(X * X + Y * Y + Z * Z); X *= b; Y *= b; Z *= b;
            float ao = 0.35f + 0.65f * Ort.Sinirla((s * p.z + c * q.z) * 0.9f + 0.6f, 0, 1);
            float ka = Math.Max(X * Ort.Ay.x + Y * Ort.Ay.y + Z * Ort.Ay.z, 0) * 1.75f, kk = Math.Max(X * Ort.Kor.x + Y * Ort.Kor.y + Z * Ort.Kor.z, 0) * 1.4f, ko = Math.Max(X * Ort.On.x + Y * Ort.On.y + Z * Ort.On.z, 0) * 0.42f, gk = (0.5f + 0.5f * Z) * ao * 0.38f;
            float sa = Us(X * hAy.x + Y * hAy.y + Z * hAy.z) * 0.62f * par, sk = Us(X * hKor.x + Y * hKor.y + Z * hKor.z) * 0.42f * par, so = Us(X * hOn.x + Y * hOn.y + Z * hOn.z) * 0.5f * par, kn = 1 - c; kn = kn * kn * par * 0.7f;
            r = (r * (ka + kk * 1.35f + ko + gk) + sa * 0.75f + sk * 1.3f + so * 0.35f + kn * 0.10f) * (0.4f + 0.6f * ao); ye = (ye * (ka * 1.15f + kk * 0.5f + ko * 1.1f + gk * 1.15f) + sa * 0.9f + sk * 0.5f + so * 0.42f + kn * 0.17f) * (0.4f + 0.6f * ao); m = (m * (ka * 1.4f + kk * 0.2f + ko * 1.4f + gk * 1.7f) + sa * 1.15f + sk * 0.2f + so * 0.6f + kn * 0.34f) * (0.4f + 0.6f * ao);
            Koy(o, r, ye, m, al); uz[o] = uu;
          }
        }
    }
    /// a..b aralığını egim * x + sabit >= 0 olan yere daraltır.
    static void Kirp(ref float a, ref float b, float egim, float sabit)
    {
        if (egim > 1e-4f) a = Math.Max(a, -sabit / egim); else if (egim < -1e-4f) b = Math.Min(b, -sabit / egim); else if (sabit < -1) b = a - 9;
    }
    static float Us(float x) { if (x <= 0) return 0; x *= x; x *= x; x *= x; x *= x; return x * x; }
    static uint Karart(uint c, float k) { int f = (int)(k * 256); return (c & 0xff000000) | ((uint)(((c & 0xff00ff) * f) >> 8) & 0xff00ff) | ((uint)(((c & 0xff00) * f) >> 8) & 0xff00); }
    void Koy(int o, float r, float g, float b, float a)
    {
        uint R = Kok[(int)(Math.Min(r, 1) * 4096)], G = Kok[(int)(Math.Min(g, 1) * 4096)], B = Kok[(int)(Math.Min(b, 1) * 4096)];
        if (a >= 0.996f) { T[o] = 0xff000000 | R << 16 | G << 8 | B; return; }
        Karis(o, (uint)(a * 255 + 0.5f) << 24 | (uint)(R * a) << 16 | (uint)(G * a) << 8 | (uint)(B * a));
    }
    void Karis(int o, uint c) { uint k = 255 - (c >> 24), t = T[o]; if (k == 0) { T[o] = c; return; } T[o] = c + ((((t & 0xff00ff) * k + 0x800080) >> 8) & 0xff00ff) + (((((t >> 8) & 0xff00ff) * k + 0x800080)) & 0xff00ff00); }

    void YeleCiz(int i, float R, float zaman, int ya, int yb)
    {
        int j = i + 1; float a0 = u[i] / 1.15f, a1 = u[j] / 1.15f; bool uc = (int)a1 != (int)a0; float f0 = a0 - (int)a0, f1 = uc ? 1 : a1 - (int)a0;
        float bx = cx[i] - Ox, by = cy[i] - Oy - w[i] * Ort.CosE * 0.93f, dx = cx[j] - Ox, dy = cy[j] - Oy - w[j] * Ort.CosE * 0.93f, ha, hb; float y = Yele(u[i]);
        ha = y * Profil(f0); hb = y * Profil(f1); float egik = 0.7f, dal = 0.10f * (float)Math.Sin(zaman * 2.1f - u[i] * 0.6f);
        float ax = bx + (tx[i] * egik - ty[i] * dal) * ha * R, ay = by + (ty[i] * egik + tx[i] * dal) * ha * R - ha * R * Ort.CosE, ex = dx + (tx[j] * egik - ty[j] * dal) * hb * R, ey = dy + (ty[j] * egik + tx[j] * dal) * hb * R - hb * R * Ort.CosE;
        Zar(bx, by, ax, ay, dx, dy, ex, ey, f0, f1, u[i], ya, yb);
        if (uc) { float hh = y * 1.12f; Diken(dx, dy, dx + tx[j] * egik * hh * R, dy + ty[j] * egik * hh * R - hh * R * Ort.CosE, 0.11f * R * Math.Min(y + 0.3f, 1), u[i], ya, yb); }
    }
    static float Profil(float a) { float b = 1 - a; return 0.42f + 0.58f * b * b; }
    void KuyrukYuzgeci(int i, float R, int ya, int yb)
    {
        float a = Hareket.Boy - 5.2f, b = Hareket.Boy - 0.6f; if (u[i] < a || u[i + 1] > b) return; int j = i + 1; float f0 = (u[i] - a) / (b - a), f1 = (u[j] - a) / (b - a);
        for (int s = -1; s < 2; s += 2)
        {
            float h0 = 1.25f * (float)Math.Sin(f0 * 3.1416f) * (0.6f + 0.4f * f0) * R * s, h1 = 1.25f * (float)Math.Sin(f1 * 3.1416f) * (0.6f + 0.4f * f1) * R * s;
            V3 y0 = new V3(-A[i].y, A[i].x, 0), y1 = new V3(-A[j].y, A[j].x, 0); float bx = cx[i] - Ox, by = cy[i] - Oy, dx = cx[j] - Ox, dy = cy[j] - Oy, k = 0.9f * R * f0, k1 = 0.9f * R * f1;
            Zar(bx, by, bx + y0.x * h0 + tx[i] * k, by - y0.y * Ort.SinE * h0 + ty[i] * k, dx, dy, dx + y1.x * h1 + tx[j] * k1, dy - y1.y * Ort.SinE * h1 + ty[j] * k1, 0.5f, 0.5f, u[i], ya, yb);
        }
    }
    /// Dört köşeli zar parçası: b dip, a tepe; d, e bir sonraki kesitin dibi ve tepesi.
    void Zar(float bx, float by, float ax, float ay, float dx, float dy, float ex, float ey, float f0, float f1, float uu, int ya, int yb) { Ucgen(bx, by, 0, f0, ax, ay, 1, f0, dx, dy, 0, f1, uu, ya, yb); Ucgen(dx, dy, 0, f1, ax, ay, 1, f0, ex, ey, 1, f1, uu, ya, yb); }
    void Ucgen(float x0, float y0, float h0, float g0, float x1, float y1, float h1, float g1, float x2, float y2, float h2, float g2, float uu, int ya, int yb)
    {
        float al = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0); if (Math.Abs(al) < 0.3f) return; al = 1 / al;
        int a = Math.Max((int)Math.Min(x0, Math.Min(x1, x2)), 0), b = Math.Min((int)Math.Max(x0, Math.Max(x1, x2)) + 1, W - 1), c = Math.Max((int)Math.Min(y0, Math.Min(y1, y2)), ya), d = Math.Min((int)Math.Max(y0, Math.Max(y1, y2)) + 1, yb);
        for (int y = c; y <= d; y++) for (int x = a; x <= b; x++)
        {
            float px = x + 0.5f - x0, py = y + 0.5f - y0, s = (px * (y2 - y0) - (x2 - x0) * py) * al, t = ((x1 - x0) * py - px * (y1 - y0)) * al; if (s < 0 || t < 0 || s + t >= 1) continue;
            float h = h0 + (h1 - h0) * s + (h2 - h0) * t, g = g0 + (g1 - g0) * s + (g2 - g0) * t, dam = 0.5f + 0.5f * (float)Math.Sin(g * 31), k = 0.55f + 0.45f * h, isk = 0.75f + 0.5f * dam;
            Koy(y * En + x, 0.17f * k * isk, 0.085f * k * isk, 0.17f * k * isk, 0.93f * Ort.Yumusak(1, 0.86f, h) + 0.0f); uz[y * En + x] = uu;
        }
    }
    void Diken(float x0, float y0, float x1, float y1, float kal, float uu, int ya, int yb)
    {
        float dx = x1 - x0, dy = y1 - y0, l2 = dx * dx + dy * dy; if (l2 < 1) return; int a = Math.Max((int)(Math.Min(x0, x1) - 3), 0), b = Math.Min((int)(Math.Max(x0, x1) + 3), W - 1), c = Math.Max((int)(Math.Min(y0, y1) - 3), ya), d = Math.Min((int)(Math.Max(y0, y1) + 3), yb);
        for (int y = c; y <= d; y++) for (int x = a; x <= b; x++)
        {
            float px = x + 0.5f - x0, py = y + 0.5f - y0, t = Ort.Sinirla((px * dx + py * dy) / l2, 0, 1), qx = px - dx * t, qy = py - dy * t, q = (float)Math.Sqrt(qx * qx + qy * qy), r = kal * (1 - 0.85f * t) + 0.25f, al = Ort.Sinirla(r - q + 0.5f, 0, 1); if (al <= 0) continue;
            float k = (0.5f + 0.5f * (1 - q / (r + 0.5f))) * (0.35f + 0.9f * t); Koy(y * En + x, 0.24f * k, 0.22f * k, 0.36f * k, al); uz[y * En + x] = uu;
        }
    }

    void BasCiz(Hareket h, float gor, float zaman, int ya, int yb)
    {
        const int K = Olcu.Kare, Y = Olcu.Yon; float aci = (float)Math.Atan2(-h.Vy, h.Vx); if (aci < 0) aci += 6.28318f; float b = aci * Y / 6.28318f; int no = (int)Math.Round(b); float kalan = (b - no) * 6.28318f / Y; no %= Y;
        bool dil = zaman % 3.1f < 0.35f || zaman % 3.1f > 0.5f && zaman % 3.1f < 0.75f; int hal = h.Agiz > 0.72f ? 3 : h.Agiz > 0.28f ? 2 : dil ? 1 : 0;
        int kx = no % 16 * K, ky = (hal * (Y / 16) + no / 16) * K; float o = Olcu.R / h.R, c = (float)Math.Cos(kalan) * o, s = (float)Math.Sin(kalan) * o, mx = h.X[0] - Ox, my = h.Y[0] - Oy; int yar = (int)(K / 2 / o); int g = (int)(gor * 256);
        for (int y = Math.Max((int)my - yar, ya); y <= Math.Min((int)my + yar, yb); y++) for (int x = Math.Max((int)mx - yar, 0); x <= Math.Min((int)mx + yar, W - 1); x++)
        {
            float px = x + 0.5f - mx, py = y + 0.5f - my, fx = px * c - py * s + K / 2 - 0.5f, fy = px * s + py * c + K / 2 - 0.5f; int ix = (int)fx, iy = (int)fy; if (fx < 0 || fy < 0 || ix >= K - 1 || iy >= K - 1) continue;
            int q = (ky + iy) * basEn + kx + ix; uint a00 = bas[q], a10 = bas[q + 1], a01 = bas[q + basEn], a11 = bas[q + basEn + 1]; if ((a00 | a10 | a01 | a11) == 0) continue;
            uint wx = (uint)((fx - ix) * 16), wy = (uint)((fy - iy) * 16), w11 = wx * wy, w10 = wx * 16 - w11, w01 = wy * 16 - w11, w00 = 256 - w10 - w01 - w11;
            uint rb = (((a00 & 0xff00ff) * w00 + (a10 & 0xff00ff) * w10 + (a01 & 0xff00ff) * w01 + (a11 & 0xff00ff) * w11) >> 8) & 0xff00ff, ag = (((a00 >> 8) & 0xff00ff) * w00 + ((a10 >> 8) & 0xff00ff) * w10 + ((a01 >> 8) & 0xff00ff) * w01 + ((a11 >> 8) & 0xff00ff) * w11) & 0xff00ff00, r = rb | ag;
            if (g < 256) r = (((r & 0xff00ff) * (uint)g >> 8) & 0xff00ff) | ((((r >> 8) & 0xff00ff) * (uint)g) & 0xff00ff00);
            Karis(y * En + x, r);
        }
    }
}
