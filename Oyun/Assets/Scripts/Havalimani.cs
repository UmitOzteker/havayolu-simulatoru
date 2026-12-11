using System.Collections.Generic;
using UnityEngine;

// Pist, taksi yolu, apron, terminal, körükler, kule, hangar, şehir.
public static class Havalimani
{
    public const int KapiSayisi = 7;
    public const float KapiAralik = 52f, PistZ = -70f, TaksiZ = -8f, ParkZ = 34f, TerminalZ = 64f;
    public static float KapiX(int i) => (i - (KapiSayisi - 1) / 2f) * KapiAralik;

    public static readonly List<Light> GeceIsiklari = new List<Light>();
    public static Material CamMat, SehirMat, PistLambaMat;

    public static void Kur(Transform kok, string ad, int[] seviye, List<Insaat> insaat)
    {
        var cim = Yapi.Mat("#4f6b3a", .05f);
        var asfalt = Yapi.Mat("#33363b", .15f);
        var beton = Yapi.Mat("#8d9297", .1f);
        var beyaz = Yapi.Mat("#e9ecee", .1f);
        var sari = Yapi.Mat("#e8b923", .1f);

        Yapi.Kutu(kok, new Vector3(0, -1, 0), new Vector3(3000, 2, 3000), cim);
        Yapi.Kutu(kok, new Vector3(0, .02f, 27), new Vector3(460, .1f, 82), beton);       // apron
        Yapi.Kutu(kok, new Vector3(0, .04f, PistZ), new Vector3(760, .1f, 34), asfalt);   // pist
        Yapi.Kutu(kok, new Vector3(0, .06f, TaksiZ), new Vector3(640, .1f, 11), asfalt);  // taksi yolu
        foreach (float x in new[] { -250f, 270f })
            Yapi.Kutu(kok, new Vector3(x, .07f, (PistZ + TaksiZ) / 2), new Vector3(11, .1f, TaksiZ - PistZ), asfalt);

        for (float x = -330; x <= 330; x += 30) Yapi.Kutu(kok, new Vector3(x, .1f, PistZ), new Vector3(16, .05f, .9f), beyaz);
        foreach (float z in new[] { -15.5f, 15.5f }) Yapi.Kutu(kok, new Vector3(0, .1f, PistZ + z), new Vector3(740, .05f, .6f), beyaz);
        foreach (float x in new[] { -362f, 362f })
            for (int k = -5; k <= 5; k++) if (k != 0) Yapi.Kutu(kok, new Vector3(x, .1f, PistZ + k * 2.6f), new Vector3(22, .05f, 1.2f), beyaz);
        Yapi.Yazi(kok, new Vector3(325, .2f, PistZ), Quaternion.Euler(90, -90, 0), "27", 14, Color.white);
        Yapi.Yazi(kok, new Vector3(-325, .2f, PistZ), Quaternion.Euler(90, 90, 0), "09", 14, Color.white);
        Yapi.Kutu(kok, new Vector3(0, .13f, TaksiZ), new Vector3(630, .04f, .45f), sari);

        PistLambaMat = Yapi.Isik("#ffd9a0");
        for (float x = -375; x <= 375; x += 22)
            foreach (float z in new[] { -18.5f, 18.5f }) Yapi.Kure(kok, new Vector3(x, .5f, PistZ + z), .8f, PistLambaMat);
        var mavi = Yapi.Isik("#3f8cff");
        for (float x = -310; x <= 310; x += 20)
            foreach (float z in new[] { -6.5f, 6.5f }) Yapi.Kure(kok, new Vector3(x, .35f, TaksiZ + z), .5f, mavi);

        Terminal(kok, ad);
        for (int i = 0; i < KapiSayisi; i++) Kapi(kok, i, sari);
        Kule(kok, new Vector3(-250, 0, 70));
        Hangar(kok, new Vector3(260, 0, 62));
        Cevre(kok);
        Tesisler(kok, seviye, insaat);
    }

