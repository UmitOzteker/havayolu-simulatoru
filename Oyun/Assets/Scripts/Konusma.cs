using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Olay ekranı: telsiz ve telefon konuşmaları.
public partial class Oyun
{
    class Replik { public string kim, ne; public Seslendirme.Is ses; }
    readonly List<Replik> konusma = new List<Replik>();
    readonly Queue<Replik> bekleyen = new Queue<Replik>();
    readonly HashSet<string> sorulan = new HashSet<string>();
    float replikZamani;
    Vector2 konusmaKay;

    // olay: kaptanın ilk çağrısı, kuleden yanıt, kabinden haber, teknik görüş
    static readonly Dictionary<string, string[]> Telsiz = new Dictionary<string, string[]> {
        { "med", new[] { "Pan pan, pan pan! Kabinde bir yolcu rahatsızlandı, göğüs ağrısı var. Talimat bekliyorum.", "{fn}, anlaşıldı. İhtiyaç halinde {alt} için öncelik verebiliriz.", "Yolcunun rengi soluk. Oksijen verdik, nabzını takip ediyoruz.", "Uçakta sorun yok. Karar tamamen yolcunun durumuna bağlı." } },
        { "bird", new[] { "Kalkışta kuşa girdik. Bir numaralı motorda titreşim hissediyoruz.", "{fn}, pistte kuş kalıntısı bulduk. Dönmek isterseniz pist hazır.", "Yolcular bir patlama sesi duymuş. Biraz tedirginler.", "Titreşim değerlerini izliyoruz. Fan kanadı hasar görmüş olabilir." } },
        { "eng", new[] { "Pan pan! İki numaralı motorda yağ basıncı uyarısı. Kontrol listesine başladık.", "{fn}, anlaşıldı. {alt} şu an açık, rüzgâr uygun.", "Kabinde bir şey hissedilmiyor. Servisi durdurdum, herkes yerinde.", "Sensör de olabilir, gerçek bir yağ kaçağı da. Uzaktan ayırt edemiyoruz." } },
        { "turb", new[] { "Önümüzde sert bir hava var. Etrafından dolaşmak yakıt yakacak.", "{fn}, güneyden dolaşmanız için izin verebiliriz.", "Servis arabaları koridorda. Toplamam için birkaç dakika lazım.", "Uçağın yapısı için risk yok; mesele kabindekilerin güvenliği." } },
        { "unruly", new[] { "Kabinden kokpit kapısına yüklenen biri bildirildi. Kapı kilitli.", "{fn}, güvenlik ekiplerini hazır tutuyoruz. Niyetinizi bildirin.", "Adam çok sarhoş. İki arkadaşım zor tutuyor, yolcular yardım ediyor.", "Kelepçe takımı kabinde. Kapı uçuşta açılamaz." } },
        { "fog", new[] { "Varışta görüş çok düşük. Yakıtımız beklemeye yeter ama sınırsız değil.", "{fn}, görüş 150 metre. Sırada üç uçak var.", "Yolcular bağlantılı uçuşlarını soruyor.", "Otomatik iniş sistemi çalışır durumda; eski uçaklarda güvenmem." } },
        { "press", new[] { "Kabin irtifası yükseliyor. Maskeleri hazır tutuyoruz.", "{fn}, gerekirse acil alçalma için hava sahasını boşaltırız.", "Arka kapıdan hafif bir ıslık sesi geliyor.", "Büyük ihtimalle kapı contası. Ama kötüleşebilir." } },
        { "smoke", new[] { "Mayday, mayday! Kokpitte yanık kokusu. Oksijen maskeleri takılı.", "{fn}, mayday anlaşıldı. {alt} sizin, tüm trafik beklemede.", "Ön mutfakta da hafif koku var. Fırını kapattım.", "Elektrik kaynaklıysa her dakika önemli." } },
        { "battery", new[] { "Kabinde pil yangını bildirildi. Ekip müdahale ediyor.", "{fn}, durumunuzu bildirin. Yardım ister misiniz?", "Powerbank su dolu kapta. Alev söndü, koltukta yanık var.", "Lityum piller yeniden tutuşabilir. Sürekli gözlem şart." } },
        { "baby", new[] { "Kabinde doğum başlamak üzere. Divert mi edelim?", "{fn}, {alt} meydanında ambulans hazırlayabiliriz.", "Sancılar sıklaştı! Yolcular arasında bir ebe var gibi.", "Uçakta ilk yardım seti tam; doğum seti de mevcut." } },
        { "bomb", new[] { "Tuvalette tehdit notu bulundu. Prosedürü başlatıyorum.", "{fn}, anlaşıldı. İzole park yeri ve güvenlik ekipleri hazırlanıyor.", "Notu gördüm. Yolculara belli etmiyoruz.", "Kabin araması uçuşta sınırlı yapılabilir." } },
        { "lightning", new[] { "Yıldırım yedik. Tüm sistemler normal görünüyor.", "{fn}, radarda sizi net görüyoruz. İnişe devam edebilirsiniz.", "Büyük bir flaş ve ses oldu. Birkaç yolcu korktu.", "Gövdede giriş ve çıkış izi arayacağız." } },
        { "tyre", new[] { "İnişte bir lastik gitti. Pisti güvenle boşalttık.", "{fn}, çekici yola çıktı. Pist 10 dakika kapalı.", "Yolcular iyi, sert bir sarsıntı oldu o kadar.", "Yedek lastik burada yok. Ekspres getirtebiliriz." } },
        { "aog", new[] { "Kalkış öncesi hidrolik uyarısı. Bu haliyle uçmam.", "{fn}, kapıda bekleyebilirsiniz, slot yeniden verilecek.", "Yolcular kapıda soru soruyor, ne diyelim?", "Pompa değişecek. En az iki gün." } },
        { "overbook", new[] { "Kapıda yolcu fazlalığı var, kalkışımız gecikiyor.", "{fn}, slotunuz 15 dakika sonra doluyor.", "Dokuz kişi ayakta bekliyor, gerginlik artıyor.", "Uçak tarafında sorun yok; bu satış sisteminin hatası." } },
        { "luggage", new[] { "Bagajların bir kısmı yüklenemedi. Beklersek slot kaçacak.", "{fn}, bekleme süreniz sınırlı.", "Yolcular henüz bilmiyor. Varışta çok şikâyet olur.", "Bagaj bandı arızalı; bugün düzelmez." } },
        { "vip", new[] { "Bu seferde tanınmış bir yolcumuz var, ekip heyecanlı.", "{fn}, iyi uçuşlar.", "Ekonomide oturuyor, etrafı kalabalıklaştı.", "Business'ta boş koltuk var." } },
        { "drone", new[] { "Varışta pist yakınında drone bildirildi. Bekliyoruz.", "{fn}, tüm inişler durduruldu. Süre belirsiz.", "Yolcular gecikmeyi sordu, bilgilendirme anonsu yaptım.", "Yakıtımız bir süre beklemeye yeter." } } };

