using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Havalimanını kullanan diğer havayolları ve köşedeki kalkış-iniş tablosu.
public partial class Oyun
{
    const int TrafikSayisi = 3;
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
        if (Ucak.pisttekI == u) Ucak.pisttekI = null;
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
        var dolu = new HashSet<int>(Ucak.hepsi.Select(u => u.kapi));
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

    void KalkisTablosu(float W, float H)
    {
        var liste = Ucak.hepsi.Where(u => u.durum != Durum.Bosta)
            .Select(u => { var (inis, sn) = u.Sonraki(); return (u, inis, sn); })
            .OrderBy(x => x.sn).Take(6).ToList();
        float yuk = tabloKucuk ? 44 : 66 + Mathf.Max(1, liste.Count) * 27;
        var r = Alan(14, H - 14 - yuk, 400, yuk);
        GUI.Box(r, GUIContent.none, kutu);
        GUI.Label(new Rect(r.x + 14, r.y + 10, 220, 24), "Kalkış ve inişler", kalin);
        GUI.Label(new Rect(r.xMax - 128, r.y + 11, 70, 22), SaatYazi(0), kalin);
        if (GUI.Button(new Rect(r.xMax - 46, r.y + 7, 36, 30), tabloKucuk ? "▴" : "▾", dugme)) Yap(() => tabloKucuk = !tabloKucuk);
        if (tabloKucuk) return;
        float y = r.y + 40;
        GUI.Label(new Rect(r.x + 14, y, 60, 20), "Saat", soluk); GUI.Label(new Rect(r.x + 70, y, 70, 20), "Uçuş", soluk);
        GUI.Label(new Rect(r.x + 148, y, 120, 20), "Şehir", soluk); GUI.Label(new Rect(r.x + 272, y, 120, 20), "Durum", soluk);
        y += 22;
        if (liste.Count == 0) GUI.Label(new Rect(r.x + 14, y + 2, 360, 22), "Planlanan uçuş yok", soluk);
        foreach (var x in liste)
        {
            var u = x.u;
            var sr = new Rect(r.x + 8, y, r.width - 16, 26);
            if (GUI.Button(sr, GUIContent.none, takip == u ? satir : menuD)) { takip = u; uzaklik = 90; pitch = 15; }
            GUI.Label(new Rect(r.x + 14, y + 3, 60, 22), SaatYazi(x.sn), yazi);
            GUI.Label(new Rect(r.x + 70, y + 3, 76, 22), u.yabanci == null ? Y("<b>" + u.ucusNo + "</b>", Vurgu) : u.ucusNo, yazi);
            string sehir = u.sehir.Length > 13 ? u.sehir.Substring(0, 12) + "…" : u.sehir;
            GUI.Label(new Rect(r.x + 148, y + 3, 124, 22), sehir, yazi);
            GUI.Label(new Rect(r.x + 272, y + 4, 120, 22), (x.inis ? "↓ " : "↑ ") + u.DurumYazi, soluk);
            y += 27;
        }
        if (takip != null && takip.yabanci != null)
        {
            var e = Alan(r.x, r.y - 44, 400, 36);
            GUI.Box(e, GUIContent.none, kutu);
            GUI.Label(new Rect(e.x + 14, e.y + 7, 380, 22), takip.yabanci + " · " + takip.tip.Ad, yazi);
        }
    }
}
