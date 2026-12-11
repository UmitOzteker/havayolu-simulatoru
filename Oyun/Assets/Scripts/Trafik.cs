using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Havalimanını kullanan diğer havayolları ve köşedeki kalkış-iniş tablosu.
public partial class Oyun
{
    int TrafikSayisi => 2 + Havalimani.PistSayisi;
    Transform trafikKok;
    float trafikSayac = 2;
    bool tabloKucuk;

    static readonly Dictionary<string, string> HavayoluKodu = new Dictionary<string, string> {
        { "Turkish Airlines", "TK" }, { "Pegasus", "PC" }, { "AJet", "VF" }, { "SunExpress", "XQ" }, { "Lufthansa", "LH" }, { "British Airways", "BA" },
        { "Air France", "AF" }, { "KLM", "KL" }, { "Emirates", "EK" }, { "Qatar Airways", "QR" }, { "Ryanair", "FR" }, { "easyJet", "U2" }, { "Wizz Air", "W6" },
        { "Aegean", "A3" }, { "Iberia", "IB" }, { "ITA Airways", "AZ" }, { "Swiss", "LX" }, { "Austrian", "OS" }, { "SAS", "SK" }, { "LOT", "LO" }, { "TAP Air Portugal", "TP" },
        { "Aer Lingus", "EI" }, { "El Al", "LY" }, { "EgyptAir", "MS" }, { "Saudia", "SV" }, { "flydubai", "FZ" }, { "Azerbaijan Airlines", "J2" }, { "Uzbekistan Airways", "HY" },
        { "Air Astana", "KC" }, { "Air India", "AI" }, { "IndiGo", "6E" }, { "Singapore Airlines", "SQ" }, { "Cathay Pacific", "CX" }, { "Air China", "CA" }, { "China Eastern", "MU" },
        { "ANA", "NH" }, { "Japan Airlines", "JL" }, { "Korean Air", "KE" }, { "Thai Airways", "TG" }, { "Malaysia Airlines", "MH" }, { "Ethiopian Airlines", "ET" },
        { "Kenya Airways", "KQ" }, { "Royal Air Maroc", "AT" }, { "American Airlines", "AA" }, { "Delta Air Lines", "DL" }, { "United Airlines", "UA" }, { "Air Canada", "AC" },
        { "Aeroméxico", "AM" }, { "LATAM", "LA" }, { "Aerolíneas Argentinas", "AR" }, { "Qantas", "QF" } };

    void TrafikTemizle()
    {
        if (trafikKok) { foreach (var u in trafikKok.GetComponentsInChildren<Ucak>(true)) Ucak.hepsi.Remove(u); Destroy(trafikKok.gameObject); }
        trafikKok = null; trafikSayac = 1;
    }

    // oyuncunun uçağına kapı açmak için o kapıdaki yabancıyı kaldırır
    void TrafikKapiBosalt(int kapi)
    {
        foreach (var u in Ucak.hepsi.Where(u => u.yabanci != null && u.kapi == kapi).ToList()) TrafikSil(u);
    }
    void TrafikSil(Ucak u)
    {
        Ucak.hepsi.Remove(u);
        u.PistiBirak();
        if (takip == u) takip = null;
        Destroy(u.transform.parent.gameObject);
    }

    void TrafikGuncelle()
    {
        if (Sirket.S == null || baslangic) return;
        // seferini tamamlayan yabancı uçak yerini yenisine bırakır
        foreach (var u in Ucak.hepsi.Where(u => u.yabanci != null && u.durum == Durum.Uzakta && u.ucusTamam).ToList()) TrafikSil(u);
        trafikSayac -= Time.deltaTime;
        if (trafikSayac > 0 || Ucak.hepsi.Count(u => u.yabanci != null) >= TrafikSayisi) return;
        trafikSayac = 6;
        var dolu = new HashSet<int>(Ucak.hepsi.Where(u => !u.ozel).Select(u => u.kapi));
        var bos = Enumerable.Range(0, Havalimani.KapiSayisi).Where(i => !dolu.Contains(i)).ToList();
        if (bos.Count == 0) return;
        TrafikEkle(bos[bos.Count - 1], UnityEngine.Random.value < .4f);
    }

