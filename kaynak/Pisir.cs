// Yılanın başını (her yöne, dört ağız hâli) ve pullu derisini bir kez hesaplayıp resme yazar.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

static class Bas
{
    // Malzemeler: 0 deri, 1 boynuz, 2 zar, 3 diş, 4 ağız içi, 5 dil, 6 göz
    [ThreadStatic] static int mal;
    [ThreadStatic] static float sonX;
    [ThreadStatic] static int sonMal;
    static float acC, acS, agiz; static int dil;

    static float Kap(V3 p, V3 a, V3 b, float r1, float r2)
    {
        V3 pa = p - a, ba = b - a; float h = Ort.Sinirla(V3.Nokta(pa, ba) / V3.Nokta(ba, ba), 0, 1);
        return (pa - ba * h).Boy() - Ort.Kar(r1, r2, h);
    }
    static float Elips(V3 p, V3 m, V3 r)
    {
        p = p - m; float k0 = new V3(p.x / r.x, p.y / r.y, p.z / r.z).Boy(), k1 = new V3(p.x / (r.x * r.x), p.y / (r.y * r.y), p.z / (r.z * r.z)).Boy();
        return k1 < 1e-6f ? -0.3f : k0 * (k0 - 1) / k1;
    }
    static float Bir(float a, float b, float k) { float h = Math.Max(k - Math.Abs(a - b), 0) / k; return Math.Min(a, b) - h * h * k * 0.25f; }
    static float Kes(float a, float b, float k) { return -Bir(-a, -b, k); }
    static float Ucgen(V3 p, V3 a, V3 b, V3 c, float kal)
    {
        V3 ba = b - a, pa = p - a, cb = c - b, pb = p - b, ac = a - c, pc = p - c, n = V3.Capraz(ba, ac);
        bool ic = V3.Nokta(V3.Capraz(ba, n), pa) >= 0 && V3.Nokta(V3.Capraz(cb, n), pb) >= 0 && V3.Nokta(V3.Capraz(ac, n), pc) >= 0;
        if (ic) return Math.Abs(V3.Nokta(n, pa)) / n.Boy() - kal;
        return Math.Min(Kap(p, a, b, 0, 0), Math.Min(Kap(p, b, c, 0, 0), Kap(p, c, a, 0, 0))) - kal;
    }
    static void Al(ref float d, float e, int m) { if (e < d) { d = e; mal = m; } }
    static V3 N(float x, float y, float z) { return new V3(x, y, z); }

    static readonly V3 Goz = N(1.2f, 0.62f, 0.3f); const float GozR = 0.27f;
    static readonly V3[] Yanak = { N(-1.75f, 1.75f, 0.75f), N(-1.95f, 1.95f, 0.1f), N(-1.6f, 1.75f, -0.5f) };
    static readonly V3[] YanakDip = { N(-0.75f, 0.9f, 0.45f), N(-0.7f, 1.0f, 0.02f), N(-0.6f, 0.92f, -0.38f) };

