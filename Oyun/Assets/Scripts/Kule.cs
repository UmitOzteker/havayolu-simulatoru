using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Kule ve yer operasyonu: izinleri sen verirsin, yakıt/bagaj/ikram/temizlik araçlarını sen gönderirsin,
// kaptanla telsizden konuşursun.
public partial class Oyun
{
    class Soz { public string kim, metin; public Seslendirme.Is ses; public bool telsiz, istendi; }
    readonly Queue<Soz> telsizSirasi = new Queue<Soz>();
    float telsizSonraki;
    bool kuleKucuk;
    Vector2 kuleKay;
    int kuleIzin, kuleRotar;

    static readonly string[] HizmetAdi = { "Yakıt", "Bagaj", "İkram", "Temizlik" };

    // kaptanın yerde sorabileceği şeyler: soru, birinci seçenek, ikinci seçenek
    static readonly string[][] KaptanSorulari = {
        new[] { "Bir yolcumuz kapıya geç kaldı, bagajı uçakta. Bekleyelim mi?", "Bekleyin", "Kapıyı kapatın" },
        new[] { "Kokpitte küçük bir uyarı lambası yandı. Teknik ekip baksın mı?", "Baksın", "Devam" },
        new[] { "Varışta hava bozuyor. Beklemek için ekstra yakıt alalım mı?", "Alın", "Gerek yok" },
        new[] { "İkramın bir kısmı eksik gelmiş. Tamamlanmasını bekleyelim mi?", "Bekleyin", "Böyle gidelim" },
        new[] { "Kabin ekibinden biri rahatsız. Yedek görevli çağıralım mı?", "Çağırın", "İdare edin" } };

    string PistAdi(int i) => "Pist " + (i + 1);
    string PistKisa(int i) => Havalimani.PistSayisi > 3 ? "P" + (i + 1) : PistAdi(i);
    static string Ad(Ucak u) => (u.yabanci ?? Sirket.S.ad) + " " + u.ucusNo;

    // ---------- telsiz ----------
    void Telsizden(string kim, string metin, bool cizirti = true)
    {
        while (telsizSirasi.Count > 3) telsizSirasi.Dequeue();
        telsizSirasi.Enqueue(new Soz { kim = kim, metin = metin, telsiz = cizirti });
    }

    void TelsizGuncelle()
    {
        if (telsizSirasi.Count == 0 || Time.unscaledTime < telsizSonraki || karar != null) return;
        var s = telsizSirasi.Peek();
        // yalnızca sırası gelen cümle seslendirilir, yoksa acil konuşmalar kuyrukta bekler
        if (!s.istendi) { s.istendi = true; s.ses = Seslendirme.Iste(s.metin, s.kim, s.telsiz && s.kim != "Sen"); telsizSonraki = Time.unscaledTime; }
        if (s.ses != null && !s.ses.bitti && Time.unscaledTime < telsizSonraki + 6) return;
        telsizSirasi.Dequeue();
        anonsKim = s.kim; anonsMetin = s.metin;
        float sure = s.ses?.klip ? s.ses.klip.length : Mathf.Clamp(s.metin.Length * .05f, 1.5f, 4);
        altyaziBitis = Time.unscaledTime + sure + 1.5f;
        telsizSonraki = Time.unscaledTime + sure + .25f;
        if (s.telsiz) Ses.Cal(Ses.Telsiz, .35f);
        Seslendirme.Cal(s.ses, .9f);
    }

