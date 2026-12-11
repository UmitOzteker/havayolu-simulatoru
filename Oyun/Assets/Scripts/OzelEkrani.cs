using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// VIP (helikopter ve iş jeti: işler, filom, satın al) ve sponsorluk ekranları.
public partial class Oyun
{
    int vipSekme, vipTur, vipUretici;
    readonly Dictionary<string, RenderTexture> ozelResim = new Dictionary<string, RenderTexture>();
    readonly Queue<OzelTip> ozelResimSira = new Queue<OzelTip>();
    string ozelResimImza;

    Texture OzelResim(OzelTip t)
    {
        if (ozelResim.TryGetValue(t.Kod, out var r)) return r;
        if (!ozelResimSira.Contains(t)) ozelResimSira.Enqueue(t);
        return null;
    }

    // Update'ten: her karede birkaç küçük resim
    void OzelResimler()
    {
        var S = Sirket.S;
        if (S == null) return;
        string imza = S.Imza();
        if (imza != ozelResimImza) { ozelResimImza = imza; foreach (var r in ozelResim.Values) r.Release(); ozelResim.Clear(); ozelResimSira.Clear(); }
        for (int n = 0; n < 2 && ozelResimSira.Count > 0; n++)
        {
            var t = ozelResimSira.Dequeue();
            if (ozelResim.ContainsKey(t.Kod)) continue;
            var kok = new GameObject("ozelKucuk").transform;
            kok.position = new Vector3(0, 3500, 0);
            var govde = Yapi.Mat(S.govde, .65f, .15f); var kuyruk = Yapi.Mat(S.kuyruk, .6f, .15f); var serit = Yapi.Mat(S.serit, .6f, .3f);
            if (t.Heli)
            {
                var h = Helikopter.Olustur(kok, t.Kod, kok.position, govde, kuyruk, serit, "K", true);
                h.enabled = false; h.transform.position = kok.position; h.transform.rotation = Quaternion.identity;
            }
            else
            {
                var u = Ucak.Olustur(kok, t.Govde, 0, S, "K");
                Ucak.hepsi.Remove(u); u.enabled = false;
                u.transform.localScale = Vector3.one; u.transform.position = kok.position;
            }
            Bounds b = default; bool ilk = true;
            foreach (var rr in kok.GetComponentsInChildren<MeshRenderer>())
            {
                if (rr.GetComponent<TextMesh>()) continue;
                if (ilk) { b = rr.bounds; ilk = false; } else b.Encapsulate(rr.bounds);
            }
            var kam = new GameObject("ozelKam").AddComponent<Camera>();
            kam.enabled = false; kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = Yapi.Hex("#a9cbe6");
            kam.orthographic = true; kam.farClipPlane = 600;
            var yon = new Vector3(1, .22f, .55f).normalized;
            kam.transform.position = b.center + yon * 200;
            kam.transform.LookAt(b.center);
            kam.orthographicSize = Mathf.Max(b.size.magnitude * .5f / (400f / 170f), b.size.y * .62f) * 1.12f;
            var rt = new RenderTexture(400, 170, 24) { antiAliasing = 4 };
            // gölgede kalmasın diye resim çekerken bakış yönünden ışık
            var isik = kam.gameObject.AddComponent<Light>();
            isik.type = LightType.Directional; isik.intensity = .85f;
            kam.targetTexture = rt; kam.Render(); kam.targetTexture = null; isik.enabled = false;
            kok.gameObject.SetActive(false); Destroy(kok.gameObject); Destroy(kam.gameObject);
            ozelResim[t.Kod] = rt;
        }
    }

    void Sekmele(string[] adlar, int secili, Action<int> sec)
    {
        GUILayout.BeginHorizontal();
        for (int i = 0; i < adlar.Length; i++) { int k = i; if (Dugme(adlar[i], secili == i)) Yap(() => sec(k)); }
        GUILayout.EndHorizontal();
    }

    void VipEkrani()
    {
        var S = Sirket.S;
        if (S.isler.Count == 0) Yap(Sirket.IlanTamamla);
        Sekmele(new[] { $"İşler ({S.isler.Count})", $"Filom ({S.ozelFilo.Count})", "Satın al" }, vipSekme, k => vipSekme = k);
        if (vipSekme == 0) IslerSekmesi();
        else if (vipSekme == 1) FiloSekmesi();
        else AlisSekmesi();
    }