    void TrafikEkle(int kapi, bool kapida)
    {
        if (!trafikKok) trafikKok = new GameObject("Trafik").transform;
        string us = Us; var u0 = Meydan.Bul[us];
        var yerli = Rakip.Hepsi.Where(r => r.Merkez.Contains(us) || u0.Bolge == "TR" && (r.Ad == "Turkish Airlines" || r.Ad == "Pegasus" || r.Ad == "AJet" || r.Ad == "SunExpress")).ToList();
        var havayolu = yerli.Count > 0 && UnityEngine.Random.value < .6f ? yerli[UnityEngine.Random.Range(0, yerli.Count)] : Rakip.Hepsi[UnityEngine.Random.Range(0, Rakip.Hepsi.Length)];
        // varış: havayolunun merkezi; merkez burasıysa büyük bir şehir
        string diger = havayolu.Merkez.FirstOrDefault(k => k != us && Meydan.Bul.ContainsKey(k));
        if (diger == null || havayolu.Merkez.Contains(us))
        {
            var buyuk = Meydan.Hepsi.Where(m => m.Boyut >= 4 && m.Kod != us).ToList();
            diger = buyuk[UnityEngine.Random.Range(0, buyuk.Count)].Kod;
        }
        string[] dar = { "A20N", "B38M", "A321", "B738", "A320" }, genis = { "A333", "B77W", "B789", "A359" };
        var liste = Meydan.Mesafe(us, diger) > 4500 ? genis : dar;
        var tip = Tip.Bul[liste[UnityEngine.Random.Range(0, liste.Length)]];
        // yabancı uçaklar logosuz ve yazısız, sade boyanır
        string[] renkler = { "#6b7a89", "#8a4b4b", "#3f6f78", "#6d5f86", "#4f7058", "#8a6d45" };
        string renk = renkler[UnityEngine.Random.Range(0, renkler.Length)];
        var boya = new Durumu { ad = "", kod = "", kuyruk = renk, serit = renk, logo = "txt" };
        var u = Ucak.Olustur(trafikKok, tip, kapi, boya, "YB" + kapi);
        u.id = -1 - kapi; u.yabanci = havayolu.Ad;
        HavayoluKodu.TryGetValue(havayolu.Ad, out var kod);
        u.ucusNo = (kod ?? "XX") + " " + UnityEngine.Random.Range(100, 999);
        u.sehir = Meydan.Bul[diger].Ad;
        if (kapida) u.KapidaBaslat(UnityEngine.Random.Range(4f, 40f)); else u.UzaktaBaslat(UnityEngine.Random.Range(3f, 30f));
    }

    // ---------- kalkış / iniş tablosu ----------
    // oyun saati: 1 saniye = 1,5 dakika
    string SaatYazi(float saniyeSonra)
    {
        float s = Mathf.Repeat(saat + saniyeSonra / 40f, 24f);
        int dk = Mathf.FloorToInt(s * 60);
        return (dk / 60 % 24).ToString("00") + ":" + (dk % 60).ToString("00");
    }

    GUIStyle panoYazi, panoBaslik;
    static readonly Color PanoSari = new Color32(255, 196, 40, 255);

    void PanoMetni(Rect r, string s, Color c, GUIStyle stil = null)
    {
        var st = stil ?? panoYazi; Renk(st, "#" + ColorUtility.ToHtmlStringRGB(c));
        GUI.Label(r, s, st);
    }

    // gerçek terminal panolarındaki durum sözleri
    static (string, string) PanoDurum(Ucak u, bool inis)
    {
        bool yanip = Mathf.Repeat(Time.unscaledTime, 1.2f) < .8f;
        switch (u.durum)
        {
            case Durum.Uzakta: return u.Istek == Ucak.Izin.Inis ? ("HAVADA BEKLİYOR", "#ff9a3c") : inis ? ("ZAMANINDA", "#e8eef5") : ("BEKLENİYOR", "#8fa3b8");
            case Durum.Yaklasma: return ("ALÇALIYOR", yanip ? "#ffc428" : "#8a6c1c");
            case Durum.Inis: return ("İNDİ", "#4fd17a");
            case Durum.TaksiGelis: return inis ? ("İNDİ", "#4fd17a") : ("GELİYOR", "#e8eef5");
            case Durum.YolcuIniyor: return ("KAPIDA", "#e8eef5");
            case Durum.Hizmet: return ("HAZIRLANIYOR", "#e8eef5");
            case Durum.Binis: return u.sayac > 8 ? ("BİNİŞ", yanip ? "#4fd17a" : "#276b3e") : ("SON ÇAĞRI", yanip ? "#ff5a4d" : "#7d2c26");
            case Durum.Geriitme: return ("KAPI KAPANDI", "#ff9a3c");
            case Durum.TaksiGidis: case Durum.Bekliyor: return ("PİSTTE", "#ffc428");
            case Durum.Kalkis: return ("KALKTI", "#4fd17a");
            default: return ("-", "#8fa3b8");
        }
    }