    // uçak yeni bir izin istediğinde kaptan telsizden söyler; çok bekletilirse rötar yazılır
    void KuleGuncelle()
    {
        TelsizGuncelle();
        if (Sirket.S == null || baslangic || Time.timeScale == 0) return;
        HeliGuncelle();
        foreach (var u in Ucak.hepsi.ToList())
        {
            if (u.soruIstegi) { u.soruIstegi = false; SoruSor(u); }
            var istek = u.Istek;
            if (istek != u.sonIstek)
            {
                u.sonIstek = istek; u.bekleme = 0; u.gecikti = false; u.sustur = 0;
                if (istek == Ucak.Izin.Inis) Telsizden("Kaptan", $"Kule, {Ad(u)}, iniş için izin istiyorum.");
                else if (istek == Ucak.Izin.GeriItme) Telsizden("Kaptan", $"Kule, {u.ucusNo}, A {u.kapi + 1} kapısındayız, geri itme izni istiyorum.");
                else if (istek == Ucak.Izin.Taksi) Telsizden("Kaptan", $"Kule, {u.ucusNo}, taksi için hazırız.");
                else if (istek == Ucak.Izin.Kalkis && u.durum == Durum.Bekliyor) Telsizden("Kaptan", $"Kule, {u.ucusNo}, pist başındayız, kalkışa hazırız.");
            }
            if (istek == Ucak.Izin.Yok) continue;
            u.bekleme += Time.deltaTime;
            if (!u.gecikti && u.bekleme > 60)
            {
                u.gecikti = true; kuleRotar++;
                Sirket.S.itibar = Mathf.Max(1, (float)Sirket.S.itibar - .4f);
                Telsizden("Kaptan", istek == Ucak.Izin.Inis ? $"Kule, {u.ucusNo}, yakıtımız azalıyor, öncelik istiyorum!" : $"Kule, {u.ucusNo}, hâlâ bekliyoruz.");
            }
            // havada sonsuza kadar tutulamaz
            if (istek == Ucak.Izin.Inis && u.bekleme > 130 && Ucak.BosPist() >= 0)
            {
                Telsizden("Kaptan", $"{u.ucusNo}, yakıt acil durumu, {PistAdi(Ucak.BosPist())} üzerine iniyorum!");
                Sirket.S.itibar = Mathf.Max(1, (float)Sirket.S.itibar - 1);
                u.InisIzni(Ucak.BosPist());
            }
        }
    }

    // helikopterler de kuleden izin ister
    void HeliGuncelle()
    {
        foreach (var h in helikopterler)
        {
            if (!h || !h.IzinIstiyor) continue;
            if (!h.soylendi)
            {
                h.soylendi = true; h.bekleme = 0;
                Telsizden("Kaptan", h.hal == Helikopter.Hal.InisBekliyor ? $"Kule, {h.ad}, pistime yaklaştım, iniş izni istiyorum." : $"Kule, {h.ad}, yolcular bindi, kalkış izni istiyorum.");
            }
            if ((h.bekleme += Time.deltaTime) > 100) { h.IzinVer(); kuleRotar++; Sirket.S.itibar = Mathf.Max(1, (float)Sirket.S.itibar - .4f); }
        }
    }

    void HeliKarti(Helikopter h)
    {
        var o = h;
        bool inis = h.hal == Helikopter.Hal.InisBekliyor;
        GUILayout.BeginVertical(kart);
        GUILayout.BeginHorizontal();
        GUILayout.Label($"<b>{h.ad}</b>  {Mathf.FloorToInt(h.bekleme)} sn", yazi);
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Göster", dugme, GUILayout.Width(76))) Yap(() => { takip = null; odak = o.transform.position; uzaklik = 70; pitch = 16; });
        GUILayout.EndHorizontal();
        Soluk(h.DurumYazi);
        if (Dugme(inis ? "İniş serbest" : "Kalkış serbest", true))
            Yap(() =>
            {
                o.IzinVer(); kuleIzin++;
                Telsizden("Sen", $"{o.ad}, {(inis ? "iniş" : "kalkış")} serbest.", false);
                Telsizden("Kaptan", inis ? "İniyorum, teşekkürler." : "Kalkıyorum, iyi günler.");
            });
        GUILayout.EndVertical();
    }

    void SoruSor(Ucak u)
    {
        u.soru = Random.Range(0, KaptanSorulari.Length);
        Telsizden("Kaptan", $"{u.ucusNo}: {KaptanSorulari[u.soru][0]}");
    }

