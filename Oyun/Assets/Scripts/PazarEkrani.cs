using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Uçak alım ekranı: solda süzgeçler, ortada resimli kartlar, sağda ayrıntı.
public partial class Oyun
{
    int pazarUretici, pazarSekli, pazarSira, seciliTeklif;
    Vector2 pazarKay;

    // ---------- küçük uçak resimleri ----------
    readonly Dictionary<string, RenderTexture> kucukler = new Dictionary<string, RenderTexture>();
    readonly Queue<Tip> kucukSira = new Queue<Tip>();
    string kucukImza;
    Camera kucukKam;

    Texture Kucuk(Tip t)
    {
        if (kucukler.TryGetValue(t.Kod, out var r)) return r;
        if (!kucukSira.Contains(t)) kucukSira.Enqueue(t);
        return null;
    }

    // Update'ten çağrılır: her karede birkaç resim çizer
    void KucukResimler()
    {
        if (Sirket.S == null) return;
        string imza = Sirket.S.Imza();
        if (imza != kucukImza) { kucukImza = imza; foreach (var r in kucukler.Values) r.Release(); kucukler.Clear(); kucukSira.Clear(); }
        for (int n = 0; n < 3 && kucukSira.Count > 0; n++)
        {
            var t = kucukSira.Dequeue();
            if (kucukler.ContainsKey(t.Kod)) continue;
            if (!kucukKam)
            {
                kucukKam = new GameObject("kucukKam").AddComponent<Camera>();
                kucukKam.enabled = false; kucukKam.clearFlags = CameraClearFlags.SolidColor; kucukKam.backgroundColor = Yapi.Hex("#a9cbe6");
                kucukKam.orthographic = true; kucukKam.farClipPlane = 400;
            }
            var rt = new RenderTexture(420, 170, 24) { antiAliasing = 4 };
            var kok = new GameObject("kucuk").transform;
            var u = Ucak.Olustur(kok, t, 0, Sirket.S, "K");
            Ucak.hepsi.Remove(u); u.enabled = false;
            u.transform.localScale = Vector3.one;
            u.transform.position = new Vector3(0, 3000, 0);
            var bak = new Vector3(0, 3000 + t.Cap / 2 + 4.5f, -t.Boy * .02f);
            var yon = new Vector3(1, .12f, .28f).normalized;
            kucukKam.transform.position = bak + yon * 150;
            kucukKam.transform.LookAt(bak);
            kucukKam.orthographicSize = t.Boy * .54f / (420f / 170f) + 1.5f;
            kucukKam.targetTexture = rt; kucukKam.Render(); kucukKam.targetTexture = null;
            kok.gameObject.SetActive(false); Destroy(kok.gameObject);
            kucukler[t.Kod] = rt;
        }
    }

    static string Uretici(Tip t) => t.Ad.StartsWith("Airbus") ? "Airbus" : t.Ad.StartsWith("Boeing") ? "Boeing" : "Diğer";
    static string Sinifi(Tip t) => t.Kargo ? "Kargo uçağı" : t.Genis ? "Geniş gövde" : t.Pervane ? "Pervaneli" : t.Yolcu < 150 ? "Bölgesel jet" : "Dar gövde";

    List<Teklif> PazarListesi()
    {
        var l = Sirket.S.pazar.Where(o =>
        {
            var t = Tip.Bul[o.tip];
            int sinif = t.Kargo ? 4 : t.Genis ? 3 : t.Yolcu < 150 ? 1 : 2;
            if (t.Kargo && Sirket.Herhangi("cargo") == 0) return false;          // kargo terminali yoksa kargo uçağı satılmaz
            if (pazarSuzgec != 0 && pazarSuzgec != sinif) return false;
            if (pazarUretici != 0 && Uretici(t) != new[] { "", "Airbus", "Boeing", "Diğer" }[pazarUretici]) return false;
            int sekil = o.kira ? 3 : o.yas > 0 ? 2 : 1;
            return pazarSekli == 0 || pazarSekli == sekil;
        });
        double Odenecek(Teklif o) => o.kira ? o.fiyat * 2 : o.fiyat;
        l = pazarSira == 1 ? l.OrderBy(o => -Tip.Bul[o.tip].Yolcu) : pazarSira == 2 ? l.OrderBy(o => -Tip.Bul[o.tip].Menzil) : pazarSira == 3 ? l.OrderBy(o => o.teslim) : l.OrderBy(Odenecek);
        return l.ToList();
    }