    // Biten tesisler bina olarak, süren inşaatlar vinç ve yarım yapı olarak görünür.
    static void Tesisler(Transform kok, int[] seviye, List<Insaat> insaat)
    {
        var duvar = Yapi.Mat("#c7ced4", .3f); var cati = Yapi.Mat("#5b6b78", .4f, .3f); var sari = Yapi.Mat("#e8b923", .3f);
        var iskele = Yapi.Mat("#8a6d3b", .1f); var toprak = Yapi.Mat("#7a6650", .05f);
        for (int i = 0; i < Tesis.Hepsi.Length; i++)
        {
            var yer = new Vector3(-240 + i * 60, 0, 185);
            Insaat s = null;
            foreach (var x in insaat) if (x.tesis == i) s = x;
            int lv = seviye[i];
            if (lv == 0 && s == null) continue;
            float yuk = i == 8 ? 34 : i == 0 ? 14 : 12;
            if (lv > 0)
            {
                float h = yuk + (lv - 1) * 7;
                if (Tesis.Hepsi[i].Kod == "fuel")
                    for (int k = -1; k <= 1; k++) Yapi.Silindir(kok, yer + new Vector3(k * 14, 6, 0), 12, 12, Yapi.Mat("#eef1f3", .6f, .4f), Vector3.up);
                else
                {
                    Yapi.Kutu(kok, yer + Vector3.up * h / 2, new Vector3(42, h, 22), duvar);
                    Yapi.Kutu(kok, yer + Vector3.up * (h + .6f), new Vector3(44, 1.2f, 24), cati);
                    for (float y = 3.5f; y < h - 2; y += 5) Yapi.Kutu(kok, yer + new Vector3(0, y, -11.2f), new Vector3(36, 2, .2f), CamMat);
                }
                Yapi.Yazi(kok, yer + new Vector3(0, h + 4, -11), Quaternion.identity, Tesis.Hepsi[i].Ad.ToUpper(Meydan.Tr), 2.6f, Color.white);
            }
            if (s != null)
            {
                float u = Mathf.Clamp01((Sirket.S.gun - s.bas) / (float)Mathf.Max(1, s.bit - s.bas));
                var o = yer + new Vector3(0, 0, lv > 0 ? 36 : 0);
                Yapi.Kutu(kok, o + Vector3.up * .15f, new Vector3(46, .2f, 24), toprak);
                float h = 2 + u * yuk;
                Yapi.Kutu(kok, o + Vector3.up * h / 2, new Vector3(34, h, 16), duvar);
                for (float x = -18; x <= 18; x += 6) Yapi.Kutu(kok, o + new Vector3(x, (h + 2) / 2, -9), new Vector3(.3f, h + 2, .3f), iskele);
                for (float y = 3; y < h + 2; y += 3) Yapi.Kutu(kok, o + new Vector3(0, y, -9), new Vector3(36, .25f, 1.2f), iskele);
                var v = Yapi.Obj("vinc", kok, o + new Vector3(22, 0, 6)).transform;
                Yapi.Kutu(v, new Vector3(0, 16, 0), new Vector3(1.4f, 32, 1.4f), sari);
                var kol = Yapi.Obj("kol", v, new Vector3(0, 32, 0)).transform;
                Yapi.Kutu(kol, new Vector3(-10, 0, 0), new Vector3(30, 1, 1), sari);
                Yapi.Kutu(kol, new Vector3(-20, -6, 0), new Vector3(.15f, 12, .15f), cati);
                Yapi.Kutu(kol, new Vector3(-20, -12, 0), new Vector3(3, 1.2f, 2), iskele);
                kol.gameObject.AddComponent<Donen>();
                Yapi.Yazi(kok, o + new Vector3(0, h + 6, -9), Quaternion.identity, Tesis.Hepsi[i].Ad.ToUpper(Meydan.Tr) + "  İNŞAAT %" + Mathf.RoundToInt(u * 100), 2.4f, new Color(1f, .8f, .3f));
            }
        }
    }

