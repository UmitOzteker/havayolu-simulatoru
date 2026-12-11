using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Ekip merkezi: genel durum, başvurular, pilot kadrosu ve kabin ekibi.
public partial class Oyun
{
    int ekipSekme;
    string ekipAile = "";
    Vector2 ekipKay;

    static string Tecrube(Pilot x) => x.saat >= 9000 ? "Usta" : x.saat >= 3000 ? "Deneyimli" : "Yeni";
    static string BasHarf(string ad) => string.Concat(ad.Split(' ').Take(2).Select(s => s.Substring(0, 1)));

    void Avatar(Rect r, Pilot x)
    {
        GUI.DrawTexture(r, Logo.Sekil("i_nokta", x.kaptan ? "#1f5fd6" : "#5b8fb0"), ScaleMode.ScaleToFit);
        var s = new GUIStyle(kalin) { alignment = TextAnchor.MiddleCenter }; Renk(s, "#ffffff");
        GUI.Label(r, BasHarf(x.ad), s);
    }

    void Cubuk(Rect r, float oran, string renk)
    {
        Boyali(r, Yapi.Hex("#dde5ee"));
        Boyali(new Rect(r.x, r.y, r.width * Mathf.Clamp01(oran), r.height), Yapi.Hex(renk));
    }

    // aynı boyda özet kutusu
    void Kutucuk(Rect r, string ust, string deger, string alt)
    {
        GUI.Box(r, GUIContent.none, kart);
        GUI.Label(new Rect(r.x + 14, r.y + 8, r.width - 20, 20), ust, soluk);
        GUI.Label(new Rect(r.x + 14, r.y + 28, r.width - 20, 32), deger, baslik);
        GUI.Label(new Rect(r.x + 14, r.y + 60, r.width - 20, 20), alt, soluk);
    }