    void Cevapla(Ucak u, int secim)
    {
        var S = Sirket.S; int s = u.soru; u.soru = -1;
        var p = S.filo.FirstOrDefault(x => x.id == u.id);
        Telsizden("Sen", KaptanSorulari[s][secim + 1] + ".", false);
        string yanit = "Anlaşıldı.";
        switch (s)
        {
            case 0:
                if (secim == 0) { u.ekSure += 20; S.itibar = Mathf.Min(99, (float)S.itibar + .4f); yanit = "Tamam, yolcuyu bekliyoruz."; }
                else { S.itibar = Mathf.Max(1, (float)S.itibar - .4f); yanit = "Bagajını indirtip kapıyı kapatıyorum."; }
                break;
            case 1:
                if (secim == 0) { u.ekSure += 25; Sirket.Ode(8000, 2); if (p != null) p.saglik = Mathf.Min(100, (float)p.saglik + 3); yanit = "Teknik ekibi bekliyoruz."; }
                else { if (p != null) p.saglik = Mathf.Max(5, (float)p.saglik - 5); yanit = "Peki, gözüm üstünde olacak."; }
                break;
            case 2:
                if (secim == 0) { Sirket.Ode(2500, 0); yanit = "Ekstra yakıt iyi olur, teşekkürler."; }
                else if (Random.value < .3f) { Sirket.Ode(30000, 0); S.itibar = Mathf.Max(1, (float)S.itibar - .5f); yanit = "Umarım açılır. Açılmazsa divert ederiz."; Sirket.HaberEkle(u.ucusNo + " ekstra yakıt alınmadığı için varışta divert etti.", true, true); }
                break;
            case 3:
                if (secim == 0) { u.ekSure += 15; S.itibar = Mathf.Min(99, (float)S.itibar + .2f); yanit = "İkramı bekliyoruz."; }
                else { S.itibar = Mathf.Max(1, (float)S.itibar - .4f); yanit = "Yolculardan şikâyet gelebilir."; }
                break;
            case 4:
                if (secim == 0) { u.ekSure += 20; Sirket.Ode(1500, 1); yanit = "Yedek görevliyi bekliyoruz."; }
                else { S.itibar = Mathf.Max(1, (float)S.itibar - .3f); yanit = "Bir kişi eksik idare ederiz."; }
                break;
        }
        Telsizden("Kaptan", yanit);
    }

    // ---------- izinler ----------
    void Izin(string soyle, string yanit, Ucak u)
    {
        Telsizden("Sen", soyle, false);
        Telsizden("Kaptan", yanit);
        if (!u.gecikti) { kuleIzin++; Sirket.S.itibar = Mathf.Min(99, (float)Sirket.S.itibar + .03f); }
        u.gecikti = false;
    }

    float YakitIhtiyaci(Ucak u)
    {
        var p = Sirket.S.filo.FirstOrDefault(x => x.id == u.id);
        var r = p == null ? null : Sirket.HatBul(p.rota);
        double km = r == null ? 800 : Meydan.Mesafe(r.a, r.b);
        return Mathf.Round((float)(u.tip.Yakit * Sirket.BlokSaat(km, u.tip) / 1000) + 2);
    }

    void YakitVer(Ucak u, int secim)
    {
        float t = YakitIhtiyaci(u), ver = Mathf.Round(t * (secim == 0 ? .8f : secim == 1 ? 1 : 1.15f));
        Telsizden("Sen", $"{u.ucusNo}, {ver} ton yakıt gönderiyorum.", false);
        if (secim == 0) { Telsizden("Kaptan", $"Olmaz, bu yakıtla kalkmam. En az {t} ton istiyorum."); return; }
        if (secim == 2) Sirket.Ode((ver - t) * 800, 0);
        Telsizden("Kaptan", secim == 2 ? "Fazlası göz çıkarmaz, teşekkürler." : "Anlaşıldı, ikmal başlasın.");
        u.yakitSorusu = false;
        u.HizmetBaslat(0);
    }

