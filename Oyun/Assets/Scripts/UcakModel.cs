using System;
using System.Collections.Generic;
using UnityEngine;

// Her tipin kendine özgü hatları: burun, gövde, kanat, kanat ucu, motor, kuyruk, iniş takımı.
public partial class Ucak
{
    class Bicim
    {
        public string burun = "airbus", ucTipi = "kucuk";
        public float burunB = 1.55f, kuyrukB = 2.7f;      // gövde çapı cinsinden burun ve kuyruk konisi boyu
        public float ok = 28, kokKord = .17f, ucKord = .25f, dihedral = 5, esneme;
        public float fin = 6.2f, ovallik = 1, kuyrukEni = 1, ucNokta = .1f;
        public bool tKuyruk, arkaMotor, ustKanat, sirtYuzgeci, tirtik, yassiMotor, maske, buyukCam, kambur, ciftKat;
        public int dingil = 1;
    }

    static Bicim BicimBul(Tip t)
    {
        var b = new Bicim();
        switch (t.Aile)
        {
            case "ATR":
            case "ATR 72":
                b = new Bicim { burun = "pervane", burunB = 1.35f, ustKanat = true, tKuyruk = true, ok = 3, kokKord = .1f, ucKord = .6f, dihedral = 1, ucTipi = "duz", fin = 4.6f, sirtYuzgeci = true }; break;
            case "Dash 8":
                b = new Bicim { burun = "sivri", burunB = 1.8f, kuyrukB = 3f, ustKanat = true, tKuyruk = true, ok = 4, kokKord = .095f, ucKord = .5f, dihedral = 2, ucTipi = "duz", fin = 5f, sirtYuzgeci = true }; break;
            case "CRJ":
                b = new Bicim { burun = "sivri", burunB = 2.3f, kuyrukB = 3.2f, tKuyruk = true, arkaMotor = true, ok = 29, kokKord = .17f, dihedral = 3, ucTipi = "kucuk", fin = 4.4f }; break;
            case "E-Jet":
                b = new Bicim { burun = "sivri", burunB = 1.8f, ok = 27, ucTipi = t.Kod == "E175" ? "blended" : "rake", fin = 5.8f, dihedral = 5 }; break;
            case "SSJ":
                b = new Bicim { burun = "sivri", burunB = 1.65f, ok = 29, ucTipi = "kilic", fin = 6f }; break;
            case "A220":
                b = new Bicim { burun = "a220", burunB = 1.6f, ok = 29, ucTipi = "blended", buyukCam = true, fin = 6.6f, kuyrukEni = .6f }; break;
            case "A320 ailesi":
                b = new Bicim { ucTipi = t.Kod == "A320" ? "cit" : "sharklet" }; break;
            case "737":
                b = new Bicim { burun = "737", burunB = 1.6f, ucTipi = "blended", fin = 7f, sirtYuzgeci = true, yassiMotor = true, ucNokta = .05f }; break;
            case "737 MAX":
                b = new Bicim { burun = "737", burunB = 1.6f, ucTipi = "max", fin = 7f, sirtYuzgeci = true, yassiMotor = true, tirtik = true, ucNokta = .05f, kuyrukEni = .45f }; break;
            case "C919":
                b = new Bicim { burun = "a220", burunB = 1.6f, ucTipi = "blended", fin = 6.4f }; break;
            case "757":
                b = new Bicim { burun = "sivri", burunB = 2f, ok = 27, ucTipi = "blended", fin = 7.8f }; break;
            case "767":
                b = new Bicim { burun = "737", burunB = 1.55f, ok = 33, kokKord = .18f, ucTipi = "blended", fin = 9f, dingil = 2 }; break;
            case "A330":
                bool neo = t.Kod == "A338" || t.Kod == "A339";
                b = new Bicim { ok = 31, kokKord = .18f, ucKord = .2f, ucTipi = neo ? "egik" : "kucuk", maske = neo, fin = 9.5f, dingil = 2, dihedral = 6, esneme = neo ? 1.5f : .5f }; break;
            case "787":
                b = new Bicim { burun = "787", burunB = 1.85f, kuyrukB = 3f, ok = 34, kokKord = .18f, ucKord = .18f, ucTipi = "rake", esneme = 3f, buyukCam = true, tirtik = true, fin = 10f, dingil = 2, kuyrukEni = .6f }; break;
            case "A350":
                b = new Bicim { burun = "a350", burunB = 1.75f, kuyrukB = 2.9f, ok = 33, kokKord = .18f, ucKord = .2f, ucTipi = "egik", esneme = 2.4f, maske = true, fin = 10.2f, dingil = t.Kod == "A35K" ? 3 : 2 }; break;
            case "777":
                b = new Bicim { burun = "kunt", burunB = 1.45f, ok = 33, kokKord = .18f, ucKord = .2f, ucTipi = t.Kod == "B772" ? "duz" : "rake", esneme = t.Kod == "B779" ? 2.6f : 1f, tirtik = t.Kod == "B779", fin = 11f, dingil = 3, kuyrukEni = .3f, ucNokta = .16f }; break;
            case "747":
                b = new Bicim { burun = "kunt", burunB = 1.5f, ok = 37, kokKord = .19f, ucKord = .22f, dihedral = 7, ucTipi = "rake", esneme = 1.5f, kambur = true, tirtik = true, fin = 11f, dingil = 2, kuyrukB = 3.2f }; break;
            case "A380":
                b = new Bicim { burun = "a380", burunB = 1.35f, ok = 34, kokKord = .22f, ucKord = .2f, dihedral = 7, ucTipi = "cit", ciftKat = true, ovallik = 1.18f, fin = 14f, dingil = 3, kuyrukB = 2.8f }; break;
        }
        return b;
    }

