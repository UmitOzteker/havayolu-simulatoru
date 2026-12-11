using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Havalimanına inen havayollarının boyaları ve işaretleri. Renkler gerçek markalara yakındır;
// işaretler ise Logo.cs içindeki sade şekillerden seçilmiş benzetmelerdir (birebir logo kopyası değil).
public static class Markalar
{
    // Ad | IATA kodu (yeni olanlar için) | merkez meydanlar | gövde | kuyruk | şerit | işaret | gövdedeki yazı
    const string Veri = @"
Turkish Airlines||||#c8102e|#1b2a49|globe|TURKISH AIRLINES
Pegasus||||#f6b30c|#d71920|wing|PEGASUS
AJet||||#0a2f6b|#e30a17|arrow|AJET
SunExpress||||#f7a800|#0066b3|sun|SUNEXPRESS
Lufthansa||||#05164d|#ffb400|bird|LUFTHANSA
British Airways||||#1c2b5e|#d6001c|wing|BRITISH AIRWAYS
Air France||||#0b2d6e|#e1001a|wing|AIR FRANCE
KLM|||#00a1de|#00a1de|#ffffff|cres|KLM
Emirates||||#d71921|#b8942b|star|EMIRATES
Qatar Airways|||#ecebee|#5c0632|#5c0632|bird|QATAR AIRWAYS
Ryanair||||#073590|#f1c933|star|RYANAIR
easyJet||||#ff6600|#ff6600|txt|EASYJET
Wizz Air||||#c6007e|#c6007e|wing|WIZZ AIR
Aegean||||#0b3c8f|#f4b400|wing|AEGEAN
Iberia||||#d7192d|#f4c20d|arrow|IBERIA
ITA Airways||||#0b2a5b|#00a1de|arrow|ITA AIRWAYS
Swiss||||#e30613|#e30613|cross|SWISS
Austrian||||#d1001f|#d1001f|arrow|AUSTRIAN
SAS||||#0d1b5c|#c8102e|arrow|SAS
LOT||||#0e2a6f|#ffffff|bird|LOT
TAP Air Portugal||||#00a14b|#e2231a|wing|TAP PORTUGAL
Aer Lingus||||#00a770|#00a770|ring|AER LINGUS
El Al||||#11407a|#0b2a54|wing|EL AL
EgyptAir||||#1a3668|#c8102e|bird|EGYPTAIR
Saudia||||#006c35|#1b4f9c|wing|SAUDIA
flydubai||||#e63a2e|#1a2c5c|wing|FLYDUBAI
Azerbaijan Airlines||||#0b5ea8|#00a651|arrow|AZAL
Uzbekistan Airways||||#0a60a8|#f2b705|bird|UZBEKISTAN
Air Astana||||#0b2d52|#f2b705|sun|AIR ASTANA
Air India||||#c40e2d|#f2a900|ring|AIR INDIA
IndiGo||||#243a8f|#243a8f|arrow|INDIGO
Singapore Airlines||||#1a2d6b|#f0a30a|bird|SINGAPORE AIRLINES
Cathay Pacific||||#006564|#006564|wing|CATHAY PACIFIC
Air China||||#cf0a2c|#cf0a2c|bird|AIR CHINA
China Eastern||||#1b3e8c|#e50012|bird|CHINA EASTERN
ANA||||#0b3b7c|#2aa3dd|wing|ANA
Japan Airlines||||#d7000f|#c8102e|bird|JAPAN AIRLINES
Korean Air||||#00a1de|#1c3f94|ring|KOREAN AIR
Thai Airways||||#4b1d6b|#c79d2c|arrow|THAI
Malaysia Airlines||||#0b2a6e|#d4002a|wing|MALAYSIA
Ethiopian Airlines||||#009a44|#f9d71c|bird|ETHIOPIAN
Kenya Airways||||#d42129|#009a44|bird|KENYA AIRWAYS
Royal Air Maroc||||#c1272d|#006233|star|ROYAL AIR MAROC
American Airlines|||#d3d8dd|#b61f24|#0d4b9c|bird|AMERICAN
Delta Air Lines||||#c01933|#003366|arrow|DELTA
United Airlines||||#0033a0|#0033a0|globe|UNITED
Air Canada||||#d52b1e|#1a1a1a|star|AIR CANADA
Aeroméxico||||#0b2a5a|#ffffff|bird|AEROMEXICO
LATAM||||#1b0088|#e6007e|wing|LATAM
Aerolíneas Argentinas||||#0072bc|#ffffff|wing|ARGENTINAS
Qantas||||#e40000|#e40000|wing|QANTAS
Norwegian|DY|OSL|||#d81939|#d81939|bird|NORWEGIAN
Vueling|VY|BCN|||#ffcc00|#555555|wing|VUELING
Eurowings|EW|DUS CGN|||#c8003c|#c8003c|arrow|EUROWINGS
Condor|DE|FRA|||#ffcb00|#7a5c00|sun|CONDOR
TUI fly|X3|HAJ|||#d40e14|#0b2a5b|cres|TUI
Jet2|LS|MAN LBA|||#d71920|#0b2a5b|arrow|JET2
Virgin Atlantic|VS|LHR|||#c8102e|#6b0f2a|wing|VIRGIN ATLANTIC
Transavia|HV|AMS|||#00a651|#00a651|wing|TRANSAVIA
Brussels Airlines|SN|BRU|||#003a79|#e30613|ring|BRUSSELS
Icelandair|FI|KEF|||#00549f|#f4b400|ring|ICELANDAIR
airBaltic|BT|RIX|||#9ac31c|#0b2a5b|wing|AIRBALTIC
Croatia Airlines|OU|ZAG|||#0b3d91|#c8102e|diamond|CROATIA
Air Serbia|JU|BEG|||#c8102e|#0b2a5b|star|AIR SERBIA
Bulgaria Air|FB|SOF|||#0e7c3a|#d4002a|wing|BULGARIA AIR
TAROM|RO|OTP|||#0b3d91|#f4b400|wing|TAROM
Czech Airlines|OK|PRG|||#c8102e|#0b2a5b|ring|CZECH AIRLINES
Georgian Airways|A9|TBS|||#d4002a|#f4f4f4|cross|GEORGIAN
Etihad|EY|AUH|||#b8860b|#1a1a1a|bird|ETIHAD
Gulf Air|GF|BAH|||#a68a52|#c8102e|bird|GULF AIR
Oman Air|WY|MCT|||#7a0f2b|#c0a060|sun|OMAN AIR
Kuwait Airways|KU|KWI|||#00548f|#c8102e|bird|KUWAIT AIRWAYS
Royal Jordanian|RJ|AMM|||#7a1d3a|#c0a060|wing|ROYAL JORDANIAN
Middle East Airlines|ME|BEY|||#00854a|#c8102e|cross|MEA
Air Arabia|G9|SHJ|||#c8102e|#1a1a1a|wing|AIR ARABIA
flynas|XY|RUH JED|||#6a1b9a|#00a3e0|wing|FLYNAS
Jazeera Airways|J9|KWI|||#f4b400|#0b2a5b|sun|JAZEERA
Pakistan International|PK|KHI LHE|||#006a3c|#006a3c|star|PAKISTAN
Biman Bangladesh|BG|DAC|||#c8102e|#006a4e|bird|BIMAN
SriLankan|UL|CMB|||#0b2a5b|#c8102e|bird|SRILANKAN
Vietnam Airlines|VN|SGN HAN|||#005b99|#f4b400|ring|VIETNAM AIRLINES
VietJet|VJ|SGN HAN|||#e30613|#f4b400|wing|VIETJET
Philippine Airlines|PR|MNL|||#0b3d91|#c8102e|sun|PHILIPPINE
Cebu Pacific|5J|MNL|||#ffcb05|#1a4fa0|wing|CEBU PACIFIC
Garuda Indonesia|GA|CGK|||#0a6fb3|#0a6fb3|bird|GARUDA
Lion Air|JT|CGK|||#d4002a|#f4f4f4|wing|LION AIR
AirAsia|AK|KUL|||#e00000|#e00000|wing|AIRASIA
Scoot|TR|SIN|||#ffcc00|#555555|wing|SCOOT
EVA Air|BR|TPE|||#00833e|#f08c00|wing|EVA AIR
China Airlines|CI|TPE|||#c8102e|#0b2a5b|ring|CHINA AIRLINES
Asiana|OZ|ICN|||#c8102e|#1a1a1a|ring|ASIANA
Jeju Air|7C|CJU ICN|||#f26522|#f26522|wing|JEJU AIR
Hainan Airlines|HU|HAK PEK|||#c8102e|#d4a017|bird|HAINAN
Sichuan Airlines|3U|CTU|||#c8102e|#d4a017|bird|SICHUAN
China Southern|CZ|CAN|||#0b3d91|#c8102e|star|CHINA SOUTHERN
Hawaiian|HA|HNL|||#5b2a86|#c8102e|bird|HAWAIIAN
Alaska Airlines|AS|SEA|||#00496f|#01a9e0|bird|ALASKA
JetBlue|B6|JFK|||#003876|#0099d8|wing|JETBLUE
Southwest|WN|DAL MDW|||#304cb2|#f9b612|ring|SOUTHWEST
WestJet|WS|YYC|||#00a3a1|#00a3a1|wing|WESTJET
Avianca|AV|BOG|||#c8102e|#c8102e|bird|AVIANCA
Copa Airlines|CM|PTY|||#0033a0|#1e90ff|bird|COPA
Azul|AD|VCP|||#0033a0|#00a3e0|wing|AZUL
GOL|G3|GRU|||#f26522|#1a1a1a|wing|GOL
Air New Zealand|NZ|AKL|||#1a1a1a|#ffffff|ring|AIR NEW ZEALAND
Virgin Australia|VA|BNE|||#c8102e|#6b0f2a|wing|VIRGIN AUSTRALIA
South African Airways|SA|JNB|||#0b2a5b|#f4b400|bird|SOUTH AFRICAN
RwandAir|WB|KGL|||#0b5ea8|#f4b400|bird|RWANDAIR
Air Algérie|AH|ALG|||#c8102e|#00854a|star|AIR ALGERIE
Tunisair|TU|TUN|||#c8102e|#c8102e|cres|TUNISAIR
FedEx|FX|MEM IND|||#4d148c|#ff6600|arrow|FEDEX
UPS|5X|SDF|||#3b2314|#ffb500|shield|UPS
DHL|D0|LEJ CGN|||#d40511|#ffcc00|arrow|DHL
Cargolux|CV|LUX|||#003b7a|#c8102e|wing|CARGOLUX
Atlas Air|5Y|ORD CVG|||#1e4a8c|#ffffff|wing|ATLAS AIR
MNG Airlines|MB|IST|||#e30613|#1a1a1a|wing|MNG AIRLINES
ULS Airlines Cargo|GO|SAW|||#0b3d91|#f4b400|arrow|ULS CARGO
Silk Way West|7L|GYD|||#d4a017|#0b3d91|star|SILK WAY
";