    void Secenekler(string baslik_, string[] adlar, int secili, Action<int> sec)
    {
        GUILayout.Space(2); Kalin(baslik_);
        for (int i = 0; i < adlar.Length; i++) { int k = i; if (B(adlar[i], 190, secili == i)) Yap(() => { sec(k); pazarKay = Vector2.zero; }); }
    }

    void Olcu(string ad, double deger, double azami, string yazisi)
    {
        var r = GUILayoutUtility.GetRect(330, 36, GUILayout.Width(330), GUILayout.Height(36));
        GUI.Label(new Rect(r.x, r.y, 160, 20), ad, soluk);
        GUI.Label(new Rect(r.xMax - 170, r.y - 2, 170, 22), yazisi, sagYazi);
        Boyali(new Rect(r.x, r.y + 23, r.width, 6), Yapi.Hex("#e1e8f0"));
        Boyali(new Rect(r.x, r.y + 23, r.width * Mathf.Clamp01((float)(deger / azami)), 6), Yapi.Hex(Vurgu));
    }

    void PazarPenceresi(float W, float H)
    {
        var S = Sirket.S;
        float en = Mathf.Min(1470, W - 130), x0 = 110 + (W - 124 - en) / 2;
        var alanR = Alan(x0, 78, en, H - 92);
        GUI.Box(alanR, GUIContent.none, kutu);
        var liste = PazarListesi();
        var secili = liste.FirstOrDefault(o => o.id == seciliTeklif) ?? liste.FirstOrDefault();

        // sol: süzgeçler
        GUILayout.BeginArea(new Rect(alanR.x + 14, alanR.y + 12, 200, alanR.height - 24));
        GUILayout.Label("Uçak al", baslik);
        Soluk($"Kasanda {Sirket.Para(S.nakit)}");
        Secenekler("Sınıf", new[] { "Tümü", "Pervaneli / bölgesel", "Dar gövde", "Geniş gövde", "Kargo uçağı" }, pazarSuzgec, i => pazarSuzgec = i);
        if (Sirket.Herhangi("cargo") == 0) Soluk("Kargo uçağı için bir üste kargo terminali inşa et.");
        Secenekler("Üretici", new[] { "Hepsi", "Airbus", "Boeing", "Diğer" }, pazarUretici, i => pazarUretici = i);
        Secenekler("Alım şekli", new[] { "Hepsi", "Sıfır", "İkinci el", "Kiralık" }, pazarSekli, i => pazarSekli = i);
        Secenekler("Sırala", new[] { "En ucuz", "En çok koltuk", "En uzun menzil", "En erken teslim" }, pazarSira, i => pazarSira = i);
        GUILayout.EndArea();

        // sağ: ayrıntı
        float detayEn = 370;
        var detay = new Rect(alanR.xMax - detayEn - 12, alanR.y + 12, detayEn, alanR.height - 24);

        // orta: kartlar
        var orta_ = new Rect(alanR.x + 222, alanR.y + 12, detay.x - alanR.x - 232, alanR.height - 24);
        GUI.Label(new Rect(orta_.x, orta_.y, 300, 22), liste.Count + " teklif · liste her ay yenilenir", soluk);
        var gorus = new Rect(orta_.x, orta_.y + 26, orta_.width, orta_.height - 26);
        int sutun = Mathf.Max(1, (int)((gorus.width - 20) / 270));
        float kartEn = (gorus.width - 20) / sutun, kartBoy = 196;
        pazarKay = GUI.BeginScrollView(gorus, pazarKay, new Rect(0, 0, gorus.width - 22, Mathf.CeilToInt(liste.Count / (float)sutun) * kartBoy));
        for (int i = 0; i < liste.Count; i++)
        {
            var o = liste[i]; var t = Tip.Bul[o.tip];
            var k = new Rect(i % sutun * kartEn + 3, i / sutun * kartBoy + 3, kartEn - 8, kartBoy - 8);
            if (k.yMax < pazarKay.y - 20 || k.y > pazarKay.y + gorus.height + 20) continue;
            bool sec = secili == o;
            if (sec) Boyali(new Rect(k.x - 3, k.y - 3, k.width + 6, k.height + 6), Yapi.Hex(Vurgu));
            var id = o.id;
            if (GUI.Button(k, GUIContent.none, satir)) Yap(() => seciliTeklif = id);
            var resim = Kucuk(t);
            var rr = new Rect(k.x + 6, k.y + 6, k.width - 12, 100);
            if (resim) GUI.DrawTexture(rr, resim, ScaleMode.ScaleAndCrop); else Boyali(rr, Yapi.Hex("#dfe8f1"));
            GUI.Label(new Rect(k.x + 10, k.y + 110, k.width - 16, 22), t.Ad, kalin);
            GUI.Label(new Rect(k.x + 10, k.y + 132, k.width - 16, 20), (t.Kargo ? $"{t.Yuk:0.#} ton yük · {Sirket.Sayi(t.Menzil)} km" : $"{t.Yolcu} koltuk · {Sirket.Sayi(t.Menzil)} km"), soluk);
            GUI.Label(new Rect(k.x + 10, k.y + 156, k.width * .55f, 22), o.kira ? Y("Kiralık", "#7a4bb0") : o.yas > 0 ? Y($"İkinci el · {o.yas} yaş", Uyari) : Y("Sıfır", Iyi), soluk);
            GUI.Label(new Rect(k.xMax - 160, k.y + 153, 150, 24), Sirket.Para(o.fiyat) + (o.kira ? "/ay" : ""), sagYazi);
        }
        GUI.EndScrollView();

        if (secili == null) { GUI.Label(new Rect(detay.x, detay.y + 40, detay.width, 40), "Bu süzgece uyan uçak yok.", yazi); return; }
        var tip = Tip.Bul[secili.tip];
        GUILayout.BeginArea(detay, kart);
        GUILayout.BeginHorizontal();
        GUILayout.Label(tip.Ad, baslik);
        GUILayout.FlexibleSpace();
        if (B("✕", 38)) Yap(() => panel = 1);
        GUILayout.EndHorizontal();
        Soluk(Sinifi(tip) + " · " + Uretici(tip) + " · " + tip.Aile);
        OnizlemeCiz(340);
        GUILayout.Space(8);
        if (tip.Kargo) Olcu("Yük kapasitesi", tip.Yuk, 140, tip.Yuk.ToString("0.#", Meydan.Tr) + " ton"); else Olcu("Koltuk", tip.Yolcu, 750, tip.Yolcu + " yolcu");
        Olcu("Menzil", tip.Menzil, 16100, Sirket.Sayi(tip.Menzil) + " km");
        Olcu("Hız", tip.Hiz, 920, tip.Hiz + " km/sa");
        if (tip.Kargo) Olcu("Yakıt (ton yük başı)", tip.Yakit / tip.Yuk, 140, (tip.Yakit / tip.Yuk).ToString("0", Meydan.Tr) + " kg/sa");
        else Olcu("Yakıt (koltuk başı)", tip.Yakit / (double)tip.Yolcu, 20, (tip.Yakit / (double)tip.Yolcu).ToString("0.0", Meydan.Tr) + " kg/sa");
        Olcu("Teknik durum", secili.saglik, 100, "%" + secili.saglik.ToString("0"));
        GUILayout.Space(4);
        int erisen = S.hatlar.Count(h => Meydan.Mesafe(h.a, h.b) <= tip.Menzil);
        bool aile = S.filo.Any(p => p.T.Aile == tip.Aile);
        L($"Teslimat: <b>{secili.teslim} gün</b>");
        L(S.hatlar.Count == 0 ? "Henüz rotan yok." : $"Menzili {S.hatlar.Count} rotandan <b>{erisen}</b> tanesine yetiyor.");
        L(aile ? Y("Bu aileyi uçuran pilotların var.", Iyi) : Y("Yeni uçak ailesi: ayrıca pilot gerekir.", Uyari));
        GUILayout.FlexibleSpace();
        double pesin = secili.kira ? secili.fiyat * 2 : secili.fiyat;
        L(secili.kira ? $"Aylık kira <b>{Sirket.Para(secili.fiyat)}</b> · peşin {Sirket.Para(pesin)}" : $"Fiyat <b>{Sirket.Para(secili.fiyat)}</b>");
        if (S.nakit < pesin) L(Y($"{Sirket.Para(pesin - S.nakit)} eksiğin var.", Kotu));
        var teklif = secili;
        if (GUILayout.Button((tip.Kargo ? "" : "Koltukları seç ve ") + (secili.kira ? (tip.Kargo ? "Kirala" : "kirala") : (tip.Kargo ? "Satın al" : "satın al")), ana, GUILayout.Height(48))) Yap(() => { if (tip.Kargo) Sirket.Al(teklif, 0, 0, KoltukRenkleri[0]); else KabinAc(teklif, null); });
        GUILayout.EndArea();
    }

    Tip OnizlemeTipi()
    {
        if (kabin != null) return kabin.t;
        if (panel == 2 && Sirket.S != null)
        {
            var l = PazarListesi();
            var o = l.FirstOrDefault(x => x.id == seciliTeklif) ?? l.FirstOrDefault();
            if (o != null) return Tip.Bul[o.tip];
        }
        return Tip.Bul["A20N"];
    }
}
