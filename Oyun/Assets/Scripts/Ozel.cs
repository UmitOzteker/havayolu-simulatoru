using System;
using System.Collections.Generic;
using System.Linq;

[Serializable] public class OzelArac
{
    public int id, bitis, odeme, itibarOdul;     // bitis: işin biteceği gün (0 = boşta)
    public string tip, tescil, isAd = "";
    public double saglik = 100;
    public OzelTip T => OzelTip.Bul[tip];
}
[Serializable] public class VipIs
{
    public int id, koltuk, menzil, gun, odeme, itibar, sonGun, itibarOdul;
    public bool heli;
    public string baslik, aciklama;
}
[Serializable] public class Sponsor
{
    public string ad, is_;
    public int odeme, kalan, itibar, filo;       // odeme haftalık; kalan hafta
}

// VIP filo (helikopter ve iş jeti), özel işler ve sponsorluklar.
public static partial class Sirket
{
    public static readonly string[] DestekAd = { "Futbol takımı forma sponsorluğu", "Basketbol takımı", "Milli sporcular", "Film festivali", "Çocuklar uçuyor projesi" };
    public static readonly int[] DestekUcret = { 160000, 70000, 50000, 35000, 18000 };     // haftalık
    public static readonly int[] DestekPuan = { 7, 4, 3, 2, 2 };                           // itibar hedefine katkı
    public static int DestekToplam => Enumerable.Range(0, DestekAd.Length).Where(i => S.destekler.Contains(DestekAd[i])).Sum(i => DestekPuan[i]);

    public static int HeliYeri_ => 4 + 2 * Herhangi("heli");
    public const int JetYeri = 5;
    public static bool OzelYerVar(OzelTip t) => S.ozelFilo.Count(a => a.T.Heli == t.Heli) < (t.Heli ? HeliYeri_ : JetYeri);
    public static double OzelSatis(OzelArac a) => a.T.Fiyat * .7 * (.6 + .4 * a.saglik / 100);
    public static double OzelBakimBedeli(OzelArac a) => Math.Round((100 - a.saglik) * a.T.Fiyat * .0006);
    public static double OzelGiderGunluk(OzelArac a) => a.T.Fiyat * .0003 + (a.T.Heli ? 900 : 2500);

    public static void OzelAl(OzelTip t)
    {
        if (!OzelYerVar(t)) { Bildir(t.Heli ? "Helikopter yeri kalmadı. Üs ekranından helikopter pisti yapın." : "Özel jet apronunda yer yok."); return; }
        if (S.nakit < t.Fiyat) { Bildir("Nakit yetersiz."); return; }
        S.nakit -= t.Fiyat;
        string harf = "ABCDEFGHJKLMNPRSTUVYZ", tescil;
        do tescil = "TC-" + (t.Heli ? "H" : "V") + harf[R.Next(harf.Length)] + harf[R.Next(harf.Length)]; while (S.ozelFilo.Any(a => a.tescil == tescil));
        S.ozelFilo.Add(new OzelArac { id = ++S.sira, tip = t.Kod, tescil = tescil });
        HaberEkle(t.Ad + " (" + tescil + ") VIP filosuna katıldı.", false, true);
        IlanTamamla();
        Kaydet(); Degisti();
    }
    public static void OzelSat(OzelArac a)
    {
        if (a.bitis > 0) { Bildir("Görevdeki araç satılamaz."); return; }
        S.nakit += OzelSatis(a); S.ozelFilo.Remove(a); Kaydet(); Degisti();
    }
    public static void OzelBakim(OzelArac a)
    {
        double c = OzelBakimBedeli(a);
        if (S.nakit < c) { Bildir("Nakit yetersiz."); return; }
        Harca(2, c); a.saglik = 100; Kaydet();
    }

    public static bool Uygun(OzelArac a, VipIs i) => a.bitis == 0 && a.saglik >= 40 && a.T.Heli == i.heli && a.T.Koltuk >= i.koltuk && a.T.Menzil >= i.menzil;
    public static void IseGonder(OzelArac a, VipIs i)
    {
        if (!Uygun(a, i)) return;
        if (S.itibar < i.itibar) { Bildir("Bu müşteri en az %" + i.itibar + " itibar istiyor."); return; }
        a.bitis = S.gun + i.gun; a.odeme = i.odeme; a.isAd = i.baslik; a.itibarOdul = i.itibarOdul;
        S.isler.Remove(i);
        HaberEkle(a.tescil + " göreve çıktı: " + i.baslik + ".");
        Kaydet();
    }