    void EkipPenceresi(float W, float H)
    {
        var S = Sirket.S;
        float en = Mathf.Min(1180, W - 130), x0 = 110 + (W - 124 - en) / 2;
        var alanR = Alan(x0, 78, en, H - 92);
        GUI.Box(alanR, GUIContent.none, kutu);
        var ihtiyac = Sirket.PilotIhtiyac(); int kn = Sirket.KabinIhtiyac();
        double maas = S.pilotlar.Sum(x => x.maas);

        GUILayout.BeginArea(new Rect(alanR.x + 16, alanR.y + 12, alanR.width - 32, 92));
        GUILayout.BeginHorizontal();
        GUILayout.Label("Ekip merkezi", baslik);
        GUILayout.FlexibleSpace();
        if (Sirket.EkipEksik() && B("Eksik ekibi tamamla", 220, true)) Yap(() => { Sirket.EkibiTamamla(); Sirket.Kaydet(); });
        if (B("✕", 38)) Yap(() => panel = -1);
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        string[] sekme = { "Genel bakış", $"İş başvuruları ({S.basvuru.Count})", $"Pilot kadrosu ({S.pilotlar.Count})", $"Kabin ekibi ({S.kabin})" };
        for (int i = 0; i < 4; i++) { int k = i; if (B(sekme[i], 220, ekipSekme == i)) Yap(() => { ekipSekme = k; ekipKay = Vector2.zero; ekipAile = ""; }); }
        GUILayout.EndHorizontal();
        GUILayout.EndArea();

        var ic = new Rect(alanR.x + 16, alanR.y + 112, alanR.width - 32, alanR.height - 124);
        GUILayout.BeginArea(ic);
        ekipKay = GUILayout.BeginScrollView(ekipKay);
        if (ekipSekme == 0) EkipOzet(ic.width - 26, ihtiyac, kn, maas);
        else if (ekipSekme == 3) KabinSayfasi(ic.width - 26, kn);
        else
        {
            var kaynak = ekipSekme == 1 ? S.basvuru : S.pilotlar;
            GUILayout.BeginHorizontal();
            if (B("Tüm tipler", 110, ekipAile == "")) Yap(() => ekipAile = "");
            foreach (var f in kaynak.Select(x => x.aile).Distinct().OrderBy(x => x).Take(7).ToList()) { var a = f; if (B(f, 125, ekipAile == f)) Yap(() => ekipAile = a); }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            var liste = kaynak.Where(x => ekipAile == "" || x.aile == ekipAile).OrderBy(x => x.aile).ThenByDescending(x => x.kaptan).ThenByDescending(x => x.saat).ToList();
            if (liste.Count == 0) Soluk(ekipSekme == 1 ? "Şu an başvuru yok. Yeni başvurular her ay gelir." : "Kadroda pilot yok.");
            foreach (var x in liste) PilotSatiri(x, ekipSekme == 1);
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    void EkipOzet(float en, Dictionary<string, int> ihtiyac, int kn, double maas)
    {
        var S = Sirket.S;
        var r = GUILayoutUtility.GetRect(en, 90);
        float k = (r.width - 36) / 4;
        Kutucuk(new Rect(r.x, r.y, k, 86), "Pilot", S.pilotlar.Count + " kişi", $"{S.pilotlar.Count(x => x.kaptan)} kaptan · {S.pilotlar.Count(x => !x.kaptan)} ikinci pilot");
        Kutucuk(new Rect(r.x + (k + 12), r.y, k, 86), "Kabin ekibi", S.kabin + " kişi", "gereken " + kn);
        Kutucuk(new Rect(r.x + 2 * (k + 12), r.y, k, 86), "Haftalık maaş", Sirket.Para(maas + S.kabin * 550), $"pilot {Sirket.Para(maas)} · kabin {Sirket.Para(S.kabin * 550)}");
        Kutucuk(new Rect(r.x + 3 * (k + 12), r.y, k, 86), "Durum", Sirket.EkipEksik() ? Y("Eksik var", Kotu) : Y("Tam", Iyi), $"{S.pilotlar.Count(x => x.egitim > S.gun)} pilot eğitimde");
        GUILayout.Space(10); Kalin("Uçak ailesine göre pilot ihtiyacı");
        var aileler = ihtiyac.Keys.Union(S.pilotlar.Select(x => x.aile)).ToList();
        if (aileler.Count == 0) Soluk("Rota açtığında ihtiyaç burada görünür.");
        foreach (var f in aileler)
        {
            ihtiyac.TryGetValue(f, out int n);
            int kap = Sirket.PilotSayi(f, true), ikinci = Sirket.PilotSayi(f, false);
            var s = GUILayoutUtility.GetRect(en, 70);
            GUI.Box(new Rect(s.x, s.y + 3, s.width, 64), GUIContent.none, kart);
            GUI.Label(new Rect(s.x + 14, s.y + 14, 200, 22), f, kalin);
            int uc = S.filo.Count(p => p.T.Aile == f);
            GUI.Label(new Rect(s.x + 14, s.y + 38, 200, 20), uc + " uçak", soluk);
            float cx = s.x + 230, cw = (s.width - 440) / 2;
            GUI.Label(new Rect(cx, s.y + 12, cw, 20), $"Kaptan {kap} / {n}", yazi);
            Cubuk(new Rect(cx, s.y + 42, cw - 20, 9), n == 0 ? 1 : kap / (float)n, kap >= n ? Iyi : Kotu);
            GUI.Label(new Rect(cx + cw, s.y + 12, cw, 20), $"İkinci pilot {ikinci} / {n}", yazi);
            Cubuk(new Rect(cx + cw, s.y + 42, cw - 20, 9), n == 0 ? 1 : ikinci / (float)n, ikinci >= n ? Iyi : Kotu);
            GUI.Label(new Rect(s.xMax - 150, s.y + 22, 136, 24), n == 0 ? Y("sefer yok", Soluk_) : kap >= n && ikinci >= n ? Y("kadro tam", Iyi) : Y("eksik", Kotu), sagYazi);
        }
    }

    void PilotSatiri(Pilot x, bool aday)
    {
        var S = Sirket.S;
        var r = GUILayoutUtility.GetRect(100, 76, GUILayout.ExpandWidth(true), GUILayout.Height(76));
        GUI.Box(new Rect(r.x, r.y + 3, r.width, 70), GUIContent.none, kart);
        Avatar(new Rect(r.x + 12, r.y + 13, 50, 50), x);
        GUI.Label(new Rect(r.x + 76, r.y + 14, 230, 22), x.ad, kalin);
        GUI.Label(new Rect(r.x + 76, r.y + 40, 230, 20), (x.kaptan ? "Kaptan" : "İkinci pilot") + " · " + x.aile, soluk);
        GUI.Label(new Rect(r.x + 310, r.y + 14, 200, 22), Tecrube(x) + " · " + Sirket.Sayi(x.saat) + " saat", yazi);
        Cubuk(new Rect(r.x + 310, r.y + 46, 160, 8), x.saat / 15000f, Vurgu);
        GUI.Label(new Rect(r.x + 510, r.y + 14, 160, 22), Sirket.Para(x.maas) + " / hafta", yazi);
        bool egitimde = x.egitim > S.gun;
        GUI.Label(new Rect(r.x + 510, r.y + 40, 190, 20), aday ? "imza primi " + Sirket.Para(x.maas * 4) : egitimde ? Y($"eğitimde, {x.egitim - S.gun} gün", Uyari) : Y("göreve hazır", Iyi), soluk);
        var p = x;
        if (aday)
        {
            if (GUI.Button(new Rect(r.xMax - 142, r.y + 18, 128, 40), "İşe al", ana)) Yap(() => Sirket.IseAl(p));
            return;
        }
        if (GUI.Button(new Rect(r.xMax - 94, r.y + 18, 80, 40), "Çıkar", dugme))
            Yap(() => Sor("Pilotu işten çıkar", p.ad + " ile yollar ayrılsın mı?", () => { S.pilotlar.Remove(p); Sirket.Kaydet(); }));
        if (egitimde) return;
        // filodaki başka bir tipe geçiş eğitimi
        var hedef = S.filo.Select(u => u.T.Aile).Distinct().FirstOrDefault(a => a != p.aile && Sirket.PilotIhtiyac().TryGetValue(a, out var n) && Sirket.PilotSayi(a, p.kaptan) < n);
        if (hedef != null && GUI.Button(new Rect(r.xMax - 270, r.y + 18, 170, 40), hedef + " eğitimi", dugme))
            Yap(() => Sor("Tip eğitimi", $"{p.ad}, {hedef} için eğitime gönderilsin mi? {Sirket.Para(Sirket.EgitimBedeli)}, 21 gün.", () => Sirket.Egit(p, hedef)));
        else if (hedef == null && !p.kaptan && p.saat >= 3000 && GUI.Button(new Rect(r.xMax - 270, r.y + 18, 170, 40), "Kaptan yap", dugme))
            Yap(() => Sor("Kaptanlığa yükselt", $"{p.ad} kaptan yapılsın mı? {Sirket.Para(Sirket.TerfiBedeli)}, 14 gün eğitim; maaşı artar.", () => Sirket.Terfi(p)));
    }

    void KabinSayfasi(float en, int kn)
    {
        var S = Sirket.S;
        var r = GUILayoutUtility.GetRect(en, 90);
        float k = (r.width - 24) / 3;
        Kutucuk(new Rect(r.x, r.y, k, 86), "Kadroda", S.kabin + " kişi", S.kabin >= kn ? Y("yeterli", Iyi) : Y((kn - S.kabin) + " kişi eksik", Kotu));
        Kutucuk(new Rect(r.x + k + 12, r.y, k, 86), "Gereken", kn + " kişi", "açık seferlerine göre");
        Kutucuk(new Rect(r.x + 2 * (k + 12), r.y, k, 86), "Haftalık maaş", Sirket.Para(S.kabin * 550), "kişi başı " + Sirket.Para(550));
        GUILayout.Space(8);
        GUILayout.BeginHorizontal();
        if (B("+4 kişi al", 150, true)) Yap(() => Sirket.KabinAl(4));
        if (B("+12 kişi al", 150, true)) Yap(() => Sirket.KabinAl(12));
        if (B("4 kişi çıkar", 150, false, S.kabin >= 4)) Yap(() => Sirket.KabinAl(-4));
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        Soluk($"İşe alım kişi başı {Sirket.Para(2000)}.");
        GUILayout.Space(10); Kalin("Uçak başına kabin ekibi");
        foreach (var p in S.filo)
        {
            var hat = Sirket.HatBul(p.rota);
            GUILayout.BeginHorizontal(kart);
            GUILayout.Label($"<b>{p.T.Ad}</b> · {p.reg}", yazi, GUILayout.Width(320));
            GUILayout.Label($"uçuş başına {Math.Max(1, (int)Math.Ceiling(p.T.Yolcu / 50.0))} kabin görevlisi", yazi, GUILayout.Width(280));
            GUILayout.Label(hat == null ? "sefer yok" : hat.a + " – " + hat.b + " · " + p.sefer + " sefer/hf", soluk);
            GUILayout.EndHorizontal();
        }
    }
}