    void KonusmaBaslat()
    {
        Seslendirme.Sustur(); konusma.Clear(); bekleyen.Clear(); sorulan.Clear(); konusmaKay = Vector2.zero; replikZamani = Time.unscaledTime + .3f;
        if (karar.is_)
        {
            Soyle("Asistanın", "Bir dakikanız var mı? Karar vermeniz gereken bir konu geldi.");
            Soyle("Finans müdürü", $"Kasada {Sirket.Para(Sirket.S.nakit)} var. İki seçeneğin de maliyetini hesaba katmalıyız.");
            return;
        }
        if (!Telsiz.TryGetValue(karar.id, out var t)) return;
        Soyle("Kaptan", Doldur(t[0]));
        Soyle("Kule", Doldur(t[1]));
    }

    string Doldur(string s) => s.Replace("{fn}", baglam.fn).Replace("{alt}", baglam.alt);
    Replik Yeni(string kim, string ne) => new Replik { kim = kim, ne = ne, ses = Seslendirme.Iste(ne, kim, !karar.is_ && kim != "Sen") };
    void Soyle(string kim, string ne) => bekleyen.Enqueue(Yeni(kim, ne));

    // Update'ten: sıradaki repliği telsiz sesiyle ekler
    void KonusmaGuncelle()
    {
        if (karar == null || bekleyen.Count == 0 || Time.unscaledTime < replikZamani) return;
        var sira = bekleyen.Peek();
        // ses henüz hazırlanıyorsa en çok birkaç saniye bekle
        if (sira.ses != null && !sira.ses.bitti && Time.unscaledTime < replikZamani + 6) return;
        var r = bekleyen.Dequeue();
        konusma.Add(r);
        konusmaKay.y = 1e6f;
        replikZamani = Time.unscaledTime + (r.ses?.klip ? r.ses.klip.length + .35f : Mathf.Clamp(r.ne.Length * .018f, .7f, 2.2f));
        if (!karar.is_ && r.kim != "Sen") Ses.Cal(Ses.Telsiz, .5f);
        Seslendirme.Cal(r.ses);
    }

