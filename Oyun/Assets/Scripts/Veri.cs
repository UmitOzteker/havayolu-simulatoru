using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

public class Tip
{
    public string Kod, Ad, Aile;
    public int Yolcu, Menzil, Hiz, Yakit, Ekip, Bakim;
    public double Fiyat, Kira;
    public bool Genis;
    public float Boy, Kanat, Cap, Motor; public bool Pervane, Dort;
    public double Yuk; public bool Kargo => Yuk > 0;     // kargo uçağı: ton yük, koltuk yok

    public static readonly List<Tip> Hepsi = new List<Tip>();
    public static readonly Dictionary<string, Tip> Bul = new Dictionary<string, Tip>();

    // kod|ad|aile|koltuk|menzil|hız|yakıt kg/sa|fiyat Mn|kira B/ay|ekip $/sa|bakım $/sa|geniş|boy|kanat|çap|motor|bayrak|yük ton (yalnız kargo uçakları)
    const string Veriler = @"AT46|ATR 42-600|ATR|50|1300|500|550|19|140|650|330|0|22.7|24.6|2.8|1.2|p
AT76|ATR 72-600|ATR 72|72|1500|510|650|24|180|750|380|0|27.2|27|2.8|1.3|p
DH8D|Dash 8 Q400|Dash 8|82|2000|660|950|32|230|750|420|0|32.8|28.4|2.7|1.3|p
CRJ9|CRJ900|CRJ|90|2900|830|1300|46|260|800|450|0|36.2|24.9|2.7|1.4|
E175|Embraer E175|E-Jet|88|4000|830|1350|48|270|800|440|0|31.7|28.7|3|1.5|
E290|Embraer E190-E2|E-Jet|114|5300|840|1500|60|340|950|480|0|36.2|33.7|3|2|
E295|Embraer E195-E2|E-Jet|146|4800|840|1700|68|380|1050|500|0|41.5|35.1|3|2|
SU95|Sukhoi Superjet 100|SSJ|103|3000|830|1700|36|210|850|520|0|29.9|27.8|3.4|1.7|
A221|Airbus A220-100|A220|135|6300|830|1750|45|290|1100|540|0|35|35.1|3.5|2.1|
A223|Airbus A220-300|A220|150|6100|830|1900|48|320|1200|560|0|38.7|35.1|3.5|2.1|
A319|Airbus A319neo|A320 ailesi|160|6900|830|2000|50|330|1200|580|0|33.8|35.8|3.9|2.2|
A320|Airbus A320ceo|A320 ailesi|180|6100|830|2500|48|290|1250|660|0|37.6|35.8|3.9|2.1|
A321|Airbus A321ceo|A320 ailesi|220|5900|830|2900|57|340|1350|720|0|44.5|35.8|3.9|2.1|
A20N|Airbus A320neo|A320 ailesi|186|6300|830|2150|55|370|1250|600|0|37.6|35.8|3.9|2.4|
A21N|Airbus A321neo|A320 ailesi|232|7400|830|2500|65|430|1350|660|0|44.5|35.8|3.9|2.4|
A21X|Airbus A321XLR|A320 ailesi|220|8700|830|2550|72|480|1400|680|0|44.5|35.8|3.9|2.4|
B737|Boeing 737-700|737|148|6200|830|2350|45|260|1200|650|0|33.6|35.8|3.8|1.8|
B738|Boeing 737-800|737|189|5400|830|2600|50|300|1250|680|0|39.5|35.8|3.8|1.8|
B739|Boeing 737-900ER|737|215|5900|830|2800|54|320|1350|700|0|42.1|35.8|3.8|1.8|
B37M|Boeing 737 MAX 7|737 MAX|172|7100|840|2050|50|320|1200|600|0|35.6|35.9|3.8|2.1|
B38M|Boeing 737 MAX 8|737 MAX|189|6500|840|2200|53|355|1250|620|0|39.5|35.9|3.8|2.1|
B39M|Boeing 737 MAX 9|737 MAX|204|6500|840|2300|57|380|1300|630|0|42.2|35.9|3.8|2.1|
B3XM|Boeing 737 MAX 10|737 MAX|230|6100|840|2450|61|400|1350|640|0|43.8|35.9|3.8|2.1|
C919|COMAC C919|C919|168|5500|834|2400|46|280|1150|700|0|38.9|35.8|4|2.2|
B752|Boeing 757-200|757|228|7200|850|3400|42|260|1400|900|0|47.3|38|3.8|2.4|
B763|Boeing 767-300ER|767|300|11000|850|4800|70|420|2500|1200|1|54.9|47.6|5|2.8|
A332|Airbus A330-200|A330|320|13400|870|5700|90|620|2800|1350|1|58.8|60.3|5.6|3|
A333|Airbus A330-300|A330|420|11700|870|6000|100|680|2900|1350|1|63.7|60.3|5.6|3|
A338|Airbus A330-800|A330|330|15000|870|5100|105|740|2750|1220|1|58.8|64|5.6|3.3|
A339|Airbus A330-900|A330|400|13300|870|5300|115|820|2900|1250|1|63.7|64|5.6|3.3|
B788|Boeing 787-8|787|340|13500|903|5000|125|880|2800|1250|1|56.7|60.1|5.8|3.4|
B789|Boeing 787-9|787|390|14000|903|5500|145|1000|3000|1300|1|62.8|60.1|5.8|3.4|
B78X|Boeing 787-10|787|440|11900|903|5900|170|1150|3200|1380|1|68.3|60.1|5.8|3.4|
A359|Airbus A350-900|A350|410|15000|903|5800|155|1080|3050|1350|1|66.8|64.8|6|3.5|
A35K|Airbus A350-1000|A350|480|16100|903|6700|180|1250|3350|1500|1|73.8|64.8|6|3.6|
B772|Boeing 777-200ER|777|420|14300|905|7000|90|650|3200|1700|1|63.7|60.9|6.2|3.6|
B77W|Boeing 777-300ER|777|480|13600|905|7300|105|780|3400|1700|1|73.9|64.8|6.2|4|
B779|Boeing 777-9|777|520|13500|905|7500|210|1450|3500|1750|1|76.7|71.8|6.2|4.1|
B748|Boeing 747-8|747|600|14300|910|10200|190|1300|4200|2300|1|76.3|68.4|6.5|3|4
A388|Airbus A380-800|A380|750|15000|900|11800|230|1500|5000|2700|1|72.7|79.8|7.1|3.2|4
AT7F|ATR 72-600F kargo|ATR 72|0|1400|510|650|22|150|600|330|0|27.2|27|2.8|1.3|p|8.5
B73F|Boeing 737-800BCF kargo|737|0|3700|830|2600|30|185|900|700|0|39.5|35.8|3.8|1.8||23
A21F|Airbus A321P2F kargo|A320 ailesi|0|3900|830|2900|46|275|1000|700|0|44.5|35.8|3.9|2.1||28
B75F|Boeing 757-200F kargo|757|0|5800|850|3400|48|290|1000|900|0|47.3|38|3.8|2.4||39
B76F|Boeing 767-300F kargo|767|0|6000|850|4800|72|450|1200|1200|1|54.9|47.6|5|2.8||52
A33F|Airbus A330-200F kargo|A330|0|7400|870|5700|105|680|1300|1300|1|58.8|60.3|5.6|3||65
B77F|Boeing 777F kargo|777|0|9000|905|7000|175|1150|1600|1700|1|63.7|64.8|6.2|3.6||102
B74F|Boeing 747-8F kargo|747|0|8000|910|10200|210|1400|1900|2300|1|76.3|68.4|6.5|3|4|134";