    static float Uzaklik(V3 p0)
    {
        V3 p = new V3(p0.x, Math.Abs(p0.y), p0.z);
        mal = 0;
        // Üst çene ve kafatası
        float u = Elips(p, N(0.05f, 0, 0.22f), N(1.35f, 1.02f, 0.82f));
        u = Bir(u, Kap(p, N(0.8f, 0.12f, 0.2f), N(2.75f, 0.13f, -0.02f), 0.66f, 0.34f), 0.5f);
        u = Bir(u, Elips(p, N(2.85f, 0.14f, 0.06f), N(0.42f, 0.32f, 0.27f)), 0.2f);
        u = Bir(u, Kap(p, N(0.15f, 0.72f, 0.72f), N(1.85f, 0.44f, 0.46f), 0.24f, 0.14f), 0.2f);
        u = Bir(u, Elips(p, N(0.05f, 0.78f, -0.02f), N(0.85f, 0.42f, 0.5f)), 0.3f);
        u = Kes(u, -((p - N(1.24f, 0.86f, 0.3f)).Boy() - 0.3f), 0.1f);
        u = Kes(u, -((p - N(2.98f, 0.22f, 0.2f)).Boy() - 0.085f), 0.06f);
        // Boyun
        float boyun = Kap(p, N(-0.2f, 0, 0), N(-2.6f, 0, 0), 0.78f, 0.8f);
        float dudak = -(p.z + 0.17f - 0.05f * (float)Math.Sin(p.x * 2.2f));
        float ust = p.x > -0.1f ? Math.Max(u, dudak) : u;
        float ustIc = dudak > u - 0.03f && p.x > -0.1f ? 1 : 0;
        // Alt çene menteşeden döner
        V3 q = p - N(-0.25f, 0, -0.2f); q = N(q.x * acC - q.z * acS, q.y, q.x * acS + q.z * acC);
        float alt = Bir(Elips(q, N(0.3f, 0.35f, -0.08f), N(0.9f, 0.55f, 0.42f)), Kap(q, N(0.7f, 0.2f, -0.06f), N(2.8f, 0.14f, -0.04f), 0.42f, 0.22f), 0.3f);
        float altUst = q.z - 0.0f; float oyuk = -Elips(q, N(1.5f, 0, 0.12f), N(1.35f, 0.36f, 0.2f));
        bool altIc = altUst > alt - 0.03f || oyuk > alt - 0.03f;
        alt = Math.Max(Math.Max(alt, altUst), oyuk);
        float d = 99;
        Al(ref d, ust, ustIc > 0 ? 4 : 0);
        Al(ref d, alt, altIc ? 4 : 0);
        float g = Bir(d, boyun, 0.35f); if (g < d) { if (boyun < d) mal = 0; d = g; }
        Al(ref d, (p - Goz).Boy() - GozR, 6);
        // Boynuzlar
        float b1 = Kap(p, N(-0.35f, 0.6f, 0.72f), N(-1.05f, 0.82f, 1.22f), 0.27f, 0.2f);
        b1 = Bir(b1, Kap(p, N(-1.05f, 0.82f, 1.22f), N(-1.75f, 0.92f, 1.5f), 0.2f, 0.12f), 0.08f);
        b1 = Bir(b1, Kap(p, N(-1.75f, 0.92f, 1.5f), N(-2.5f, 0.84f, 1.98f), 0.12f, 0.012f), 0.06f);
        float bb = Bir(d, b1, 0.14f); if (b1 < d) mal = 1; d = bb;
        Al(ref d, Kap(p, N(-0.55f, 0.95f, 0.32f), N(-1.3f, 1.35f, 0.62f), 0.12f, 0.01f), 1);
        // Yanak yüzgeci
        if ((p - N(-1.2f, 1.35f, 0.1f)).Boy() - 1.05f < d)
            for (int i = 0; i < 3; i++)
            {
                Al(ref d, Kap(p, YanakDip[i], Yanak[i], 0.07f, 0.015f), 1);
                if (i < 2)
                {
                    V3 cukur = V3.Kar(V3.Kar(Yanak[i], Yanak[i + 1], 0.5f), V3.Kar(YanakDip[i], YanakDip[i + 1], 0.5f), 0.4f);
                    Al(ref d, Ucgen(p, YanakDip[i], Yanak[i], cukur, 0.014f), 2);
                    Al(ref d, Ucgen(p, YanakDip[i], cukur, YanakDip[i + 1], 0.014f), 2);
                    Al(ref d, Ucgen(p, YanakDip[i + 1], cukur, Yanak[i + 1], 0.014f), 2);
                }
            }
        // Tepe dikenleri
        if ((p - N(-1.2f, 0, 1f)).Boy() - 1.75f < d)
            for (int i = 0; i < 4; i++)
            {
                float x = 0.1f - i * 0.62f, z = i == 0 ? 0.95f : i == 1 ? 0.93f : 0.76f, h = 0.35f + 0.17f * i;
                V3 dip = N(x, 0, z - 0.1f), uc = N(x - 0.42f - 0.1f * i, 0, z + h);
                Al(ref d, Kap(p, dip, uc, 0.06f, 0.01f), 1);
                if (i < 3)
                {
                    float x2 = x - 0.62f; V3 dip2 = N(x2, 0, (i == 0 ? 0.93f : 0.76f) - 0.1f), orta = N(x2 - 0.05f, 0, dip2.z + 0.24f);
                    Al(ref d, Ucgen(p, dip, uc, orta, 0.012f), 2); Al(ref d, Ucgen(p, dip, orta, dip2, 0.012f), 2);
                }
            }
        // Dişler
        if (agiz > 0.02f && p.x > 0.5f && (p - N(1.8f, 0.3f, -0.6f)).Boy() - 1.5f < d)
        {
            float s = Ort.Sinirla((float)Math.Round((p.x - 0.95f) / 0.26f), 0, 7), x = 0.95f + s * 0.26f, y = Ort.Kar(0.62f, 0.31f, (x - 0.8f) / 2.1f);
            bool az = s == 6; float uz = az ? 0.62f : 0.2f + 0.07f * (s % 2);
            Al(ref d, Kap(p, N(x, y, -0.14f), N(x - (az ? 0.12f : 0.04f), y * 0.95f, -0.14f - uz), az ? 0.085f : 0.05f, 0.006f), 3);
            float s2 = Ort.Sinirla((float)Math.Round((q.x - 1.0f) / 0.26f), 0, 7); x = 1.0f + s2 * 0.26f; y = Ort.Kar(0.5f, 0.24f, (x - 0.8f) / 2.1f);
            az = s2 == 6; uz = az ? 0.46f : 0.17f + 0.06f * (s2 % 2);
            Al(ref d, Kap(q, N(x, y, -0.04f), N(x - 0.05f, y, uz), az ? 0.07f : 0.045f, 0.006f), 3);
        }
        // Çatal dil
        if (dil > 0)
        {
            float ze = -0.12f - agiz * 0.75f;
            Al(ref d, Kap(p, N(0.8f, 0, -0.2f - agiz * 0.35f), N(3.3f, 0, ze - 0.02f), 0.13f, 0.06f), 5);
            Al(ref d, Kap(p, N(3.3f, 0, ze - 0.02f), N(4.05f, 0.2f, ze - 0.22f), 0.055f, 0.012f), 5);
        }
        return d;
    }

