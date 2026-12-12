using System.Collections.Generic;
using UnityEngine;

// Pist, taksi yolu, apron, terminal, körükler, kule, hangar, şehir.
public static class Havalimani
{
    public static int GateSeviye = 1;
    public static int KapiSayisi => 7 + 2 * (Mathf.Clamp(GateSeviye, 1, 3) - 1);     // terminal kanadı başına iki kapı
    public const float KapiAralik = 52f, TaksiZ = -8f, ParkZ = 34f, TerminalZ = 64f;
    public static int PistSayisi = 1;
    public static int UyduKapi, Uydu2Kapi;         // uydu terminaldeki (0, 4, 8) ve ikinci iskeledeki kapı sayısı
    public static int ToplamKapi => KapiSayisi + UyduKapi + Uydu2Kapi;
    public const float UyduParkZ = -48f, UyduIskeleZ = -82f, Uydu2Dz = -172f;
    public static float PistZ => Uydu2Kapi > 0 ? -150f + Uydu2Dz : UyduKapi > 0 ? -150f : -70f;     // iskeleler büyüdükçe pistler uzağa kayar
    public static bool Uydude(int kapi) => kapi >= KapiSayisi;
    public static bool Uydu2de(int kapi) => kapi >= KapiSayisi + UyduKapi;
    public static string KapiAdi(int i) => i < KapiSayisi ? "A" + (i + 1) : i < KapiSayisi + UyduKapi ? "B" + (i - KapiSayisi + 1) : "C" + (i - KapiSayisi - UyduKapi + 1);
    public static List<string> SponsorAdlari = new List<string>();
    public static int Asama;                       // terminalin gelişme aşaması (0-3)
    static int Kacinci(string kod) => System.Array.FindIndex(Tesis.Hepsi, t => t.Kod == kod);
    // tesis geliştirdikçe ana bina büyür (baştaki terminal seviyesi sayılmaz)
    public static int AsamaBul(int[] seviye)
    {
        int puan = -1;
        foreach (var x in seviye) puan += x;
        return puan >= 7 ? 3 : puan >= 4 ? 2 : puan >= 2 ? 1 : 0;
    }
    public static float PistKonum(int i) => PistZ - 75f * i;
    public static float KapiX(int i) => i < KapiSayisi ? (i - (KapiSayisi - 1) / 2f) * KapiAralik : i < KapiSayisi + UyduKapi ? (i - KapiSayisi - (UyduKapi - 1) / 2f) * KapiAralik : (i - KapiSayisi - UyduKapi - (Uydu2Kapi - 1) / 2f) * KapiAralik;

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
        Yapi.Kutu(kok, new Vector3(0, .02f, 27), new Vector3(KapiSayisi * KapiAralik + 110, .1f, 82), beton);       // apron
        PistSayisi = Mathf.Clamp(1 + seviye[Kacinci("pist")], 1, 5);
        Asama = AsamaBul(seviye);
        GateSeviye = seviye[Kacinci("gates")];
        UyduKapi = 4 * Mathf.Clamp(seviye[Kacinci("uydu")], 0, 2);
        Uydu2Kapi = UyduKapi > 0 ? 4 * Mathf.Clamp(seviye[Kacinci("uydu2")], 0, 2) : 0;
        float enAlt = PistKonum(PistSayisi - 1);
        Yapi.Kutu(kok, new Vector3(0, .06f, TaksiZ), new Vector3(Mathf.Max(800, KapiSayisi * KapiAralik + 200), .1f, 11), asfalt);  // taksi yolu
        foreach (float x in new[] { -250f, 270f })
            Yapi.Kutu(kok, new Vector3(x, .07f, (enAlt + TaksiZ) / 2), new Vector3(11, .1f, TaksiZ - enAlt), asfalt);
        Yapi.Kutu(kok, new Vector3(0, .13f, TaksiZ), new Vector3(Mathf.Max(790, KapiSayisi * KapiAralik + 190), .04f, .45f), sari);
        if (Uydu2Kapi > 0)
        {
            Yapi.Kutu(kok, new Vector3(0, .06f, TaksiZ + Uydu2Dz), new Vector3(800, .1f, 11), asfalt);                       // ikinci taksi yolu
            Yapi.Kutu(kok, new Vector3(0, .13f, TaksiZ + Uydu2Dz), new Vector3(790, .04f, .45f), sari);
        }

