// Pişirici ile programın ortak kullandığı matematik, renk ve ışık.
// Uzay: X sağ, Y uzağa, Z yukarı. Kamera yere 52 derece yukarıdan bakar. Ölçü birimi: yılanın gövde yarıçapı.
using System;

struct V3
{
    public float x, y, z;
    public V3(float a, float b, float c) { x = a; y = b; z = c; }
    public static V3 operator +(V3 a, V3 b) { return new V3(a.x + b.x, a.y + b.y, a.z + b.z); }
    public static V3 operator -(V3 a, V3 b) { return new V3(a.x - b.x, a.y - b.y, a.z - b.z); }
    public static V3 operator *(V3 a, float k) { return new V3(a.x * k, a.y * k, a.z * k); }
    public static V3 operator *(V3 a, V3 b) { return new V3(a.x * b.x, a.y * b.y, a.z * b.z); }
    public static float Nokta(V3 a, V3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
    public static V3 Capraz(V3 a, V3 b) { return new V3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
    public float Boy() { return (float)Math.Sqrt(x * x + y * y + z * z); }
    public V3 Birim() { float b = Boy(); return b > 1e-9f ? this * (1 / b) : this; }
    public V3 DonZ(float c, float s) { return new V3(x * c - y * s, x * s + y * c, z); }
    public static V3 Kar(V3 a, V3 b, float t) { return a + (b - a) * t; }
}

static class Ort
{
    public const float SinE = 0.788f, CosE = 0.6157f;
    public static readonly V3 Bakis = new V3(0, -CosE, SinE);
    // Soldan arkadan soğuk ay ışığı, sağdan kor kızılı.
    public static readonly V3 Ay = new V3(-0.5f, 0.28f, 0.82f).Birim(), Kor = new V3(0.86f, 0.42f, 0.2f).Birim(), On = new V3(-0.25f, -0.8f, 0.5f).Birim();

    public static float Sinirla(float x, float a, float b) { return x < a ? a : x > b ? b : x; }
    public static float Yumusak(float a, float b, float x) { float t = Sinirla((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    public static float Kar(float a, float b, float t) { return a + (b - a) * t; }
    public static float Rast(int a, int b, int c)
    {
        unchecked
        {
            uint h = (uint)(a * 374761393 + b * 668265263 + c * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffffff) / 16777216f;
        }
    }
    public static float Gurultu(float x, float y, int tohum, int sarX)
    {
        int i = (int)Math.Floor(x), j = (int)Math.Floor(y);
        float f = x - i, g = y - j; f = f * f * (3 - 2 * f); g = g * g * (3 - 2 * g);
        int a = ((i % sarX) + sarX) % sarX, b = (a + 1) % sarX;
        return Kar(Kar(Rast(a, j, tohum), Rast(b, j, tohum), f), Kar(Rast(a, j + 1, tohum), Rast(b, j + 1, tohum), f), g);
    }

    /// Doğrusal renk döndürür. parlak: 0 mat, 1 ıslak pul. golge: ay ışığının ne kadarı ulaşıyor.
    public static V3 Isik(V3 n, V3 v, V3 ay, V3 kor, V3 on, V3 renk, float parlak, float ao, float golge)
    {
        float a = Math.Max(V3.Nokta(n, ay), 0) * golge, k = Math.Max(V3.Nokta(n, kor), 0), o = Math.Max(V3.Nokta(n, on), 0);
        float gok = 0.5f + 0.5f * n.z, kenar = 1 - Math.Max(V3.Nokta(n, v), 0); kenar = kenar * kenar * kenar;
        V3 isik = new V3(1.75f, 2.0f, 2.45f) * a + new V3(1.9f, 0.72f, 0.3f) * (k * 0.75f) + new V3(0.5f, 0.55f, 0.7f) * (o * 0.8f) + new V3(0.36f, 0.42f, 0.62f) * (gok * ao);
        V3 c = renk * isik;
        float ya = Us(V3.Nokta(n, (ay + v).Birim())) * golge, yk = Us(V3.Nokta(n, (kor + v).Birim())), yo = Us(V3.Nokta(n, (on + v).Birim()));
        c = c + (new V3(0.75f, 0.9f, 1.15f) * (ya * 0.85f) + new V3(1.3f, 0.5f, 0.2f) * (yk * 0.6f) + new V3(0.35f, 0.42f, 0.6f) * (yo * 0.5f)) * (parlak * ao);
        return c + (new V3(0.10f, 0.17f, 0.34f) * (kenar * ao * parlak));
    }
    static float Us(float x) { if (x <= 0) return 0; x *= x; x *= x; x *= x; x *= x; return x * x; } // x^32
    public static byte Bayt(float x) { return x <= 0 ? (byte)0 : x >= 1 ? (byte)255 : (byte)(Math.Sqrt(x) * 255 + 0.5); }
}

static class Olcu { public const int Kare = 176, Yon = 48; public const float R = 21; }