    static void Terminal(Transform kok, string ad)
    {
        var duvar = Yapi.Mat("#d9dde1", .3f);
        var koyu = Yapi.Mat("#3b4752", .4f, .2f);
        CamMat = Yapi.Isik("#ffd38a");
        CamMat.color = Yapi.Hex("#4f7f9e");
        CamMat.SetColor("_EmissionColor", Color.black);
        float w = KapiSayisi * KapiAralik + 30;
        float on = TerminalZ + 4;
        Yapi.Kutu(kok, new Vector3(0, 8, on + 14), new Vector3(w, 16, 28), duvar);
        for (float x = -w / 2 + 3; x < w / 2 - 2; x += 5.2f)
            Yapi.Kutu(kok, new Vector3(x, 8.5f, on - .15f), new Vector3(4.4f, 10, .3f), CamMat);
        // dalgalı çatı
        for (float x = -w / 2; x < w / 2; x += 13)
        {
            var r = Yapi.Kutu(kok, new Vector3(x + 6.5f, 17.4f, on + 12), new Vector3(13.4f, .9f, 36), Yapi.Mat("#eef1f3", .5f, .1f));
            r.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(x * .1f) * 4f);
        }
        Yapi.Kutu(kok, new Vector3(0, 19.6f, on - 3), new Vector3(96, 4.6f, .6f), koyu);
        Yapi.Yazi(kok, new Vector3(0, 19.6f, on - 3.4f), Quaternion.identity, (ad + " HAVALİMANI").ToUpper(Meydan.Tr), Mathf.Min(3.4f, 130f / (ad.Length + 11)), Color.white);
    }

    static void Kapi(Transform kok, int i, Material sari)
    {
        float x = KapiX(i);
        Yapi.Kutu(kok, new Vector3(x, .13f, 26), new Vector3(.4f, .04f, 62), sari);
        Yapi.Kutu(kok, new Vector3(x, .14f, ParkZ + 14), new Vector3(7, .04f, .5f), sari);

        // körük: üstü açık, yolcular görünür
        Vector3 a = new Vector3(x - 13, 3.2f, TerminalZ + 4), b = new Vector3(x - 3.6f, 3.2f, ParkZ + 10);
        var k = Yapi.Obj("koruk", kok, (a + b) / 2);
        k.transform.rotation = Quaternion.LookRotation(b - a);
        float len = Vector3.Distance(a, b);
        var zemin = Yapi.Mat("#9aa3ab", .3f, .2f);
        var yan = Yapi.Mat("#5b6b78", .4f, .3f);
        Yapi.Kutu(k.transform, Vector3.zero, new Vector3(2.8f, .35f, len), zemin);
        foreach (float s in new[] { -1.45f, 1.45f })
        {
            Yapi.Kutu(k.transform, new Vector3(s, .6f, 0), new Vector3(.18f, .9f, len), yan);
            Yapi.Kutu(k.transform, new Vector3(s, 2.5f, 0), new Vector3(.16f, .16f, len), yan);
            for (float z = -len / 2; z <= len / 2; z += 3.4f) Yapi.Kutu(k.transform, new Vector3(s, 1.4f, z), new Vector3(.12f, 2.2f, .12f), yan);
        }
        Yapi.Silindir(kok, new Vector3(b.x - .9f, 1.5f, b.z + 1), .9f, 3f, yan, Vector3.up);
        Yapi.Kutu(kok, new Vector3(a.x, 11.8f, TerminalZ + 3.6f), new Vector3(6, 3, .4f), Yapi.Mat("#17222c", .4f));
        Yapi.Yazi(kok, new Vector3(a.x, 11.8f, TerminalZ + 3.3f), Quaternion.identity, "A" + (i + 1), 2.2f, Yapi.Hex("#ffd24a"));
    }

    static void Kule(Transform kok, Vector3 p)
    {
        var g = Yapi.Mat("#cfd4d8", .3f);
        Yapi.Silindir(kok, p + Vector3.up * 22, 7, 44, g, Vector3.up);
        Yapi.Silindir(kok, p + Vector3.up * 47, 15, 6, Yapi.Mat("#27455c", .85f, .4f), Vector3.up);
        Yapi.Silindir(kok, p + Vector3.up * 51, 16, 1.6f, g, Vector3.up);
        Yapi.Silindir(kok, p + Vector3.up * 56, .6f, 9, g, Vector3.up);
        Yapi.Kure(kok, p + Vector3.up * 61, 1.4f, Yapi.Isik("#ff3b30"));
    }

    static void Hangar(Transform kok, Vector3 p)
    {
        var m = Yapi.Mat("#aab4bc", .45f, .5f);
        var ic = Yapi.Mat("#1d262e", .2f);
        Yapi.Kutu(kok, p + new Vector3(-29, 10, 14), new Vector3(2, 20, 40), m);
        Yapi.Kutu(kok, p + new Vector3(29, 10, 14), new Vector3(2, 20, 40), m);
        Yapi.Kutu(kok, p + new Vector3(0, 10, 33), new Vector3(60, 20, 2), m);
        Yapi.Kutu(kok, p + new Vector3(0, 21, 14), new Vector3(62, 2.4f, 42), m);
        Yapi.Kutu(kok, p + new Vector3(0, .2f, 14), new Vector3(56, .1f, 38), ic);
    }

    static void Cevre(Transform kok)
    {
        var rnd = new System.Random(7);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        var govde = Yapi.Mat("#5a3d28", .05f);
        var yaprak = new[] { Yapi.Mat("#2f5a2c", .05f), Yapi.Mat("#3b6b33", .05f), Yapi.Mat("#46753a", .05f) };
        for (int i = 0; i < 320; i++)
        {
            Vector3 p = new Vector3(R(-600, 600), 0, R(-420, 420));
            if (Mathf.Abs(p.x) < 420 && p.z > -110 && p.z < 130) continue;
            float s = R(2.5f, 5f);
            Yapi.Silindir(kok, p + Vector3.up * s * .4f, s * .18f, s * .8f, govde, Vector3.up);
            Yapi.Kure(kok, p + Vector3.up * s * 1.2f, s * 1.3f, yaprak[rnd.Next(3)]);
        }
        SehirMat = Yapi.Isik("#ffcf7a");
        SehirMat.color = Yapi.Hex("#7d8791");
        SehirMat.SetColor("_EmissionColor", Color.black);
        var koyu = Yapi.Mat("#656f79", .35f);
        for (int i = 0; i < 150; i++)
        {
            Vector3 p = new Vector3(R(-700, 700), 0, R(240, 560));
            float h = R(12, 70), w = R(12, 24);
            Yapi.Kutu(kok, p + Vector3.up * h / 2, new Vector3(w, h, w), koyu);
            for (float y = 4; y < h - 3; y += 6)
                Yapi.Kutu(kok, p + new Vector3(0, y, -w / 2 - .1f), new Vector3(w * .8f, 2f, .2f), SehirMat);
        }
    }
}

// vinç kolu sallanır
public class Donen : MonoBehaviour
{
    void Update() { transform.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * .25f) * 55, 0); }
}