    // tür: heli mi, başlık, açıklama, en az koltuk, en çok koltuk, menzil, itibar şartı, ödül
    static readonly (bool heli, string ad, string not, int k1, int k2, int menzil, int itibar, int odul)[] IsKaliplari =
    {
        (true, "Şehir içi VIP transferi", "Bir iş adamı trafiğe takılmadan toplantısına yetişmek istiyor.", 1, 6, 80, 0, 0),
        (true, "Hava ambulansı", "Hastaneler arası acil hasta nakli.", 3, 8, 200, 0, 2),
        (true, "Organ nakli", "Dakikalar önemli: nakil ekibi ve organ.", 2, 5, 350, 45, 3),
        (true, "Boğaz turu", "Turist grubu İstanbul'u havadan görmek istiyor.", 3, 8, 100, 0, 0),
        (true, "Film çekimi", "Dizi ekibi havadan çekim yapacak.", 2, 5, 150, 0, 0),
        (true, "Gelin transferi", "Düğüne helikopterle gelmek isteyen bir çift var.", 2, 4, 80, 0, 0),
        (true, "Açık deniz platformu", "Petrol platformuna personel değişimi.", 8, 16, 450, 40, 1),
        (true, "Orman yangını gözlemi", "Yangın bölgesinde keşif ve ekip taşıma.", 4, 10, 300, 40, 3),
        (true, "Dağda arama kurtarma", "Mahsur kalan dağcılar için ekip götürülecek.", 4, 12, 300, 45, 3),
        (true, "Enerji hattı kontrolü", "Yüksek gerilim hatları havadan taranacak.", 1, 4, 300, 0, 0),
        (true, "Konser sanatçısı", "Festival alanına gidiş dönüş.", 4, 10, 200, 50, 1),
        (false, "Toplantı uçuşu", "Yönetim kurulu aynı gün gidip dönecek.", 4, 9, 2000, 0, 0),
        (false, "Futbol takımı deplasmanı", "Takım ve teknik heyet deplasmana gidiyor.", 30, 45, 3000, 50, 2),
        (false, "Sanatçı turnesi", "Birkaç şehirlik Avrupa turnesi.", 6, 14, 3500, 45, 1),
        (false, "Devlet heyeti", "Resmi ziyaret için heyet taşınacak.", 12, 19, 7000, 70, 4),
        (false, "Aile tatili", "Maldivler'e özel uçakla tatil.", 6, 12, 8000, 55, 1),
        (false, "Yatırımcı turu", "Körfez ve Londra duraklı yatırımcı gezisi.", 6, 12, 5000, 40, 0),
        (false, "Medikal tahliye", "Yurt dışındaki hasta Türkiye'ye getirilecek.", 4, 8, 3500, 35, 3),
        (false, "Fuar delegasyonu", "İhracatçılar uluslararası fuara gidiyor.", 12, 40, 2500, 35, 0),
        (false, "Okyanus aşırı özel sefer", "New York'tan Tokyo'ya aktarmasız VIP yolculuk.", 8, 19, 12000, 65, 2),
    };

    // iş, ona uyan en ucuz araca göre fiyatlanır
    static VipIs IlanUret(OzelTip icin = null)
    {
        for (int deneme = 0; deneme < 60; deneme++)
        {
            var k = IsKaliplari[R.Next(IsKaliplari.Length)];
            if (icin != null && k.heli != icin.Heli) continue;
            int koltuk = k.k1 + R.Next(k.k2 - k.k1 + 1), menzil = (int)(k.menzil * (.8 + Rnd() * .3));
            if (icin != null) { if (icin.Koltuk < k.k1 || icin.Menzil < menzil) continue; koltuk = Math.Min(koltuk, icin.Koltuk); }
            var uyan = OzelTip.Hepsi.Where(t => t.Heli == k.heli && t.Koltuk >= koltuk && t.Menzil >= menzil).OrderBy(t => t.Fiyat).FirstOrDefault();
            if (uyan == null) continue;
            int gun = 1 + R.Next(k.heli ? 3 : 5);
            double ucret = (uyan.Fiyat * .004 + (k.heli ? 6000 : 20000)) * gun * (.9 + Rnd() * .4) * (1 + .1 * Herhangi("heli") * (k.heli ? 1 : 0) + DestekToplam * .01);
            return new VipIs
            {
                id = ++S.sira, heli = k.heli, baslik = k.ad, aciklama = k.not, koltuk = koltuk, menzil = menzil, gun = gun,
                odeme = (int)(Math.Round(ucret / 500) * 500), itibar = k.itibar, itibarOdul = k.odul, sonGun = S.gun + 8 + R.Next(8)
            };
        }
        return null;
    }

