using System;
using System.Collections.Generic;
using System.Linq;

// Karar gerektiren olaylar (uçuş acil durumları ve iş kararları).
public class OlayBaglam
{
    public Plane p; public Hat r;
    public string fn, A, B, alt, rv;
    public double W => p.T.Genis ? 2.2 : 1;
}
public class Secenek { public string ad; public Func<OlayBaglam, string> sonuc; }
public class Karar
{
    public string id, baslik; public bool is_; public Func<OlayBaglam, string> metin; public Secenek[] sec;
}

public static partial class Sirket
{
    static bool Sans(double p) => Rnd() < p;
    public static void Ode(double x, int kalem = 8) => Harca(kalem, x);
    static void Puan(double x) => S.itibar = Math.Max(1, Math.Min(99, S.itibar + x));
    static void Ariza(OlayBaglam c, int gun, double bedel, double hasar = 0, string ad = "Arıza onarımı")
    {
        c.p.durum = "mx"; c.p.biter = S.gun + gun; c.p.isAdi = ad; c.p.saglik = Math.Max(5, c.p.saglik - hasar);
        if (bedel > 0) Harca(2, bedel);
        Yenile();
    }
    static Secenek O(string ad, Func<OlayBaglam, string> f) => new Secenek { ad = ad, sonuc = f };
    static Karar K(string id, string baslik, Func<OlayBaglam, string> m, params Secenek[] s) => new Karar { id = id, baslik = baslik, metin = m, sec = s };
    static Karar Is(string id, string baslik, Func<OlayBaglam, string> m, params Secenek[] s) => new Karar { id = id, baslik = baslik, metin = m, sec = s, is_ = true };

