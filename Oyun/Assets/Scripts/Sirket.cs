using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// ---------- kayıtlı veri ----------
[Serializable] public class Plane { public int id; public string reg, tip, durum = "ok", isAdi = ""; public bool kira = true; public int bus, eko, rota, sefer, biter; public string renk = ""; public double yas, saglik = 100, aylik, deger, saatA, saatC; public bool wifi, ife, koltuk, motor; public Tip T => Tip.Bul[tip]; }
[Serializable] public class Hat { public int id, acildi; public string a, b; public double eko, bus, hPax, hKap, hKar, sonPax, sonLf, sonKar; public bool veriVar; public int oto; }   // oto: 0 elle, 1 %90+ doluluk, 2 en yüksek kâr
[Serializable] public class Rekabet { public string k; public double sefer, fiyat; }
[Serializable] public class Pilot { public int id, egitim, saat; public string ad, aile; public bool kaptan; public double maas; }
[Serializable] public class Teklif { public int id, teslim; public string tip; public bool kira; public double yas, saglik = 100, fiyat; }
[Serializable] public class UsTesis { public string us; public int[] seviye = new int[10]; }
[Serializable] public class Insaat { public string us; public int tesis, seviye, bas, bit; }
[Serializable] public class Haber { public int gun; public string metin; public bool kotu; }
[Serializable] public class Hafta { public int gun; public double gelir, gider; public double kar => gelir - gider; }
[Serializable] public class Olay { public string k, bolge; public int bit; }
[Serializable] public class Ortak { public string k; public int bit; }

[Serializable]
public class Durumu
{
    public string ad = "Ayasofya Hava Yolları", kod = "AY", kuyruk = "#13294b", serit = "#c9a227", govde = "#f5f4ef";
    public string logo = "txt", logoDosya = "";
    public int gun, sira, servis = 1, olaySik = 1, sonOlay;
    public double nakit, borc, itibar = 55, yakit = .78, ekipCarpan = 1, dakiklik = .9, hedgeFiyat;
    public int hedgeBit, kabin;
    public int otoFiyat;                        // yeni rotaların fiyat modu
    public bool otoBakim = true, iflas;
    public List<string> usler = new List<string>(), sonOlaylar = new List<string>();
    public List<Plane> filo = new List<Plane>();
    public List<Hat> hatlar = new List<Hat>();
    public List<Rekabet> rekabet = new List<Rekabet>();
    public List<Pilot> pilotlar = new List<Pilot>(), basvuru = new List<Pilot>();
    public List<Teklif> pazar = new List<Teklif>();
    public List<UsTesis> tesisler = new List<UsTesis>();
    public List<Insaat> insaatlar = new List<Insaat>();
    public List<Haber> haberler = new List<Haber>();
    public List<Hafta> haftalar = new List<Hafta>();
    public List<Olay> olaylar = new List<Olay>();
    public List<Ortak> ortaklar = new List<Ortak>();
    public double hGelir; public double[] hGider = new double[9];
    public List<OzelArac> ozelFilo = new List<OzelArac>();
    public List<VipIs> isler = new List<VipIs>();
    public List<Sponsor> sponsorlar = new List<Sponsor>(), teklifler = new List<Sponsor>();
    public List<string> destekler = new List<string>();
    public string Imza() => ad + kod + kuyruk + serit + logo + logoDosya;
}

public class Tahmin
{
    public double mesafe, refE, refB, sefer, kapE, kapB, yolcuE, yolcuB, gelir, kargo, gider, kar, doluluk, pay;
    public double[] kalem = new double[7]; // yakıt, ekip, bakım, meydan, hava sahası, ikram, satış
}

// ---------- oyun kuralları ----------
public static partial class Sirket
{
    public static Durumu S;
    public static event Action Degisti;       // filo / marka / tesis değişince 3D yenilenir
    public static Action<string> Bildir = _ => { };
    public static string KayitYolu;

