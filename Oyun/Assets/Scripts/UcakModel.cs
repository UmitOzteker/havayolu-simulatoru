using UnityEngine;

// Uçağın gövdesi Blender modelinden gelir (blender/uret.py); şirket adı, kuyruk logosu ve ışıklar burada eklenir.
public partial class Ucak
{
    void Model(Durumu mk)
    {
        var veri = ModelDosyasi.Yukle(tip.Kod);
        float O(string k) { veri.olcu.TryGetValue(k, out var v); return v; }
        float r = tip.Cap / 2, L = tip.Boy, yari = tip.Kanat / 2;
        irtifaTekerlek = O("irtifa");
        var kok = Yapi.Obj("model", transform, new Vector3(0, irtifaTekerlek, 0)).transform;

        var govde = Yapi.Mat(mk.govde, .65f, .15f);
        var kuyruk = Yapi.Mat(mk.kuyruk, .65f, .15f);
        var serit = Yapi.Mat(mk.serit, .6f, .3f);
        ModelDosyasi.Ekle(kok, tip.Kod, m => m == "Govde" ? govde : m == "Kuyruk" ? kuyruk : m == "Serit" ? serit : null);

        // şirket adı
        bool ciftKat = O("ciftKat") > 0; float oval = O("ovallik");
        float ad = Mathf.Min(Mathf.Min(r * .55f, 1.5f), L * .5f / Mathf.Max(8, mk.ad.Length) * 1.15f);
        float ty = (ciftKat ? .18f : .5f) * r * oval;
        float altKenar = Mathf.Max(0, ty - ad * .42f) / (r * oval);
        float tx = r * Mathf.Sqrt(Mathf.Max(0, 1 - altKenar * altKenar)) + .07f;
        if (ciftKat) { ty = r * .17f; tx = r + .07f; ad = Mathf.Min(ad, 1.2f); }
        foreach (float s in new[] { -1f, 1f })
            Yapi.Yazi(kok, new Vector3(s * tx, ty, L * .07f), Quaternion.Euler(0, -s * 90, 0), mk.ad.ToUpper(new System.Globalization.CultureInfo("tr-TR")), ad, Yapi.Hex(mk.kuyruk));

        // kuyruk logosu
        float boy = O("logoBoy");
        var resim = Logo.Doku(mk);
        foreach (float s in new[] { -1f, 1f })
        {
            var yer = new Vector3(s * .24f, O("logoY"), O("logoZ"));
            // hazır şekillerin kenarı saydam olduğu için daha büyük çizilir
            if (resim) Yapi.Resim(kok, yer, Quaternion.Euler(0, -s * 90, 0), resim, boy * (Logo.Dosya(mk.logoDosya) ? .85f : 1.05f));
            else Yapi.Yazi(kok, yer, Quaternion.Euler(0, -s * 90, 0), mk.kod, boy * .5f, Yapi.Hex(mk.serit));
        }

        // ışıklar
        Yapi.Kure(kok, new Vector3(yari, O("ucY"), O("ucZ")), .35f, Yapi.Isik("#38ff6a"));
        Yapi.Kure(kok, new Vector3(-yari, O("ucY"), O("ucZ")), .35f, Yapi.Isik("#ff3b30"));
        flasTop = Yapi.Kure(kok, new Vector3(0, r * oval + .12f, 0), .45f, Yapi.Isik("#ff2a2a"));
        flas = flasTop.AddComponent<Light>();
        flas.color = Color.red; flas.range = 14; flas.intensity = 0;   // yalnızca hareket halinde yanıp söner
    }
}