        PistLambaMat = Yapi.Isik("#ffd9a0");
        for (int n = 0; n < PistSayisi; n++)
        {
            float pz = PistKonum(n);
            Yapi.Kutu(kok, new Vector3(0, .04f, pz), new Vector3(760, .1f, 34), asfalt);
            for (float x = -330; x <= 330; x += 30) Yapi.Kutu(kok, new Vector3(x, .1f, pz), new Vector3(16, .05f, .9f), beyaz);
            foreach (float z in new[] { -15.5f, 15.5f }) Yapi.Kutu(kok, new Vector3(0, .1f, pz + z), new Vector3(740, .05f, .6f), beyaz);
            foreach (float x in new[] { -362f, 362f })
                for (int k = -5; k <= 5; k++) if (k != 0) Yapi.Kutu(kok, new Vector3(x, .1f, pz + k * 2.6f), new Vector3(22, .05f, 1.2f), beyaz);
            Yapi.Yazi(kok, new Vector3(325, .2f, pz), Quaternion.Euler(90, -90, 0), "27", 14, Color.white);
            Yapi.Yazi(kok, new Vector3(-325, .2f, pz), Quaternion.Euler(90, 90, 0), "09", 14, Color.white);
            Yapi.Yazi(kok, new Vector3(285, .2f, pz), Quaternion.Euler(90, -90, 0), (n + 1).ToString(), 10, Yapi.Hex("#ffd24a"));
            for (float x = 380; x <= 560; x += 15)                                   // yaklaşma ışıkları
                foreach (float yon in new[] { -1f, 1f }) Yapi.Kure(kok, new Vector3(yon * x, .4f, pz), .6f, PistLambaMat);
            for (float x = -375; x <= 375; x += 22)
                foreach (float z in new[] { -18.5f, 18.5f }) Yapi.Kure(kok, new Vector3(x, .5f, pz + z), .8f, PistLambaMat);
        }
        var mavi = Yapi.Isik("#3f8cff");
        for (float x = -(int)(KapiSayisi * 26 / 20) * 20 - 160; x <= (int)(KapiSayisi * 26 / 20) * 20 + 160; x += 20)
            foreach (float z in new[] { -6.5f, 6.5f }) { Yapi.Kure(kok, new Vector3(x, .35f, TaksiZ + z), .5f, mavi); if (Uydu2Kapi > 0) Yapi.Kure(kok, new Vector3(x, .35f, TaksiZ + Uydu2Dz + z), .5f, mavi); }