    // burun profili: (uçtan uzaklık oranı, yarıçap oranı, merkez yüksekliği oranı)
    static Vector3[] BurunProfili(string tur)
    {
        switch (tur)
        {
            case "737": return new[] { V(0, .02f, -.26f), V(.05f, .2f, -.23f), V(.18f, .43f, -.16f), V(.4f, .69f, -.09f), V(.68f, .9f, -.03f), V(1, 1, 0) };
            case "787": return new[] { V(0, .02f, -.3f), V(.07f, .23f, -.25f), V(.22f, .48f, -.17f), V(.48f, .76f, -.08f), V(.75f, .93f, -.02f), V(1, 1, 0) };
            case "a350": return new[] { V(0, .02f, -.2f), V(.06f, .25f, -.17f), V(.2f, .5f, -.12f), V(.45f, .77f, -.06f), V(.73f, .94f, -.01f), V(1, 1, 0) };
            case "kunt": return new[] { V(0, .02f, -.14f), V(.05f, .32f, -.12f), V(.16f, .57f, -.09f), V(.38f, .81f, -.04f), V(.68f, .96f, -.01f), V(1, 1, 0) };
            case "a380": return new[] { V(0, .02f, -.22f), V(.05f, .38f, -.2f), V(.16f, .62f, -.15f), V(.38f, .85f, -.07f), V(.68f, .97f, -.01f), V(1, 1, 0) };
            case "sivri": return new[] { V(0, .02f, -.32f), V(.1f, .2f, -.26f), V(.3f, .45f, -.17f), V(.6f, .77f, -.07f), V(.82f, .93f, -.02f), V(1, 1, 0) };
            case "pervane": return new[] { V(0, .02f, -.24f), V(.07f, .38f, -.21f), V(.25f, .63f, -.13f), V(.55f, .88f, -.04f), V(1, 1, 0) };
            case "a220": return new[] { V(0, .02f, -.2f), V(.06f, .27f, -.17f), V(.2f, .51f, -.12f), V(.43f, .76f, -.06f), V(.7f, .92f, -.02f), V(1, 1, 0) };
            default: return new[] { V(0, .02f, -.16f), V(.05f, .29f, -.14f), V(.17f, .53f, -.1f), V(.4f, .79f, -.05f), V(.68f, .95f, -.01f), V(1, 1, 0) };
        }
    }
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // ---------- gövde yüzeyi ----------
    struct Halka { public float z, rx, ry, yc; }
    class Yuzey
    {
        public readonly List<Halka> h = new List<Halka>();   // z artan sırada
        public Halka Bul(float z)
        {
            if (z <= h[0].z) return h[0];
            for (int i = 1; i < h.Count; i++)
                if (z <= h[i].z)
                {
                    Halka a = h[i - 1], b = h[i]; float k = Mathf.InverseLerp(a.z, b.z, z);
                    return new Halka { z = z, rx = Mathf.Lerp(a.rx, b.rx, k), ry = Mathf.Lerp(a.ry, b.ry, k), yc = Mathf.Lerp(a.yc, b.yc, k) };
                }
            return h[h.Count - 1];
        }
        // teta: tepeden yana doğru derece; s: sağ (+1) / sol (-1)
        public Vector3 Nokta(float s, float z, float teta, float dis)
        {
            var k = Bul(z); float a = teta * Mathf.Deg2Rad;
            return new Vector3(s * Mathf.Sin(a) * (k.rx * dis + .012f), k.yc + Mathf.Cos(a) * (k.ry * dis + .012f), z);
        }
    }