    public static readonly string[] GiderAdi = { "Yakıt", "Ekip", "Bakım", "Meydan", "Hava sahası", "İkram", "Satış", "Kira", "Genel + faiz" };
    public static readonly string[] ServisAdi = { "Düşük maliyet", "Standart", "Premium" };
    static readonly double[] ServisE = { 1.5, 5, 11 }, ServisB = { 15, 30, 60 }, ServisQ = { -.08, 0, .08 }, ServisR = { -10, 0, 9 };
    static readonly HashSet<string> Slot = new HashSet<string> { "LHR", "CDG", "FRA", "AMS", "JFK", "HND", "DXB", "HKG", "SIN", "IST" };
    public const double AINT = 750, CINT = 7500;
    static System.Random R = new System.Random();
    public static double Rnd() => R.NextDouble();
    static double Gauss() => Math.Sqrt(-2 * Math.Log(1 - Rnd())) * Math.Cos(2 * Math.PI * Rnd());
    static double Sinir(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
    static double Karma(string s) { uint h = 2166136261; foreach (var c in s) h = unchecked((h ^ c) * 16777619u); return h / 4294967296.0; }

    public static string Para(double v)
    {
        double a = Math.Abs(v); string s = v < 0 ? "−" : "";
        if (a >= 1e9) return s + "$" + (a / 1e9).ToString("0.00", Meydan.Tr) + " Mr";
        if (a >= 1e6) return s + "$" + (a / 1e6).ToString("0.0", Meydan.Tr) + " Mn";
        if (a >= 1e3) return s + "$" + Math.Round(a / 1e3) + " B";
        return s + "$" + Math.Round(a);
    }
    public static string Sayi(double v) => Math.Round(v).ToString("N0", Meydan.Tr);
    public static DateTime Tarih(int gun) => new DateTime(2026, 11, 20).AddDays(gun);
    public static void Yenile() => Degisti?.Invoke();

    // ---------- kayıt ----------
    public static void Kaydet() { if (S != null) try { File.WriteAllText(KayitYolu, JsonUtility.ToJson(S)); } catch (Exception e) { Debug.LogWarning(e.Message); } }
    public static bool Yukle()
    {
        try { if (!File.Exists(KayitYolu)) return false; S = JsonUtility.FromJson<Durumu>(File.ReadAllText(KayitYolu)); return S != null && S.usler.Count > 0; }
        catch (Exception e) { Debug.LogWarning(e.Message); return false; }
    }

    public static void YeniOyun(string ad, string kod, string kuyruk, string serit, string us, string logo = "txt", string logoDosya = "")
    {
        S = new Durumu { ad = ad, kod = kod, kuyruk = kuyruk, serit = serit, nakit = 90e6, logo = logo, logoDosya = logoDosya };
        S.usler.Add(us);
        foreach (var t in new[] { "A20N", "B38M", "A320" })
        {
            var p = YeniUcak(t); p.aylik = Math.Round(Tip.Bul[t].Kira * .85); p.deger = Tip.Bul[t].Fiyat * .8; p.yas = 3 + R.Next(5); p.saglik = 85 + R.Next(10); p.saatA = Rnd() * 500; p.saatC = 1500 + Rnd() * 4000; p.bus = 12;
            S.filo.Add(p);
        }
        PazarYenile(); BasvuruYenile(); EkibiTamamla();
        HaberEkle("Şirket " + Meydan.Bul[us].Ad + " üssünde 3 uçakla kuruldu. Rotalar ekranından ilk hattınızı açın.");
        Kaydet(); Yenile();
    }

    public static Plane YeniUcak(string tip)
    {
        const string L = "ABCDEFGHJKLMNPRSTUVYZ";
        string reg;
        do reg = "TC-" + L[R.Next(21)] + L[R.Next(21)] + L[R.Next(21)]; while (S.filo.Any(p => p.reg == reg));
        return new Plane { id = ++S.sira, reg = reg, tip = tip, aylik = Tip.Bul[tip].Kira, deger = Tip.Bul[tip].Fiyat };
    }

    public static void HaberEkle(string t, bool kotu = false, bool goster = false)
    {
        S.haberler.Insert(0, new Haber { gun = S.gun, metin = t, kotu = kotu });
        if (S.haberler.Count > 80) S.haberler.RemoveAt(80);
        if (goster) Bildir(t);
    }

    // ---------- tesisler ----------
    public static int[] Seviye(string us)
    {
        var u = S.tesisler.FirstOrDefault(x => x.us == us);
        if (u == null) { u = new UsTesis { us = us }; if (us == S.usler[0]) u.seviye[0] = 1; S.tesisler.Add(u); }
        if (u.seviye.Length < Tesis.Hepsi.Length) Array.Resize(ref u.seviye, Tesis.Hepsi.Length);   // eski kayıtlar
        return u.seviye;
    }
    static int Sira(string kod) => Array.FindIndex(Tesis.Hepsi, t => t.Kod == kod);
    public static int Herhangi(string kod) { int i = Sira(kod); return S.usler.Max(b => Seviye(b)[i]); }
    static int Rotada(string a, string b, string kod) { int i = Sira(kod); return Math.Max(S.usler.Contains(a) ? Seviye(a)[i] : 0, S.usler.Contains(b) ? Seviye(b)[i] : 0); }
    public static int Kapi(string us) => 4 * (Seviye(us)[0] + 1) + 4 * Seviye(us)[Sira("uydu")] + 4 * Seviye(us)[Sira("uydu2")];
    public static int Bagli(string us) => S.filo.Count(p => { var r = HatBul(p.rota); return r != null && (r.a == us || r.b == us); });
    public static bool KapiYetersiz(string us) => S.usler.Contains(us) && Bagli(us) > Kapi(us);
    public static bool Insa(string us, int i)
    {
        var t = Tesis.Hepsi[i]; int lv = Seviye(us)[i];
        if (lv >= t.Azami || S.insaatlar.Any(x => x.us == us && x.tesis == i)) return false;
        if (t.Kod == "uydu2" && Seviye(us)[Sira("uydu")] < 1) { Bildir("İkinci iskele için önce uydu terminal gerekli."); return false; }
        if (S.nakit < t.Fiyat[lv]) { Bildir("İnşaat için nakit yetersiz."); return false; }
        Harca(8, t.Fiyat[lv]);
        S.insaatlar.Add(new Insaat { us = us, tesis = i, seviye = lv + 1, bas = S.gun, bit = S.gun + t.Gun[lv] });
        HaberEkle(Meydan.Bul[us].Ad + ": " + t.Ad + " inşaatı başladı (" + t.Gun[lv] + " gün).", false, true);
        Kaydet(); Yenile(); return true;
    }
    public static double UsBedeli(string kod) => Meydan.Bul[kod].Boyut * 1.5e6 + (Slot.Contains(kod) ? 6e6 : 0);
    public static void UsAc(string kod)
    {
        double c = UsBedeli(kod);
        if (S.usler.Contains(kod)) return;
        if (S.nakit < c) { Bildir("Yeterli nakit yok."); return; }
        Harca(8, c); S.usler.Add(kod); HaberEkle(Meydan.Bul[kod].Ad + " yeni üs olarak açıldı.", false, true); Kaydet(); Yenile();
    }
    static void Harca(int kalem, double v) { S.hGider[kalem] += v; S.nakit -= v; }

    // ---------- talep ve ekonomi ----------
    public static string HatKodu(string a, string b) => string.CompareOrdinal(a, b) < 0 ? a + "-" + b : b + "-" + a;
    public static double BlokSaat(double d, Tip t) => d / t.Hiz + .6;
    public static int AzamiSefer(double d, Tip t) => Math.Max(0, (int)Math.Floor((t.Genis ? 18 : 20) * 7 / (2 * (BlokSaat(d, t) + (t.Genis ? 1.5 : .8)))));
    public static double KargoTarife(double km) => Math.Max(.26, .55 - km / 30000.0) * .72;     // $ / ton-km
    public static int BusYer(Tip t) => t.Genis ? 3 : 2;                       // bir business koltuğu kaç ekonomi yeri kaplar
    public static int EnCokBus(Tip t) => t.Pervane ? 0 : (int)(t.Yolcu * .45) / BusYer(t);
    public static int EnCokEko(Tip t, int bus) => t.Yolcu - bus * BusYer(t);
    public static int EkoKoltuk(Plane p) => p.eko > 0 ? Math.Min(p.eko, EnCokEko(p.T, p.bus)) : EnCokEko(p.T, p.bus);
    // boş bırakılan yer = diz mesafesi
    public static double Ferahlik(Tip t, int eko, int bus) => t.Yolcu == 0 ? 0 : Math.Max(0, 1 - (eko + bus * BusYer(t)) / (double)t.Yolcu);
    public static double FerahlikPrimi(double f) => Math.Min(.1, f * .45);
    public static double KabinBedeli(Plane p, int eko, int bus) => eko == EkoKoltuk(p) && bus == p.bus ? 60e3 : p.T.Genis ? 900e3 : 300e3;
    public static void KabinDegistir(Plane p, int eko, int bus, string renk)
    {
        if (p.durum != "ok") return;
        double c = KabinBedeli(p, eko, bus); int gun = c > 60e3 ? 4 : 2;
        if (S.nakit < c) { Bildir("Nakit yetersiz."); return; }
        Harca(2, c); p.eko = eko; p.bus = bus; p.renk = renk;
        p.durum = "mx"; p.isAdi = "Kabin yenileme"; p.biter = S.gun + gun;
        HaberEkle(p.reg + " kabini yenileniyor (" + gun + " gün).", false, true); Kaydet(); Yenile();
    }
    public static double RefFiyat(double d) => 42 + .062 * d;
    public static double RefBus(double d) => RefFiyat(d) * (d > 3000 ? 4 : 2.8);
    public static double YakitFiyati => S.hedgeBit > S.gun ? S.hedgeFiyat : S.yakit;

    static double TemelTalep(string a, string b)
    {
        Meydan A = Meydan.Bul[a], B = Meydan.Bul[b]; double d = Meydan.Mesafe(a, b);
        double f = d < 450 ? .25 + .75 * d / 450 : 1; if (d > 2500) f *= Math.Pow(2500 / d, .55);
        double w = Math.Pow((A.Gelir + B.Gelir) / 2, 1.2), dom = A.Ulke == B.Ulke ? 2.4 : .8, tm = Math.Max(A.Turizm, B.Turizm), tour = 1 + 2.2 * tm * tm * tm;
        return 900 * Math.Sqrt(A.Nufus * B.Nufus) * w * f * dom * tour;
    }
    static double Mevsim(string a, string b)
    {
        Meydan A = Meydan.Bul[a], B = Meydan.Bul[b], L = A.Turizm > B.Turizm ? A : B;
        double s = Math.Cos(2 * Math.PI * (Tarih(S.gun).Month - 1 - 6.5) / 12) * (L.Lat < 0 ? -1 : 1);
        double v = 1 + .38 * L.Turizm * L.Turizm * s;
        if (L.Turizm > .6 && S.olaylar.Any(e => e.k == "boom")) v *= 1.12;
        return v;
    }
    public static Rekabet Rek(string a, string b)
    {
        string k = HatKodu(a, b);
        var c = S.rekabet.FirstOrDefault(x => x.k == k);
        if (c == null)
        {
            double D = TemelTalep(a, b), h = Karma(k), h2 = Karma(k + "x");
            c = new Rekabet { k = k, sefer = D < 400 && h < .6 ? 0 : Math.Min(170, Math.Round(D / 165 * (.55 + .6 * h))), fiyat = .95 + .12 * h2 };
            S.rekabet.Add(c);
        }
        return c;
    }
    public static List<(string ad, int sefer)> Rakipler(string a, string b)
    {
        var c = Rek(a, b); var L = new List<(string ad, double w)>();
        if (c.sefer <= 0) return new List<(string, int)>();
        Meydan A = Meydan.Bul[a], B = Meydan.Bul[b]; double d = Meydan.Mesafe(a, b); string k = HatKodu(a, b);
        foreach (var x in Rakip.Hepsi)
        {
            double w = 0;
            if (x.Merkez.Contains(a) || x.Merkez.Contains(b)) w = 3;
            else if (x.Ucuz && d < 3200 && ((A.Bolge == "EU" && B.Bolge == "EU" && (x.Ad == "Ryanair" || x.Ad == "easyJet" || x.Ad == "Wizz Air"))
                || ((A.Bolge == "TR" && B.Bolge == "TR" || (A.Bolge == "TR" || B.Bolge == "TR") && (A.Bolge == "EU" || B.Bolge == "EU")) && (x.Ad == "Pegasus" || x.Ad == "AJet" || x.Ad == "SunExpress"))) && Karma(k + x.Ad) < .55) w = 1.5;
            else if (x.Ad == "Turkish Airlines" && (A.Bolge == "TR" || B.Bolge == "TR")) w = 2;
            if (w > 0) L.Add((x.Ad, w * Math.Sqrt(x.Filo) * (.6 + .8 * Karma(k + x.Ad + "w"))));
        }
        if (L.Count == 0) return new List<(string, int)> { ("Diğer taşıyıcılar", (int)c.sefer) };
        var ilk = L.OrderByDescending(x => x.w).Take(4).ToList(); double W = ilk.Sum(x => x.w);
        return ilk.Select(x => (x.ad, (int)Math.Max(1, Math.Round(c.sefer * x.w / W)))).ToList();
    }
    public static string BasRakip(string a, string b) { var l = Rakipler(a, b); return l.Count > 0 ? l[0].ad : "Rakip bir taşıyıcı"; }

    public static Hat HatBul(int id) { if (id == 0) return null; foreach (var h in S.hatlar) if (h.id == id) return h; return null; }
    public static IEnumerable<Plane> Ucaklar(Hat r) => S.filo.Where(p => p.rota == r.id);
    public static Tahmin Hesapla(Hat r, bool hepsi = false) => Hesapla(r.a, r.b, r.eko, r.bus, Ucaklar(r).Where(p => hepsi || p.durum == "ok").Select(p => (p, p.sefer)).ToList());

    // Haftalık ekonomi (her iki yön)
    public static Tahmin Hesapla(string a, string b, double pe, double pb, List<(Plane p, int sefer)> liste)
    {
        double d = Meydan.Mesafe(a, b); Meydan A = Meydan.Bul[a], B = Meydan.Bul[b];
        double D = TemelTalep(a, b) * Mevsim(a, b), refE = RefFiyat(d), refB = RefBus(d), bs = .05 + .05 * (A.Gelir + B.Gelir) / 2 + (d > 3000 ? .03 : 0);
        var o = new Tahmin { mesafe = d, refE = refE, refB = refB };
        double fl = 0, capE = 0, capB = 0;
        foreach (var x in liste) { fl += x.sefer; capE += x.sefer * EkoKoltuk(x.p); capB += x.sefer * x.p.bus; }
        o.sefer = fl; o.kapE = capE * 2; o.kapB = capB * 2;
        if (fl <= 0) return o;
        var cp = Rek(a, b);
        // kalite
        double yas = liste.Average(x => x.p.yas), up = liste.Average(x => (x.p.wifi ? .025 : 0) + (x.p.ife ? (x.p.T.Genis ? .04 : .02) : 0) + (x.p.koltuk ? .03 : 0));
        double q = .6 + .4 * S.itibar / 100 + ServisQ[S.servis] + up + (yas < 5 ? .05 : yas > 15 ? -.07 : 0);
        q += FerahlikPrimi(liste.Average(x => Ferahlik(x.p.T, EkoKoltuk(x.p), x.p.bus)));
        if (KapiYetersiz(a) || KapiYetersiz(b)) q *= .94;
        if (S.ortaklar.Any(x => x.k == HatKodu(a, b) && x.bit > S.gun)) q *= 1.06;
        int bagli = 0; foreach (var u in new[] { a, b }) if (S.usler.Contains(u)) bagli = Math.Max(bagli, S.hatlar.Count(h => h.a == u || h.b == u));
        double hub = Math.Min(1.5, 1 + .025 * Math.Max(0, bagli - 1));
        int kl = Rotada(a, b, "cargo");
        bool lo = Rotada(a, b, "lounge") > 0, ca = kl > 0, fu = Rotada(a, b, "fuel") > 0, ct = Rotada(a, b, "catering") > 0, ho = Rotada(a, b, "hotel") > 0;
        bool ac = Herhangi("academy") > 0, si = Herhangi("sim") > 0, hg = Herhangi("hangar") > 0;
        // kargo uçakları: koltuk yok, haftalık ton talebi ve ton-kilometre tarifesi
        double capK = 0, yukK = 0;
        foreach (var x in liste) if (x.p.T.Kargo) capK += x.sefer * x.p.T.Yuk;
        if (capK > 0)
        {
            double talep = (40 + D * .12) * hub * (1 + .15 * Math.Min(kl, 2)) * Sinir(Mevsim(a, b), .8, 1.2);
            yukK = Math.Min(capK, talep * .9);
            o.kargo += 2 * yukK * d * KargoTarife(d) * (1 + .06 * Math.Min(kl, 2));
        }
        double pmE = Math.Max(.2, pe / refE), pmB = Math.Max(.2, pb / refB);
        double uE = Math.Pow(fl, 1.1) * q * hub * Math.Pow(pmE, -1.4), cE = Math.Pow(cp.sefer, 1.1) * .62 * Math.Pow(cp.fiyat, -1.4);
        double uB = Math.Pow(fl, 1.3) * q * hub * (lo ? 1.25 : 1) * Math.Pow(pmB, -.6), cB = Math.Pow(cp.sefer, 1.3) * .62 * Math.Pow(cp.fiyat, -.6);
        double shE = uE / (uE + cE), shB = uB / (uB + cB);
        double dE = D * (1 - bs) * shE * Sinir(Math.Pow(pmE, -.6), .35, 1.7), dB = D * bs * shB * Sinir(Math.Pow(pmB, -.3), .5, 1.3);
        if (capB <= 0) { dE += dB * .4; dB = 0; }
        double paxE = Math.Min(capE, dE), paxB = Math.Min(capB, dB);
        o.pay = shE; o.yolcuE = paxE * 2; o.yolcuB = paxB * 2;
        o.gelir = 2 * (paxE * pe + paxB * pb);
        double capT = capE + capB > 0 ? capE + capB : 1;
        var c = o.kalem;
        foreach (var x in liste)
        {
            var ty = x.p.T; double bh = BlokSaat(d, ty), legs = 2 * x.sefer, koltuk = EkoKoltuk(x.p) + x.p.bus, pay = x.sefer * koltuk / capT;
            double px = (paxE + paxB) * 2 * pay, pxB = paxB * 2 * pay, pxE = px - pxB;
            double dolu = ty.Kargo ? (capK > 0 ? yukK / capK : 0) : legs > 0 && koltuk > 0 ? px / (legs * koltuk) : 0;
            c[0] += (fu ? .96 : 1) * ty.Yakit * bh * YakitFiyati * legs * (.92 + .08 * dolu) * (x.p.motor ? .975 : 1);
            c[1] += .45 * ty.Ekip * bh * legs * S.ekipCarpan * (ac ? .92 : 1) * (si ? .95 : 1);
            if (ca && !ty.Kargo) o.kargo += legs * bh * (ty.Genis ? 2600 : 480);
            c[2] += ty.Bakim * bh * legs * (1 + x.p.yas * .03) * (hg ? .9 : 1);
            c[3] += legs * (ty.Yolcu * (2.2 + .9 * (A.Boyut + B.Boyut) / 2.0) + 200 + ty.Yuk * 12) + px * (3 + .9 * (A.Boyut + B.Boyut));
            c[4] += d * (ty.Genis ? 1.1 : .55) * legs;
            c[5] += (pxE * ServisE[S.servis] + pxB * ServisB[S.servis]) * (bh > 6 ? 3 : bh > 3 ? 2 : 1) * (ct ? .7 : 1);
        }
        if (ho) o.kargo += (o.yolcuE + o.yolcuB) * 2.2;
        o.gelir += o.kargo;
        c[6] = o.gelir * .06;
        o.gider = c.Sum(); o.kar = o.gelir - o.gider;
        o.doluluk = o.kapE + o.kapB > 0 ? (o.yolcuE + o.yolcuB) / (o.kapE + o.kapB) : capK > 0 ? yukK / capK : 0;
        return o;
    }

    // ---------- otomatik bilet fiyatı ----------
    public const double HedefDoluluk = .9;

    // Verilen uçaklar için fiyatı bulur. mod 1: doluluk %90'ın altına düşmeyen en yüksek fiyat, mod 2: en yüksek kâr.
    // Dönen değer false ise %90 hiçbir makul fiyatta tutmuyor demektir (o sınıfta en kârlı fiyat kullanılır).
    public static bool FiyatBul(string a, string b, List<(Plane p, int sefer)> liste, int mod, ref double eko, ref double bus)
    {
        if (mod == 0 || liste.Count == 0) return true;
        double d = Meydan.Mesafe(a, b), refE = RefFiyat(d), refB = RefBus(d), e0 = eko, b0 = bus;
        bool tamam = true;
        for (int sinif = 0; sinif < 2; sinif++)
        {
            double r = sinif == 0 ? refE : refB, ust = sinif == 0 ? 2.2 : 2.0, alt = .4;
            int s = sinif;
            Func<double, Tahmin> dene = m => s == 0 ? Hesapla(a, b, Math.Round(r * m), b0, liste) : Hesapla(a, b, e0, Math.Round(r * m), liste);
            var ilk = dene(alt);
            if ((s == 0 ? ilk.kapE : ilk.kapB) <= 0) continue;           // bu sınıfta koltuk yok
            Func<Tahmin, double> dol = t => s == 0 ? t.yolcuE / t.kapE : t.yolcuB / t.kapB;
            double sec;
            if (mod == 1 && dol(ilk) >= HedefDoluluk + .02)
            {
                double lo = alt, hi = 3;                                  // doluluk fiyat arttıkça düşer: ikiye bölerek ara
                for (int i = 0; i < 14; i++) { double o = (lo + hi) / 2; if (dol(dene(o)) >= HedefDoluluk + .02) lo = o; else hi = o; }
                sec = lo;
            }
            else
            {
                if (mod == 1) tamam = false;
                double en = double.MinValue; sec = 1;
                for (double m = alt; m <= ust + .001; m += .1) { double k = dene(m).kar; if (k > en) { en = k; sec = m; } }
                double orta = sec;
                for (double m = Math.Max(alt, orta - .09); m <= Math.Min(ust, orta + .09); m += .01) { double k = dene(m).kar; if (k > en) { en = k; sec = m; } }
            }
            if (s == 0) eko = Math.Round(r * sec); else bus = Math.Round(r * sec);
        }
        return tamam;
    }

    public static bool OtoFiyat(Hat r)
    {
        if (r.oto == 0) return true;
        var l = Ucaklar(r).Where(p => p.durum == "ok").ToList();
        if (l.Count == 0) l = Ucaklar(r).ToList();
        return FiyatBul(r.a, r.b, l.Select(p => (p, p.sefer)).ToList(), r.oto, ref r.eko, ref r.bus);
    }

    // rota açmadan yapılan tahminler rekabet kayıtlarını (kayıt dosyasını) büyütmesin
    public static T Kayitsiz<T>(Func<T> f)
    {
        int n = S.rekabet.Count;
        try { return f(); }
        finally { if (S.rekabet.Count > n) S.rekabet.RemoveRange(n, S.rekabet.Count - n); }
    }

    // ---------- rotalar ----------
    public static double AcilisBedeli(string a, string b) => 40000 + (Slot.Contains(a) || Slot.Contains(b) ? 350000 : 0);
    public static bool RotaAc(string a, string b, Plane p, int sefer, double eko, double bus)
    {
        var r = S.hatlar.FirstOrDefault(x => HatKodu(x.a, x.b) == HatKodu(a, b));
        if (r == null)
        {
            double c = AcilisBedeli(a, b);
            if (S.nakit < c) { Bildir("Açılış maliyeti için nakit yetersiz."); return false; }
            Harca(8, c);
            r = new Hat { id = ++S.sira, a = a, b = b, eko = eko, bus = bus, acildi = S.gun };
            S.hatlar.Add(r); HaberEkle(a + "–" + b + " rotası açıldı (" + sefer + " sefer/hafta).", false, true);
        }
        p.rota = r.id; p.sefer = sefer;
        Kaydet(); Yenile(); return true;
    }
    public static void RotadanCikar(Plane p) { p.rota = 0; p.sefer = 0; Kaydet(); Yenile(); }
    public static void RotaKapat(Hat r) { foreach (var p in Ucaklar(r).ToList()) { p.rota = 0; p.sefer = 0; } S.hatlar.Remove(r); Kaydet(); Yenile(); }

    // ---------- pazar ----------
    public static void PazarYenile()
    {
        var L = new List<Teklif>();
        foreach (var t in Tip.Hepsi) L.Add(new Teklif { id = ++S.sira, tip = t.Kod, fiyat = t.Fiyat * 1.08, teslim = 75 + R.Next(60) });
        for (int i = 0; i < 22; i++) { var t = Tip.Hepsi[R.Next(Tip.Hepsi.Count)]; int yas = 2 + R.Next(13); L.Add(new Teklif { id = ++S.sira, tip = t.Kod, yas = yas, saglik = 70 + R.Next(25), kira = true, fiyat = Math.Round(t.Kira * (1 - yas * .035) / 1e3) * 1e3, teslim = 5 + R.Next(16) }); }
        for (int i = 0; i < 12; i++) { var t = Tip.Hepsi[R.Next(Tip.Hepsi.Count)]; int yas = 4 + R.Next(14); L.Add(new Teklif { id = ++S.sira, tip = t.Kod, yas = yas, saglik = 65 + R.Next(25), fiyat = Math.Round(t.Fiyat * (1 - yas * .045) / 1e5) * 1e5, teslim = 10 + R.Next(20) }); }
        S.pazar = L;
    }
    public static bool Al(Teklif o, int eko, int bus, string renk)
    {
        var t = Tip.Bul[o.tip];
        if (t.Kargo && Herhangi("cargo") == 0) { Bildir("Kargo uçağı için önce bir üste kargo terminali inşa etmelisin."); return false; }
        double cost = o.kira ? o.fiyat * 2 : o.fiyat;
        if (S.nakit < cost) { Bildir("Nakit yetersiz: " + Para(cost) + " gerekiyor. Finans ekranından kredi alabilirsiniz."); return false; }
        if (o.kira) Harca(7, cost); else S.nakit -= cost;
        var p = YeniUcak(o.tip);
        p.bus = Math.Min(bus, EnCokBus(t)); p.eko = Math.Min(eko, EnCokEko(t, p.bus)); p.renk = renk;
        p.yas = o.yas; p.saglik = o.saglik; p.kira = o.kira; p.aylik = o.kira ? o.fiyat : 0; p.deger = o.kira ? t.Fiyat * (1 - o.yas * .045) : o.fiyat;
        p.durum = "tes"; p.biter = S.gun + o.teslim;
        S.filo.Add(p); S.pazar.Remove(o);
        HaberEkle(t.Ad + (o.kira ? " kiralandı: " : " satın alındı: ") + p.reg + ", teslimat " + o.teslim + " gün.", false, true);
        Kaydet(); Yenile(); return true;
    }
    public static double ElCikarmaDegeri(Plane p) => p.kira ? -p.aylik * 3 : p.deger * (.8 + .15 * p.saglik / 100);
    public static void ElCikar(Plane p)
    {
        double v = ElCikarmaDegeri(p);
        if (p.kira) Harca(7, -v); else S.nakit += v;
        S.filo.Remove(p);
        HaberEkle(p.reg + (p.kira ? " kiralayana iade edildi." : " satıldı: " + Para(v) + "."));
        Kaydet(); Yenile();
    }
    public static readonly string[] UpAdi = { "Wi-Fi", "Eğlence ekranı", "Konfor koltuk", "Motor modifikasyonu" };
    static readonly double[,] UpFiyat = { { .6e6, 1e6 }, { 1.2e6, 3e6 }, { 1.5e6, 4e6 }, { 2.5e6, 5e6 } };
    public static bool UpVar(Plane p, int i) => i == 0 ? p.wifi : i == 1 ? p.ife : i == 2 ? p.koltuk : p.motor;
    public static double UpBedel(Plane p, int i) => UpFiyat[i, p.T.Genis ? 1 : 0];
    public static void Gelistir(Plane p, int i)
    {
        double c = UpBedel(p, i);
        if (UpVar(p, i) || p.durum != "ok") return;
        if (S.nakit < c) { Bildir("Nakit yetersiz."); return; }
        Harca(2, c);
        if (i == 0) p.wifi = true; else if (i == 1) p.ife = true; else if (i == 2) p.koltuk = true; else p.motor = true;
        p.durum = "mx"; p.isAdi = "Modifikasyon"; p.biter = S.gun + 5; p.deger += c * .5;
        HaberEkle(p.reg + " uçağına " + UpAdi[i] + " takılıyor (5 gün)."); Kaydet(); Yenile();
    }

    // ---------- bakım ----------
    public static void Bakima(Plane p, bool oto = false)
    {
        double hm = new[] { 1, .75, .55 }[Herhangi("hangar")], hasar = 100 - p.saglik;
        int gun = (int)Math.Ceiling((Math.Ceiling(hasar / 12) + 1) * hm); double cost = (p.T.Fiyat * .00035 * hasar + 20000) * hm;
        p.durum = "mx"; p.biter = S.gun + gun; p.isAdi = "Bakım"; Harca(2, cost);
        HaberEkle(p.reg + (oto ? " otomatik olarak" : "") + " bakıma alındı: " + gun + " gün, " + Para(cost) + ".");
        Yenile();
    }
    static void Kontrol(Plane p, bool c, bool zorla)
    {
        double hm = new[] { 1, .8, .65 }[Herhangi("hangar")];
        int gun = c ? (int)Math.Ceiling((p.T.Genis ? 24 : 16) * hm) : 1;
        double cost = (c ? (p.T.Genis ? 3.2e6 : 1.3e6) : (p.T.Genis ? 60e3 : 25e3)) * hm;
        p.durum = "mx"; p.biter = S.gun + gun; p.isAdi = c ? "C-check" : "A-check"; Harca(2, cost);
        p.saatA = 0; if (c) { p.saatC = 0; p.saglik = 100; } else p.saglik = Math.Min(100, p.saglik + 8);
        HaberEkle(p.reg + " " + p.isAdi + " bakımında: " + gun + " gün, " + Para(cost) + (zorla ? ". Yasal limit aşıldı, uçak yere indirildi." : "."), zorla, zorla);
        if (zorla) S.itibar = Math.Max(1, S.itibar - 2);
        Yenile();
    }

    // ---------- ekip ----------
    static readonly string[] Adlar = "Ahmet Mehmet Ayşe Zeynep Mustafa Elif Burak Emre Selin Deniz Can Merve Okan Seda Kerem Ece Tolga Gizem Hakan Derya Yusuf İrem Onur Pınar Serkan Cem".Split(' ');
    static readonly string[] Soyadlar = "Yılmaz Kaya Demir Şahin Çelik Yıldız Aydın Öztürk Arslan Doğan Kılıç Aslan Çetin Kara Koç Kurt Özdemir Polat Güneş Aksoy Erdem Tekin".Split(' ');
    static Pilot YeniPilot(bool kaptan, string aile)
    {
        int h = (int)(kaptan ? 4000 + Rnd() * 11000 : 300 + Rnd() * 3500);
        return new Pilot { id = ++S.sira, ad = Adlar[R.Next(Adlar.Length)] + " " + Soyadlar[R.Next(Soyadlar.Length)], kaptan = kaptan, aile = aile, saat = h, maas = Math.Round(((kaptan ? 3000 : 1600) + h * (kaptan ? .09 : .12)) / 50) * 50 };
    }
    static double HaftaSaat(Plane p) { var r = HatBul(p.rota); if (r == null || p.sefer == 0) return 0; double bh = BlokSaat(Meydan.Mesafe(r.a, r.b), p.T); return 2 * p.sefer * bh * (bh > 8 ? 1.5 : 1); }
    public static Dictionary<string, int> PilotIhtiyac()
    {
        var m = new Dictionary<string, double>();
        foreach (var p in S.filo) { double h = HaftaSaat(p); if (h > 0) { m.TryGetValue(p.T.Aile, out var v); m[p.T.Aile] = v + h; } }
        return m.ToDictionary(x => x.Key, x => Math.Max(1, (int)Math.Ceiling(x.Value / 22)));
    }
    public static int PilotSayi(string aile, bool kaptan) => S.pilotlar.Count(x => x.aile == aile && x.kaptan == kaptan && x.egitim <= S.gun);
    public static int KabinIhtiyac() => S.filo.Sum(p => { double h = HaftaSaat(p); return h > 0 && !p.T.Kargo ? Math.Max(1, (int)Math.Ceiling(h / 22)) * Math.Max(1, (int)Math.Ceiling(p.T.Yolcu / 50.0)) : 0; });
    public static Dictionary<string, double> EkipOrani()
    {
        int n = KabinIhtiyac(); double k = n > 0 ? Math.Min(1, (double)S.kabin / n) : 1;
        return PilotIhtiyac().ToDictionary(x => x.Key, x => k * Math.Min(1, Math.Min((double)PilotSayi(x.Key, true) / x.Value, (double)PilotSayi(x.Key, false) / x.Value)));
    }
    public static bool EkipEksik() => EkipOrani().Values.Any(v => v < 1);
    public static void EkibiTamamla()
    {
        double bedel = 0;
        foreach (var x in PilotIhtiyac()) foreach (var k in new[] { true, false })
            while (PilotSayi(x.Key, k) < x.Value) { var p = YeniPilot(k, x.Key); S.pilotlar.Add(p); if (S.gun > 0) bedel += p.maas * 4; }
        int kb = Math.Max(0, KabinIhtiyac() + 4 - S.kabin); S.kabin += kb; if (S.gun > 0) bedel += kb * 2000;
        if (bedel > 0) { Harca(8, bedel); Bildir("Eksik ekip işe alındı: " + Para(bedel)); }
    }
    public static void KabinAl(int n)
    {
        if (n > 0) { if (S.nakit < n * 2000) { Bildir("Nakit yetersiz."); return; } Harca(8, n * 2000); }
        S.kabin = Math.Max(0, S.kabin + n); Kaydet();
    }
    public static void BasvuruYenile()
    {
        var benim = S.filo.Select(p => p.T.Aile).Distinct().ToList(); var hepsi = Tip.Hepsi.Select(t => t.Aile).Distinct().ToList();
        S.basvuru = new List<Pilot>();
        for (int i = 0; i < 10; i++) { var havuz = benim.Count > 0 && i < 7 ? benim : hepsi; S.basvuru.Add(YeniPilot(i % 2 == 0, havuz[(i / 2) % havuz.Count])); }
    }
    public static void IseAl(Pilot x)
    {
        if (S.nakit < x.maas * 4) { Bildir("İmza primi için nakit yetersiz."); return; }
        Harca(8, x.maas * 4); S.pilotlar.Add(x); S.basvuru.Remove(x); Kaydet();
    }

    public const double EgitimBedeli = 40e3, TerfiBedeli = 30e3;
    public static void Egit(Pilot x, string aile)
    {
        if (S.nakit < EgitimBedeli) { Bildir("Eğitim için nakit yetersiz."); return; }
        Harca(8, EgitimBedeli); x.aile = aile; x.egitim = S.gun + 21;
        HaberEkle(x.ad + " " + aile + " eğitimine gitti (21 gün).", false, true); Kaydet();
    }
    public static void Terfi(Pilot x)
    {
        if (x.kaptan) return;
        if (S.nakit < TerfiBedeli) { Bildir("Terfi eğitimi için nakit yetersiz."); return; }
        Harca(8, TerfiBedeli); x.kaptan = true; x.egitim = S.gun + 14; x.maas = Math.Round((3000 + x.saat * .09) / 50) * 50;
        HaberEkle(x.ad + " kaptanlığa yükseliyor (14 gün eğitim).", false, true); Kaydet();
    }

    // yalnızca riskli seçenek seçilirse ve çok düşük olasılıkla
    public static double KazaOlasiligi(Karar k, int secim, Plane p)
    {
        bool riskli = secim == 1 && (k.id == "eng" || k.id == "smoke" || k.id == "bird" || k.id == "press" || k.id == "battery");
        return riskli ? .015 + (100 - p.saglik) * .001 : 0;
    }
    public static bool KazaOlur(Karar k, int secim, Plane p) => Rnd() < KazaOlasiligi(k, secim, p);
    public static string Kaza(OlayBaglam c)
    {
        var p = c.p;
        double sigorta = p.kira ? 0 : p.deger * .7, tazminat = p.T.Yolcu * 60e3;
        S.nakit += sigorta; Harca(8, tazminat);
        S.itibar = Math.Max(1, S.itibar - 30);
        S.filo.Remove(p);
        string m = c.fn + " (" + p.reg + ", " + p.T.Ad + ") kaza kırıma uğradı. Can kaybı var. İtibar −30, tazminat " + Para(tazminat) + (sigorta > 0 ? ", sigortadan " + Para(sigorta) : "") + ".";
        HaberEkle(m, true);
        Kaydet(); Yenile(); return m;
    }

    // ---------- günlük simülasyon ----------
    static double IptalOrani(Hat r)
    {
        double c = 0;
        foreach (var e in S.olaylar)
        {
            if (e.k == "grev") c = Math.Max(c, .9);
            if (e.k == "atc" && (Meydan.Bul[r.a].Bolge == e.bolge || Meydan.Bul[r.b].Bolge == e.bolge)) c = Math.Max(c, .7);
            if (e.k == "firtina" && (r.a == e.bolge || r.b == e.bolge)) c = Math.Max(c, .5);
        }
        return c;
    }
    static void PiyasaOlayi()
    {
        double r = Rnd(); var h = S.hatlar.Count > 0 ? S.hatlar[R.Next(S.hatlar.Count)] : null;
        if (r < .15) { S.yakit *= 1.16; HaberEkle("Jet yakıtı %16 pahalandı.", true, true); }
        else if (r < .3) { S.yakit *= .88; HaberEkle("Jet yakıtı %12 ucuzladı.", false, true); }
        else if (r < .42) { S.olaylar.Add(new Olay { k = "atc", bolge = "EU", bit = S.gun + 3 }); HaberEkle("Avrupa'da hava trafik grevi: AB uçuşlarının çoğu 3 gün iptal.", true, true); }
        else if (r < .56 && h != null) { var ap = Rnd() < .5 ? h.a : h.b; S.olaylar.Add(new Olay { k = "firtina", bolge = ap, bit = S.gun + 2 }); HaberEkle(Meydan.Bul[ap].Ad + " havalimanında fırtına: 2 gün iptal ve rötar.", true, true); }
        else if (r < .66) { S.olaylar.Add(new Olay { k = "boom", bit = S.gun + 30 }); HaberEkle("Tatil rotalarında talep %12 arttı (30 gün).", false, true); }
        else if (r < .74) { S.ekipCarpan *= 1.05; HaberEkle("Toplu sözleşme: ekip maliyetleri %5 arttı.", true, true); }
        else if (h != null) { var c = Rek(h.a, h.b); bool ek = r < .88; c.sefer = Math.Round(ek ? c.sefer * 1.25 + 7 : c.sefer * .7); HaberEkle(BasRakip(h.a, h.b) + " " + h.a + "–" + h.b + (ek ? " hattına sefer ekledi." : " hattında kapasite kesti. Fırsat!"), ek, true); }
    }

    public static void Gun()
    {
        if (S.iflas) return;
        S.gun++;
        S.yakit = Sinir(S.yakit + (.78 - S.yakit) * .012 + Gauss() * .011 * S.yakit, .45, 1.6);
        S.olaylar.RemoveAll(e => e.bit <= S.gun);
        S.ortaklar.RemoveAll(e => e.bit <= S.gun);
        if (Rnd() < .025) PiyasaOlayi();
        bool filoDegisti = false;
        foreach (var p in S.filo)
        {
            p.yas += 1.0 / 365;
            if (!p.kira) p.deger *= 1 - .05 / 365;
            if (p.durum == "tes" && p.biter <= S.gun) { p.durum = "ok"; filoDegisti = true; HaberEkle(p.reg + " (" + p.T.Ad + ") teslim alındı.", false, true); }
            if (p.durum == "mx" && p.biter <= S.gun) { p.durum = "ok"; filoDegisti = true; if (p.isAdi == "Bakım") p.saglik = Math.Max(p.saglik, 97); HaberEkle(p.reg + ": " + p.isAdi + " tamamlandı."); }
        }
        double legs = 0, iptal = 0, rotar = 0;
        var oran = EkipOrani(); double Ekip(Plane p) => oran.TryGetValue(p.T.Aile, out var v) ? v : 1;
        foreach (var r in S.hatlar)
        {
            OtoFiyat(r);
            var e = Hesapla(r);
            if (e.sefer <= 0) continue;
            double cr = IptalOrani(r), gurultu = 1 + Gauss() * .06;
            var ucaklar = Ucaklar(r).Where(p => p.durum == "ok").ToList();
            double tekn = 0, tl = 1e-9, ekipli = 0;
            foreach (var p in ucaklar)
            {
                double l = 2 * p.sefer / 7.0; legs += l; tl += l; ekipli += l * Ekip(p);
                double bh = BlokSaat(e.mesafe, p.T);
                tekn += l * (p.saglik < 55 ? (55 - p.saglik) / 120 : 0);
                rotar += l * (Math.Max(.02, (Herhangi("sim") > 0 ? .06 : .08) - .015 * Herhangi("pist")) + (p.saglik < 70 ? (70 - p.saglik) / 100 : 0));
                double uc = l * (1 - cr) * Ekip(p); p.saatA += uc * bh; p.saatC += uc * bh;
                p.saglik = Math.Max(0, p.saglik - uc * bh * .018 * (1 + p.yas / 30));
            }
            double k = (1 - cr) * (ekipli / tl) * (1 - tekn / tl), f = k / 7;
            iptal += tl * (1 - k);
            double gelir = e.gelir * f * gurultu; S.hGelir += gelir; S.nakit += gelir;
            double gider = 0;
            for (int i = 0; i < 7; i++) { double v = e.kalem[i] * f * (i >= 3 && i != 4 ? gurultu : 1); if (i == 1) v = e.kalem[i] / 7 * (1 - cr * .5); Harca(i, v); gider += v; }
            if (e.kapE + e.kapB > 0) { r.hPax += (e.yolcuE + e.yolcuB) * f * gurultu; r.hKap += (e.kapE + e.kapB) * f; }
            else { r.hPax += e.doluluk * f; r.hKap += f; }          // yalnız kargo: yük doluluğu
            r.hKar += gelir - gider;
        }
        OzelGun();
        UyariGun();
        // sabit giderler
        Harca(1, (S.pilotlar.Sum(x => x.maas) + S.kabin * 550) / 7);
        foreach (var p in S.filo) { if (p.kira) Harca(7, p.aylik / 30.4); Harca(8, p.deger * .001 / 30.4 + 2200); }
        Harca(8, 8000 + S.filo.Count * 2500 + S.usler.Count * 6000);   // genel merkez gideri filoyla büyür
        Harca(8, S.usler.Sum(b => Seviye(b).Sum()) * 20000 / 7.0);
        foreach (var b in S.insaatlar.Where(x => x.bit <= S.gun).ToList())
        {
            Seviye(b.us)[b.tesis] = b.seviye; S.insaatlar.Remove(b); filoDegisti = true;
            HaberEkle(Meydan.Bul[b.us].Ad + ": " + Tesis.Hepsi[b.tesis].Ad + " tamamlandı ve hizmete girdi.", false, true);
        }
        Harca(8, S.borc * .085 / 365);
        // bakım
        foreach (var p in S.filo.ToList())
        {
            if (S.otoBakim && p.durum == "ok" && p.saglik < 62) Bakima(p, true);
            if (p.durum != "ok") continue;
            if (p.saatC >= CINT && (S.otoBakim || p.saatC > CINT * 1.03)) Kontrol(p, true, !S.otoBakim);
            else if (p.saatA >= AINT && (S.otoBakim || p.saatA > AINT * 1.1)) Kontrol(p, false, !S.otoBakim);
        }
        // itibar
        double otp = legs > 0 ? Sinir(1 - rotar / legs - iptal / legs * .5, 0, 1) : .9;
        S.dakiklik = S.dakiklik * .9 + otp * .1;
        double yas = S.filo.Count > 0 ? S.filo.Average(p => p.yas) : 8;
        double hedef = Sinir(52 + (Herhangi("lounge") > 0 ? 2 : 0) + (Herhangi("sim") > 0 ? 2 : 0) - (S.usler.Any(KapiYetersiz) ? 3 : 0) + ServisR[S.servis] + DestekToplam * .8 + (S.dakiklik - .82) * 110 + (yas < 6 ? 5 : yas > 14 ? -6 : 0), 5, 98);
        S.itibar += (hedef - S.itibar) * .03 - (legs > 0 ? iptal / legs * 3 : 0); S.itibar = Sinir(S.itibar, 1, 99);
        if (S.gun % 7 == 3 && EkipEksik()) HaberEkle("Ekip eksiği yüzünden bazı seferler iptal ediliyor. Ekip ekranından işe alım yapın.", true, true);
        if (S.gun % 7 == 0) HaftaKapat();
        if (S.gun % 30 == 0) { PazarYenile(); BasvuruYenile(); }
        if (S.nakit < 0)
        {
            double lim = KrediLimiti() - S.borc, gerek = -S.nakit + 2e6;
            if (lim >= gerek) { S.borc += gerek; S.nakit += gerek; HaberEkle("Nakit açığı için " + Para(gerek) + " kredi çekildi.", true, true); }
            else S.iflas = true;
        }
        if (filoDegisti) Yenile();
    }
    static void HaftaKapat()
    {
        foreach (var x in S.pilotlar) if (x.egitim <= S.gun) x.saat += 18;   // pilotlar uçtukça tecrübe kazanır
        var h = new Hafta { gun = S.gun, gelir = S.hGelir, gider = S.hGider.Sum() };
        S.haftalar.Add(h); if (S.haftalar.Count > 26) S.haftalar.RemoveAt(0);
        foreach (var r in S.hatlar)
        {
            r.veriVar = true; r.sonPax = r.hPax; r.sonLf = r.hKap > 0 ? r.hPax / r.hKap : 0; r.sonKar = r.hKar; r.hPax = r.hKap = r.hKar = 0;
            var e = Hesapla(r); var cp = Rek(r.a, r.b);
            if (e.pay > .35 && cp.sefer > 0 && cp.fiyat > .8) { cp.fiyat -= .02; if (cp.fiyat < .9 && Rnd() < .3) HaberEkle(BasRakip(r.a, r.b) + " " + r.a + "–" + r.b + " hattında fiyat kırıyor.", true); }
            else if (e.pay < .15 && cp.fiyat < 1) cp.fiyat = Math.Min(1, cp.fiyat + .01);
        }
        HaberEkle("Haftalık sonuç: gelir " + Para(h.gelir) + ", gider " + Para(h.gider) + ", " + (h.kar >= 0 ? "kâr " : "zarar ") + Para(Math.Abs(h.kar)) + ".", h.kar < 0);
        S.hGelir = 0; S.hGider = new double[9];
        Kaydet();
    }
    public static double KrediLimiti() => 40e6 + .5 * S.filo.Where(p => !p.kira).Sum(p => p.deger);
    public static void Kredi() { if (S.borc + 10e6 > KrediLimiti()) { Bildir("Kredi limiti doldu."); return; } S.borc += 10e6; S.nakit += 10e6; Kaydet(); }
    public static void Odeme() { double a = Math.Min(10e6, Math.Min(S.borc, Math.Max(0, S.nakit))); S.borc -= a; S.nakit -= a; Kaydet(); }
}