    void IslerSekmesi()
    {
        var S = Sirket.S;
        if (S.ozelFilo.Count == 0) Soluk("VIP iş almak için önce bir helikopter ya da iş jeti satın al.");
        foreach (var i in S.isler.OrderByDescending(x => S.ozelFilo.Any(a => Sirket.Uygun(a, x))).ThenByDescending(x => x.odeme).ToList())
        {
            var o = i;
            GUILayout.BeginVertical(kart);
            Kalin($"{(i.heli ? "Helikopter" : "İş jeti")} · {i.baslik}");
            Soluk(i.aciklama);
            L($"{Y(Sirket.Para(i.odeme), Iyi)}  ·  {i.gun} gün  ·  en az {i.koltuk} koltuk, {i.menzil:N0} km");
            if (i.itibar > 0) L(Y($"İtibar şartı %{i.itibar}", S.itibar >= i.itibar ? Soluk_ : Kotu));
            var uygun = S.ozelFilo.Where(a => Sirket.Uygun(a, o)).ToList();
            foreach (var a in uygun) { var x = a; if (Dugme($"Gönder: {a.T.Ad} ({a.tescil})", true, S.itibar >= i.itibar)) Yap(() => Sirket.IseGonder(x, o)); }
            if (uygun.Count == 0)
            {
                var oneri = OzelTip.Hepsi.Where(t => t.Heli == o.heli && t.Koltuk >= o.koltuk && t.Menzil >= o.menzil).OrderBy(t => t.Fiyat).FirstOrDefault();
                if (oneri != null && Dugme($"Uygun aracın yok · en ucuzu {oneri.Ad}")) Yap(() => { vipSekme = 2; vipTur = oneri.Heli ? 0 : 1; vipUretici = 0; });
            }
            Soluk($"İlan {i.sonGun - S.gun} gün daha geçerli");
            GUILayout.EndVertical();
        }
    }

    void FiloSekmesi()
    {
        var S = Sirket.S;
        Soluk($"Helikopter {S.ozelFilo.Count(a => a.T.Heli)}/{Sirket.HeliYeri_} · iş jeti {S.ozelFilo.Count(a => !a.T.Heli)}/{Sirket.JetYeri}. VIP filo ana üste ({Meydan.Bul[S.usler[0]].Ad}) durur.");
        if (Dugme("VIP apronunu göster")) Yap(() => { panel = -1; usNo = 0; kirli = true; takip = null; odak = new Vector3(330, 4, -45); yaw = 8; pitch = 30; uzaklik = 330; });
        foreach (var a in S.ozelFilo.ToList())
        {
            var o = a;
            GUILayout.BeginVertical(kart);
            Resim(a.T);
            Kalin($"{a.T.Ad}  ·  {a.tescil}");
            L(a.bitis > 0 ? Y($"Görevde: {a.isAd} · {a.bitis - S.gun} gün sonra {Sirket.Para(a.odeme)}", Uyari) : Y("Boşta", Iyi));
            Soluk($"Teknik durum %{a.saglik:0} · günlük gider {Sirket.Para(Sirket.OzelGiderGunluk(a))}" + (a.saglik < 40 ? " · bakımsız araç göreve çıkamaz" : ""));
            GUILayout.BeginHorizontal();
            if (Dugme("Bakım " + Sirket.Para(Sirket.OzelBakimBedeli(a)), a.saglik < 40, a.saglik < 99 && a.bitis == 0)) Yap(() => Sirket.OzelBakim(o));
            if (Dugme("Sat " + Sirket.Para(Sirket.OzelSatis(a)), false, a.bitis == 0)) Yap(() => Sor("Aracı sat", $"{o.T.Ad} ({o.tescil}) {Sirket.Para(Sirket.OzelSatis(o))} karşılığında satılsın mı?", () => Sirket.OzelSat(o)));
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }
    }

    void Resim(OzelTip t)
    {
        var r = GUILayoutUtility.GetRect(300, 150, GUILayout.ExpandWidth(true), GUILayout.Height(150));
        var doku = OzelResim(t);
        if (doku) GUI.DrawTexture(r, doku, ScaleMode.ScaleAndCrop);
    }