    // Baş pulları: 3B hücreler. Sınıra uzaklığı ve hücrenin kimliğini verir.
    static float Hucre(V3 p, out float kimlik, out V3 egim)
    {
        float buyuk = Ort.Yumusak(-0.6f, 1.0f, p.x); float o = Ort.Kar(5.2f, 3.1f, buyuk);
        V3 q = new V3(p.x * o * 0.8f, p.y * o, p.z * o); int i = (int)Math.Floor(q.x), j = (int)Math.Floor(q.y), k = (int)Math.Floor(q.z);
        float d1 = 9, d2 = 9; V3 e1 = q, e2 = q; kimlik = 0;
        for (int a = -1; a < 2; a++) for (int b = -1; b < 2; b++) for (int c = -1; c < 2; c++)
        {
            int X = i + a, Y = j + b, Z = k + c;
            V3 m = new V3(X + 0.15f + 0.7f * Ort.Rast(X, Y, Z), Y + 0.15f + 0.7f * Ort.Rast(Y, Z, X + 7), Z + 0.15f + 0.7f * Ort.Rast(Z, X, Y + 13)) - q;
            float d = m.Boy(); if (d < d1) { d2 = d1; e2 = e1; d1 = d; e1 = m; kimlik = Ort.Rast(X + 5, Y - 9, Z + 3); } else if (d < d2) { d2 = d; e2 = m; }
        }
        egim = e1 * -1f; return d2 - d1;
    }

    static V3 Normal(V3 p)
    {
        const float e = 0.006f; int m = mal;
        V3 n = new V3(Uzaklik(p + N(e, 0, 0)) - Uzaklik(p - N(e, 0, 0)), Uzaklik(p + N(0, e, 0)) - Uzaklik(p - N(0, e, 0)), Uzaklik(p + N(0, 0, e)) - Uzaklik(p - N(0, 0, e))).Birim();
        mal = m; return n;
    }