    // aynı malzemedeki küçük yüzeyleri tek ağda toplar
    class Ag
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<int> t = new List<int>();
        public void Ucgen(Vector3 a, Vector3 b, Vector3 c)
        {
            int i = v.Count; v.Add(a); v.Add(b); v.Add(c); t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }
        public void Dortgen(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 disari)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), disari) < 0) { var x = b; b = d; d = x; }
            Ucgen(a, b, c); Ucgen(a, c, d);
        }
        // yüzeye yapışık dörtgen; köşeler (z, teta)
        public void Yama(Yuzey y, float s, float dis, Vector2 a, Vector2 b, Vector2 c, Vector2 d, int nz = 3, int nt = 5)
        {
            Vector3 P(float u, float w) { var p = Vector2.Lerp(Vector2.Lerp(a, b, u), Vector2.Lerp(d, c, u), w); return y.Nokta(s, p.x, p.y, dis); }
            for (int i = 0; i < nz; i++)
                for (int j = 0; j < nt; j++)
                {
                    float u0 = j / (float)nt, u1 = (j + 1) / (float)nt, w0 = i / (float)nz, w1 = (i + 1) / (float)nz;
                    Vector3 p0 = P(u0, w0), p1 = P(u1, w0), p2 = P(u1, w1), p3 = P(u0, w1);
                    var mk = y.Bul(p0.z);
                    Dortgen(p0, p1, p2, p3, (p0 + p2) / 2 - new Vector3(0, mk.yc, p0.z));
                }
        }
        public void Ciz(Transform kok, Material m)
        {
            if (v.Count == 0) return;
            var mesh = new Mesh();
            mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals();
            var g = Yapi.Obj("ag", kok, Vector3.zero);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = m;
        }
    }

    // kesit halkalarını birbirine bağlayan kapalı yüzey
    static void Dokum(Transform kok, List<Vector3[]> halkalar, Material m, bool keskin = false)
    {
        int n = halkalar[0].Length;
        var v = new List<Vector3>(); var t = new List<int>();
        if (!keskin)
        {
            foreach (var h in halkalar) { v.AddRange(h); v.Add(h[0]); }
            int w = n + 1;
            for (int k = 0; k < halkalar.Count - 1; k++)
                for (int i = 0; i < n; i++) { int a = k * w + i, b = a + 1, c = a + w, d = c + 1; t.AddRange(new[] { a, b, c, b, d, c }); }
        }
        else
            for (int k = 0; k < halkalar.Count - 1; k++)
                for (int i = 0; i < n; i++)
                {
                    int j = v.Count;
                    v.Add(halkalar[k][i]); v.Add(halkalar[k][(i + 1) % n]); v.Add(halkalar[k + 1][i]); v.Add(halkalar[k + 1][(i + 1) % n]);
                    t.AddRange(new[] { j, j + 1, j + 2, j + 1, j + 3, j + 2 });
                }
        // uç kapakları
        foreach (int uc in new[] { 0, halkalar.Count - 1 })
        {
            var h = halkalar[uc]; var o = Vector3.zero; foreach (var p in h) o += p; o /= n;
            int j = v.Count; v.Add(o); v.AddRange(h);
            for (int i = 0; i < n; i++)
            {
                int a = j + 1 + i, b = j + 1 + (i + 1) % n;
                if (uc == 0) t.AddRange(new[] { j, b, a }); else t.AddRange(new[] { j, a, b });
            }
        }
        // içi dışına dönmüşse çevir
        var merkez = Vector3.zero; foreach (var p in v) merkez += p; merkez /= v.Count;
        float hacim = 0;
        for (int i = 0; i < t.Count; i += 3) hacim += Vector3.Dot(v[t[i]] - merkez, Vector3.Cross(v[t[i + 1]] - merkez, v[t[i + 2]] - merkez));
        if (hacim < 0) for (int i = 0; i < t.Count; i += 3) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
        var mesh = new Mesh();
        mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals();
        var g = Yapi.Obj("dokum", kok, Vector3.zero);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
    }

    static void GovdeDok(Transform kok, Yuzey y, Material m)
    {
        const int n = 36;
        var l = new List<Vector3[]>();
        foreach (var k in y.h)
        {
            var r = new Vector3[n];
            for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2; r[i] = new Vector3(Mathf.Sin(a) * k.rx, k.yc + Mathf.Cos(a) * k.ry, k.z); }
            l.Add(r);
        }
        Dokum(kok, l, m);
    }

    // kanat kesiti: hücum kenarı noktası, veter, kalınlık, kalınlık yönü
    struct Kesit
    {
        public Vector3 p; public float veter, kalin; public Vector3 yon;
        public Kesit(Vector3 p, float veter, float kalin, Vector3 yon) { this.p = p; this.veter = veter; this.kalin = kalin; this.yon = yon.normalized; }
    }
    static void KanatDok(Transform kok, Material m, params Kesit[] k)
    {
        float[] u = { 0, .06f, .3f, .65f, 1 }, kal = { 0, .65f, 1, .6f, .04f };
        var l = new List<Vector3[]>();
        foreach (var s in k)
        {
            var r = new Vector3[8];
            for (int i = 0; i < 5; i++) r[i] = s.p + Vector3.back * s.veter * u[i] + s.yon * s.kalin * kal[i];
            for (int i = 3; i >= 1; i--) r[8 - i] = s.p + Vector3.back * s.veter * u[i] - s.yon * s.kalin * kal[i] * .6f;
            l.Add(r);
        }
        Dokum(kok, l, m);
    }

    // eksen boyunca dönel parça (motor); yassi: alt tarafı basık
    static void Donel(Transform kok, Vector3 merkez, Material m, bool yassi, params Vector2[] profil)   // (z, yarıçap)
    {
        const int n = 24;
        var l = new List<Vector3[]>();
        foreach (var p in profil)
        {
            var r = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2, c = Mathf.Cos(a);
                r[i] = merkez + new Vector3(Mathf.Sin(a) * p.y, c * p.y * (yassi && c < 0 ? .8f : 1), p.x);
            }
            l.Add(r);
        }
        Dokum(kok, l, m);
    }

    void Model(Durumu mk)
    {
        var b = BicimBul(tip);
        float r = tip.Cap / 2, L = tip.Boy, h = L / 2, D = tip.Cap, yari = tip.Kanat / 2, mr = tip.Motor / 2;
        float burunL = b.burunB * D, kuyrukL = Mathf.Min(b.kuyrukB * D, L * .34f);

        // kanat ölçüleri
        float tanOk = Mathf.Tan(b.ok * Mathf.Deg2Rad), tanDh = Mathf.Tan(b.dihedral * Mathf.Deg2Rad);
        float cr = tip.Kanat * b.kokKord, ct = cr * b.ucKord, x0 = r * .8f;
        float yk = b.ustKanat ? r * .86f : -r * .52f * b.ovallik;
        float z0 = cr * .62f - (b.arkaMotor ? L * .07f : 0);
        float xk = b.ustKanat ? x0 + (yari - x0) * .5f : x0 + (yari - x0) * .3f;   // kırık noktası
        float ZH(float x) => z0 - (x - x0) * tanOk;                                // hücum kenarı
        float KY(float x) { float k = Mathf.InverseLerp(x0, yari, x); return yk + (x - x0) * tanDh + b.esneme * k * k * k; }
        float ck = b.ustKanat ? Mathf.Lerp(cr, ct, .2f) : Mathf.Max(ct * 1.6f, cr - (xk - x0) * tanOk * .92f);

        // motor yeri ve yerden yükseklik
        float[] oranlar = tip.Dort ? new[] { .3f, .56f } : tip.Pervane ? new[] { .31f } : new[] { .32f };
        float alt = r * b.ovallik + 1.9f;
        if (!b.arkaMotor && !tip.Pervane) alt = Mathf.Max(alt, -(KY(yari * oranlar[0]) - mr * 2.25f) + .7f);
        irtifaTekerlek = Mathf.Max(r + 2.4f, alt);
        var kok = Yapi.Obj("model", transform, new Vector3(0, irtifaTekerlek, 0)).transform;

        var govde = Yapi.Mat(mk.govde, .65f, .15f);
        var kuyruk = Yapi.Mat(mk.kuyruk, .65f, .15f);
        var serit = Yapi.Mat(mk.serit, .6f, .3f);
        var metal = Yapi.Mat("#aeb9c1", .6f, .6f);
        var kanatM = Yapi.Mat("#c3ccd3", .55f, .45f);
        var koyu = Yapi.Mat("#12202c", .85f, .3f);
        var cam = Yapi.Mat("#2b4256", .92f, .4f);
        var lastik = Yapi.Mat("#15171a", .1f);

        // ---------- gövde ----------
        var y = new Yuzey();
        float[,] kk = { { 0, b.ucNokta, .66f }, { .18f, .31f, .52f }, { .42f, .58f, .31f }, { .7f, .86f, .1f } };
        for (int i = 0; i < 4; i++)
        {
            float oran = kk[i, 1], en = Mathf.Lerp(b.kuyrukEni, 1, Mathf.Clamp01(kk[i, 0] * 2));
            y.h.Add(new Halka { z = -h + kk[i, 0] * kuyrukL, rx = r * oran * en, ry = r * oran * b.ovallik, yc = r * kk[i, 2] * b.ovallik });
        }
        y.h.Add(new Halka { z = -h + kuyrukL, rx = r, ry = r * b.ovallik, yc = 0 });
        var burun = BurunProfili(b.burun);
        for (int i = burun.Length - 1; i >= 0; i--)
        {
            var p = burun[i];
            y.h.Add(new Halka { z = h - p.x * burunL, rx = r * p.y, ry = r * p.y * b.ovallik, yc = r * p.z * b.ovallik });
        }
        GovdeDok(kok, y, govde);

        // 747 kamburu
        Yuzey hump = null;
        if (b.kambur)
        {
            hump = new Yuzey();
            void H(float d, float rx, float ry, float yc) => hump.h.Add(new Halka { z = h - d * L, rx = r * rx, ry = r * ry, yc = r * yc });
            H(.44f, .2f, .12f, .85f); H(.37f, .55f, .42f, .78f); H(.28f, .74f, .66f, .68f); H(.17f, .74f, .68f, .62f); H(.1f, .66f, .62f, .54f); H(.055f, .46f, .44f, .48f); H(.035f, .2f, .18f, .36f);
            GovdeDok(kok, hump, govde);
        }
        // kanat-gövde karnı
        if (!b.ustKanat)
            Dokum(kok, Karin(z0 + cr * .2f, z0 - cr * 1.25f, r * 1.05f, r * .62f, -r * .5f * b.ovallik), govde);

        // ---------- camlar, kapılar, şerit ----------
        var cA = new Ag(); var mA = new Ag(); var kA = new Ag(); var sA = new Ag(); var gA = new Ag(); var mskA = new Ag();
        Vector2 P(float d, float teta) => new Vector2(h - d * D, teta);

        foreach (float s in new[] { -1f, 1f })
        {
            // kokpit camları (uzaklıklar gövde çapı cinsinden)
            if (b.kambur)
            {
                Vector2 Q(float d, float teta) => new Vector2(h - L * .052f - d * D, teta);
                cA.Yama(hump, s, 1.02f, Q(.0f, 2), Q(.05f, 36), Q(.3f, 40), Q(.27f, 2));
                cA.Yama(hump, s, 1.02f, Q(.07f, 40), Q(.18f, 66), Q(.42f, 62), Q(.33f, 43));
            }
            else
            {
                float k = b.burunB / 1.55f, a = b.ciftKat ? 22 : 0;     // A380'de kokpit alçakta
                Vector2 Q(float d, float teta) => P(d * k, teta + a);
                if (b.maske) mskA.Yama(y, s, 1.006f, Q(.34f, 0), Q(.5f, 60), Q(1.12f, 66), Q(.98f, 0), 5, 8);
                if (b.burun == "737")
                {
                    cA.Yama(y, s, 1.016f, Q(.5f, 2), Q(.55f, 32), Q(.82f, 38), Q(.8f, 2));
                    cA.Yama(y, s, 1.016f, Q(.57f, 36), Q(.7f, 66), Q(.92f, 64), Q(.84f, 40));
                    cA.Yama(y, s, 1.016f, Q(.74f, 68), Q(.95f, 74), Q(1.05f, 64), Q(.95f, 66));
                    cA.Yama(y, s, 1.016f, Q(.86f, 41), Q(.95f, 60), Q(1.07f, 56), Q(1.05f, 42));
                }
                else if (b.burun == "787" || b.burun == "a220" || b.burun == "sivri")
                {
                    cA.Yama(y, s, 1.018f, Q(.48f, 2), Q(.58f, 38), Q(.88f, 44), Q(.82f, 2));
                    cA.Yama(y, s, 1.018f, Q(.62f, 42), Q(.86f, 70), Q(1.12f, 58), Q(.92f, 46));
                }
                else
                {
                    cA.Yama(y, s, 1.018f, Q(.46f, 2), Q(.52f, 34), Q(.8f, 38), Q(.76f, 2));
                    cA.Yama(y, s, 1.018f, Q(.55f, 38), Q(.7f, 68), Q(.93f, 66), Q(.84f, 42));
                    cA.Yama(y, s, 1.018f, Q(.74f, 70), Q(.98f, 70), Q(1.08f, 55), Q(.97f, 66));
                }
            }

            // yolcu pencereleri
            float on = h - burunL - (b.kambur ? .2f : .5f), arka = -h + kuyrukL * .75f;
            float pe = b.buyukCam ? .36f : .27f, pb = b.buyukCam ? .54f : .38f, ara = tip.Pervane ? .85f : .92f;
            float[] sira = b.ciftKat ? new[] { 60f, 100f } : new[] { 80f };
            foreach (var teta in sira)
            {
                float da = pb / (r * b.ovallik) * Mathf.Rad2Deg / 2;
                for (float z = arka; z < on; z += ara)
                    mA.Yama(y, s, 1.008f, new Vector2(z, teta - da), new Vector2(z, teta + da), new Vector2(z + pe, teta + da), new Vector2(z + pe, teta - da), 1, 2);
            }
            if (b.kambur)
                for (float z = h - L * .31f; z < h - L * .12f; z += ara)
                    mA.Yama(hump, s, 1.012f, new Vector2(z, 62), new Vector2(z, 76), new Vector2(z + pe, 76), new Vector2(z + pe, 62), 1, 2);

            // kapılar
            var kapilar = new List<float> { h - burunL * .86f, -h + kuyrukL * .86f };
            if (L > 44) kapilar.Add(z0 + cr * .25f);
            if (L > 60) { kapilar.Add(h - L * .3f); kapilar.Add(-h + L * .3f); }
            float ust = b.ciftKat ? 82 : 56;
            float alt_ = tip.Pervane ? 108 : 112;
            foreach (var z in kapilar)
            {
                float g = tip.Genis ? 1.15f : .9f;
                kA.Yama(y, s, 1.012f, new Vector2(z - g / 2, ust), new Vector2(z - g / 2, alt_), new Vector2(z + g / 2, alt_), new Vector2(z + g / 2, ust), 1, 6);
                gA.Yama(y, s, 1.02f, new Vector2(z - g / 2 + .11f, ust + 2), new Vector2(z - g / 2 + .11f, alt_ - 2), new Vector2(z + g / 2 - .11f, alt_ - 2), new Vector2(z + g / 2 - .11f, ust + 2), 1, 6);
            }
            // dar gövdelerde kanat üstü acil çıkış
            if (!tip.Genis && !tip.Pervane && L > 30)
                foreach (var z in new[] { z0 - cr * .32f, z0 - cr * .32f - 1f })
                    kA.Yama(y, s, 1.012f, new Vector2(z, 64), new Vector2(z, 92), new Vector2(z + .55f, 92), new Vector2(z + .55f, 64), 1, 3);
            // gövde şeridi
            sA.Yama(y, s, 1.004f, new Vector2(-h + kuyrukL * .7f, 96), new Vector2(-h + kuyrukL * .7f, 104), new Vector2(h - burunL * .6f, 104), new Vector2(h - burunL * .6f, 96), 16, 2);
        }
        mskA.Ciz(kok, Yapi.Mat("#0d0f12", .6f, .2f));
        cA.Ciz(kok, b.maske ? cam : koyu);
        mA.Ciz(kok, koyu);
        kA.Ciz(kok, metal);
        gA.Ciz(kok, govde);
        sA.Ciz(kok, serit);

        // şirket adı
        {
            float ad = Mathf.Min(Mathf.Min(r * .55f, 1.5f), L * .5f / Mathf.Max(8, mk.ad.Length) * 1.15f);
            float ty = (b.ciftKat ? .18f : .5f) * r * b.ovallik;
            var kh = y.Bul(0);
            float altKenar = Mathf.Max(0, ty - ad * .42f) / kh.ry;
            float tx = kh.rx * Mathf.Sqrt(Mathf.Max(0, 1 - altKenar * altKenar)) + .07f;
            if (b.ciftKat) { ty = r * .17f; tx = kh.rx + .07f; ad = Mathf.Min(ad, 1.2f); }
            foreach (float s in new[] { -1f, 1f })
                Yapi.Yazi(kok, new Vector3(s * tx, ty, L * .07f), Quaternion.Euler(0, -s * 90, 0), mk.ad.ToUpper(new System.Globalization.CultureInfo("tr-TR")), ad, Yapi.Hex(mk.kuyruk));
        }

        // ---------- kanatlar ----------
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 Yon(float derece) => new Vector3(-s * Mathf.Sin(derece * Mathf.Deg2Rad), Mathf.Cos(derece * Mathf.Deg2Rad), 0);
            Kesit K(float x, float veter, float kalin) => new Kesit(new Vector3(s * x, KY(x), ZH(x)), veter, kalin, Yon(0));
            float kal = cr * .062f;
            float x1 = Mathf.Lerp(xk, yari, .4f), x2 = Mathf.Lerp(xk, yari, .72f);
            KanatDok(kok, kanatM, K(x0 * .4f, cr * 1.03f, kal), K(x0, cr, kal), K(xk, ck, kal * .72f),
                K(x1, Mathf.Lerp(ck, ct, .4f), kal * .52f), K(x2, Mathf.Lerp(ck, ct, .72f), kal * .4f), K(yari, ct, kal * .26f));

            // kanat ucu
            var uc = new Vector3(s * yari, KY(yari), ZH(yari));
            Kesit T(float dx, float dy, float dz, float veter, float egim) => new Kesit(uc + new Vector3(s * dx, dy, -dz), veter, .06f, Yon(egim));
            var kok0 = new Kesit(uc, ct, cr * .016f, Yon(0));
            float olc = Mathf.Clamp(tip.Kanat / 36f, .7f, 1.7f);
            switch (b.ucTipi)
            {
                case "rake":
                    KanatDok(kok, kanatM, kok0, T(1.2f * olc, .15f * olc, 1.3f * olc, ct * .62f, 4), T(2.9f * olc, .45f * olc, 4.1f * olc, ct * .12f, 6)); break;
                case "egik":
                    KanatDok(kok, kuyruk, kok0, T(.8f * olc, .25f * olc, .7f * olc, ct * .82f, 22), T(1.4f * olc, .9f * olc, 1.6f * olc, ct * .62f, 48), T(1.8f * olc, 2f * olc, 3f * olc, ct * .24f, 66)); break;
                case "sharklet":
                    KanatDok(kok, kuyruk, kok0, T(.3f, .15f, .2f, ct * .9f, 30), T(.55f, .6f, .6f, ct * .78f, 66), T(.9f, 2.5f, 1.95f, ct * .34f, 80)); break;
                case "blended":
                    KanatDok(kok, kuyruk, kok0, T(.45f * olc, .18f, .35f, ct * .86f, 28), T(.8f * olc, .8f * olc, .95f * olc, ct * .66f, 62), T(1.15f * olc, 2.5f * olc, 2.2f * olc, ct * .28f, 76)); break;
                case "max":
                    KanatDok(kok, kuyruk, kok0, T(.35f, .2f, .25f, ct * .86f, 35), T(.65f, .8f, .8f, ct * .64f, 66), T(1.05f, 2.7f, 2.4f, ct * .22f, 78));
                    KanatDok(kok, kuyruk, new Kesit(uc + new Vector3(0, 0, -ct * .25f), ct * .7f, .08f, Yon(0)), T(.55f, -.45f, ct * .7f, ct * .48f, -55), T(.95f, -1.35f, ct * 1.35f, ct * .14f, -68)); break;
                case "cit":
                    KanatDok(kok, kuyruk, T(0, 0, .2f, ct * .9f, 90), T(.1f, 1.05f * olc, 1.1f * olc, ct * .3f, 90));
                    KanatDok(kok, kuyruk, T(0, 0, .2f, ct * .9f, 90), T(.1f, -.95f * olc, 1.1f * olc, ct * .3f, 90)); break;
                case "kilic":
                    KanatDok(kok, kuyruk, kok0, T(.6f, .3f, .7f, ct * .7f, 35), T(1f, 1.5f, 2.3f, ct * .14f, 70)); break;
                case "kucuk":
                    KanatDok(kok, kuyruk, kok0, T(.25f, .35f, .55f, ct * .75f, 62), T(.65f, 1.75f * olc, 1.8f * olc, ct * .3f, 70)); break;
            }

            // kanat altı flap mekanizması
            if (!tip.Pervane)
                foreach (var o in new[] { .2f, .45f, .64f })
                {
                    float x = Mathf.Lerp(x0, yari, o), veter = Mathf.Lerp(cr, ct, o);
                    Donel(kok, new Vector3(s * x, KY(x) - veter * .075f, ZH(x) - veter * .8f), kanatM, false,
                        new Vector2(-veter * .38f, .04f), new Vector2(-veter * .16f, .2f), new Vector2(veter * .08f, .22f), new Vector2(veter * .3f, .04f));
                }

            // ---------- motorlar ----------
            if (b.arkaMotor)
            {
                var m = new Vector3(s * (r + mr * 1.15f), r * .3f, -h + L * .25f);
                Fan(kok, m, mr, tip.Motor * 2.3f, kuyruk, metal, koyu, b);
                KanatDok(kok, kanatM, new Kesit(new Vector3(s * r * .8f, m.y, m.z + .9f), 2.4f, .16f, Vector3.up), new Kesit(new Vector3(m.x - s * mr * .7f, m.y, m.z + .4f), 1.8f, .12f, Vector3.up));
            }
            else
                foreach (var oran in oranlar)
                {
                    float x = yari * oran;
                    if (tip.Pervane) { Pervane(kok, new Vector3(s * x, KY(x) - mr * .35f, ZH(x)), mr, tip.Aile == "Dash 8", kuyruk, metal, koyu); continue; }
                    float boy = tip.Motor * (b.ucTipi == "rake" || b.yassiMotor ? 1.75f : 1.9f);
                    var m = new Vector3(s * x, KY(x) - mr * 1.18f, ZH(x) + boy * .28f);
                    Fan(kok, m, mr, boy, kuyruk, metal, koyu, b);
                    KanatDok(kok, kanatM,
                        new Kesit(new Vector3(s * x, m.y + mr * .85f, m.z + boy * .12f), boy * .75f, .13f, Vector3.right),
                        new Kesit(new Vector3(s * x, KY(x) + .02f, ZH(x) - .3f), Mathf.Lerp(cr, ct, oran) * .55f, .13f, Vector3.right));
                }
        }

        // ---------- kuyruk ----------
        float fh = b.fin, taban = r * .82f * b.ovallik;
        float kokV = fh * (b.tKuyruk ? 1.05f : .98f), ucV = fh * (b.tKuyruk ? .55f : .36f);
        float arkaZ = -h + kuyrukL * .22f;                        // kök firar kenarı
        float onZ = arkaZ + kokV;
        float tepeOn = onZ - fh * (b.tKuyruk ? .82f : .93f);
        Vector3 yanF = Vector3.right;
        Kesit F(float k, float kalin) => new Kesit(new Vector3(0, taban + fh * k, Mathf.Lerp(onZ, tepeOn, k)), Mathf.Lerp(kokV, ucV, k), kalin, yanF);
        KanatDok(kok, kuyruk, new Kesit(new Vector3(0, r * .25f * b.ovallik, onZ + fh * .08f), kokV * 1.06f, .24f, yanF), F(0, .22f), F(.5f, .17f), F(1, .09f));
        if (b.sirtYuzgeci)
            KanatDok(kok, kuyruk,
                new Kesit(new Vector3(0, r * .96f, onZ + fh * .85f), fh * .9f, .05f, yanF),
                new Kesit(new Vector3(0, taban + fh * .27f, Mathf.Lerp(onZ, tepeOn, .27f) - .1f), .4f, .05f, yanF));

        // yatay kuyruk
        float yy = tip.Kanat * (b.tKuyruk ? .17f : .18f), hv = yy * .36f;
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 kk0, kk1;
            if (b.tKuyruk) { kk0 = new Vector3(0, taban + fh, tepeOn + .3f); kk1 = new Vector3(s * yy * .92f, taban + fh + .15f, tepeOn - yy * .3f); hv = Mathf.Max(ucV * .85f, 1.6f); }
            else
            {
                float z = -h + kuyrukL * .5f + hv * .55f, yu = y.Bul(z - hv * .5f).yc + r * .15f;
                kk0 = new Vector3(s * r * .15f, yu, z); kk1 = new Vector3(s * yy, yu + yy * .1f, z - yy * Mathf.Max(.2f, tanOk));
            }
            KanatDok(kok, kanatM, new Kesit(kk0, hv, .16f, Vector3.up), new Kesit(kk1, hv * .42f, .06f, Vector3.up));
        }

        // kuyruk logosu
        {
            float k = b.tKuyruk ? .45f : .5f;
            float veter = Mathf.Lerp(kokV, ucV, k), mz = Mathf.Lerp(onZ, tepeOn, k) - veter * .5f, my = taban + fh * k;
            float boy = Mathf.Min(veter * .82f, fh * .55f);
            var resim = Logo.Doku(mk);
            foreach (float s in new[] { -1f, 1f })
            {
                var yer = new Vector3(s * .24f, my, mz);
                // hazır şekillerin kenarı saydam olduğu için daha büyük çizilir
                if (resim) Yapi.Resim(kok, yer, Quaternion.Euler(0, -s * 90, 0), resim, boy * (Logo.Dosya(mk.logoDosya) ? .85f : 1.05f));
                else Yapi.Yazi(kok, yer, Quaternion.Euler(0, -s * 90, 0), mk.kod, boy * .5f, Yapi.Hex(mk.serit));
            }
        }

        // ---------- iniş takımı ----------
        float teker = tip.Genis ? .72f : tip.Pervane ? .42f : .55f;
        float gz = z0 - cr * .8f;
        void Takim(float x, float z, int dingil, float ustY)
        {
            float alt_ = -irtifaTekerlek + teker;
            Yapi.Silindir(kok, new Vector3(x, (ustY + alt_) / 2, z), tip.Genis ? .42f : .28f, ustY - alt_, metal, Vector3.up);
            float aralik = teker * 2.15f;
            if (dingil > 1) Yapi.Kutu(kok, new Vector3(x, alt_, z), new Vector3(.22f, .22f, (dingil - 1) * aralik), metal);
            for (int i = 0; i < dingil; i++)
            {
                float zz = z + (i - (dingil - 1) / 2f) * aralik;
                foreach (float s in new[] { -1f, 1f })
                    Yapi.Silindir(kok, new Vector3(x + s * teker * .55f, alt_, zz), teker * 2, teker * .7f, lastik, Vector3.right);
            }
        }
        foreach (float s in new[] { -1f, 1f })
        {
            if (tip.Aile == "Dash 8") Takim(s * yari * oranlar[0], z0 - cr * .75f, 1, KY(yari * oranlar[0]) - mr);
            else if (b.ustKanat)
            {
                // gövde yanındaki takım yuvaları
                Donel(kok, new Vector3(s * r * .92f, -r * .7f, z0 - cr * .6f), govde, false, new Vector2(-2.4f, .08f), new Vector2(-1.2f, r * .34f), new Vector2(1f, r * .36f), new Vector2(2.2f, .08f));
                Takim(s * r * 1.15f, z0 - cr * .6f, 1, -r * .7f);
            }
            else if (b.kambur || b.ciftKat)
            {
                Takim(s * r * 1.75f, gz + 1.5f, 2, KY(r * 1.75f));
                Takim(s * r * .75f, gz - 2f, b.dingil, -r * .8f);
            }
            else Takim(s * Mathf.Max(r * 1.3f, tip.Kanat * .095f), gz, b.dingil, KY(Mathf.Max(r * 1.3f, tip.Kanat * .095f)));
        }
        float nz = h - burunL * .8f, na = -irtifaTekerlek + teker * .75f;
        Yapi.Silindir(kok, new Vector3(0, (na - r * .7f) / 2, nz), .24f, -r * .7f - na, metal, Vector3.up);
        foreach (float s in new[] { -1f, 1f }) Yapi.Silindir(kok, new Vector3(s * teker * .5f, na, nz), teker * 1.5f, teker * .55f, lastik, Vector3.right);

        // ışıklar
        Yapi.Kure(kok, new Vector3(yari, KY(yari), ZH(yari)), .35f, Yapi.Isik("#38ff6a"));
        Yapi.Kure(kok, new Vector3(-yari, KY(yari), ZH(yari)), .35f, Yapi.Isik("#ff3b30"));
        flasTop = Yapi.Kure(kok, new Vector3(0, r * b.ovallik + .12f, 0), .45f, Yapi.Isik("#ff2a2a"));
        flas = flasTop.AddComponent<Light>();
        flas.color = Color.red; flas.range = 14; flas.intensity = 0;   // yalnızca hareket halinde yanıp söner
    }

    static List<Vector3[]> Karin(float on, float arka, float rx, float ry, float yc)
    {
        var l = new List<Vector3[]>();
        float[,] p = { { 0, .35f }, { .12f, .8f }, { .35f, 1 }, { .65f, 1 }, { .88f, .8f }, { 1, .35f } };
        for (int i = 0; i < 6; i++)
        {
            var r = new Vector3[24];
            for (int j = 0; j < 24; j++) { float a = j / 24f * Mathf.PI * 2; r[j] = new Vector3(Mathf.Sin(a) * rx * p[i, 1], yc + Mathf.Cos(a) * ry * p[i, 1], Mathf.Lerp(arka, on, p[i, 0])); }
            l.Add(r);
        }
        return l;
    }

    static void Fan(Transform kok, Vector3 m, float mr, float boy, Material govde, Material metal, Material koyu, Bicim b)
    {
        bool y = b.yassiMotor;
        Donel(kok, m, govde, y, new Vector2(-boy * .22f, mr * .86f), new Vector2(0, mr * .98f), new Vector2(boy * .25f, mr), new Vector2(boy * .46f, mr * .94f));
        Donel(kok, m, metal, y, new Vector2(boy * .455f, mr * .95f), new Vector2(boy * .5f, mr * .87f));      // hava alığı dudağı
        Donel(kok, m, koyu, y, new Vector2(boy * .49f, mr * .8f), new Vector2(boy * .505f, mr * .8f));          // fan
        Donel(kok, m, metal, false, new Vector2(boy * .5f, mr * .24f), new Vector2(boy * .62f, mr * .02f));     // göbek konisi
        Donel(kok, m, metal, false, new Vector2(-boy * .38f, mr * .5f), new Vector2(-boy * .21f, mr * .68f));  // sıcak hava çıkışı
        Donel(kok, m, koyu, false, new Vector2(-boy * .52f, mr * .08f), new Vector2(-boy * .37f, mr * .4f));
        if (!b.tirtik) return;
        // testere dişli egzoz kenarı
        var a = new Ag();
        const int n = 14;
        for (int i = 0; i < n; i++)
        {
            Vector3 P(float k, float z, float rr) { float t = k / n * Mathf.PI * 2, c = Mathf.Cos(t); return m + new Vector3(Mathf.Sin(t) * rr, c * rr * (y && c < 0 ? .8f : 1), z); }
            Vector3 p0 = P(i, -boy * .21f, mr * .87f), p1 = P(i + 1, -boy * .21f, mr * .87f), p2 = P(i + .5f, -boy * .36f, mr * .8f);
            a.Ucgen(p0, p1, p2); a.Ucgen(p0, p2, p1);
        }
        a.Ciz(kok, govde);
    }

    // turboprop: motor kaportası ve altı palli pervane
    static void Pervane(Transform kok, Vector3 m, float mr, bool uzun, Material govde, Material metal, Material koyu)
    {
        Donel(kok, m, govde, false, new Vector2(uzun ? -5.4f : -3.4f, .08f), new Vector2(-2f, mr * .72f), new Vector2(.2f, mr * .95f), new Vector2(1.7f, mr * .85f), new Vector2(2.1f, mr * .55f));
        Donel(kok, m, metal, false, new Vector2(2.1f, mr * .5f), new Vector2(2.5f, mr * .34f), new Vector2(2.85f, .03f));
        for (int k = 0; k < 6; k++)
        {
            var q = Quaternion.Euler(0, 0, k * 60 + 15);
            var pal = Yapi.Kutu(kok, m + new Vector3(0, 0, 2.3f) + q * new Vector3(0, 1.15f, 0), new Vector3(.24f, 1.75f, .06f), koyu);
            pal.transform.localRotation = q * Quaternion.Euler(0, 18, 0);
            var uc = Yapi.Kutu(kok, m + new Vector3(0, 0, 2.3f) + q * new Vector3(0, 1.98f, 0), new Vector3(.2f, .18f, .07f), Yapi.Mat("#e8b923"));
            uc.transform.localRotation = pal.transform.localRotation;
        }
    }
}
