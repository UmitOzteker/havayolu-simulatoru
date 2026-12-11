using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// VIP filonun 3B hali: helikopterler pistlerinde, iş jetleri kendi apronunda; göreve gidince uçup giderler.
public partial class Oyun
{
    Transform ozelKok;
    string ozelImza = "";
    readonly List<Helikopter> helikopterler = new List<Helikopter>();
    class JetIz { public Ucak u; public bool gitti; public int id; }
    readonly List<JetIz> jetler = new List<JetIz>();

    // helikopter pistleri ve jet apronu pist ile taksi yolu arasında
    static Vector3 HeliPad(int i) => new Vector3(315 + i % 4 * 29, 0, -31 - i / 4 * 29);
    static Vector3 JetPark(int i) => new Vector3(-290 - i % 3 * 44, 0, -31 - i / 3 * 50);

    void OzelSahneKur(Durumu marka)
    {
        var S = Sirket.S;
        bool merkez = S != null && usNo % S.usler.Count == 0;      // VIP filo ana üste durur
        var filo = merkez ? S.ozelFilo : new List<OzelArac>();
        string imza = Us + marka.kuyruk + marka.govde + marka.serit + marka.ad + string.Join(",", filo.Select(a => a.id));
        if (ozelKok && imza == ozelImza) return;
        ozelImza = imza;
        if (ozelKok) Destroy(ozelKok.gameObject);
        foreach (var j in jetler) if (j.u) Ucak.hepsi.Remove(j.u);
        helikopterler.Clear(); jetler.Clear();
        ozelKok = new GameObject("VipFilo").transform;

        var haber = Yapi.Mat("#c0392b", .5f);
        Helikopter.Olustur(ozelKok, "H125", new Vector3(0, 95, 300), Yapi.Mat("#f2f3f4", .6f), haber, haber, "HABER", true);

        var govde = Yapi.Mat(marka.govde, .65f, .15f); var kuyruk = Yapi.Mat(marka.kuyruk, .6f, .15f); var serit = Yapi.Mat(marka.serit, .6f, .3f);
        int h = 0, v = 0;
        foreach (var a in filo)
        {
            if (a.T.Heli)
            {
                var yer = HeliPad(h++);
                PadCiz(ozelKok, yer);
                var heli = Helikopter.Olustur(ozelKok, a.tip, yer + Vector3.up * .25f, govde, kuyruk, serit, a.tescil, false);
                heli.id = a.id;
                if (a.bitis > 0) heli.Disarida();
                helikopterler.Add(heli);
            }
            else
            {
                var yer = JetPark(v++);
                Yapi.Kutu(ozelKok, yer + new Vector3(0, .05f, 4), new Vector3(42, .1f, 42), Yapi.Mat("#8d9297", .1f));
                var u = Ucak.Olustur(ozelKok, a.T.Govde, 0, marka, a.tescil);
                u.ozel = true; u.ozelPark = yer; u.id = -a.id; u.ucusNo = a.tescil; u.sehir = "VIP";
                u.olcek = 1; u.transform.localScale = Vector3.one * Mathf.Min(1, 40f / a.T.Aciklik);
                u.BostaBaslat();
                var j = new JetIz { u = u, id = a.id };
                if (a.bitis > 0) { j.gitti = true; u.Gorevde(); }
                jetler.Add(j);
            }
        }
    }

    static void PadCiz(Transform kok, Vector3 p)
    {
        Yapi.Silindir(kok, p + Vector3.up * .12f, 27, .2f, Yapi.Mat("#4a4f56", .1f), Vector3.up);
        var beyaz = Yapi.Mat("#e9ecee", .1f);
        foreach (float x in new[] { -3.5f, 3.5f }) Yapi.Kutu(kok, p + new Vector3(x, .25f, 0), new Vector3(1.6f, .06f, 11), beyaz);
        Yapi.Kutu(kok, p + new Vector3(0, .25f, 0), new Vector3(7, .06f, 1.6f), beyaz);
        for (int k = 0; k < 12; k++)
            Yapi.Kure(kok, p + Quaternion.Euler(0, k * 30, 0) * new Vector3(0, .5f, 12.8f), .6f, Havalimani.PistLambaMat);
    }

    // görevdeki araçlar gider, işi biten döner
    void OzelSahneGuncelle()
    {
        var S = Sirket.S;
        if (S == null || !ozelKok) return;
        foreach (var h in helikopterler)
        {
            var a = S.ozelFilo.FirstOrDefault(x => x.id == h.id);
            if (h && a != null) h.gorevde = a.bitis > 0;
        }
        foreach (var j in jetler)
        {
            var a = S.ozelFilo.FirstOrDefault(x => x.id == j.id);
            if (a == null || !j.u) continue;
            bool gorevde = a.bitis > 0;
            if (gorevde && !j.gitti && j.u.durum == Durum.Bosta) { j.gitti = true; j.u.OzelGonder(); }
            if (j.gitti && !gorevde && j.u.durum == Durum.Uzakta) j.u.Don();
            if (j.gitti && j.u.durum == Durum.Bosta) j.gitti = false;
        }
    }
}