    static Tip()
    {
        var ci = CultureInfo.InvariantCulture;
        foreach (var satir in Veriler.Split('\n'))
        {
            var f = satir.Trim().Split('|');
            float S(int i) => float.Parse(f[i], ci);
            var t = new Tip
            {
                Kod = f[0], Ad = f[1], Aile = f[2], Yolcu = (int)S(3), Menzil = (int)S(4), Hiz = (int)S(5), Yakit = (int)S(6),
                Fiyat = S(7) * 1e6, Kira = S(8) * 1e3, Ekip = (int)S(9), Bakim = (int)S(10), Genis = f[11] == "1",
                Boy = S(12), Kanat = S(13), Cap = S(14), Motor = S(15), Pervane = f[16] == "p", Dort = f[16] == "4", Yuk = f.Length > 17 ? S(17) : 0
            };
            Hepsi.Add(t); Bul[t.Kod] = t;
        }
    }
}

public class Meydan
{
    public string Kod, Ad, Ulke, Bolge, Ara;
    public double Lat, Lon, Nufus, Gelir, Turizm; public int Boyut;

    public static readonly List<Meydan> Hepsi = new List<Meydan>();
    public static readonly Dictionary<string, Meydan> Bul = new Dictionary<string, Meydan>();
    public static readonly CultureInfo Tr = new CultureInfo("tr-TR");