    public static readonly Karar[] Kararlar = {
    K("med", "Tıbbi acil durum", c => $"{c.fn} ({c.A} – {c.B}) seyirde. 60 yaşlarında bir yolcunun göğüs ağrısı var. En yakın uygun meydan: {c.alt}.",
        O("Alternatife divert et", c => { Ode(45e3 * c.W); Puan(3); return $"{c.alt} meydanına inildi, yolcu hastaneye kaldırıldı. Maliyet {Para(45e3 * c.W)}."; }),
        O("Doktor anonsu yap", c => { if (Sans(.55)) { Puan(2); return "Uçakta bir kardiyolog vardı; yolcu stabil, uçuş normal devam etti."; } Ode(55e3 * c.W); Puan(1); return "Doktor çıkmadı, gecikmeli divert edildi."; }),
        O("Varışa devam et", c => { if (Sans(.7)) return "Yolcu varışta ambulansla alındı, durumu iyi."; Puan(-7); return "Yolcunun durumu ağırlaştı, eleştiri büyüdü. İtibar −7."; })),
    K("bird", "Kuş çarpması", c => $"{c.fn} {c.A} kalkışında kuş sürüsüne girdi. Sol motorda titreşim var, değerler limit içinde.",
        O("Kalkış meydanına dön", c => { Ariza(c, 3, 150e3 * c.W, 5, "Motor muayenesi"); return "Güvenle dönüldü. Motor muayenesi 3 gün sürecek."; }),
        O("Devam et, motoru izle", c => { if (Sans(.6)) return "Uçuş sorunsuz tamamlandı."; Ariza(c, 10, 900e3 * c.W, 20, "Motor değişimi"); Puan(-4); return "Fan kanatlarında ciddi hasar: motor değişimi, 10 gün."; })),
    K("eng", "Motor uyarısı", c => $"{c.fn} kokpitinde 2 numaralı motor yağ basıncı uyarısı. Yakındaki meydan: {c.alt}.",
        O("Motoru kapat, divert et", c => { Ariza(c, 5, 180e3 * c.W, 8); Ode(60e3 * c.W); Puan(2); return $"Tek motorla {c.alt} meydanına güvenli iniş. Yağ pompası arızalıymış."; }),
        O("Rölantiye al, devam et", c => { if (Sans(.8)) return "Sensör arızasıymış; uçuş normal tamamlandı."; Ariza(c, 14, 2e6 * c.W, 25, "Motor değişimi"); Puan(-8); return "Motor uçuşta durdu, acil iniş yapıldı. Haberlerde manşet oldu."; })),
    K("turb", "Şiddetli türbülans", c => $"{c.fn} rotasında 30 dakika sonra şiddetli türbülans var. Kabin servisi sürüyor.",
        O("Etrafından dolaş", c => { Ode(14e3 * c.W, 0); return "Rota uzadı ama yolcular sarsıntı hissetmedi."; }),
        O("Kemerleri bağlat, rotada kal", c => { if (Sans(.65)) return "Sarsıntılı geçti, kimse yaralanmadı."; Ode(80e3); Puan(-5); return "Üç kişi hafif yaralandı. Tazminat ödendi."; })),
    K("unruly", "Kural dışı yolcu", c => $"{c.fn} kabininde alkollü bir yolcu ekibe saldırdı ve kapıya yöneldi.",
        O("En yakın meydana in", c => { Ode(50e3 * c.W); Puan(1); return $"{c.alt} meydanında polis yolcuyu gözaltına aldı."; }),
        O("Kelepçele, devam et", c => { if (Sans(.75)) return "Yolcu etkisiz hale getirildi, varışta teslim edildi."; Puan(-4); Ode(20e3); return "Kavga büyüdü, videolar yayıldı."; })),
    K("fog", "Varışta yoğun sis", c => $"{c.B} meydanında görüş 150 metre. {c.fn} 40 dakika içinde varacak.",
        O("Bekleme paternine gir", c => { if (Sans(.65)) { Ode(18e3, 0); return "Sis açıldı, iniş yapıldı."; } Ode(75e3 * c.W); Puan(-2); return $"Sis açılmadı, {c.alt} meydanına divert edildi."; }),
        O("CAT III otomatik iniş", c => { if (c.p.yas < 10 && Sans(.85)) return "Otomatik iniş sistemi kusursuz çalıştı."; Ode(80e3 * c.W); return $"Pas geçildi, {c.alt} meydanına divert edildi."; }),
        O("Alternatif meydana git", c => { Ode(60e3 * c.W); Puan(-1); return $"{c.alt} meydanına inildi."; })),
    K("press", "Kabin basıncı düşüyor", c => $"{c.fn} 37.000 ft'te. Kabin irtifası yavaşça artıyor.",
        O("Acil alçal ve divert et", c => { Ariza(c, 4, 110e3 * c.W, 5); Puan(2); return "Kontrollü alçalma ve güvenli iniş. Kapı contası değişti."; }),
        O("10.000 ft'te devam et", c => { if (Sans(.85)) { Ode(30e3 * c.W, 0); return "Fazla yakıt yakıldı ama uçuş tamamlandı."; } Ariza(c, 6, 200e3 * c.W, 10); Puan(-3); return "Sorun büyüdü, divert edildi."; })),
    K("smoke", "Kokpitte duman kokusu", c => $"{c.fn} pilotları elektrik yanığı kokusu bildiriyor.",
        O("Derhal divert et", c => { Ariza(c, 3, 90e3 * c.W, 4); Puan(1); return "Arızalı fırın kablosu bulundu."; }),
        O("Kaynağı araştır", c => { if (Sans(.6)) return "Mutfak fırınıymış; uçuş normal devam etti."; Ariza(c, 6, 250e3 * c.W, 10); Puan(-3); return "Elektrik paneli ısındı, acil iniş yapıldı."; })),
    K("battery", "Kabinde pil yangını", c => $"{c.fn} kabininde bir powerbank alev aldı; ekip müdahale etti.",
        O("Divert et", c => { Ode(70e3 * c.W); Puan(1); return "İhtiyaten inildi, koltuk değiştirildi."; }),
        O("Söndü, devam et", c => { if (Sans(.85)) return "Uçuş olaysız tamamlandı."; Puan(-6); Ode(120e3); return "Pil yeniden alev aldı; soruşturma açıldı."; })),
    K("baby", "Uçakta doğum", c => $"{c.fn} yolcularından hamile bir kadının sancıları başladı.",
        O("Divert et", c => { Ode(55e3 * c.W); Puan(3); return "Sağlıklı bir bebek dünyaya geldi."; }),
        O("Uçakta doğuma yardım et", c => { if (Sans(.75)) { Puan(6); return "Bebek uçakta doğdu, haberlerde manşet. İtibar +6."; } Puan(-5); Ode(60e3); return "Komplikasyon oldu, divert edildi."; })),
    K("bomb", "Bomba ihbarı", c => $"{c.fn} tuvaletinde \"uçakta bomba var\" notu bulundu.",
        O("Divert et, tam arama", c => { Ode(160e3 * c.W); Puan(2); return "Arama yapıldı, asılsız çıktı. Yolcular takdir etti."; }),
        O("Devam et, güvenliği uyar", c => { if (Sans(.9)) { Puan(-5); return "Asılsızdı ama prosedüre uymadığınız basına sızdı."; } Puan(-15); Ode(500e3); return "Otorite soruşturma açtı, büyük ceza."; })),
    K("lightning", "Yıldırım çarpması", c => $"{c.fn} alçalırken yıldırım çarptı. Sistemler normal.",
        O("Varışta detaylı muayene", c => { Ariza(c, 1, 25e3); return "Küçük yanık izi 1 günde onarıldı."; }),
        O("Görsel kontrolle devam", c => { if (Sans(.7)) return "Sorun çıkmadı."; Ariza(c, 7, 400e3 * c.W, 12); return "Radomda gizli hasar bulundu: 7 gün yerde."; })),
    K("tyre", "İnişte lastik patladı", c => $"{c.fn} {c.B} meydanında lastik patlattı.",
        O("Parçayı ekspres getir", c => { Ariza(c, 1, 90e3); return "Uçak ertesi gün uçtu."; }),
        O("Normal tedarik bekle", c => { Ariza(c, 5, 20e3); return "Uçak 5 gün yerde kaldı."; })),
    K("aog", "Yerde teknik arıza", c => $"{c.p.reg} kalkış öncesi hidrolik pompa arızası verdi.",
        O("Wet lease ile uç", c => { Ode(120e3 * c.W); Ariza(c, 2, 60e3); return "Kiralık uçakla sefer yapıldı."; }),
        O("Seferi iptal et", c => { Ariza(c, 2, 60e3); Ode(50e3 * c.W); Puan(-3); return "Yolculara tazminat ödendi."; })),
    K("overbook", "Fazla satış", c => $"{c.fn} kapısında 9 yolcu fazla.",
        O("Gönüllülere kupon ver", c => { Ode(2700); Puan(1); return "9 gönüllü çıktı."; }),
        O("Rastgele yolcu indir", c => { Ode(5400); Puan(-4); return "Video yayıldı. İtibar −4."; })),
    K("luggage", "Kayıp bagaj krizi", c => $"Bagaj sistemi çöktü; {c.fn} yolcularının 140 bavulu yüklenemedi.",
        O("Kuryeyle gönder + 100$", c => { Ode(30e3); Puan(2); return "Yolcular memnun kaldı."; }),
        O("Standart prosedür", c => { Ode(5e3); Puan(-4); return "Şikayet yağdı. İtibar −4."; })),
    K("vip", "Ünlü yolcu", c => $"Ünlü bir futbolcu {c.fn} seferinde ekonomide uçuyor.",
        O("Business'a yükselt", c => { Puan(3); return "Paylaşımı 2 milyon izlendi. İtibar +3."; }),
        O("Kurallara göre davran", c => { if (Sans(.5)) return "Bir şey olmadı."; Puan(-2); return "Gecikmeyi eleştirdi."; })),
    K("drone", "Pistte drone", c => $"{c.B} meydanında drone görüldü, trafik durdu.",
        O("Beklemeye gir", c => { if (Sans(.7)) { Ode(15e3, 0); return "25 dakika sonra trafik açıldı."; } Ode(70e3 * c.W); return $"Kapanış uzadı, {c.alt} meydanına divert."; }),
        O("Alternatife git", c => { Ode(60e3 * c.W); return $"{c.alt} meydanına inildi."; })),
    Is("pricewar", "Fiyat saldırısı", c => $"{c.rv}, {c.A} – {c.B} hattında %15 indirim başlattı.",
        O("Fiyatı düşür (−%12)", c => { c.r.eko = Math.Round(c.r.eko * .88); Rek(c.r.a, c.r.b).fiyat *= .9; return $"Bilet {c.r.eko}$ oldu; payınız korundu."; }),
        O("Sadakat kampanyası", c => { Ode(150e3); Puan(2); Rek(c.r.a, c.r.b).fiyat *= .92; return "Kampanya müşterileri tuttu."; }),
        O("Görmezden gel", c => { Rek(c.r.a, c.r.b).fiyat *= .85; return "Rakip ucuzladı; yolcu kaybedebilirsiniz."; })),
    Is("codeshare", "Ortak uçuş teklifi", c => $"{c.rv}, {c.A} – {c.B} hattında codeshare öneriyor.",
        O("Kabul et", c => { var k = Rek(c.r.a, c.r.b); k.sefer = Math.Round(k.sefer * .85); S.ortaklar.Add(new Ortak { k = HatKodu(c.r.a, c.r.b), bit = S.gun + 180 }); return "180 günlük anlaşma yapıldı."; }),
        O("Reddet", c => "Bağımsız kaldınız.")),
    Is("hedge", "Yakıt sabitleme teklifi", c => $"Bankanız jet yakıtını 90 gün ton başı ${Math.Round(S.yakit * 1030)} sabitlemeyi teklif ediyor (bugün ${Math.Round(S.yakit * 1000)}).",
        O("Kabul et", c => { S.hedgeFiyat = S.yakit * 1.03; S.hedgeBit = S.gun + 90; return "Yakıt fiyatı 90 gün sabit."; }),
        O("Reddet", c => "Spot piyasada kaldınız.")),
    Is("union", "Sendika talebi", c => "Pilot sendikası %6 zam istiyor; aksi halde iş bırakacak.",
        O("Zammı ver", c => { S.ekipCarpan *= 1.06; Puan(1); return "Anlaşma sağlandı."; }),
        O("%3 teklif et", c => { S.ekipCarpan *= 1.03; if (Sans(.55)) return "%3'te uzlaşıldı."; S.olaylar.Add(new Olay { k = "grev", bit = S.gun + 2 }); Puan(-5); return "2 gün grev yapıldı, sonra %3'te anlaşıldı."; }),
        O("Reddet", c => { S.olaylar.Add(new Olay { k = "grev", bit = S.gun + 3 }); Puan(-8); return "3 gün grev. Ağır itibar kaybı."; })),
    Is("slot", "Slot fırsatı", c => $"{c.A} havalimanında sabah slotları satışta.",
        O("Satın al ($2 Mn)", c => { Ode(2e6); var k = Rek(c.r.a, c.r.b); k.sefer = Math.Round(k.sefer * .8); Puan(1); return "Sabah slotları sizin."; }),
        O("Geç", c => { var k = Rek(c.r.a, c.r.b); k.sefer = Math.Round(k.sefer * 1.1 + 2); return $"Slotları {c.rv} aldı."; })),
    Is("inspect", "Denetim", c => $"Otorite {c.p.reg} için denetim yapacak. Teknik durum %{Math.Round(c.p.saglik)}.",
        O("Hazırlan (1 gün yerde)", c => { Ariza(c, 1, 15e3, 0, "Denetim hazırlığı"); c.p.saglik = Math.Min(100, c.p.saglik + 5); return "Denetim kusursuz geçti."; }),
        O("Olduğu gibi kalsın", c => { if (c.p.saglik > 70) return "Denetimden geçti."; Ode(250e3); Puan(-4); Ariza(c, 4, 50e3); return "Eksik bulundu: ceza kesildi, 4 gün yerde."; })),
    };

