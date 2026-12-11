using System.Collections.Generic;
using UnityEngine;

// Günlük akıştaki konuşmalar: kule izinleri ve kapı anonsları (altyazılı).
public partial class Oyun
{
    Seslendirme.Is anonsIs;
    string anonsKim, anonsMetin;
    float anonsAra, altyaziBitis;
    bool anonsBekliyor;
    readonly Dictionary<Ucak, Durum> oncekiDurum = new Dictionary<Ucak, Durum>();

    void AnonsYap(Ucak u, Durum d)
    {
        string ad = u.yabanci ?? Sirket.S.ad, no = u.ucusNo, kim = "Kule", m = null;
        bool bizim = u.yabanci == null;
        if (Ucak.kuleElle && (d == Durum.Yaklasma || d == Durum.Bekliyor)) return;
        if (d == Durum.Yaklasma) m = $"{ad} {no}, rüzgâr sakin, pist iki yedi, iniş serbest.";
        else if (d == Durum.Bekliyor && bizim) m = $"{ad} {no}, pist iki yedi, kalkış serbest. İyi uçuşlar.";
        else if (d == Durum.Binis && bizim) { kim = "Anons"; m = $"Sayın yolcularımız, {u.sehir} seferini yapacak {no} sayılı uçuşumuz için A {u.kapi + 1} kapısında biniş başlamıştır."; }
        if (m == null) return;
        anonsKim = kim; anonsMetin = m;
        anonsIs = Seslendirme.Iste(m, kim, kim == "Kule");
        anonsBekliyor = true;
        anonsAra = Time.unscaledTime + 22;
    }

    void AnonsGuncelle()
    {
        if (Sirket.S == null || baslangic) return;
        foreach (var u in Ucak.hepsi)
        {
            if (oncekiDurum.TryGetValue(u, out var d) && d != u.durum && Time.unscaledTime > anonsAra && karar == null && hiz <= 1 && Seslendirme.Acik) AnonsYap(u, u.durum);
            oncekiDurum[u] = u.durum;
        }
        if (!anonsBekliyor || anonsIs != null && !anonsIs.bitti) return;
        anonsBekliyor = false;
        if (karar != null) return;
        if (anonsKim == "Kule") Ses.Cal(Ses.Telsiz, .4f);
        Seslendirme.Cal(anonsIs, .8f);
        altyaziBitis = Time.unscaledTime + (anonsIs?.klip ? anonsIs.klip.length + 1 : 6);
    }

    void Altyazi(float W, float H)
    {
        if (Time.unscaledTime > altyaziBitis || karar != null || panel == 2 || panel == 3) return;
        float en = Mathf.Min(620, W - 560);
        var r = new Rect(Mathf.Max(520, (W - en) / 2), H - 150, en, 76);
        GUI.Box(r, GUIContent.none, kutu);
        GUI.Label(new Rect(r.x + 14, r.y + 8, 200, 20), Y("<b>" + anonsKim + "</b>", anonsKim == "Kule" ? "#7a4bb0" : "#128a52"), yazi);
        GUI.Label(new Rect(r.x + 14, r.y + 28, r.width - 24, 44), anonsMetin, yazi);
    }
}