    void Sorgula(string kime)
    {
        if (!sorulan.Add(kime)) return;
        var c = baglam; var p = c.p;
        int yolcu = (int)((Sirket.EkoKoltuk(p) + p.bus) * (.7 + (p.id % 7) * .04));
        Telsiz.TryGetValue(karar.id, out var t);
        switch (kime)
        {
            case "kaptan":
                Soyle("Sen", "Kaptan, uçağın durumu ne?");
                Soyle("Kaptan", $"{p.reg}, {p.T.Ad}. Uçağı kontrol edebiliyoruz. Yaklaşık {(1.2 + (p.id % 5) * .3).ToString("0.0", Meydan.Tr)} saatlik yakıtımız var.");
                Soyle("Kaptan", p.saglik > 80 ? "Uçak bakımlı, bunun dışında bir arıza görmüyorum." : "Açık söyleyeyim, bu uçağın bakımı biraz geride kalmış.");
                break;
            case "kabin":
                Soyle("Sen", "Kabinde durum nasıl, yolcular ne halde?");
                Soyle("Kabin amiri", $"Uçakta {yolcu} yolcu, {2 + Math.Max(1, p.T.Yolcu / 50)} mürettebat var; {yolcu / 14} tanesi çocuk.");
                if (t != null) Soyle("Kabin amiri", Doldur(t[2]));
                break;
            case "kule":
                Soyle("Sen", "Kule, en yakın seçeneklerimiz neler?");
                Soyle("Kule", $"En uygun meydan {c.alt}. {c.B} için de beklemeniz mümkün, karar sizde.");
                break;
            case "teknik":
                Soyle("Sen", "Teknik ekip, sizce ne kadar ciddi?");
                if (t != null) Soyle("Teknik şef", t[3]);
                Soyle("Teknik şef", $"Kayıtlara göre teknik durum %{p.saglik.ToString("0")}, son A-bakımdan beri {p.saatA.ToString("0")} saat uçmuş.");
                break;
            case "finans":
                Soyle("Sen", "Rakamlar ne diyor?");
                Soyle("Finans müdürü", Sirket.S.haftalar.Count > 0 ? $"Geçen hafta {Sirket.Para(Sirket.S.haftalar.Last().kar)} sonuçla kapandı; borcumuz {Sirket.Para(Sirket.S.borc)}." : "Henüz haftalık raporumuz yok, temkinli olalım.");
                break;
            case "satis":
                Soyle("Sen", "Bu hatta rekabet nasıl?");
                Soyle("Satış müdürü", $"{c.A} – {c.B} hattında en güçlü rakip {c.rv}. Pazar payımız %{(Sirket.Hesapla(c.r, true).pay * 100).ToString("0")} civarında.");
                break;
        }
    }

    void KararVer(Secenek sec)
    {
        var c = baglam;
        string ad = sec.ad.Replace("${alt}", c.alt);
        bekleyen.Clear();
        Seslendirme.Sustur();
        konusma.Add(new Replik { kim = "Sen", ne = ad + "." });
        if (Sirket.KazaOlur(karar, System.Array.IndexOf(karar.sec, sec), c.p)) { KazaYasandi(c); return; }
        sonuc = sec.sonuc(c);
        Sirket.HaberEkle(karar.baslik + " (" + c.fn + "): " + sonuc);
        Soyle(karar.is_ ? "Asistanın" : "Kaptan", karar.is_ ? "Anlaşıldı, gereğini yapıyorum." : "Anlaşıldı, uyguluyoruz.");
        replikZamani = Time.unscaledTime;
        konusmaKay.y = 1e6f;
    }