    public static void Yukle()
    {
        if (Hepsi.Count > 0) return;
        var ci = CultureInfo.InvariantCulture;
        foreach (var satir in Resources.Load<TextAsset>("havalimanlari").text.Split('\n'))
        {
            var f = satir.Trim().Split('|');
            if (f.Length < 10 || Bul.ContainsKey(f[0])) continue;
            double S(int i) => double.Parse(f[i], ci);
            var m = new Meydan { Kod = f[0], Ad = f[1], Ulke = f[2], Bolge = f[3], Lat = S(4), Lon = S(5), Nufus = S(6), Gelir = S(7), Turizm = S(8), Boyut = (int)S(9) };
            m.Ara = Sade(m.Kod + " " + m.Ad + " " + m.Ulke);
            Hepsi.Add(m); Bul[m.Kod] = m;
        }
    }

    // Türkçe harfleri sadeleştirir: "İzmir" = "izmir"
    public static string Sade(string s) => s.ToLower(Tr).Replace('ı', 'i').Replace('ş', 's').Replace('ğ', 'g').Replace('ü', 'u').Replace('ö', 'o').Replace('ç', 'c');

    public static double Mesafe(string a, string b)
    {
        Meydan A = Bul[a], B = Bul[b];
        const double r = Math.PI / 180;
        double x = Math.Sin((B.Lat - A.Lat) * r / 2), y = Math.Sin((B.Lon - A.Lon) * r / 2);
        double h = x * x + Math.Cos(A.Lat * r) * Math.Cos(B.Lat * r) * y * y;
        return 2 * 6371 * Math.Asin(Math.Sqrt(h));
    }
}

public class Rakip
{
    public string Ad; public string[] Merkez; public int Filo, Yolcu; public bool Ucuz;

    // gerçek rakip havayolları (yaklaşık değerler)
    public static readonly Rakip[] Hepsi = new[] {
        "Turkish Airlines|IST|480|85|0", "Pegasus|SAW|120|37|1", "AJet|SAW ESB|90|20|1", "SunExpress|AYT ADB|70|13|1",
        "Lufthansa|FRA MUC|300|60|0", "British Airways|LHR|280|45|0", "Air France|CDG|220|45|0", "KLM|AMS|170|33|0", "Emirates|DXB|260|53|0", "Qatar Airways|DOH|230|40|0",
        "Ryanair|DUB BER MAD BCN FCO LIS WAW STN|600|200|1", "easyJet|LGW CDG AMS BER|340|90|1", "Wizz Air|BUD WAW OTP|230|62|1", "Aegean|ATH|75|16|0", "Iberia|MAD|90|25|0", "ITA Airways|FCO|100|18|0",
        "Swiss|ZRH|95|18|0", "Austrian|VIE|65|15|0", "SAS|CPH ARN|130|25|0", "LOT|WAW|80|11|0", "TAP Air Portugal|LIS|100|16|0", "Aer Lingus|DUB|60|13|0",
        "El Al|TLV|45|6|0", "EgyptAir|CAI|70|9|0", "Saudia|JED RUH|150|35|0", "flydubai|DXB|85|14|1", "Azerbaijan Airlines|GYD|25|2|0", "Uzbekistan Airways|TAS|35|4|0", "Air Astana|ALA|50|9|0",
        "Air India|DEL BOM|200|40|0", "IndiGo|DEL BOM|380|100|1", "Singapore Airlines|SIN|150|27|0", "Cathay Pacific|HKG|180|22|0", "Air China|PEK|500|75|0", "China Eastern|PVG|780|120|0",
        "ANA|HND|220|50|0", "Japan Airlines|HND|220|40|0", "Korean Air|ICN|160|25|0", "Thai Airways|BKK|80|14|0", "Malaysia Airlines|KUL|80|13|0", "Ethiopian Airlines|ADD|140|17|0", "Kenya Airways|NBO|40|5|0",
        "Royal Air Maroc|CMN|50|7|0", "American Airlines|DFW ORD MIA JFK|950|225|0", "Delta Air Lines|ATL JFK LAX|970|200|0", "United Airlines|ORD SFO EWR|940|175|0", "Air Canada|YYZ|200|45|0",
        "Aeroméxico|MEX|150|25|0", "LATAM|GRU|330|80|0", "Aerolíneas Argentinas|EZE|80|14|0", "Qantas|SYD|130|30|0" }
        .Select(s => s.Split('|')).Select(f => new Rakip { Ad = f[0], Merkez = f[1].Split(' '), Filo = int.Parse(f[2]), Yolcu = int.Parse(f[3]), Ucuz = f[4] == "1" }).ToArray();
}

