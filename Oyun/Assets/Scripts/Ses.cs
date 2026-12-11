using System;
using UnityEngine;

// Bütün sesler kodla üretilir; dışarıdan dosya yoktur.
public static class Ses
{
    const int Hz = 44100;
    public static AudioClip Jet, Pervane, Ortam, Tik, Bildirim, Anons, Alarm, Teker, Kalkis, TersItki, Telsiz, Heli;
    static AudioSource arayuz, ortam;
    static int seviye = 2;                       // 0 kapalı, 1 kısık, 2 orta, 3 yüksek
    public static readonly string[] SeviyeAdi = { "Kapalı", "Kısık", "Orta", "Yüksek" };
    static readonly float[] Guc = { 0, .35f, .7f, 1 };

    public static int Seviye
    {
        get => seviye;
        set { seviye = Mathf.Clamp(value, 0, 3); AudioListener.volume = Guc[seviye]; PlayerPrefs.SetInt("ses", seviye); }
    }

    public static void Kur(GameObject kok)
    {
        var r = new System.Random(7);
        Jet = Dongu("jet", 3f, JetUret(r));
        Pervane = Dongu("pervane", 2f, PervaneUret(r));
        Ortam = Dongu("ortam", 6f, OrtamUret(r));
        Tik = Tek("tik", .05f, t => Mathf.Sin(t * 2 * Mathf.PI * 1300) * Mathf.Exp(-t * 130) * .5f);
        Bildirim = Tek("bildirim", .45f, t => (Nota(t, 0, 880) + Nota(t, .11f, 1318)) * .22f);
        Anons = Tek("anons", 1.5f, t => (Nota(t * .45f, 0, 784) + Nota(t * .45f, .22f, 622)) * .3f);
        Alarm = Tek("alarm", 1.2f, t =>
        {
            float k = t % .4f;
            return k < .26f ? Mathf.Sin(t * 2 * Mathf.PI * (t % .8f < .4f ? 960 : 720)) * .32f * Mathf.Min(1, Mathf.Min(k, .26f - k) * 80) : 0;
        });
        var g = new System.Random(3);
        float suzgec = 0;
        Teker = Tek("teker", .7f, t =>
        {
            suzgec += ((float)g.NextDouble() * 2 - 1 - suzgec) * .35f;
            float ciyak = Mathf.Sin(t * 2 * Mathf.PI * (1150 - t * 500) + Mathf.Sin(t * 190) * 3);
            return (ciyak * .25f + suzgec * .6f) * Mathf.Exp(-t * 6) * Mathf.Min(1, t * 90);
        });

        // kalkış: giderek yükselen, sonra uzaklaşan gürleme
        var k1 = new System.Random(11); float a1 = 0, b1 = 0, faz = 0;
        Kalkis = Tek("kalkis", 11f, t =>
        {
            float g1 = (float)k1.NextDouble() * 2 - 1;
            a1 += (g1 - a1) * .045f; b1 += (g1 - b1) * .3f;
            faz += 2 * Mathf.PI * Mathf.Lerp(620, 1750, Mathf.Clamp01(t / 4)) / Hz;
            float guc = Mathf.Min(1, .25f + t / 3) * Mathf.Clamp01((11 - t) / 4);
            return (a1 * 3.2f + b1 * .35f + Mathf.Sin(faz) * .06f + Mathf.Sin(faz * 1.51f) * .03f) * guc * .75f;
        });
        // iniş sonrası ters itki
        var k2 = new System.Random(13); float a2 = 0, b2 = 0;
        TersItki = Tek("tersitki", 5f, t =>
        {
            float g2 = (float)k2.NextDouble() * 2 - 1;
            a2 += (g2 - a2) * .07f; b2 += (g2 - b2) * .45f;
            float guc = Mathf.Min(1, t * 3) * Mathf.Clamp01((5 - t) / 2.5f);
            return (a2 * 2.4f + b2 * .45f) * guc * .7f;
        });
        // telsiz cızırtısı ve bip
        var k3 = new System.Random(17);
        Telsiz = Tek("telsiz", .32f, t => t < .07f ? Mathf.Sin(t * 2 * Mathf.PI * 1850) * .22f : ((float)k3.NextDouble() * 2 - 1) * .13f * Mathf.Clamp01((.32f - t) * 8));

        // helikopter: pervane palası vuruşları
        var k4 = new System.Random(23); float a4 = 0;
        Heli = Dongu("heli", 2f, t =>
        {
            a4 += ((float)k4.NextDouble() * 2 - 1 - a4) * .08f;
            float vurus = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 2 * Mathf.PI * 11)), 3);
            return a4 * (.5f + vurus * 3.4f) + Mathf.Sin(t * 2 * Mathf.PI * 62) * vurus * .25f + Mathf.Sin(t * 2 * Mathf.PI * 940) * .025f;
        });

        arayuz = kok.AddComponent<AudioSource>(); arayuz.playOnAwake = false; arayuz.ignoreListenerPause = true;
        ortam = kok.AddComponent<AudioSource>(); ortam.clip = Ortam; ortam.loop = true; ortam.volume = .22f; ortam.Play();
        Seviye = PlayerPrefs.GetInt("ses", 2);
    }

    public static void Cal(AudioClip c, float guc = 1) { if (arayuz && c) arayuz.PlayOneShot(c, guc); }

    // sahnedeki bir noktadan duyulan ses
    public static AudioSource Kaynak(GameObject g, AudioClip c, bool dongu)
    {
        var a = g.AddComponent<AudioSource>();
        a.clip = c; a.loop = dongu; a.playOnAwake = false;
        a.spatialBlend = 1; a.dopplerLevel = .3f;
        a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 40; a.maxDistance = 900;
        return a;
    }

    // ---------- üreticiler ----------
    static float Nota(float t, float bas, float frekans)
    {
        float k = t - bas;
        return k < 0 ? 0 : (Mathf.Sin(k * 2 * Mathf.PI * frekans) + .25f * Mathf.Sin(k * 4 * Mathf.PI * frekans)) * Mathf.Exp(-k * 9) * Mathf.Min(1, k * 200);
    }

    static AudioClip Klip(string ad, float[] d)
    {
        var c = AudioClip.Create(ad, d.Length, 1, Hz, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip Tek(string ad, float sure, Func<float, float> f)
    {
        var d = new float[(int)(sure * Hz)];
        for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(f(i / (float)Hz), -1, 1);
        return Klip(ad, d);
    }

    // sonu başına yumuşakça bağlanan, kesintisiz dönen ses
    static AudioClip Dongu(string ad, float sure, Func<float, float> f)
    {
        int n = (int)(sure * Hz), gecis = Hz / 4;
        var ham = new float[n + gecis];
        for (int i = 0; i < ham.Length; i++) ham[i] = f(i / (float)Hz);
        var d = new float[n];
        Array.Copy(ham, d, n);
        for (int i = 0; i < gecis; i++)
        {
            float k = i / (float)gecis;
            d[i] = ham[i] * k + ham[n + i] * (1 - k);
        }
        float tepe = .001f;
        foreach (var x in d) tepe = Mathf.Max(tepe, Mathf.Abs(x));
        for (int i = 0; i < n; i++) d[i] *= .8f / tepe;
        return Klip(ad, d);
    }

    static Func<float, float> JetUret(System.Random r)
    {
        float a = 0, b = 0;
        return t =>
        {
            float g = (float)r.NextDouble() * 2 - 1;
            a += (g - a) * .035f; b += (g - b) * .25f;      // gürleme + hışırtı
            float islik = Mathf.Sin(t * 2 * Mathf.PI * 2140) * .035f + Mathf.Sin(t * 2 * Mathf.PI * 3215) * .018f;
            return a * 1.7f + b * .22f + islik + Mathf.Sin(t * 2 * Mathf.PI * 92) * .09f;
        };
    }

    static Func<float, float> PervaneUret(System.Random r)
    {
        float a = 0;
        return t =>
        {
            a += ((float)r.NextDouble() * 2 - 1 - a) * .09f;
            float pal = .65f + .35f * Mathf.Sin(t * 2 * Mathf.PI * 18);
            float ton = Mathf.Sin(t * 2 * Mathf.PI * 102) * .5f + Mathf.Sin(t * 2 * Mathf.PI * 204) * .28f + Mathf.Sin(t * 2 * Mathf.PI * 306) * .14f;
            return (ton + a * .9f) * pal;
        };
    }

    static Func<float, float> OrtamUret(System.Random r)
    {
        float a = 0, b = 0;
        return t =>
        {
            float g = (float)r.NextDouble() * 2 - 1;
            a += (g - a) * .006f; b += (g - b) * .05f;      // uzak uğultu ve rüzgâr
            return a * 3 + b * (.14f + .08f * Mathf.Sin(t * 2 * Mathf.PI / 6));
        };
    }
}