    public class Marka { public string Ad, Kod, govde, kuyruk, serit, logo, yazi; public string[] Merkez; }
    static Dictionary<string, Marka> tablo;

    static void Kur()
    {
        tablo = new Dictionary<string, Marka>();
        foreach (var satir in Veri.Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0))
        {
            var f = satir.Split('|').ToList();
            if (f.Count == 9) f.RemoveAt(3);      // yeni şirket satırlarında fazladan boş gövde alanı
            tablo[f[0]] = new Marka { Ad = f[0], Kod = f[1], Merkez = f[2].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries),
                govde = f[3] == "" ? "#f4f5f6" : f[3], kuyruk = f[4], serit = f[5], logo = f[6], yazi = f[7] };
        }
    }

    public static Marka Bul(string ad) { if (tablo == null) Kur(); return tablo.TryGetValue(ad, out var m) ? m : null; }

    // oyuncunun havayolu dışında kalan, trafik için eklenen şirketler (pazar payına girmez)
    static Rakip[] ek;
    public static Rakip[] Ekler
    {
        get
        {
            if (ek == null)
            {
                if (tablo == null) Kur();
                ek = tablo.Values.Where(m => m.Kod != "").Select(m => new Rakip { Ad = m.Ad, Merkez = m.Merkez, Filo = 60, Yolcu = 8, Ucuz = false }).ToArray();
            }
            return ek;
        }
    }

    public static IEnumerable<string> Adlar() { if (tablo == null) Kur(); return tablo.Keys.ToList(); }

    public static string Kod(string ad) { var m = Bul(ad); return m != null && m.Kod != "" ? m.Kod : null; }

    public static Durumu Boya(string ad)
    {
        var m = Bul(ad);
        if (m == null) return null;
        return new Durumu { ad = m.yazi, kod = m.Kod != "" ? m.Kod : "", govde = m.govde, kuyruk = m.kuyruk, serit = m.serit, logo = m.logo };
    }
}