    // ---------- ekran ----------
    void KulePaneli(float W, float H)
    {
        if (Sirket.S == null || panel >= 0) return;
        float x = W - 424, y = 78;
        var ust = Alan(x, y, 410, 92);
        GUI.Box(ust, GUIContent.none, kutu);
        GUI.Label(new Rect(x + 14, y + 8, 220, 24), "Kule ve yer operasyonu", kalin);
        if (GUI.Button(new Rect(x + 364, y + 6, 36, 28), kuleKucuk ? "▾" : "▴", dugme)) Yap(() => kuleKucuk = !kuleKucuk);
        if (GUI.Button(new Rect(x + 12, y + 40, 188, 38), "Kule: " + (Ucak.kuleElle ? "sende" : "otomatik"), Ucak.kuleElle ? ana : dugme))
            Yap(() => { Ucak.kuleElle = !Ucak.kuleElle; PlayerPrefs.SetInt("kuleElle", Ucak.kuleElle ? 1 : 0); });
        if (GUI.Button(new Rect(x + 210, y + 40, 188, 38), "Yer hizmeti: " + (Ucak.yerElle ? "sende" : "otomatik"), Ucak.yerElle ? ana : dugme))
            Yap(() => { Ucak.yerElle = !Ucak.yerElle; PlayerPrefs.SetInt("yerElle", Ucak.yerElle ? 1 : 0); });
        if (kuleKucuk) return;

        // bekleyen işler: önce en uzun bekleyen
        var isler_ = Ucak.hepsi.Where(u => u.Istek != Ucak.Izin.Yok || u.YerdeBekliyor || u.durum == Durum.Yaklasma && Ucak.kuleElle)
            .OrderByDescending(u => u.bekleme).ToList();
        var govdeR = Alan(x, y + 98, 410, H - y - 112);
        GUILayout.BeginArea(govdeR);
        kuleKay = GUILayout.BeginScrollView(kuleKay);
        GUILayout.BeginVertical(kart);
        string pistler = string.Join("   ", Enumerable.Range(0, Havalimani.PistSayisi).Select(i => PistAdi(i) + ": " + (Ucak.pistte[i] ? Y(Ucak.pistte[i].ucusNo, Uyari) : Y("boş", Iyi))));
        GUILayout.Label(pistler, yazi);
        GUILayout.Label($"Zamanında {kuleIzin} izin · {kuleRotar} rötar", soluk);
        GUILayout.EndVertical();
        if (isler_.Count == 0 && !helikopterler.Any(h => h && h.IzinIstiyor)) { GUILayout.BeginVertical(kart); Soluk("Şu an bekleyen iş yok."); GUILayout.EndVertical(); }
        foreach (var u in isler_) IsKarti(u);
        foreach (var h in helikopterler) if (h && h.IzinIstiyor) HeliKarti(h);
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    bool Dugme(string t, bool vurgulu = false, bool aktif = true)
    {
        bool e = GUI.enabled; GUI.enabled = e && aktif;
        bool b = GUILayout.Button(t, vurgulu ? ana : dugme, GUILayout.Height(34));
        GUI.enabled = e; return b;
    }

    void IsKarti(Ucak u)
    {
        var o = u;
        GUILayout.BeginVertical(kart);
        GUILayout.BeginHorizontal();
        GUILayout.Label($"<b>{u.ucusNo}</b>  {u.sehir}", yazi);
        GUILayout.FlexibleSpace();
        if (u.Istek != Ucak.Izin.Yok) GUILayout.Label(Y(Mathf.FloorToInt(u.bekleme) + " sn", u.bekleme > 45 ? Kotu : Soluk_), soluk);
        if (GUILayout.Button("Göster", dugme, GUILayout.Width(76))) Yap(() => { takip = o; uzaklik = 80; pitch = 18; });
        GUILayout.EndHorizontal();
        Soluk((u.yabanci ?? u.tip.Ad) + " · " + u.DurumYazi);

        if (u.YerdeBekliyor) YerKarti(u);

        bool sus = Time.unscaledTime < u.sustur;
        switch (u.Istek)
        {
            case Ucak.Izin.Inis:
                GUILayout.BeginHorizontal();
                for (int i = 0; i < Havalimani.PistSayisi; i++)
                {
                    int k = i;
                    if (Dugme("İniş: " + PistKisa(i), true, !Ucak.pistte[i])) Yap(() => { o.InisIzni(k); Izin($"{Ad(o)}, {PistAdi(k)} iniş serbest.", $"{PistAdi(k)}, iniş serbest, {o.ucusNo}.", o); });
                }
                if (Dugme("Beklet", false, !sus)) Yap(() => Beklet(o, $"{o.ucusNo}, bekleme paternine girin.", "Bekleme paternindeyiz."));
                GUILayout.EndHorizontal();
                break;
            case Ucak.Izin.GeriItme:
                GUILayout.BeginHorizontal();
                if (Dugme("Geri itme serbest", true)) Yap(() => { o.GeriItmeIzni(); Izin($"{o.ucusNo}, geri itme serbest.", "Geri itiyoruz.", o); });
                if (Dugme("Beklet", false, !sus)) Yap(() => Beklet(o, $"{o.ucusNo}, trafik var, bekleyin.", "Bekliyoruz."));
                GUILayout.EndHorizontal();
                break;
            case Ucak.Izin.Taksi:
                GUILayout.BeginHorizontal();
                for (int i = 0; i < Havalimani.PistSayisi; i++)
                {
                    int k = i;
                    if (Dugme("Taksi: " + PistKisa(i), true)) Yap(() => { o.TaksiIzni(k); Izin($"{o.ucusNo}, {PistAdi(k)} başına taksi yapın.", $"{PistAdi(k)} başına gidiyoruz.", o); });
                }
                GUILayout.EndHorizontal();
                break;
            case Ucak.Izin.Kalkis:
                GUILayout.BeginHorizontal();
                bool pistte_ = u.durum == Durum.Kalkis;
                bool bos = pistte_ || !Ucak.pistte[u.pist];
                if (!pistte_ && Dugme("Piste gir, bekle", false, bos)) Yap(() => { o.PisteGir(); Telsizden("Sen", $"{o.ucusNo}, {PistAdi(o.pist)}, pistte bekleyin.", false); Telsizden("Kaptan", "Piste giriyor, bekliyoruz."); });
                if (Dugme("Kalkış serbest", true, bos)) Yap(() => { o.KalkisIzni(); Izin($"{o.ucusNo}, {PistAdi(o.pist)}, kalkış serbest.", "Kalkıyoruz, iyi günler.", o); });
                GUILayout.EndHorizontal();
                break;
        }
        if (u.durum == Durum.Yaklasma && Ucak.kuleElle && !u.pasGeciyor && Dugme("Pas geç"))
            Yap(() => { o.PasGec(); Telsizden("Sen", $"{o.ucusNo}, pas geçin!", false); Telsizden("Kaptan", "Pas geçiyoruz, tırmanıyoruz."); });
        GUILayout.EndVertical();
    }

    void Beklet(Ucak u, string soyle, string yanit)
    {
        u.sustur = Time.unscaledTime + 20;
        if (!u.gecikti) u.bekleme = Mathf.Max(0, u.bekleme - 20);   // haber verilen uçak daha sabırlı bekler
        Telsizden("Sen", soyle, false); Telsizden("Kaptan", yanit);
    }

    void YerKarti(Ucak u)
    {
        var o = u;
        if (u.soru >= 0)
        {
            L(Y("Kaptan: ", "#7a4bb0") + KaptanSorulari[u.soru][0]);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 2; i++) { int k = i; if (Dugme(KaptanSorulari[u.soru][i + 1], i == 0)) Yap(() => Cevapla(o, k)); }
            GUILayout.EndHorizontal();
        }
        if (u.yakitSorusu)
        {
            float t = YakitIhtiyaci(u);
            L(Y("Kaptan: ", "#7a4bb0") + $"Bu sefer için {t} ton yakıt isterim.");
            GUILayout.BeginHorizontal();
            string[] ad = { $"{Mathf.Round(t * .8f)} ton", $"{t} ton", $"{Mathf.Round(t * 1.15f)} ton" };
            for (int i = 0; i < 3; i++) { int k = i; if (Dugme(ad[i], i == 1)) Yap(() => YakitVer(o, k)); }
            GUILayout.EndHorizontal();
        }
        for (int i = 0; i < 4; i++)
        {
            if (i % 2 == 0) GUILayout.BeginHorizontal();
            int k = i;
            string t = u.hizmet[i] == 2 ? HizmetAdi[i] + " ✓" : u.hizmet[i] == 1 ? $"{HizmetAdi[i]}… {Mathf.CeilToInt(u.hizmetKalan[i])} sn" : HizmetAdi[i] + " gönder";
            if (Dugme(t, false, u.hizmet[i] == 0 && !(i == 0 && u.yakitSorusu)))
                Yap(() =>
                {
                    if (k == 0) { o.yakitSorusu = true; Telsizden("Kaptan", $"{o.ucusNo}, bu sefer için {YakitIhtiyaci(o)} ton yakıt isterim."); }
                    else o.HizmetBaslat(k);
                });
            if (i % 2 == 1) GUILayout.EndHorizontal();
        }
        bool hazir = u.hizmet.All(h => h == 2) && u.soru < 0 && u.ekSure <= 0;
        if (Dugme(u.ekSure > 0 ? $"Bekleniyor… {Mathf.CeilToInt(u.ekSure)} sn" : "Binişi başlat", true, hazir)) Yap(() => o.BinisBaslat());
    }
}