    static bool Isin(V3 o, V3 yon, V3 ay, V3 kor, V3 on, out V3 renk)
    {
        renk = new V3(); float t = 0; bool var = false; V3 v = yon * -1f, p = o;
        for (int i = 0; i < 90 && t < 13; i++) { p = o + yon * t; float d = Uzaklik(p); if (d < 0.003f) { var = true; break; } t += d * 0.82f; }
        if (!var) return false;
        sonX = p.x; int m = mal; sonMal = m; V3 n = Normal(p); float parlak = 0.55f; V3 c; float pul = 1;
        float ao = 0; for (int i = 1; i <= 4; i++) { float h = 0.09f * i; ao += Math.Max(h - Uzaklik(p + n * h), 0) / h; } ao = Ort.Sinirla(1 - ao * 0.24f, 0.12f, 1);
        float golge = 1, s = 0.06f; for (int i = 0; i < 26 && s < 5; i++) { float d = Uzaklik(p + n * 0.02f + ay * s); golge = Math.Min(golge, 9 * d / s); if (golge < 0.01f) break; s += Ort.Sinirla(d, 0.04f, 0.5f); } golge = Ort.Sinirla(golge, 0, 1);
        V3 simet = new V3(p.x, Math.Abs(p.y), p.z);
        if (m == 0)
        {
            float kim; V3 eg; float kena = Hucre(p, out kim, out eg); pul = Ort.Yumusak(-0.03f, 0.13f, kena);
            n = (n + eg * (0.42f * (1 - 0.4f * Ort.Yumusak(0.2f, 0.7f, kena))) - n * (V3.Nokta(eg, n) * 0.42f)).Birim();
            c = V3.Kar(new V3(0.012f, 0.02f, 0.042f), new V3(0.038f, 0.06f, 0.11f), kim);
            c = V3.Kar(c, new V3(0.05f, 0.032f, 0.095f), kim * kim * 0.7f);
            c = V3.Kar(c, new V3(0.05f, 0.068f, 0.092f), 0.6f * Ort.Yumusak(0.6f, 2.8f, p.x));
            c = V3.Kar(c, new V3(0.035f, 0.07f, 0.085f), Ort.Yumusak(-0.1f, -0.5f, p.z) * 0.7f);
            { float lk = Ort.Gurultu(p.x * 9 + 50, p.y * 9 + p.z * 7, 4, 9999); c = c * (Ort.Kar(0.15f, 1, pul) * (0.7f + 0.6f * lk)); parlak = (0.55f + 0.5f * lk) * pul; } ao *= Ort.Kar(0.45f, 1, pul);
            float cev = (simet - N(1.22f, 0.8f, 0.3f)).Boy(); c = c * Ort.Yumusak(0.24f, 0.5f, cev);
        }
        else if (m == 1) { float h = 0.5f + 0.5f * (float)Math.Sin((p.x * 1.6f - p.z) * 19); c = V3.Kar(new V3(0.03f, 0.03f, 0.05f), new V3(0.2f, 0.17f, 0.23f), Ort.Yumusak(-0.7f, -2.4f, p.x - 0.25f * p.z)) * (0.88f + 0.12f * h); parlak = 0.5f; }
        else if (m == 2) { float dam = 0.5f + 0.5f * (float)Math.Sin((p.z * 3 + p.x * 1.2f + p.y * 2) * 16); c = V3.Kar(new V3(0.07f, 0.03f, 0.075f), new V3(0.17f, 0.085f, 0.15f), dam * 0.6f); parlak = 0.3f; golge = Math.Max(golge, 0.45f); ao = Math.Max(ao, 0.6f); }
        else if (m == 3) { c = V3.Kar(new V3(0.62f, 0.5f, 0.34f), new V3(0.95f, 0.88f, 0.74f), Ort.Yumusak(0.1f, 0.5f, Math.Abs(p.z + 0.2f))); parlak = 0.8f; golge = Math.Max(golge, 0.5f); ao = Math.Max(ao, 0.65f); }
        else if (m == 4) { c = new V3(0.13f, 0.014f, 0.024f); parlak = 0.5f; }
        else if (m == 5) { c = new V3(0.3f, 0.06f, 0.1f); parlak = 0.8f; ao = Math.Max(ao, 0.5f); golge = Math.Max(golge, 0.35f); }
        else
        {
            V3 e = simet - Goz; V3 ileri = N(0.42f, 0.86f, 0.3f).Birim(), yan = V3.Capraz(ileri, N(0, 0, 1)).Birim(), yuk = V3.Capraz(yan, ileri);
            float a = V3.Nokta(e, yan) / GozR, b = V3.Nokta(e, yuk) / GozR, r = (float)Math.Sqrt(a * a + b * b);
            float isin = 0.72f + 0.28f * (float)Math.Sin(Math.Atan2(b, a) * 17 + r * 5);
            c = V3.Kar(new V3(1.5f, 0.75f, 0.10f), new V3(0.95f, 0.16f, 0.015f), Ort.Yumusak(0.2f, 0.75f, r)) * isin * Ort.Yumusak(1.0f, 0.72f, r);
            c = c * Ort.Yumusak(0.07f, 0.14f, Math.Abs(a) + 0.09f * b * b);
            float ya = Math.Max(V3.Nokta(n, (ay + v).Birim()), 0); renk = c * 0.95f + new V3(1, 1, 1) * ((float)Math.Pow(ya, 160) * 1.6f); return true;
        }
        renk = Ort.Isik(n, v, ay, kor, on, c, parlak, ao, golge);
        return true;
    }

