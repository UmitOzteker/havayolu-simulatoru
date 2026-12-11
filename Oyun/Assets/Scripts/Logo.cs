using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;

// Hazır logo şekilleri ve oyuncunun kendi resmi.
public static class Logo
{
    public static readonly string[] Kodlar = { "txt", "fin", "wing", "star", "cres", "bird", "globe", "arrow", "tulip", "sun" };
    public static readonly string[] Adlar = { "Harfler", "Kuyruk", "Kanat", "Yıldız", "Hilal", "Kuş", "Küre", "Ok", "Lale", "Güneş" };
    public static string Klasor;
    static readonly Dictionary<string, Texture2D> bellek = new Dictionary<string, Texture2D>();

    public static List<string> Dosyalar()
    {
        if (!Directory.Exists(Klasor)) return new List<string>();
        return Directory.GetFiles(Klasor).Where(f => Resim(f)).Select(Path.GetFileName).OrderBy(x => x).ToList();
    }
    static bool Resim(string f) { var e = Path.GetExtension(f).ToLowerInvariant(); return e == ".png" || e == ".jpg" || e == ".jpeg"; }

    public static Texture2D Dosya(string ad)
    {
        if (string.IsNullOrEmpty(ad)) return null;
        if (bellek.TryGetValue("d:" + ad, out var t)) return t;
        try
        {
            t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!t.LoadImage(File.ReadAllBytes(Path.Combine(Klasor, ad)))) t = null;
            else t.wrapMode = TextureWrapMode.Clamp;
        }
        catch (Exception e) { Debug.LogWarning(e.Message); t = null; }
        return bellek["d:" + ad] = t;
    }

    // Şekli saydam zemine verilen renkle çizer (40×40 birimlik tasarım alanı).
    public static Texture2D Sekil(string kod, string renk)
    {
        string k = kod + renk;
        if (bellek.TryGetValue(k, out var t)) return t;
        const int n = 192;
        var c = Yapi.Hex(renk);
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int ic = 0;
                for (int sy = 0; sy < 3; sy++)
                    for (int sx = 0; sx < 3; sx++)
                        if (Icinde(kod, (x + (sx + .5f) / 3) * 40f / n, 40 - (y + (sy + .5f) / 3) * 40f / n)) ic++;
                var p = c; p.a = ic / 9f; px[y * n + x] = p;
            }
        t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        t.SetPixels32(px); t.Apply();
        return bellek[k] = t;
    }

    static bool Cokgen(float x, float y, params float[] p)
    {
        bool ic = false; int m = p.Length / 2;
        for (int i = 0, j = m - 1; i < m; j = i++)
        {
            float xi = p[2 * i], yi = p[2 * i + 1], xj = p[2 * j], yj = p[2 * j + 1];
            if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) ic = !ic;
        }
        return ic;
    }
    static float Uzak(float x, float y, float a, float b) => Mathf.Sqrt((x - a) * (x - a) + (y - b) * (y - b));
    // arayüz simgeleri (aynı 40×40 alanda)
    static bool Kutuda(float x, float y, float sol, float ust, float en, float boy) => x >= sol && x <= sol + en && y >= ust && y <= ust + boy;
    static float Parca(float x, float y, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax, dy = by - ay, t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy));
        return Uzak(x, y, ax + t * dx, ay + t * dy);
    }
    static bool Icinde(string kod, float x, float y)
    {
        switch (kod)
        {
            case "i_rota":
                return Uzak(x, y, 9, 31) < 6 && Uzak(x, y, 9, 31) > 2.5f || Uzak(x, y, 31, 9) < 6 && Uzak(x, y, 31, 9) > 2.5f
                    || Parca(x, y, 15, 31, 26, 31) < 1.8f || Parca(x, y, 26, 31, 26, 20) < 1.8f || Parca(x, y, 26, 20, 14, 20) < 1.8f || Parca(x, y, 14, 20, 14, 9) < 1.8f || Parca(x, y, 14, 9, 25, 9) < 1.8f;
            case "i_ucak": return Cokgen(x, y, 20, 2, 23, 5, 23, 15, 38, 24, 38, 28, 23, 24, 23, 32, 28, 35.5f, 28, 38, 20, 36, 12, 38, 12, 35.5f, 17, 32, 17, 24, 2, 28, 2, 24, 17, 15, 17, 5);
            case "i_ekip":
                return Uzak(x, y, 15, 12) < 7 || y > 22 && y < 35 && Uzak(x, y, 15, 34) < 12 || Uzak(x, y, 29, 14) < 5 || y > 23 && y < 33 && x > 28 && Uzak(x, y, 29, 33) < 9;
            case "i_bina":
                return Kutuda(x, y, 7, 5, 18, 32) && !(Kutuda(x, y, 11, 9, 4, 4) || Kutuda(x, y, 18, 9, 4, 4) || Kutuda(x, y, 11, 17, 4, 4) || Kutuda(x, y, 18, 17, 4, 4) || Kutuda(x, y, 13, 28, 6, 9))
                    || Kutuda(x, y, 26, 18, 9, 19) && !(Kutuda(x, y, 29, 22, 3, 3) || Kutuda(x, y, 29, 28, 3, 3)) || Kutuda(x, y, 3, 36, 34, 2.5f);
            case "i_grafik": return Kutuda(x, y, 6, 22, 7, 13) || Kutuda(x, y, 17, 6, 7, 29) || Kutuda(x, y, 28, 15, 7, 20) || Kutuda(x, y, 3, 36, 34, 2.5f);
            case "i_sponsor": return Uzak(x, y, 20, 20) < 17 && Uzak(x, y, 20, 20) > 13 || Uzak(x, y, 20, 20) < 6;
            case "i_ayar":
                {
                    float dx = x - 20, dy = y - 20, d = Mathf.Sqrt(dx * dx + dy * dy);
                    return d > 5.5f && d < (Mathf.Cos(Mathf.Atan2(dy, dx) * 8) > 0 ? 17 : 13);
                }
            case "i_zil": return Uzak(x, y, 20, 17) < 11 && y <= 17 || Cokgen(x, y, 9, 17, 31, 17, 31, 26, 35, 31, 5, 31, 9, 26) || Uzak(x, y, 20, 33) < 4.5f && y > 32 || Uzak(x, y, 20, 6) < 3;
            case "i_dur": return Kutuda(x, y, 10, 8, 7, 24) || Kutuda(x, y, 23, 8, 7, 24);
            case "i_oynat": return Cokgen(x, y, 11, 6, 33, 20, 11, 34);
            case "i_hizli": return Cokgen(x, y, 3, 8, 21, 20, 3, 32) || Cokgen(x, y, 21, 8, 39, 20, 21, 32);
            case "i_cokhizli": return Cokgen(x, y, 1, 11, 14, 20, 1, 29) || Cokgen(x, y, 14, 11, 27, 20, 14, 29) || Cokgen(x, y, 27, 11, 40, 20, 27, 29);
            case "i_nokta": return Uzak(x, y, 20, 20) < 18;
            case "fin": return Cokgen(x, y, 7, 31, 21, 7, 31, 7, 23, 21, 34, 21, 30, 31);
            case "wing": return Cokgen(x, y, 4, 27, 11, 25.5f, 18, 22, 25, 17, 36, 6, 32, 17, 25, 23, 15, 28, 4, 31);
            case "star": return Cokgen(x, y, 20, 3, 24.5f, 15, 37, 15.5f, 27, 23.5f, 30.5f, 36, 20, 28.5f, 9.5f, 36, 13, 23.5f, 3, 15.5f, 15.5f, 15);
            case "cres": return Uzak(x, y, 18, 20) < 15 && Uzak(x, y, 23, 18) > 12 || Cokgen(x, y, 30, 17, 31.5f, 21, 35.5f, 21, 32.5f, 23.5f, 33.5f, 27.5f, 30, 25, 26.5f, 27.5f, 27.5f, 23.5f, 24.5f, 21, 28.5f, 21);
            case "bird": return Cokgen(x, y, 2, 23, 7, 17, 13, 15.5f, 19, 19, 24, 11, 30, 8.5f, 38, 10, 31, 13.5f, 27, 19, 24, 27, 18, 23, 11, 21);
            case "globe":
                {
                    float d = Uzak(x, y, 20, 20);
                    float e = Mathf.Sqrt(Mathf.Pow((x - 20) / 7.5f, 2) + Mathf.Pow((y - 20) / 15f, 2));
                    return d > 13 && d < 16 || d < 15 && (Mathf.Abs(y - 20) < 1.2f || Mathf.Abs(e - 1) < .14f);
                }
            case "arrow": return Cokgen(x, y, 4, 31, 25, 13, 19, 11, 36, 5, 31, 22, 28, 16.5f, 9, 36);
            case "tulip": return Cokgen(x, y, 18.5f, 37, 21.5f, 37, 21.5f, 26, 28, 23, 31, 16, 31, 6, 26, 11, 20, 3, 14, 11, 9, 6, 9, 16, 12, 23, 18.5f, 26);
            case "sun":
                {
                    float dx = x - 20, dy = y - 20, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < 9) return true;
                    float a = Mathf.Repeat(Mathf.Atan2(dy, dx) + Mathf.PI / 8, Mathf.PI / 4) - Mathf.PI / 8;
                    return d > 12 && d < 18 && Mathf.Abs(Mathf.Sin(a) * d) < 1.6f;
                }
            case "shield": return Cokgen(x, y, 8, 5, 32, 5, 32, 22, 20, 36, 8, 22);
            case "cross": return Kutuda(x, y, 16, 5, 8, 30) || Kutuda(x, y, 5, 16, 30, 8);
            case "ring": { float d = Uzak(x, y, 20, 20); return d < 16 && d > 10.5f || d < 5; }
            case "diamond": return Cokgen(x, y, 20, 3, 36, 20, 20, 37, 4, 20) && !Cokgen(x, y, 20, 11, 28, 20, 20, 29, 12, 20);
            default: return false;
        }
    }

    // ---------- Windows dosya seçme penceresi ----------
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    class AcDosya
    {
        public int boyut; public IntPtr sahip, ornek;
        public string suzgec, ozelSuzgec; public int ozelEn, suzgecNo;
        public IntPtr dosya; public int dosyaEn; public IntPtr baslikDosya; public int baslikEn;
        public string ilkKlasor, baslik; public int bayrak; public short dosyaKonum, uzantiKonum;
        public string varsayilanUzanti; public IntPtr veri, kanca; public string sablon; public IntPtr ayrilmis; public int ayrilmis2, bayrakEk;
    }
    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetOpenFileNameW")] static extern bool GetOpenFileName([In, Out] AcDosya d);
    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();

    // Seçilen resmi logolar klasörüne kopyalar; dosya adını döndürür (vazgeçilirse null).
    public static string BilgisayardanSec()
    {
        var tampon = Marshal.AllocHGlobal(2100);
        try
        {
            for (int i = 0; i < 2100; i++) Marshal.WriteByte(tampon, i, 0);
            var d = new AcDosya
            {
                sahip = GetActiveWindow(), suzgec = "Resim (png, jpg)\0*.png;*.jpg;*.jpeg\0\0", dosya = tampon, dosyaEn = 1040,
                baslik = "Logo resmini seç", bayrak = 0x80000 | 0x1000 | 0x800 | 0x8
            };
            d.boyut = Marshal.SizeOf(d);
            if (!GetOpenFileName(d)) return null;
            string yol = Marshal.PtrToStringUni(tampon);
            if (!Resim(yol)) return null;
            Directory.CreateDirectory(Klasor);
            string ad = Path.GetFileName(yol), hedef = Path.Combine(Klasor, ad);
            if (Path.GetFullPath(yol) != Path.GetFullPath(hedef)) File.Copy(yol, hedef, true);
            bellek.Remove("d:" + ad);
            return ad;
        }
        catch (Exception e) { Debug.LogWarning(e.Message); return null; }
        finally { Marshal.FreeHGlobal(tampon); }
    }

    // Uçakta/ekranda gösterilecek doku. "Harfler" seçiliyse null.
    public static Texture2D Doku(Durumu m)
    {
        var d = Dosya(m.logoDosya);
        if (d) return d;
        if (string.IsNullOrEmpty(m.logo) || m.logo == "txt") return null;
        return Sekil(m.logo, Zit(m.kuyruk, m.serit));
    }
    // kuyruk üstünde okunacak renk
    public static string Zit(string zemin, string renk)
    {
        Color a = Yapi.Hex(zemin), b = Yapi.Hex(renk);
        return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < .6f ? "#ffffff" : renk;
    }
}