        Terminal(kok, ad);
        for (int i = 0; i < KapiSayisi; i++) Kapi(kok, i, sari);
        if (UyduKapi > 0) Uydu(kok, sari, 0, UyduKapi, KapiSayisi, "B", "UYDU TERMİNAL", "TÜNEL ▸ ANA TERMİNAL");
        if (Uydu2Kapi > 0) Uydu(kok, sari, Uydu2Dz, Uydu2Kapi, KapiSayisi + UyduKapi, "C", "UYDU TERMİNAL 2", "TÜNEL ▸ UYDU 1");
        Tabelalar(kok);
        Kule(kok, new Vector3(215, 0, 190));
        Hangar(kok, new Vector3(318, 0, 105));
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
            case "gates": return new Vector3(((7 + 2 * seviye) * KapiAralik + 30) / 2 - 26, 0, 82);   // yeni kanat terminalin sağ ucunda yükselir
            case "hangar": return new Vector3(seviye <= 1 ? 350 : 425, 0, 40);
            case "lounge": return new Vector3(-125, Asama == 0 ? 10.8f : 19, TerminalZ + 17);
            case "uydu": return new Vector3(0, 0, -94);
            case "uydu2": return new Vector3(0, 0, -94 + Uydu2Dz);
            case "heli": return new Vector3(-345 + (seviye - 1) * 40, 0, 88);
            case "cargo": return new Vector3(-355, 0, 45);
            case "academy": return new Vector3(-160, 0, 162);
            case "fuel": return new Vector3(-330, 0, 158);
            case "pist": return new Vector3(0, 0, PistKonum(seviye));
            case "sim": return new Vector3(-85, 0, 162);
            case "catering": return new Vector3(265, 0, 150);
            default: return new Vector3(30, 0, 170);
        }
    }

    static Vector2 TesisBoyu(string kod)
    {
        switch (kod)
        {
            case "gates": return new Vector2(50, 30);
            case "uydu": return new Vector2(220, 24);
            case "uydu2": return new Vector2(220, 24);
            case "hangar": return new Vector2(62, 42);
            case "lounge": return new Vector2(56, 18);
            case "cargo": return new Vector2(80, 34);
            case "fuel": return new Vector2(60, 30);
            case "hotel": return new Vector2(46, 22);
            case "heli": return new Vector2(30, 22);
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
            if (kod == "pist") { if (s != null) PistSantiyesi(kok, s); continue; }
            for (int n = 1; n <= lv && kod != "gates" && kod != "uydu" && kod != "uydu2" && (kod != "cargo" || n == 1); n++) Bina(kok, kod, ad, TesisYeri(kod, n));
            if (kod == "cargo" && lv > 0) KargoApron(kok, lv);     // kapı kanatları terminal modelinin parçası
            if (s != null) Santiye(kok, kod, ad, TesisYeri(kod, kod == "gates" ? s.seviye - 1 : s.seviye), s);
        }
    }

    // pist inşaatı: toprak şerit, ilerledikçe asfalt serilir
    static void PistSantiyesi(Transform kok, Insaat s)
    {
        float u = Mathf.Clamp01((Sirket.S.gun - s.bas) / (float)Mathf.Max(1, s.bit - s.bas));
        float pz = PistKonum(s.seviye);
        Yapi.Kutu(kok, new Vector3(0, .03f, pz), new Vector3(760, .1f, 36), Yapi.Mat("#7a6650", .05f));
        float uzun = 760 * u;
        if (uzun > 1) Yapi.Kutu(kok, new Vector3(-380 + uzun / 2, .09f, pz), new Vector3(uzun, .1f, 32), Yapi.Mat("#33363b", .15f));
        float x = -380 + uzun;
        var sari = Yapi.Mat("#e8b923", .3f); var koyu = Yapi.Mat("#27313a", .3f);
        Yapi.Kutu(kok, new Vector3(x + 5, 1.8f, pz), new Vector3(6, 2.4f, 8), sari);        // finişer
        Yapi.Silindir(kok, new Vector3(x - 4, 1.4f, pz - 7), 2.8f, 6, koyu, Vector3.forward);   // silindir
        for (int k = 0; k < 6; k++) HazirArac(kok, k % 2 == 0 ? "temizlik" : "bagaj", new Vector3(Mathf.Repeat(x + 60 + k * 70, 720) - 360, 0, pz + (k % 2 == 0 ? 12 : -12)), 90);
        for (float cx = -380; cx <= 380; cx += 20) Yapi.Kutu(kok, new Vector3(cx, .8f, pz + 20), new Vector3(1, 1.6f, 1), Yapi.Mat("#e07b24", .3f));
        Yapi.Yazi(kok, new Vector3(0, 14, pz), Quaternion.identity, "PİST " + (s.seviye + 1) + " İNŞAATI %" + Mathf.RoundToInt(u * 100), 4, new Color(1f, .8f, .3f));
    }

    // kargo terminalinin batısında kargo uçaklarının beklediği apron (seviye başına bir uçak)
    static void KargoApron(Transform kok, int lv)
    {
        Yapi.Kutu(kok, new Vector3(-500, .03f, 26), new Vector3(120, .1f, 110), Yapi.Mat("#8d9297", .1f));
        Yapi.Yazi(kok, new Vector3(-500, .2f, -22), Quaternion.Euler(90, 0, 0), "KARGO APRONU", 5, new Color(1f, .8f, .3f));
        string[] kod = { "B76F", "A33F" }, marka = { "FedEx", "UPS" }; float[] x = { -525, -462 };
        for (int i = 0; i < Mathf.Min(lv, 2); i++)
        {
            var u = Ucak.Olustur(kok, Tip.Bul[kod[i]], 0, Markalar.Boya(marka[i]), "KA" + i);
            Ucak.hepsi.Remove(u); u.enabled = false;
            u.transform.localScale = Vector3.one;
            u.transform.localPosition = new Vector3(x[i], 0, 18);
            u.transform.localRotation = Quaternion.identity;
            HazirArac(kok, "tanker", new Vector3(x[i] + 14, 0, 40), 90);
        }
    }

    static void Bina(Transform kok, string kod, string ad, Vector3 p)
    {
        var duvar = Yapi.Mat("#c7ced4", .3f); var cati = Yapi.Mat("#5b6b78", .4f, .3f); var koyu = Yapi.Mat("#27313a", .3f);
        var boy = TesisBoyu(kod); float tabela = 18;
        if (kod == "heli")
        {
            Yapi.Kutu(kok, p + new Vector3(0, .08f, 4), new Vector3(30, .1f, 22), Yapi.Mat("#8d9297", .1f));
            var h = Model(kok, "hangar", p); h.localScale = Vector3.one * .42f;
            return;
        }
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

    // Blender modeli araç; boyası verilen renkte
    static GameObject Arac(Transform kok, Vector3 p, string renk, float yon)
    {
        var a = Yapi.Obj("arac", kok, p);
        a.transform.localRotation = Quaternion.Euler(0, yon, 0);
        var boya = Yapi.Mat(renk, .6f, .2f);
        ModelDosyasi.Ekle(a.transform, "araba", m => m == "Boya" ? boya : null);
        return a;
    }

    static void HazirArac(Transform kok, string model, Vector3 p, float yon)
    {
        var a = Yapi.Obj(model, kok, p);
        a.transform.localRotation = Quaternion.Euler(0, yon, 0);
        ModelDosyasi.Ekle(a.transform, model);
    }

    // terminalin cephe ayrıntıları, kara tarafı yolu, otopark ve yer hizmeti araçları
    static void Ayrinti(Transform kok)
    {
        var celik = Yapi.Mat("#eef1f3", .5f, .2f); var koyu = Yapi.Mat("#3b4752", .4f, .2f); var beton = Yapi.Mat("#8d9297", .1f);
        var asfalt = Yapi.Mat("#33363b", .15f); var beyaz = Yapi.Mat("#e9ecee", .1f);
        float w = KapiSayisi * KapiAralik + 30, on = TerminalZ + 4, arka = on + 28;
        // kara tarafı: kaldırım ve yol
        float yazi = Asama == 0 ? 6.6f : 8;
        Yapi.Yazi(kok, new Vector3(-60, yazi, arka + 8.4f), Quaternion.Euler(0, 180, 0), "GİDEN YOLCU", 2.4f, Color.white);
        Yapi.Yazi(kok, new Vector3(60, yazi, arka + 8.4f), Quaternion.Euler(0, 180, 0), "GELEN YOLCU", 2.4f, Color.white);
        Yapi.Kutu(kok, new Vector3(0, .15f, arka + 5), new Vector3(w, .3f, 9), beton);
        float yol = arka + 17;
        Yapi.Kutu(kok, new Vector3(0, .12f, yol), new Vector3(1100, .1f, 14), asfalt);
        for (float x = -540; x < 540; x += 12) Yapi.Kutu(kok, new Vector3(x, .2f, yol), new Vector3(5, .05f, .35f), beyaz);
        string[] renk = { "#f4f6f8", "#c43b32", "#2f6fb4", "#e8b923", "#3a3f45", "#8a8f96" };
        int arac = 6 + Asama * 8;
        for (int i = 0; i < arac; i++)
        {
            bool doguya = i % 2 == 0;
            var a = Arac(kok, new Vector3(-520 + i * (1060f / arac) + (i % 3) * 11, 0, yol + (doguya ? -3.4f : 3.4f)), i % 5 == 0 ? "#e8b923" : renk[i % renk.Length], doguya ? 90 : -90);
            a.AddComponent<Gezen>().hiz = (doguya ? 1 : -1) * (14 + i % 4 * 3);
        }
        // otopark: son aşamada katlı otopark ve metro
        if (Asama == 3)
        {
            Model(kok, "katotopark", new Vector3(150, 0, 168));
            Model(kok, "metro", new Vector3(0, 0, 130));
            Model(kok, "vagon", new Vector3(-300, 7.8f, 130)).gameObject.AddComponent<Gezen>().hiz = 22;
        }
        var rnd = new System.Random(11);
        Yapi.Kutu(kok, new Vector3(150, .12f, 158), new Vector3(120, .1f, 50), asfalt);
        for (int sira = 0; sira < (Asama == 3 ? 0 : 2 + Asama); sira++)
            for (int k = 0; k < 24; k++)
            {
                Yapi.Kutu(kok, new Vector3(93 + k * 5, .2f, 140 + sira * 12), new Vector3(.2f, .05f, 7), beyaz);
                if (rnd.NextDouble() < .62) Arac(kok, new Vector3(95.5f + k * 5, 0, 140 + sira * 12), renk[rnd.Next(renk.Length)], 0);
            }
        Yapi.Yazi(kok, new Vector3(150, Asama == 3 ? 20 : 7, Asama == 3 ? 142 : 133), Quaternion.identity, "OTOPARK", 2.6f, Color.white);
        // apron: bagaj trenleri, yakıt tankeri, merdivenler
        for (int i = 0; i < KapiSayisi; i++)
        {
            float x = KapiX(i) + 21;
            HazirArac(kok, "bagaj", new Vector3(x, 0, 51), 0);
            if (i % 3 == 1) HazirArac(kok, "tanker", new Vector3(x - 1, 0, 23), 0);
            HazirArac(kok, "gpu", new Vector3(x - 30, 0, 49), 0);
            if (i % 2 == 0) HazirArac(kok, "merdiven", new Vector3(x - 36, 0, 14), 0);
        }
        // itfaiye istasyonu kulenin dibinde, apronda iki otobüs
        HazirArac(kok, "itfaiye", new Vector3(176, 0, 163), 90);
        HazirArac(kok, "itfaiye", new Vector3(176, 0, 178), 90);
        HazirArac(kok, "otobus", new Vector3(-KapiSayisi * KapiAralik / 2 - 45, 0, 22), 90);
        HazirArac(kok, "otobus", new Vector3(KapiSayisi * KapiAralik / 2 + 45, 0, 10), -90);
    }

    static void Terminal(Transform kok, string ad)
    {
        CamMat = Yapi.Isik("#ffd38a");
        CamMat.color = Yapi.Hex("#4f7f9e");
        CamMat.SetColor("_EmissionColor", Color.black);
        SehirMat = Yapi.Isik("#ffcf7a");
        SehirMat.color = Yapi.Hex("#9fb4c6");
        SehirMat.SetColor("_EmissionColor", Color.black);
        string ek = KapiSayisi == 7 ? "" : "_" + KapiSayisi;
        ModelDosyasi.Ekle(kok, (Asama == 0 ? "terminal_kucuk" : "terminal") + ek);
        if (Asama >= 2) ModelDosyasi.Ekle(kok, "kubbe");
        if (Asama >= 3) ModelDosyasi.Ekle(kok, "taht");
        var yer = Asama == 0 ? new Vector3(0, 12.4f, TerminalZ + 6.4f) : new Vector3(0, 22.2f, TerminalZ + 7.4f);
        Yapi.Yazi(kok, yer, Quaternion.identity, (ad + " HAVALİMANI").ToUpper(Meydan.Tr), Mathf.Min(Asama == 0 ? 2.5f : 3.4f, (Asama == 0 ? 100f : 130f) / (ad.Length + 11)), Color.white);
    }

    // sponsor adları terminalin çatısında
    static void Tabelalar(Transform kok)
    {
        float[] x = { 105, -178, 153 };
        string[] renk = { "#1f5fd6", "#c0392b", "#1e8449" };
        float y = Asama == 0 ? 13.5f : 22.5f;
        for (int i = 0; i < SponsorAdlari.Count && i < 3; i++)
        {
            var p = new Vector3(x[i], y, TerminalZ + 7);
            Yapi.Kutu(kok, p, new Vector3(38, 6, .6f), Yapi.Mat(renk[i], .3f));
            foreach (float s in new[] { -14f, 14f }) Yapi.Kutu(kok, p + new Vector3(s, -4.5f, .4f), new Vector3(.5f, 3.4f, .5f), Yapi.Mat("#b8c0c7", .5f));
            Yapi.Yazi(kok, p + new Vector3(0, 0, -.45f), Quaternion.identity, SponsorAdlari[i].ToUpper(Meydan.Tr), Mathf.Min(3.4f, 60f / SponsorAdlari[i].Length), Color.white);
        }
    }

    static void Kapi(Transform kok, int i, Material sari)
    {
        float x = KapiX(i);
        Yapi.Kutu(kok, new Vector3(x, .13f, 26), new Vector3(.4f, .04f, 62), sari);
        Yapi.Kutu(kok, new Vector3(x, .14f, ParkZ + 14), new Vector3(7, .04f, .5f), sari);

        // körük: üstü açık, yolcular görünür
        Vector3 a = new Vector3(x - 13, 3.2f, TerminalZ + 4), b = new Vector3(x - 3.6f, 3.2f, ParkZ + 10);
        var k = Model(kok, "koruk", (a + b) / 2);
        k.rotation = Quaternion.LookRotation(b - a);
        Yapi.Yazi(kok, new Vector3(a.x, Asama == 0 ? 8.1f : 11.8f, TerminalZ + 3.45f), Quaternion.identity, "A" + (i + 1), 2.2f, Yapi.Hex("#ffd24a"));
    }

    // Uydu terminal: ana terminalin karşısında, taksi yolunun öbür yanında uzanan iskele ve onun kapıları.
    static void Uydu(Transform kok, Material sari, float dz, int adet, int ilk, string harf, string baslik, string tunel)
    {
        float w = (adet - 1) * KapiAralik + 96, z0 = UyduIskeleZ + dz, orta = z0 - 12, parkZ = UyduParkZ + dz;
        var beton = Yapi.Mat("#8d9297", .1f); var duvar = Yapi.Mat("#c7ced4", .3f); var cati = Yapi.Mat("#eef1f3", .5f, .1f); var celik = Yapi.Mat("#9aa5ae", .5f, .3f);
        Yapi.Kutu(kok, new Vector3(0, .02f, -62 + dz), new Vector3(w + 70, .1f, 100), beton);                    // apron
        Yapi.Kutu(kok, new Vector3(0, 6, orta), new Vector3(w, 12, 24), duvar);
        Yapi.Kutu(kok, new Vector3(0, 7, z0 + .15f), new Vector3(w - 3, 8, .4f), CamMat);                   // hava tarafı cam cephe
        for (float x = -w / 2 + 2; x <= w / 2 - 1; x += 4) Yapi.Kutu(kok, new Vector3(x, 7, z0 + .35f), new Vector3(.3f, 8.2f, .4f), celik);
        Yapi.Kutu(kok, new Vector3(0, 12.9f, orta), new Vector3(w + 6, 1.1f, 31), cati);
        for (float x = -w / 2 + 18; x < w / 2 - 10; x += 36) Yapi.Kutu(kok, new Vector3(x, 14.1f, orta + 4), new Vector3(8, 1.4f, 5), duvar);
        foreach (float s in new[] { -1f, 1f }) Yapi.Kutu(kok, new Vector3(s * (w / 2 + 1), 6, orta), new Vector3(2, 12, 24), duvar);
        Yapi.Yazi(kok, new Vector3(0, 8.2f, z0 + .7f), Quaternion.Euler(0, 180, 0), baslik, 3, Color.white);
        Yapi.Yazi(kok, new Vector3(0, 10.5f, z0 - 24.7f), Quaternion.identity, baslik, 3, Color.white);
        // yolcuları ana terminale bağlayan yer altı tüneli girişi
        Yapi.Kutu(kok, new Vector3(0, 2.2f, z0 - 25.5f), new Vector3(16, 4.4f, 6), celik);
        Yapi.Yazi(kok, new Vector3(0, 5.2f, z0 - 28.6f), Quaternion.identity, tunel, 1.6f, Yapi.Hex("#ffd24a"));
        for (int j = 0; j < adet; j++)
        {
            float x = KapiX(ilk + j);
            Yapi.Kutu(kok, new Vector3(x, .13f, -42 + dz), new Vector3(.4f, .04f, 58), sari);
            Yapi.Kutu(kok, new Vector3(x, .14f, parkZ - 14), new Vector3(7, .04f, .5f), sari);
            Vector3 a = new Vector3(x + 13, 3.2f, z0), b = new Vector3(x + 3.6f, 3.2f, parkZ - 10);
            var k = Model(kok, "koruk", (a + b) / 2);
            k.rotation = Quaternion.LookRotation(b - a);
            Yapi.Yazi(kok, new Vector3(a.x, 11, z0 + .75f), Quaternion.Euler(0, 180, 0), harf + (j + 1), 2.2f, Yapi.Hex("#ffd24a"));
            HazirArac(kok, "bagaj", new Vector3(x - 21, 0, parkZ - 17), 180);
            if (j % 3 == 1) HazirArac(kok, "tanker", new Vector3(x + 1, 0, parkZ - 11), 180);
        }
    }

    static Transform Model(Transform kok, string ad, Vector3 p)
    {
        var g = Yapi.Obj(ad, kok, p).transform;
        ModelDosyasi.Ekle(g, ad);
        return g;
    }

    static void Kule(Transform kok, Vector3 p)
    {
        Model(kok, "kule", p);
        Yapi.Kure(kok, p + Vector3.up * 61, 1.4f, Yapi.Isik("#ff3b30"));
    }

    static void Hangar(Transform kok, Vector3 p) => Model(kok, "hangar", p);

    static void Cevre(Transform kok)
    {
        var rnd = new System.Random(7);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        for (int i = 0; i < 380; i++)
        {
            Vector3 p = new Vector3(R(-700, 700), 0, R(-1000, 480));
            if (Mathf.Abs(p.x) < 470 && p.z > PistKonum(PistSayisi - 1) - 130 && p.z < 210) continue;
            if (p.x < -430 && p.x > -590 && p.z > -50 && p.z < 110) continue;       // kargo apronu
            var g = Model(kok, "agac" + rnd.Next(3), p);
            g.localScale = Vector3.one * R(1, 2f);
            g.localRotation = Quaternion.Euler(0, R(0, 360), 0);
        }
        float[] boy = { 34, 52, 22, 44 };
        for (int i = 0; i < 130; i++)
        {
            Vector3 p = new Vector3(R(-700, 700), 0, R(240, 600));
            int tur = rnd.Next(4);
            float h = R(14, 70), w = R(.8f, 1.5f);
            var g = Model(kok, "bina" + tur, p);
            g.localScale = new Vector3(w, h / boy[tur], w);
            g.localRotation = Quaternion.Euler(0, rnd.Next(4) * 90 + R(-8, 8), 0);
        }
        Model(kok, "tepeler", Vector3.zero);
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