    // Bugün karar gerektiren bir olay var mı?
    public static (Karar, OlayBaglam)? OlayDene()
    {
        int sik = S.olaySik;
        if (S.iflas || sik == 0 || S.gun - S.sonOlay < (sik == 2 ? 8 : 30) || Rnd() > (sik == 2 ? .11 : .06)) return null;
        var uygun = S.filo.Where(p => p.durum == "ok" && p.rota != 0 && p.sefer > 0).ToList();
        if (uygun.Count == 0) return null;
        var havuz = Kararlar.Where(k => !S.sonOlaylar.Contains(k.id)).ToList();
        var olay = havuz.Count > 0 ? havuz[R.Next(havuz.Count)] : Kararlar[R.Next(Kararlar.Length)];
        return Baglam(olay, uygun[R.Next(uygun.Count)]);
    }
    public static (Karar, OlayBaglam)? Baglam(Karar olay, Plane pl)
    {
        var hat = HatBul(pl.rota); if (hat == null) return null;
        bool ters = Rnd() < .5; string a = ters ? hat.b : hat.a, b = ters ? hat.a : hat.b;
        S.sonOlay = S.gun; S.sonOlaylar.Add(olay.id); while (S.sonOlaylar.Count > 14) S.sonOlaylar.RemoveAt(0);
        // yolun ortasına en yakın büyük meydan
        Meydan A = Meydan.Bul[a], B = Meydan.Bul[b], alt = A; double en = 1e12, mlat = (A.Lat + B.Lat) / 2, mlon = A.Lon + (((B.Lon - A.Lon + 540) % 360) - 180) / 2;
        foreach (var m in Meydan.Hepsi)
        {
            if (m.Boyut < 3 || m.Kod == a || m.Kod == b) continue;
            double dx = (m.Lon - mlon + 540) % 360 - 180, dy = m.Lat - mlat, d = dx * dx + dy * dy;
            if (d < en) { en = d; alt = m; }
        }
        return (olay, new OlayBaglam { p = pl, r = hat, fn = SeferNo(pl), A = A.Ad, B = B.Ad, alt = alt.Ad + " (" + alt.Kod + ")", rv = BasRakip(hat.a, hat.b) });
    }
    public static string SeferNo(Plane p) => S.kod + " " + (100 + p.id * 7 % 900);
}