    /// Bir yönü, bir ağız hâlini çizer. olcek: birim başına piksel.
    public static void Ciz(byte[] tuval, int genis, int ox, int oy, int kare, float olcek, float ekranAci, int aa)
    {
        float yaw = (float)Math.Atan2(Math.Sin(ekranAci) / Ort.SinE, Math.Cos(ekranAci)), c = (float)Math.Cos(-yaw), s = (float)Math.Sin(-yaw);
        V3 sag = new V3(1, 0, 0).DonZ(c, s), yuk = new V3(0, Ort.SinE, Ort.CosE).DonZ(c, s), v = Ort.Bakis.DonZ(c, s), ay = Ort.Ay.DonZ(c, s), kor = Ort.Kor.DonZ(c, s), on = Ort.On.DonZ(c, s);
        Parallel.For(0, kare, y =>
        {
            for (int x = 0; x < kare; x++)
            {
                V3 top = new V3(); float ort = 0;
                for (int i = 0; i < aa * aa; i++)
                {
                    float sx = (x + (i % aa + 0.5f) / aa - kare / 2f) / olcek, sy = -(y + (i / aa + 0.5f) / aa - kare / 2f) / olcek;
                    V3 r, o = sag * sx + yuk * sy + v * 7;
                    if (Isin(o, v * -1f, ay, kor, on, out r))
                    {
                        // Boyun, gövdenin üstüne yumuşakça karışır.
                        float a = sonMal == 0 ? Ort.Yumusak(-2.1f, -1.35f, sonX) : 1;
                        top = top + new V3(Math.Min(r.x, 1.6f), Math.Min(r.y, 1.6f), Math.Min(r.z, 1.6f)) * a; ort += a;
                    }
                }
                int k = ((oy + y) * genis + ox + x) * 4; float n = aa * aa; if (ort <= 0) continue;
                float al = ort / n; tuval[k] = (byte)(Ort.Bayt(top.z / ort) * al); tuval[k + 1] = (byte)(Ort.Bayt(top.y / ort) * al); tuval[k + 2] = (byte)(Ort.Bayt(top.x / ort) * al); tuval[k + 3] = (byte)(al * 255 + 0.5f);
            }
        });
    }
    public static void Hal(int h) { agiz = h == 2 ? 0.5f : h == 3 ? 1 : 0; dil = h == 0 ? 0 : 1; float a = agiz * 0.66f; acC = (float)Math.Cos(a); acS = (float)Math.Sin(a); }
}