    void KalkisTablosu(float W, float H)
    {
        if (panoYazi == null)
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New" }, 15);
            panoYazi = new GUIStyle(GUI.skin.label) { font = font, fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip, padding = new RectOffset(0, 0, 0, 0) };
            panoBaslik = new GUIStyle(panoYazi) { fontSize = 18 };
        }
        var hepsi = Ucak.hepsi.Where(u => u.durum != Durum.Bosta).Select(u =>
        {
            var (inis, sn) = u.Sonraki();
            // saat bir kez belirlenir, pano her karede oynamaz
            if (u.planSaat < 0 || u.planInis != inis || Mathf.Abs(u.planSaat - saat - sn / 40f) > .6f) { u.planInis = inis; u.planSaat = saat + sn / 40f; }
            return (u, inis, sn);
        }).ToList();
        var gidis = hepsi.Where(x => !x.inis).OrderBy(x => x.u.planSaat).Take(4).ToList();
        var gelis = hepsi.Where(x => x.inis).OrderBy(x => x.u.planSaat).Take(4).ToList();
        float yuk = tabloKucuk ? 40 : 40 + 2 * 48 + (Mathf.Max(1, gidis.Count) + Mathf.Max(1, gelis.Count)) * 23 + 8;
        var r = Alan(14, H - 14 - yuk, 480, yuk);
        Boyali(r, new Color32(8, 14, 24, 255));
        Boyali(new Rect(r.x, r.y, r.width, 38), new Color32(18, 30, 50, 255));
        PanoMetni(new Rect(r.x + 12, r.y + 9, 300, 24), (Meydan.Bul[Us].Kod + " UÇUŞ BİLGİ").ToUpper(Meydan.Tr), Color.white, panoBaslik);
        PanoMetni(new Rect(r.xMax - 108, r.y + 9, 60, 24), SaatYazi(0), PanoSari, panoBaslik);
        if (GUI.Button(new Rect(r.xMax - 40, r.y + 5, 34, 28), tabloKucuk ? "▴" : "▾", dugme)) Yap(() => tabloKucuk = !tabloKucuk);
        if (tabloKucuk) return;
        float y = r.y + 44;
        Bolum(r, ref y, "KALKIŞLAR  DEPARTURES", "NEREYE", gidis.Select(x => x.u).ToList(), false);
        Bolum(r, ref y, "GELİŞLER  ARRIVALS", "NEREDEN", gelis.Select(x => x.u).ToList(), true);
        if (takip != null && takip.yabanci != null)
        {
            var e = Alan(r.x, r.y - 40, 480, 34);
            Boyali(e, new Color32(18, 30, 50, 255));
            PanoMetni(new Rect(e.x + 12, e.y + 8, 460, 22), takip.yabanci + " · " + takip.tip.Ad, Color.white);
        }
    }

    void Bolum(Rect r, ref float y, string ad, string yon, List<Ucak> liste, bool inis)
    {
        var gri = (Color)new Color32(120, 144, 170, 255);
        PanoMetni(new Rect(r.x + 12, y, 360, 20), ad, PanoSari);
        y += 21;
        float[] x = { 12, 66, 140, 284, 328 };
        string[] bas = { "SAAT", "UÇUŞ", yon, "KAPI", "DURUM" };
        for (int i = 0; i < 5; i++) PanoMetni(new Rect(r.x + x[i], y, 110, 18), bas[i], gri);
        y += 20;
        Boyali(new Rect(r.x + 8, y - 2, r.width - 16, 1), new Color32(60, 80, 105, 255));
        if (liste.Count == 0) { PanoMetni(new Rect(r.x + 12, y + 3, 300, 20), "uçuş yok", gri); y += 23; }
        int n = 0;
        foreach (var u in liste)
        {
            var sr = new Rect(r.x + 4, y, r.width - 8, 22);
            if (takip == u) Boyali(sr, new Color32(36, 60, 98, 255)); else if (n++ % 2 == 1) Boyali(sr, new Color32(14, 22, 36, 255));
            if (GUI.Button(sr, GUIContent.none, GUIStyle.none)) { takip = u; uzaklik = 90; pitch = 15; }
            string sehir = u.sehir.ToUpper(Meydan.Tr); if (sehir.Length > 15) sehir = sehir.Substring(0, 14) + ".";
            var (durumu, renk) = PanoDurum(u, inis);
            float s = Mathf.Repeat(u.planSaat, 24f); int dk = Mathf.FloorToInt(s * 60);
            PanoMetni(new Rect(r.x + x[0], y + 3, 52, 20), (dk / 60 % 24).ToString("00") + ":" + (dk % 60).ToString("00"), Color.white);
            PanoMetni(new Rect(r.x + x[1], y + 3, 70, 20), u.ucusNo, u.yabanci == null ? PanoSari : Color.white);
            PanoMetni(new Rect(r.x + x[2], y + 3, 142, 20), sehir, Color.white);
            PanoMetni(new Rect(r.x + x[3], y + 3, 40, 20), "A" + (u.kapi + 1), PanoSari);
            ColorUtility.TryParseHtmlString(renk, out var c);
            PanoMetni(new Rect(r.x + x[4], y + 3, 148, 20), durumu, c);
            y += 23;
        }
        y += 7;
    }
}
