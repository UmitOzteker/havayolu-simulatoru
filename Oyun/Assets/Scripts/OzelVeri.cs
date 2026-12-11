using System.Collections.Generic;

// Helikopterler ve iş jetleri (VIP filo). blender/ozel.py de bu tabloyu okur.
public class OzelTip
{
    public string Kod, Ad, Uretici, Ayar, Model;
    public bool Heli;
    public int Koltuk, Menzil, Hiz;
    public double Fiyat;                    // $
    public float Boy, Aciklik, Cap;
    public Tip Govde;                       // iş jetleri uçak gibi taksi yapar ve uçar

    public static readonly List<OzelTip> Hepsi = new List<OzelTip>();
    public static readonly Dictionary<string, OzelTip> Bul = new Dictionary<string, OzelTip>();

    // kod|ad|üretici|tür|koltuk|menzil km|hız km/sa|fiyat Mn$|boy|rotor ya da kanat|kabin/gövde çapı|motor çapı|ayar
    // helikopter ayarı: pala sayısı, kuyruk (r rotor, f fenestron, n NOTAR, k eş eksenli), iniş (s kızak, w teker)
    // jet ayarı: 3 üç motorlu, v V kuyruklu tek motorlu; model sütunu doluysa o yolcu uçağının gövdesi kullanılır
    const string OzelVeriler = @"R22|Robinson R22 Beta II|Robinson|h|1|385|177|0.4|6.3|7.7|1.1|0|2rs
R44|Robinson R44 Raven II|Robinson|h|3|560|202|0.55|9|10.1|1.3|0|2rs
R66|Robinson R66 Turbine|Robinson|h|4|650|230|1.2|9|10.1|1.5|0|2rs
B206|Bell 206L LongRanger|Bell|h|6|600|200|1.5|10|11.3|1.4|0|2rs
B505|Bell 505 Jet Ranger X|Bell|h|4|560|232|1.8|10|11.3|1.6|0|2rs
B407|Bell 407GXi|Bell|h|6|620|250|3.4|10.6|10.7|1.5|0|4rs
B429|Bell 429|Bell|h|7|720|280|7.5|11.7|11|1.8|0|4rs
B412|Bell 412EPX|Bell|h|13|670|240|12|13|14|2.4|0|4rs
B525|Bell 525 Relentless|Bell|h|16|1000|300|20|15.6|16.6|2.5|0|5rw
MD500|MD 500E|MD|h|4|430|250|1.8|7.5|8|1.4|0|5rs
MD902|MD 902 Explorer|MD|h|7|540|250|6|9.9|10.3|1.7|0|5ns
EN480|Enstrom 480B|Enstrom|h|4|690|210|1.1|9|9.8|1.5|0|3rs
H125|Airbus H125 Écureuil|Airbus|h|5|630|250|3|10.9|10.7|1.8|0|3rs
H130|Airbus H130|Airbus|h|7|610|240|3.4|10.7|10.7|2|0|3fs
H135|Airbus H135|Airbus|h|6|630|255|5|10.2|10.4|1.7|0|4fs
H145|Airbus H145|Airbus|h|9|650|250|9.5|11|10.8|1.9|0|5fs
H155|Airbus H155|Airbus|h|12|810|280|12|12.7|12.6|2.2|0|5fw
H160|Airbus H160|Airbus|h|12|880|290|16|12|13.4|2.2|0|5fw
H175|Airbus H175|Airbus|h|16|1100|285|18|15|14.8|2.3|0|5rw
H225|Airbus H225 Super Puma|Airbus|h|19|920|280|27|16.8|16.2|2.4|0|5rw
AW119|Leonardo AW119 Koala|Leonardo|h|7|950|260|3.5|11|10.8|1.7|0|4rs
AW109|Leonardo AW109 GrandNew|Leonardo|h|7|860|285|6.5|11.5|10.8|1.6|0|4rw
AW169|Leonardo AW169|Leonardo|h|10|800|290|10|12.2|12.1|2.1|0|5rw
AW139|Leonardo AW139|Leonardo|h|15|1060|300|14|13.8|13.8|2.3|0|5rw
AW189|Leonardo AW189|Leonardo|h|16|900|285|20|14.6|14.6|2.4|0|5rw
AW101|Leonardo AW101|Leonardo|h|25|1300|278|35|19.5|18.6|2.8|0|5rw
S76|Sikorsky S-76D|Sikorsky|h|12|830|285|13|13.2|13.4|2.1|0|4rw
S92|Sikorsky S-92|Sikorsky|h|19|990|280|32|17|17.2|2.5|0|4rw
MI17|Mil Mi-17|Mil|h|24|950|250|17|18.4|21.3|2.7|0|5rw
KA32|Kamov Ka-32|Kamov|h|16|800|230|12|11.3|15.9|2.6|0|3kw
T625|TUSAŞ T625 Gökbey|TUSAŞ|h|12|900|300|11|13.4|13.2|2.1|0|5rw
SF50|Cirrus Vision SF50|Cirrus|j|6|2300|560|3.3|9.4|11.8|1.7|0.7|v
HA420|HondaJet Elite II|Honda|j|6|2865|782|7|13|12.1|1.7|0.8|
M2|Cessna Citation M2|Cessna|j|7|2900|750|6|13|14.4|1.65|0.75|
CJ4|Cessna Citation CJ4|Cessna|j|9|4000|835|11|16.3|15.5|1.65|0.85|
XLS|Cessna Citation XLS|Cessna|j|9|3900|815|15|16|17.2|1.8|0.95|
LATI|Cessna Citation Latitude|Cessna|j|9|5000|825|18|19|22|2.2|1|
LONG|Cessna Citation Longitude|Cessna|j|12|6500|890|29|22.3|21|2.2|1.15|
E100|Embraer Phenom 100EV|Embraer|j|6|2200|750|5|12.8|12.3|1.7|0.7|
E300|Embraer Phenom 300E|Embraer|j|9|3700|840|11|15.6|15.9|1.7|0.85|
P500|Embraer Praetor 500|Embraer|j|9|6200|865|19|19.7|21.5|2.2|1.1|
P600|Embraer Praetor 600|Embraer|j|12|7400|865|23|20.7|21.5|2.2|1.15|
PC24|Pilatus PC-24|Pilatus|j|10|3700|815|13|16.8|17|2|0.95|
LJ75|Learjet 75 Liberty|Bombardier|j|9|3800|860|10|17.7|15.5|1.7|0.9|
CL35|Bombardier Challenger 3500|Bombardier|j|10|6300|870|27|20.9|21|2.35|1.15|
CL65|Bombardier Challenger 650|Bombardier|j|12|7400|850|33|20.9|19.6|2.7|1.25|
GL55|Bombardier Global 5500|Bombardier|j|16|10900|900|47|29.5|28.7|2.7|1.45|
GL65|Bombardier Global 6500|Bombardier|j|17|12200|900|58|30.3|28.7|2.7|1.5|
GL75|Bombardier Global 7500|Bombardier|j|19|14300|925|75|33.8|31.7|2.7|1.7|
G280|Gulfstream G280|Gulfstream|j|10|6700|850|25|20.4|19.2|2.3|1.1|
G500|Gulfstream G500|Gulfstream|j|19|9800|900|47|27.8|26.3|2.6|1.5|
G600|Gulfstream G600|Gulfstream|j|19|12000|900|58|29.3|28.7|2.6|1.5|
G650|Gulfstream G650ER|Gulfstream|j|19|13900|920|70|30.4|30.4|2.75|1.7|
G700|Gulfstream G700|Gulfstream|j|19|13900|920|80|33.5|31.4|2.75|1.8|
F2000|Dassault Falcon 2000LXS|Dassault|j|10|7400|850|35|20.2|21.4|2.5|1.2|
F900|Dassault Falcon 900LX|Dassault|j|14|8800|850|44|20.2|21.4|2.5|1|3
F6X|Dassault Falcon 6X|Dassault|j|16|10200|900|47|25.7|25.9|2.7|1.4|
F8X|Dassault Falcon 8X|Dassault|j|14|11900|900|60|24.5|26.3|2.5|1.1|3
F10X|Dassault Falcon 10X|Dassault|j|19|13900|920|75|33.4|33.6|2.8|1.6|
ACJ319|Airbus ACJ319neo|Airbus|j|40|12500|850|95|33.8|35.8|3.9|2.2|A319
ACJ320|Airbus ACJ320neo|Airbus|j|50|11100|850|105|37.6|35.8|3.9|2.4|A20N
BBJ|Boeing Business Jet|Boeing|j|50|11000|850|100|39.5|35.8|3.8|2.4|B738
BBJ787|Boeing BBJ 787|Boeing|j|60|18000|900|250|57|60|5.8|3.4|B788";

    public static void Yukle()
    {
        if (Hepsi.Count > 0) return;
        var k = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var satir in OzelVeriler.Split('\n'))
        {
            var f = satir.Trim().Split('|');
            if (f.Length < 13) continue;
            var t = new OzelTip
            {
                Kod = f[0], Ad = f[1], Uretici = f[2], Heli = f[3] == "h", Koltuk = int.Parse(f[4]), Menzil = int.Parse(f[5]), Hiz = int.Parse(f[6]),
                Fiyat = double.Parse(f[7], k) * 1e6, Boy = float.Parse(f[8], k), Aciklik = float.Parse(f[9], k), Cap = float.Parse(f[10], k), Ayar = f[12]
            };
            t.Model = !t.Heli && t.Ayar.Length > 2 ? t.Ayar : t.Kod;
            if (!t.Heli)
                t.Govde = new Tip { Kod = t.Model, Ad = t.Ad, Aile = "jet", Yolcu = t.Koltuk, Boy = t.Boy, Kanat = t.Aciklik, Cap = t.Cap, Motor = float.Parse(f[11], k) };
            Hepsi.Add(t); Bul[t.Kod] = t;
        }
    }
}