/// Gövde derisi: 16 birim boyunca ve gövdenin çevresinde dikişsiz döner. Üst yarı renk, alt yarı (eğim, eğim, parlaklık).
static class Deri
{
    public static void Yaz(string yol)
    {
        const int W = 512, H = 256, Sira = 44, Yan = 24, K = 4; var t = new byte[W * H * 2 * 4]; float La = 16f / Sira, Wa = 1f / Yan;
        Parallel.For(0, H, py =>
        {
            for (int px = 0; px < W; px++)
            {
                V3 renk = new V3(), egim = new V3();
                for (int o = 0; o < K * K; o++)
                {
                    float u = (px + (o % K + 0.5f) / K) / 32f, v = (py + (o / K + 0.5f) / K) / H, aci = (v - 0.5f) * 6.2832f, sirt = Math.Abs(aci);
                    int i0 = (int)Math.Floor(u / La); float ex = 0, ey = 0, d = -1; int si = 0, sj = 0;
                    for (int i = i0 - 2; i <= i0 + 2 && d < 0; i++)
                    {
                        float kay = (i & 1) * 0.5f; int j = (int)Math.Round(v / Wa - kay);
                        float x = (u - i * La) / (La * 1.32f), y = (v / Wa - kay - j) / 0.56f, b = 1 - (float)(Math.Pow(Math.Abs(x), 1.7) + Math.Pow(Math.Abs(y), 1.7));
                        if (b > 0) { d = b; ex = x; ey = y; si = ((i % Sira) + Sira) % Sira; sj = ((j % Yan) + Yan) % Yan; }
                    }
                    float r1 = Ort.Rast(si, sj, 1), r2 = Ort.Rast(si, sj, 2), kenar = Ort.Yumusak(-0.02f, 0.2f, d), golge = Ort.Yumusak(-0.85f, -0.05f, ex);
                    V3 c = V3.Kar(new V3(0.022f, 0.036f, 0.078f), new V3(0.055f, 0.095f, 0.18f), r1);
                    float leke = Ort.Gurultu(u * 0.75f, v * 5, 11, 12);
                    c = V3.Kar(c, new V3(0.028f, 0.095f, 0.15f), Ort.Yumusak(0.5f, 0.9f, leke) * (0.2f + 0.6f * r2));
                    c = V3.Kar(c, new V3(0.07f, 0.048f, 0.14f), Ort.Yumusak(0.5f, 0.1f, leke) * (0.2f + 0.6f * r2));
                    float bant = (float)Math.Sin(6.2832f * (u * 5 / 16) + 2.2f * (Ort.Gurultu(si * 16f / Sira * 0.5f, sj * 0.35f, 21, 8) - 0.5f) + sirt * 0.5f);
                    c = c * Ort.Kar(1, 0.13f, Ort.Yumusak(0.25f, 0.6f, bant + (r1 - 0.5f) * 0.35f));
                    c = c * Ort.Kar(0.5f, 1, Ort.Yumusak(0.05f, 0.5f, sirt));
                    c = V3.Kar(c, new V3(0.07f, 0.09f, 0.095f), Ort.Yumusak(1.9f, 2.5f, sirt));
                    c = c * ((0.12f + 0.88f * kenar) * (0.45f + 0.55f * golge) * (1 + 0.5f * Ort.Yumusak(0.1f, 0.7f, ex)));
                    renk = renk + c;
                    egim = egim + new V3(-0.16f + 0.75f * Ort.Yumusak(0.45f, 0.95f, ex) - 0.3f * Ort.Yumusak(0.12f, 0, Math.Abs(ey)) * 0, 0.6f * ey, kenar * (0.35f + 0.4f * r2) * (0.4f + 0.6f * golge));
                }
                float n = K * K; int a = (py * W + px) * 4, b2 = a + W * H * 4; renk = renk * (1 / n); egim = egim * (1 / n);
                t[a] = Ort.Bayt(renk.z * 3); t[a + 1] = Ort.Bayt(renk.y * 3); t[a + 2] = Ort.Bayt(renk.x * 3); t[a + 3] = 255;
                t[b2 + 2] = (byte)Ort.Sinirla(egim.x * 127 + 128, 0, 255); t[b2 + 1] = (byte)Ort.Sinirla(egim.y * 127 + 128, 0, 255); t[b2] = (byte)Ort.Sinirla(egim.z * 255, 0, 255); t[b2 + 3] = 255;
            }
        });
        Pisir.Kaydet(t, W, H * 2, yol);
    }
}

static class Pisir
{
    public static void Kaydet(byte[] t, int w, int h, string yol)
    {
        using (var b = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
        {
            var k = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); Marshal.Copy(t, 0, k.Scan0, t.Length); b.UnlockBits(k); b.Save(yol, ImageFormat.Png);
        }
    }
    static void Main(string[] a)
    {
        var t0 = DateTime.Now;
        if (a[0] == "bak")
        {
            int k = 260, n = 0; var t = new byte[k * 4 * k * 2 * 4];
            foreach (var g in new[] { new[] { -40, 3 }, new[] { 0, 3 }, new[] { -90, 2 }, new[] { 215, 3 }, new[] { 90, 0 }, new[] { 140, 1 }, new[] { 45, 0 }, new[] { 180, 0 } })
            { Bas.Hal(g[1]); Bas.Ciz(t, k * 4, n % 4 * k, n / 4 * k, k, 31, g[0] * (float)Math.PI / 180, 2); n++; }
            Kaydet(t, k * 4, k * 2, a[1]);
        }
        if (a[0] == "hepsi")
        {
            int k = Olcu.Kare, n = Olcu.Yon; var t = new byte[n / 4 * k * 16 * k * 4];
            for (int h = 0; h < 4; h++) { Bas.Hal(h); for (int i = 0; i < n; i++) Bas.Ciz(t, 16 * k, i % 16 * k, (h * (n / 16) + i / 16) * k, k, Olcu.R, i * 2 * (float)Math.PI / n, 2); Console.WriteLine("hal " + h); }
            Kaydet(t, 16 * k, n / 4 * k, a[1]);
        }
        if (a[0] == "deri") Deri.Yaz(a[1]);
        Console.WriteLine("sure " + (DateTime.Now - t0).TotalSeconds.ToString("0.0"));
    }
}