    void AlisSekmesi()
    {
        var S = Sirket.S;
        Sekmele(new[] { "Helikopterler", "İş jetleri" }, vipTur, k => { vipTur = k; vipUretici = 0; kaydirma[9] = Vector2.zero; });
        var hepsi = OzelTip.Hepsi.Where(t => t.Heli == (vipTur == 0)).ToList();
        var ureticiler = new[] { "Tümü" }.Concat(hepsi.Select(t => t.Uretici).Distinct()).ToArray();
        for (int i = 0; i < ureticiler.Length; i += 3)
        {
            GUILayout.BeginHorizontal();
            for (int k = i; k < Math.Min(i + 3, ureticiler.Length); k++) { int n = k; if (B(ureticiler[k], 120, vipUretici == k)) Yap(() => vipUretici = n); }
            GUILayout.EndHorizontal();
        }
        foreach (var t in hepsi.Where(t => vipUretici == 0 || t.Uretici == ureticiler[Math.Min(vipUretici, ureticiler.Length - 1)]).OrderBy(t => t.Fiyat))
        {
            var o = t;
            GUILayout.BeginVertical(kart);
            Resim(t);
            Kalin(t.Ad);
            Soluk($"{t.Koltuk} yolcu · menzil {t.Menzil:N0} km · {t.Hiz} km/sa · {t.Boy.ToString("0.0", Meydan.Tr)} m");
            if (Dugme("Satın al · " + Sirket.Para(t.Fiyat), true, S.nakit >= t.Fiyat && Sirket.OzelYerVar(t)))
                Yap(() => Sor("VIP filo", $"{o.Ad} {Sirket.Para(o.Fiyat)} karşılığında alınsın mı?", () => Sirket.OzelAl(o)));
            if (!Sirket.OzelYerVar(t)) Soluk(t.Heli ? "Helikopter yeri dolu: Üs ekranından helikopter hangarı yap." : "Jet apronu dolu.");
            GUILayout.EndVertical();
        }
    }

    void SponsorEkrani()
    {
        var S = Sirket.S;
        if (S.teklifler.Count == 0) Yap(Sirket.TeklifYenile);
        Kalin($"Sponsorların ({S.sponsorlar.Count}/{Sirket.SponsorSiniri})");
        Soluk("Her hafta öderler; isimleri terminalde tabelaya asılır. İtibar şartın 10 puan altına düşerse ayrılırlar.");
        if (S.sponsorlar.Count == 0) Soluk("Henüz sponsorun yok.");
        foreach (var s in S.sponsorlar.ToList())
        {
            var o = s;
            GUILayout.BeginVertical(kart);
            Kalin(s.ad);
            L($"{Y(Sirket.Para(s.odeme), Iyi)} / hafta · {s.kalan} hafta kaldı");
            if (Dugme("Anlaşmayı bitir")) Yap(() => Sor("Sponsorluk", o.ad + " ile anlaşma bitirilsin mi? (itibar −1)", () => Sirket.SponsorBirak(o)));
            GUILayout.EndVertical();
        }
        GUILayout.Space(8); Kalin("Gelen teklifler");
        foreach (var s in S.teklifler.ToList())
        {
            var o = s;
            GUILayout.BeginVertical(kart);
            Kalin($"{s.ad}  ({s.is_})");
            L($"{Y(Sirket.Para(s.odeme), Iyi)} / hafta · {s.kalan} hafta");
            L(Y($"Şart: itibar %{s.itibar}, en az {s.filo} uçak", Sirket.SponsorUygun(s) ? Soluk_ : Kotu));
            if (Dugme("Kabul et", true, Sirket.SponsorUygun(s) && S.sponsorlar.Count < Sirket.SponsorSiniri)) Yap(() => Sirket.SponsorKabul(o));
            GUILayout.EndVertical();
        }
        GUILayout.Space(8); Kalin("Bizim sponsorluklarımız");
        Soluk("Haftalık ödersin; itibarını yükseltir, VIP müşteriler de daha çok öder.");
        for (int i = 0; i < Sirket.DestekAd.Length; i++)
        {
            int k = i; bool var_ = S.destekler.Contains(Sirket.DestekAd[i]);
            GUILayout.BeginVertical(kart);
            Kalin(Sirket.DestekAd[i] + (var_ ? "  " + Y("destekleniyor", Iyi) : ""));
            Soluk($"{Sirket.Para(Sirket.DestekUcret[i])} / hafta · itibar hedefi +{Sirket.DestekPuan[i]}");
            if (Dugme(var_ ? "Bırak" : "Destekle", !var_)) Yap(() => Sirket.Destekle(k));
            GUILayout.EndVertical();
        }
    }
}
