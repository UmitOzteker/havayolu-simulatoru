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
        Ayrinti(kok);
        // hangar ve kargo bölgesinin beton sahası, taksi yoluna bağlı
        foreach (float x in new[] { -375f, 385f }) Yapi.Kutu(kok, new Vector3(x, .03f, 38), new Vector3(150, .1f, 100), beton);
        Tesisler(kok, seviye, insaat);
    }

    // Her tesisin gerçek bir havalimanındaki gibi kendi yeri var: kargo ve hangar hava tarafında,
    // yakıt tankları pistin karşısında, otel ve akademi kara tarafında, CIP salonu terminalin üstünde.
    public static Vector3 TesisYeri(string kod, int seviye)
    {
        switch (kod)
        {
            case "gates": return new Vector3(seviye <= 1 ? -218 : 214, 0, 70);
            case "hangar": return new Vector3(seviye <= 1 ? 350 : 425, 0, 40);
            case "lounge": return new Vector3(-125, 18.2f, TerminalZ + 17);
            case "cargo": return new Vector3(-355, 0, 45);
            case "academy": return new Vector3(-160, 0, 162);
            case "fuel": return new Vector3(-290, 0, -140);
            case "sim": return new Vector3(-85, 0, 162);
            case "catering": return new Vector3(265, 0, 150);
            default: return new Vector3(30, 0, 170);
        }
    }

    static Vector2 TesisBoyu(string kod)
    {
        switch (kod)
        {
            case "gates": return new Vector2(32, 56);
            case "hangar": return new Vector2(62, 42);
            case "lounge": return new Vector2(56, 18);
            case "cargo": return new Vector2(80, 34);
            case "fuel": return new Vector2(60, 30);
            case "hotel": return new Vector2(46, 22);
            default: return new Vector2(48, 26);
        }
    }

    // Biten tesisler bina olarak, süren inşaatlar şantiye olarak görünür.
    static void Tesisler(Transform kok, int[] seviye, List<Insaat> insaat)
    {
        for (int i = 0; i < Tesis.Hepsi.Length; i++)
        {
            string kod = Tesis.Hepsi[i].Kod, ad = Tesis.Hepsi[i].Ad.ToUpper(Meydan.Tr);
            Insaat s = null;
            foreach (var x in insaat) if (x.tesis == i) s = x;
            int lv = seviye[i];
            // başlangıçtaki ilk terminal seviyesi ana binanın kendisi
            if (kod == "gates") lv -= 1;
            for (int n = 1; n <= lv; n++) Bina(kok, kod, ad, TesisYeri(kod, n));
            if (s != null) Santiye(kok, kod, ad, TesisYeri(kod, kod == "gates" ? s.seviye - 1 : s.seviye), s);
        }
    }

    static void Bina(Transform kok, string kod, string ad, Vector3 p)
    {
        var duvar = Yapi.Mat("#c7ced4", .3f); var cati = Yapi.Mat("#5b6b78", .4f, .3f); var koyu = Yapi.Mat("#27313a", .3f);
        var boy = TesisBoyu(kod); float tabela = 18;
        if (kod == "fuel")
        {
            Yapi.Kutu(kok, p + Vector3.up * .1f, new Vector3(70, .2f, 42), Yapi.Mat("#8d9297", .1f));
            var tank = Yapi.Mat("#eef1f3", .6f, .4f);
            for (int k = -1; k <= 1; k++)
            {
                Yapi.Silindir(kok, p + new Vector3(k * 20, 6, 0), 15, 12, tank, Vector3.up);
                Yapi.Silindir(kok, p + new Vector3(k * 20, 12.4f, 0), 15.6f, .8f, cati, Vector3.up);
            }
            Yapi.Kutu(kok, p + new Vector3(0, 1, 12), new Vector3(48, .8f, .8f), Yapi.Mat("#e8b923", .3f));
            Cit(kok, p, new Vector2(70, 42));
        }
        else if (kod == "hangar")
        {
            Yapi.Kutu(kok, p + new Vector3(0, .08f, 4), new Vector3(70, .1f, 54), Yapi.Mat("#8d9297", .1f));
            Hangar(kok, p + new Vector3(0, 0, -10)); tabela = 26;
        }
        else if (kod == "gates")
        {
            // apron üzerine uzanan yeni yolcu kanadı
            Yapi.Kutu(kok, p + new Vector3(0, 6, 0), new Vector3(boy.x, 12, boy.y), duvar);
            Yapi.Kutu(kok, p + new Vector3(0, 12.6f, 0), new Vector3(boy.x + 3, 1.2f, boy.y + 3), Yapi.Mat("#eef1f3", .5f, .1f));
            for (float z = -boy.y / 2 + 3; z < boy.y / 2 - 2; z += 5.2f)
                foreach (float x in new[] { -boy.x / 2 - .1f, boy.x / 2 + .1f }) Yapi.Kutu(kok, p + new Vector3(x, 7, z), new Vector3(.3f, 7, 4.4f), CamMat);
            Yapi.Kutu(kok, p + new Vector3(0, 7, -boy.y / 2 - .1f), new Vector3(boy.x - 4, 7, .3f), CamMat);
            ad = "YENİ KANAT"; tabela = 16;
        }
        else if (kod == "lounge")
        {
            Yapi.Kutu(kok, p + new Vector3(0, 3, 0), new Vector3(boy.x, 6, boy.y), CamMat);
            Yapi.Kutu(kok, p + new Vector3(0, 6.5f, 0), new Vector3(boy.x + 4, 1, boy.y + 4), cati);
            for (float x = -boy.x / 2; x <= boy.x / 2; x += 8) Yapi.Kutu(kok, p + new Vector3(x, 3, -boy.y / 2 - .2f), new Vector3(.4f, 6, .4f), koyu);
            tabela = 9;
        }
        else if (kod == "cargo")
        {
            Yapi.Kutu(kok, p + new Vector3(0, 7, 8), new Vector3(boy.x, 14, boy.y), duvar);
            Yapi.Kutu(kok, p + new Vector3(0, 14.5f, 8), new Vector3(boy.x + 2, 1, boy.y + 2), cati);
            for (int k = -3; k <= 3; k++) Yapi.Kutu(kok, p + new Vector3(k * 11, 3.5f, -9.2f), new Vector3(8, 7, .3f), koyu);
            string[] renk = { "#b4492f", "#2f6fb4", "#3f8f5a", "#c9a227", "#8a8f96" };
            var rnd = new System.Random(3);
            for (int k = 0; k < 14; k++)
                Yapi.Kutu(kok, p + new Vector3(-36 + (k % 7) * 11.5f, 1.4f + (k >= 7 && k % 3 == 0 ? 2.8f : 0), -22), new Vector3(8, 2.7f, 3.4f), Yapi.Mat(renk[rnd.Next(renk.Length)], .3f));
        }
        else
        {
            float h = kod == "hotel" ? 40 : kod == "catering" ? 9 : kod == "sim" ? 15 : 13;
            Yapi.Kutu(kok, p + Vector3.up * h / 2, new Vector3(boy.x, h, boy.y), kod == "hotel" ? Yapi.Mat("#d8cbb4", .2f) : duvar);
            Yapi.Kutu(kok, p + Vector3.up * (h + .6f), new Vector3(boy.x + 2, 1.2f, boy.y + 2), cati);
            for (float y = 3.5f; y < h - 2; y += 4.4f)
                for (float x = -boy.x / 2 + 4; x < boy.x / 2 - 2; x += 5.5f)
                    Yapi.Kutu(kok, p + new Vector3(x, y, -boy.y / 2 - .1f), new Vector3(3.4f, 2.2f, .2f), CamMat);
            Yapi.Kutu(kok, p + new Vector3(0, 1.8f, -boy.y / 2 - 2), new Vector3(10, .5f, 4), koyu);      // giriş saçağı
            if (kod == "sim") for (int k = -1; k <= 1; k++) Yapi.Kure(kok, p + new Vector3(k * 14, h + 2, 0), 8, Yapi.Mat("#eef1f3", .5f));
            if (kod == "catering") for (int k = 0; k < 4; k++) Arac(kok, p + new Vector3(-16 + k * 9, 0, -20), "#f4f6f8", 90);
            tabela = h + 5;
        }
        Yapi.Yazi(kok, p + new Vector3(0, tabela, -boy.y / 2), Quaternion.identity, ad, 2.6f, Color.white);
    }

    static void Cit(Transform kok, Vector3 p, Vector2 boy)
    {
        var m = Yapi.Mat("#e07b24", .2f);
        float y = p.y + 1.1f;
        for (float x = -boy.x / 2; x <= boy.x / 2; x += 4)
            foreach (float z in new[] { -boy.y / 2, boy.y / 2 }) Yapi.Kutu(kok, new Vector3(p.x + x, y, p.z + z), new Vector3(.25f, 2.2f, .25f), m);
        for (float z = -boy.y / 2; z <= boy.y / 2; z += 4)
            foreach (float x in new[] { -boy.x / 2, boy.x / 2 }) Yapi.Kutu(kok, new Vector3(p.x + x, y, p.z + z), new Vector3(.25f, 2.2f, .25f), m);
        foreach (float z in new[] { -boy.y / 2, boy.y / 2 }) Yapi.Kutu(kok, new Vector3(p.x, y + .6f, p.z + z), new Vector3(boy.x, .25f, .15f), m);
        foreach (float x in new[] { -boy.x / 2, boy.x / 2 }) Yapi.Kutu(kok, new Vector3(p.x + x, y + .6f, p.z), new Vector3(.15f, .25f, boy.y), m);
    }

    // temel, ardından çelik iskelet, en son duvarlar: ilerlemeye göre yükselir
    static void Santiye(Transform kok, string kod, string ad, Vector3 p, Insaat s)
    {
        var sari = Yapi.Mat("#e8b923", .3f); var celik = Yapi.Mat("#9a4b32", .3f, .4f); var toprak = Yapi.Mat("#7a6650", .05f);
        var beton = Yapi.Mat("#b4b2ab", .1f); var koyu = Yapi.Mat("#27313a", .3f);
        float u = Mathf.Clamp01((Sirket.S.gun - s.bas) / (float)Mathf.Max(1, s.bit - s.bas));
        var boy = TesisBoyu(kod);
        float yuk = kod == "hotel" ? 40 : kod == "lounge" ? 7 : 15;
        Yapi.Kutu(kok, p + Vector3.up * .2f, new Vector3(boy.x + 12, .2f, boy.y + 12), toprak);
        Cit(kok, p, new Vector2(boy.x + 12, boy.y + 12));
        Yapi.Kutu(kok, p + Vector3.up * .6f, new Vector3(boy.x, .8f, boy.y), beton);
        float h = Mathf.Max(2, yuk * Mathf.Clamp01(u * 1.5f));
        for (float x = -boy.x / 2; x <= boy.x / 2 + .1f; x += boy.x / 6)
            foreach (float z in new[] { -boy.y / 2, 0, boy.y / 2 }) Yapi.Kutu(kok, p + new Vector3(x, h / 2 + 1, z), new Vector3(.6f, h, .6f), celik);
        for (float y = 5; y <= h; y += 5) Yapi.Kutu(kok, p + new Vector3(0, y, 0), new Vector3(boy.x, .5f, boy.y), beton);
        float duvarH = yuk * Mathf.Clamp01((u - .4f) / .6f);
        if (duvarH > .5f) Yapi.Kutu(kok, p + new Vector3(-boy.x * .2f, duvarH / 2 + 1, 0), new Vector3(boy.x * .6f, duvarH, boy.y + .4f), Yapi.Mat("#c7ced4", .3f));
        // kule vinç
        var v = Yapi.Obj("vinc", kok, p + new Vector3(boy.x / 2 + 4, 0, boy.y / 2 - 4)).transform;
        float vh = yuk + 14;
        Yapi.Kutu(v, new Vector3(0, vh / 2, 0), new Vector3(1.4f, vh, 1.4f), sari);
        var kol = Yapi.Obj("kol", v, new Vector3(0, vh, 0)).transform;
        Yapi.Kutu(kol, new Vector3(-10, 0, 0), new Vector3(30, 1, 1), sari);
        Yapi.Kutu(kol, new Vector3(8, -.8f, 0), new Vector3(5, 2, 2), koyu);
        Yapi.Kutu(kol, new Vector3(-20, -6, 0), new Vector3(.15f, 12, .15f), koyu);
        Yapi.Kutu(kol, new Vector3(-20, -12, 0), new Vector3(5, .8f, 2), celik);
        kol.gameObject.AddComponent<Donen>();
        // iş makineleri ve malzeme
        if (p.y < 1)
        {
            var e = p + new Vector3(-boy.x / 2 - 2, 0, -boy.y / 2 - 1);
            Yapi.Kutu(kok, e + Vector3.up * .8f, new Vector3(5, 1.2f, 3), koyu);
            Yapi.Kutu(kok, e + new Vector3(-.8f, 2.3f, 0), new Vector3(2.4f, 2, 2.4f), sari);
            var bom = Yapi.Kutu(kok, e + new Vector3(2.8f, 3, 0), new Vector3(5.5f, .6f, .6f), sari);
            bom.transform.localRotation = Quaternion.Euler(0, 0, -28);
            Yapi.Kure(kok, e + new Vector3(8, .8f, 3), 4.5f, toprak);
            for (int k = 0; k < 5; k++) Yapi.Kutu(kok, p + new Vector3(-6 + k * 3.2f, .9f, -boy.y / 2 - 4), new Vector3(2.4f, 1.2f, 2.4f), beton);
        }
        Yapi.Yazi(kok, p + new Vector3(0, yuk + 18, -boy.y / 2), Quaternion.identity, ad + "  İNŞAAT %" + Mathf.RoundToInt(u * 100), 2.4f, new Color(1f, .8f, .3f));
    }

    // basit kutu araç
    static GameObject Arac(Transform kok, Vector3 p, string renk, float yon)
    {
        var a = Yapi.Obj("arac", kok, p);
        a.transform.localRotation = Quaternion.Euler(0, yon, 0);
        Yapi.Kutu(a.transform, new Vector3(0, .9f, 0), new Vector3(2, 1, 4.4f), Yapi.Mat(renk, .6f, .2f));
        Yapi.Kutu(a.transform, new Vector3(0, 1.8f, -.3f), new Vector3(1.8f, .8f, 2.2f), Yapi.Mat("#27455c", .85f, .4f));
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1.4f, 1.4f }) Yapi.Silindir(a.transform, new Vector3(x, .4f, z), .8f, .35f, Yapi.Mat("#17191c", .1f), Vector3.right);
        return a;
    }

    // terminalin cephe ayrıntıları, kara tarafı yolu, otopark ve yer hizmeti araçları
    static void Ayrinti(Transform kok)
    {
        var celik = Yapi.Mat("#eef1f3", .5f, .2f); var koyu = Yapi.Mat("#3b4752", .4f, .2f); var beton = Yapi.Mat("#8d9297", .1f);
        var asfalt = Yapi.Mat("#33363b", .15f); var beyaz = Yapi.Mat("#e9ecee", .1f);
        float w = KapiSayisi * KapiAralik + 30, on = TerminalZ + 4, arka = on + 28;
        // cephe: kat çizgisi, cam doğramaları, saçak ve kolonlar
        foreach (float y in new[] { 3.4f, 6.8f, 10.2f, 13.6f }) Yapi.Kutu(kok, new Vector3(0, y, on - .35f), new Vector3(w - 4, .18f, .2f), koyu);
        Yapi.Kutu(kok, new Vector3(0, 15.4f, on - 2.4f), new Vector3(w + 4, .5f, 5), celik);
        for (float x = -w / 2; x <= w / 2; x += 26) Yapi.Silindir(kok, new Vector3(x, 8, on - 4.4f), .7f, 15, celik, Vector3.up);
        // çatı: ışıklıklar ve klima üniteleri
        for (float x = -w / 2 + 20; x < w / 2 - 10; x += 26)
        {
            Yapi.Kutu(kok, new Vector3(x, 18.6f, on + 20), new Vector3(9, .7f, 4), CamMat);
            Yapi.Kutu(kok, new Vector3(x + 12, 18.9f, on + 24), new Vector3(4, 1.6f, 3), beton);
        }
        // kara tarafı: giriş saçağı, kaldırım, yol
        for (float x = -w / 2 + 3; x < w / 2 - 2; x += 5.2f) Yapi.Kutu(kok, new Vector3(x, 8.5f, arka + .15f), new Vector3(4.4f, 9, .3f), CamMat);
        Yapi.Kutu(kok, new Vector3(0, 6, arka + 4), new Vector3(w * .7f, .5f, 8), koyu);
        for (float x = -w * .34f; x <= w * .34f; x += 22) Yapi.Silindir(kok, new Vector3(x, 3, arka + 7.4f), .5f, 6, celik, Vector3.up);
        Yapi.Yazi(kok, new Vector3(-60, 8, arka + 8.2f), Quaternion.Euler(0, 180, 0), "GİDEN YOLCU", 2.4f, Color.white);
        Yapi.Yazi(kok, new Vector3(60, 8, arka + 8.2f), Quaternion.Euler(0, 180, 0), "GELEN YOLCU", 2.4f, Color.white);
        Yapi.Kutu(kok, new Vector3(0, .15f, arka + 5), new Vector3(w, .3f, 9), beton);
        float yol = arka + 17;
        Yapi.Kutu(kok, new Vector3(0, .12f, yol), new Vector3(1100, .1f, 14), asfalt);
        for (float x = -540; x < 540; x += 12) Yapi.Kutu(kok, new Vector3(x, .2f, yol), new Vector3(5, .05f, .35f), beyaz);
        string[] renk = { "#f4f6f8", "#c43b32", "#2f6fb4", "#e8b923", "#3a3f45", "#8a8f96" };
        for (int i = 0; i < 14; i++)
        {
            bool doguya = i % 2 == 0;
            var a = Arac(kok, new Vector3(-520 + i * 76 + (i % 3) * 11, 0, yol + (doguya ? -3.4f : 3.4f)), i % 5 == 0 ? "#e8b923" : renk[i % renk.Length], doguya ? 90 : -90);
            a.AddComponent<Gezen>().hiz = (doguya ? 1 : -1) * (14 + i % 4 * 3);
        }
        // otopark
        var rnd = new System.Random(11);
        Yapi.Kutu(kok, new Vector3(150, .12f, 158), new Vector3(120, .1f, 50), asfalt);
        for (int sira = 0; sira < 4; sira++)
            for (int k = 0; k < 24; k++)
            {
                Yapi.Kutu(kok, new Vector3(93 + k * 5, .2f, 140 + sira * 12), new Vector3(.2f, .05f, 7), beyaz);
                if (rnd.NextDouble() < .62) Arac(kok, new Vector3(95.5f + k * 5, 0, 140 + sira * 12), renk[rnd.Next(renk.Length)], 0);
            }
        Yapi.Yazi(kok, new Vector3(150, 7, 133), Quaternion.identity, "OTOPARK", 2.6f, Color.white);
        // apron: bagaj trenleri, yakıt tankeri, merdivenler
        for (int i = 0; i < KapiSayisi; i++)
        {
            float x = KapiX(i) + 21;
            Arac(kok, new Vector3(x, 0, 55), "#e8b923", 0);
            for (int k = 1; k <= 3; k++)
            {
                Yapi.Kutu(kok, new Vector3(x, .9f, 55 - k * 3.6f), new Vector3(1.8f, .3f, 2.8f), koyu);
                Yapi.Kutu(kok, new Vector3(x, 1.5f, 55 - k * 3.6f), new Vector3(1.5f, 1, 2.2f), Yapi.Mat(renk[(i + k) % renk.Length], .2f));
            }
            if (i % 3 == 1)
            {
                Arac(kok, new Vector3(x - 1, 0, 24), "#f4f6f8", 0);
                Yapi.Silindir(kok, new Vector3(x - 1, 2.6f, 22.8f), 2.2f, 4.4f, celik, Vector3.forward);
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
            if (Mathf.Abs(p.x) < 470 && p.z > -180 && p.z < 210) continue;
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

// yoldaki araçlar bir uçtan girip diğerinden çıkar
public class Gezen : MonoBehaviour
{
    public float hiz;
    void Update()
    {
        var p = transform.localPosition; p.x += hiz * Time.deltaTime;
        if (p.x > 540) p.x = -540; else if (p.x < -540) p.x = 540;
        transform.localPosition = p;
    }
}

// vinç kolu sallanır
public class Donen : MonoBehaviour
{
    void Update() { transform.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * .25f) * 55, 0); }
}