    // her zaman birkaç ilan olsun; eldeki araçlara uygunları da bulunsun
    public static void IlanTamamla()
    {
        foreach (var tur in new[] { true, false })
        {
            var elde = S.ozelFilo.Where(a => a.T.Heli == tur).Select(a => a.T).ToList();
            int uygun = S.isler.Count(i => elde.Any(t => i.heli == tur && t.Koltuk >= i.koltuk && t.Menzil >= i.menzil));
            for (int n = uygun; elde.Count > 0 && n < 2; n++) { var y = IlanUret(elde[R.Next(elde.Count)]); if (y != null) S.isler.Add(y); }
            for (int n = S.isler.Count(i => i.heli == tur); n < 4; n++) { var y = IlanUret(); if (y != null) S.isler.Add(y); }
        }
    }

    static readonly (string ad, string is_)[] Markalar =
    {
        ("Anadolu Bank", "banka"), ("Zirve Telekom", "telefon"), ("Mavi Kola", "içecek"), ("Atlas Sigorta", "sigorta"), ("Boğaz Kahvesi", "kahve"),
        ("Nova Teknoloji", "elektronik"), ("Altın Saat", "saat"), ("Yıldız Enerji", "enerji"), ("Pera Giyim", "giyim"), ("Ege Zeytin", "gıda"),
        ("Kuzey Otomotiv", "otomobil"), ("Turkuaz Otelleri", "turizm")
    };
    public const int SponsorSiniri = 3;
    public static void TeklifYenile()
    {
        S.teklifler.Clear();
        foreach (var m in Markalar.Where(m => S.sponsorlar.All(s => s.ad != m.ad)).OrderBy(_ => R.Next()).Take(4))
        {
            int sart = 35 + R.Next(9) * 5, filo = 2 + R.Next(8);
            double ucret = (25000 + S.filo.Count * 6000 + S.ozelFilo.Count * 4000) * (.5 + sart / 60.0) * (.8 + Rnd() * .5);
            S.teklifler.Add(new Sponsor { ad = m.ad, is_ = m.is_, itibar = sart, filo = filo, kalan = 12 + R.Next(5) * 6, odeme = (int)(Math.Round(ucret / 1000) * 1000) });
        }
    }
    public static bool SponsorUygun(Sponsor s) => S.itibar >= s.itibar && S.filo.Count >= s.filo;
    public static void SponsorKabul(Sponsor s)
    {
        if (S.sponsorlar.Count >= SponsorSiniri) { Bildir("En fazla " + SponsorSiniri + " sponsor alınabilir."); return; }
        if (!SponsorUygun(s)) return;
        S.teklifler.Remove(s); S.sponsorlar.Add(s);
        HaberEkle(s.ad + " ana sponsorlarınız arasına katıldı.", false, true);
        Kaydet(); Degisti();
    }
    public static void SponsorBirak(Sponsor s) { S.sponsorlar.Remove(s); S.itibar = Math.Max(1, S.itibar - 1); Kaydet(); Degisti(); }
    public static void Destekle(int i)
    {
        if (!S.destekler.Remove(DestekAd[i])) { S.destekler.Add(DestekAd[i]); HaberEkle(DestekAd[i] + " desteklenmeye başladı.", false, true); }
        Kaydet(); Degisti();
    }

    // Gun() içinden
    static void OzelGun()
    {
        foreach (var a in S.ozelFilo)
        {
            Harca(8, OzelGiderGunluk(a));
            if (a.bitis == 0) continue;
            a.saglik = Math.Max(0, a.saglik - 2.5);
            if (S.gun < a.bitis) continue;
            double bahsis = Rnd() < .15 ? a.odeme * .1 : 0;
            S.hGelir += a.odeme + bahsis; S.nakit += a.odeme + bahsis;
            S.itibar = Math.Min(99, S.itibar + a.itibarOdul * .35);
            HaberEkle(a.tescil + " " + a.isAd + " görevini tamamladı: " + Para(a.odeme + bahsis) + (bahsis > 0 ? " (bahşiş dahil)" : ""), false, true);
            a.bitis = 0; a.isAd = "";
        }
        S.isler.RemoveAll(i => i.sonGun <= S.gun);
        IlanTamamla();

        if (S.gun % 7 == 0)
        {
            foreach (var s in S.sponsorlar.ToList())
            {
                if (S.itibar < s.itibar - 10) { S.sponsorlar.Remove(s); HaberEkle(s.ad + " itibar kaybı yüzünden sponsorluğu bitirdi.", true, true); continue; }
                S.hGelir += s.odeme; S.nakit += s.odeme;
                if (--s.kalan <= 0) { S.sponsorlar.Remove(s); HaberEkle(s.ad + " ile sponsorluk anlaşması sona erdi.", false, true); }
            }
            for (int i = 0; i < DestekAd.Length; i++) if (S.destekler.Contains(DestekAd[i])) Harca(8, DestekUcret[i]);
        }
        if (S.gun % 14 == 0 || S.teklifler.Count == 0) TeklifYenile();
    }
}