public class Tesis
{
    public string Kod, Ad, Aciklama; public double[] Fiyat; public int[] Gun;
    public int Azami => Fiyat.Length;

    static Tesis T(string kod, string ad, string aciklama, double f1, int g1, double f2 = 0, int g2 = 0) =>
        new Tesis { Kod = kod, Ad = ad, Aciklama = aciklama, Fiyat = f2 > 0 ? new[] { f1, f2 } : new[] { f1 }, Gun = f2 > 0 ? new[] { g1, g2 } : new[] { g1 } };

    public static readonly Tesis[] Hepsi = {
        T("gates", "Terminal genişletme", "Seviye başına +2 kapı: terminal iki yanından uzar. Kapı yetmezse yolcu memnuniyeti düşer.", 18e6, 120, 35e6, 180),
        T("hangar", "Bakım hangarı", "Bakım maliyeti ve süresi %25 (2. seviye %45) azalır.", 12e6, 90, 20e6, 120),
        T("lounge", "CIP salonu", "Bu üsse dokunan rotalarda business talebi +%25, itibar +2.", 4e6, 45),
        T("cargo", "Kargo terminali", "Kargo uçağı (yük uçağı) satın alma kilidini açar; bu üsse dokunan uçuşlarda kargo geliri. 2. seviye: kargo talebi ve tarifesi artar.", 15e6, 100, 30e6, 140),
        T("academy", "Uçuş akademisi", "Tüm şirkette ekip maliyeti %8 düşer.", 9e6, 75),
        T("fuel", "Yakıt çiftliği", "Bu üsse dokunan rotalarda yakıt %4 ucuzlar.", 7e6, 60),
        T("sim", "Simülatör merkezi", "Ekip maliyeti %5 daha düşer, rötar azalır, itibar +2.", 11e6, 80),
        T("catering", "İkram mutfağı", "Bu üsse dokunan rotalarda ikram maliyeti %30 düşer.", 5e6, 50),
        T("hotel", "Havalimanı oteli", "Bu üsse dokunan rotalarda yolcu başına ek gelir.", 22e6, 150),
        new Tesis { Kod = "pist", Ad = "Yeni pist", Aciklama = "Her seviye bir pist ekler (en çok 5): aynı anda daha çok iniş kalkış, daha az rötar, daha fazla trafik. Pistler gerçek İstanbul gibi yan yana dizilir.",
            Fiyat = new[] { 28e6, 45e6, 80e6, 120e6 }, Gun = new[] { 100, 140, 180, 220 } },
        T("heli", "Helikopter hangarı", "Her seviye +2 helikopter yeri; helikopter işleri %10 daha çok öder.", 4e6, 45, 7e6, 60),
        T("uydu", "Uydu terminal", "Ana terminalin karşısında ikinci bir iskele: seviye başına +4 kapı. Yolcular yer altı tünelinden geçer.", 40e6, 130, 70e6, 180),
        T("uydu2", "İkinci uydu iskelesi", "Birinci uydunun da ötesinde, kendi taksi yolu olan ikinci iskele: seviye başına +4 kapı (önce uydu terminal gerekir). Pistler daha da uzağa kayar.", 60e6, 150, 95e6, 200) };
}