    bool kaza;

    void KazaYasandi(OlayBaglam c)
    {
        kaza = true; bekleyen.Clear();
        sonuc = Sirket.Kaza(c);
        Soyle("Kaptan", "Mayday, mayday, mayday! " + c.fn + " kontrolü kaybediyoruz!");
        Soyle("Kule", c.fn + ", sizi duyuyoruz. " + c.fn + "? " + c.fn + ", cevap verin.");
        replikZamani = Time.unscaledTime;
        Ses.Cal(Ses.Alarm);
    }

    static string KonusanRengi(string kim) => kim == "Sen" ? "#1f5fd6" : kim == "Kule" ? "#7a4bb0" : kim.StartsWith("Kabin") ? "#128a52" : kim.StartsWith("Teknik") ? "#a86500" : "#16202b";

    void AcilEkrani(float W, float H)
    {
        if (karar == null) return;
        bool acil = !karar.is_;
        var eski = GUI.color; GUI.color = new Color(acil ? .35f : 0, 0, 0, acil ? .4f + .15f * Mathf.Sin(Time.unscaledTime * 4) : .5f);
        GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = eski;
        var c = baglam;
        float en = Mathf.Min(1180, W - 40), x = (W - en) / 2;

        // sol: olay ve karar
        GUILayout.BeginArea(new Rect(x, 70, 560, 760), kutu);
        GUILayout.BeginVertical(acil ? kirmizi : kart);
        GUILayout.Label(kaza ? "UÇAK KAZASI" : acil ? "!  ACİL DURUM  !" : "ŞİRKET KARARI", orta);
        GUILayout.Label(karar.baslik + "   ·   " + c.fn, baslik);
        GUILayout.EndVertical();
        GUILayout.Space(8); L(karar.metin(c));
        if (acil) Soluk($"{c.p.reg} · {c.p.T.Ad} · {c.A} – {c.B}");
        GUILayout.Space(10);
        if (sonuc != null)
        {
            Kalin("Sonuç");
            GUILayout.BeginVertical(kart); L(sonuc); GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Tamam", ana, GUILayout.Height(50))) Yap(() => { sonuc = null; karar = null; kaza = false; bekleyen.Clear(); Seslendirme.Sustur(); Sirket.Kaydet(); });
        }
        else
        {
            Kalin("Önce bilgi al");
            string[,] s = acil ? new[,] { { "kaptan", "Kaptana sor" }, { "kabin", "Kabin amirine sor" }, { "kule", "Kuleyle görüş" }, { "teknik", "Teknik ekibi ara" } }
                               : new[,] { { "finans", "Finans müdürü" }, { "satis", "Satış müdürü" } };
            for (int i = 0; i < s.GetLength(0); i++)
            {
                if (i % 2 == 0) GUILayout.BeginHorizontal();
                string k = s[i, 0];
                if (B(s[i, 1], 260, false, !sorulan.Contains(k))) Yap(() => Sorgula(k));
                if (i % 2 == 1 || i == s.GetLength(0) - 1) GUILayout.EndHorizontal();
            }
            GUILayout.FlexibleSpace();
            Kalin("Kararın ne?");
            foreach (var sec in karar.sec)
            {
                var o = sec;
                if (GUILayout.Button(sec.ad.Replace("${alt}", c.alt), ana, GUILayout.Height(46))) Yap(() => KararVer(o));
            }
        }
        GUILayout.EndArea();

        // sağ: konuşmalar
        float telsizUst = 70;
        if (CanliVar) { CanliCiz(new Rect(x + 576, 70, en - 576, 340)); telsizUst = 418; }
        GUILayout.BeginArea(new Rect(x + 576, telsizUst, en - 576, 830 - telsizUst), kutu);
        GUILayout.Label(acil ? "Telsiz" : "Görüşme", baslik);
        konusmaKay = GUILayout.BeginScrollView(konusmaKay);
        foreach (var r in konusma)
        {
            GUILayout.BeginVertical(kart);
            GUILayout.Label(Y("<b>" + r.kim + "</b>", KonusanRengi(r.kim)), yazi);
            L(r.ne);
            GUILayout.EndVertical();
        }
        if (bekleyen.Count > 0) Soluk("• • •");
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}
