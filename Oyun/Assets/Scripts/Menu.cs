using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Bütün ekranlar. Değişiklik yapan işlemler Yap() ile bir sonraki kareye bırakılır.
public partial class Oyun
{
    const float PanelGenislik = 440;
    static readonly string[] Sekmeler = { "Rotalar", "Filo", "Uçak al", "Ekip", "Üs", "Finans", "Rakipler", "Haberler", "Ayarlar" };
    static readonly string[,] Renkler = {
        { "Lacivert altın", "#13294b", "#c9a227" }, { "Kırmızı", "#c81e2c", "#c81e2c" }, { "Turkuaz", "#0d8f93", "#0b5f63" },
        { "Turuncu", "#f06a14", "#b3202a" }, { "Mor", "#4b2a7b", "#e2508f" }, { "Yeşil", "#1d6b40", "#97bf38" } };

    int panel = -1;
    readonly Queue<Action> isler = new Queue<Action>();
    void Yap(Action a) => isler.Enqueue(a);
    readonly List<Rect> uiAlanlari = new List<Rect>();
    readonly Vector2[] kaydirma = new Vector2[12];

    // başlangıç
    bool baslangic = true, devamVar;
    string adTaslak = "Ayasofya Hava Yolları", kodTaslak = "AY", usTaslak = "IST";
    int renkTaslak;
    string logoTaslak = "fin", logoDosyaTaslak = "";
    Durumu taslak;
    Durumu Taslak()
    {
        taslak = taslak ?? new Durumu();
        taslak.ad = string.IsNullOrWhiteSpace(adTaslak) ? "Yeni Hava Yolları" : adTaslak.Trim();
        taslak.kod = string.IsNullOrWhiteSpace(kodTaslak) ? "YN" : kodTaslak.Trim();
        taslak.kuyruk = Renkler[renkTaslak, 1]; taslak.serit = Renkler[renkTaslak, 2];
        taslak.logo = logoTaslak; taslak.logoDosya = logoDosyaTaslak;
        return taslak;
    }
    List<string> logoDosyalari;

    // kabin ayarı
    class Kabin { public Teklif teklif; public Plane ucak; public Tip t; public int eko, bus; public string renk; }
    Kabin kabin;
    static readonly string[] KoltukRenkleri = { "#1f4e8c", "#b3202a", "#6b6f76", "#1d6b40", "#4b2a7b", "#c9762b", "#2a2d33", "#c9b38c" };
    static readonly string[] KoltukAdlari = { "Mavi", "Kırmızı", "Gri", "Yeşil", "Mor", "Taba", "Siyah", "Krem" };
    void KabinAc(Teklif o, Plane p)
    {
        var t = p != null ? p.T : Tip.Bul[o.tip];
        int bus = p != null ? p.bus : t.Pervane ? 0 : t.Genis ? 30 : 12;
        kabin = new Kabin { teklif = o, ucak = p, t = t, bus = bus, eko = p != null ? Sirket.EkoKoltuk(p) : Sirket.EnCokEko(t, bus), renk = p != null && !string.IsNullOrEmpty(p.renk) ? p.renk : KoltukRenkleri[0] };
    }

    // 3D uçak önizlemesi (sahnenin çok yukarısında ayrı bir kamera)
    Camera onizlemeKam; RenderTexture onizleme; Transform onizlemeKok; string onizlemeImza = ""; Tip onizlemeTip;
    void OnizlemeGuncelle()
    {
        var m = baslangic ? Taslak() : Sirket.S;
        var tip = OnizlemeTipi();
        bool gerek = baslangic || kabin != null || panel == 8 || panel == 2;
        if (!gerek || m == null) { if (onizlemeKam) onizlemeKam.enabled = false; return; }
        if (!onizlemeKam)
        {
            onizleme = new RenderTexture(900, 360, 24) { antiAliasing = 4 };
            onizlemeKam = new GameObject("Onizleme").AddComponent<Camera>();
            onizlemeKam.targetTexture = onizleme; onizlemeKam.clearFlags = CameraClearFlags.SolidColor;
            onizlemeKam.backgroundColor = Yapi.Hex("#5d87a8"); onizlemeKam.fieldOfView = 24; onizlemeKam.farClipPlane = 300;
            var isik = new GameObject("isik").AddComponent<Light>();
            isik.transform.SetParent(onizlemeKam.transform, false); isik.type = LightType.Point; isik.range = 200; isik.intensity = .6f;
        }
        onizlemeKam.enabled = true;
        string imza = m.Imza() + tip.Kod;
        if (imza == onizlemeImza && onizlemeKok) return;
        onizlemeImza = imza; onizlemeTip = tip;
        if (onizlemeKok) Destroy(onizlemeKok.gameObject);
        onizlemeKok = new GameObject("OnizlemeUcak").transform;
        var u = Ucak.Olustur(onizlemeKok, tip, 0, m, "TC-ONZ");
        Ucak.hepsi.Remove(u); u.enabled = false;
        u.transform.localScale = Vector3.one * (38f / tip.Boy);
        u.transform.position = new Vector3(0, 2000, 0);
        var bak = new Vector3(0, 2007, -2);
        onizlemeKam.transform.position = bak + new Vector3(60, 4, 18);
        onizlemeKam.transform.LookAt(bak);
    }

    // rota planı
    class Plan { public string nereden, nereye; public int ucak, sefer, oto; public double eko, bus; public bool tutar = true; }
    readonly Plan plan = new Plan();
    int acikHat, pazarSuzgec;

    // varış / üs seçici
    bool secici; int seciciAmac; string ara = "", bolge = "";
    int siralama; Vector2 seciciKay;
    List<Meydan> seciciListe; string seciciImza;

    // olay, onay, bildirim
    Karar karar; OlayBaglam baglam; string sonuc;
    string onayBaslik, onayMetin; Action onay;
    string duyuru; float duyuruBitis;
    void Duyur(string t) { duyuru = t; duyuruBitis = Time.unscaledTime + 5; Ses.Cal(Ses.Bildirim, .7f); }
    void Sor(string baslik, string metin, Action evet) { onayBaslik = baslik; onayMetin = metin; onay = evet; }
    void OlayAc(Karar k, OlayBaglam c) { if (k.is_) Ses.Cal(Ses.Bildirim); karar = k; baglam = c; sonuc = null; KonusmaBaslat(); }

    // ---------- stiller ----------
    const string Koyu = "#16202b", Soluk_ = "#68778a", Iyi = "#128a52", Kotu = "#c43b32", Uyari = "#a86500", Vurgu = "#1f5fd6";
    GUIStyle yazi, soluk, kalin, baslik, dugme, ana, kutu, kart, alan, kirmizi, orta, satir, menuD, menuS, ortaYazi, sagYazi;

    // yuvarlak köşeli, 9 parçalı doku
    static Texture2D Doku(string hex, string kenar = null, int r = 10)
    {
        const int n = 32;
        Color c = Yapi.Hex(hex), k = kenar == null ? c : Yapi.Hex(kenar);
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Max(0, Mathf.Max(r - (x + .5f), (x + .5f) - (n - r))), dy = Mathf.Max(0, Mathf.Max(r - (y + .5f), (y + .5f) - (n - r)));
                float uzak = Mathf.Sqrt(dx * dx + dy * dy);
                float icKenar = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y));
                bool kenarda = kenar != null && (uzak > r - 1.4f || (dx == 0 && dy == 0 && icKenar < 1));
                var p = kenarda ? k : c;
                p.a *= Mathf.Clamp01(r - uzak + .5f);
                t.SetPixel(x, y, p);
            }
        t.Apply();
        return t;
    }
    // Doğrusal renk uzayında IMGUI yazı rengini koyulaştırdığı için önceden açıyoruz.
    static Color YaziRengi(string hex) => Yapi.Hex(hex).gamma;
    static string Y(string t, string renk) => "<color=#" + ColorUtility.ToHtmlStringRGB(YaziRengi(renk)) + ">" + t + "</color>";
    static void Renk(GUIStyle s, string hex) { s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = YaziRengi(hex); }
    static void Zemin(GUIStyle s, string n, string h, string a, string yaziRengi, string kenar = null)
    {
        s.normal.background = Doku(n, kenar); s.hover.background = Doku(h, kenar); s.active.background = Doku(a, kenar); s.focused.background = s.normal.background;
        s.border = new RectOffset(12, 12, 12, 12);
        Renk(s, yaziRengi);
    }
    void Stiller()
    {
        if (yazi != null) return;
        yazi = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, richText = true }; Renk(yazi, Koyu);
        soluk = new GUIStyle(yazi) { fontSize = 13 }; Renk(soluk, Soluk_);
        kalin = new GUIStyle(yazi) { fontSize = 16, fontStyle = FontStyle.Bold };
        baslik = new GUIStyle(yazi) { fontSize = 22, fontStyle = FontStyle.Bold };
        orta = new GUIStyle(baslik) { alignment = TextAnchor.MiddleCenter, fontSize = 28 };
        ortaYazi = new GUIStyle(soluk) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
        sagYazi = new GUIStyle(kalin) { alignment = TextAnchor.MiddleRight, wordWrap = false };
        dugme = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold, padding = new RectOffset(12, 12, 9, 9), margin = new RectOffset(3, 3, 3, 3), richText = true, wordWrap = true };
        Zemin(dugme, "#eaf0f7", "#dbe5f1", "#c8d7ea", Koyu);
        ana = new GUIStyle(dugme) { fontSize = 15 }; Zemin(ana, "#1f5fd6", "#3573e6", "#174aa8", "#ffffff");
        kutu = new GUIStyle(GUI.skin.box) { padding = new RectOffset(16, 16, 14, 14), border = new RectOffset(12, 12, 12, 12) };
        kutu.normal.background = Doku("#fffffff7", "#d5dee8");
        kart = new GUIStyle(kutu) { margin = new RectOffset(0, 0, 4, 4), padding = new RectOffset(12, 12, 9, 9) }; kart.normal.background = Doku("#f3f6fa");
        kirmizi = new GUIStyle(kart); kirmizi.normal.background = Doku("#fde7e5", "#e8a29c");
        satir = new GUIStyle(dugme) { padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 3, 3) }; Zemin(satir, "#f3f6fa", "#e6eef8", "#d6e3f4", Koyu);
        menuD = new GUIStyle(dugme) { fontSize = 12, alignment = TextAnchor.LowerCenter, padding = new RectOffset(2, 2, 4, 7), wordWrap = false };
        Zemin(menuD, "#ffffff00", "#e6eef8", "#d6e3f4", Soluk_);
        menuS = new GUIStyle(menuD); Zemin(menuS, "#1f5fd6", "#3573e6", "#174aa8", "#ffffff");
        alan = new GUIStyle(GUI.skin.textField) { fontSize = 17, padding = new RectOffset(10, 10, 7, 7), border = new RectOffset(12, 12, 12, 12) };
        alan.normal.background = alan.hover.background = Doku("#ffffff", "#b9c6d6"); alan.focused.background = alan.active.background = alan.onFocused.background = Doku("#ffffff", Vurgu);
        Renk(alan, Koyu);
        GUI.skin.settings.cursorColor = Yapi.Hex(Koyu);
    }

    // kısa yardımcılar
    void L(string t) => GUILayout.Label(t, yazi);
    void Soluk(string t) => GUILayout.Label(t, soluk);
    void Kalin(string t) => GUILayout.Label(t, kalin);
    bool B(string t, float w = 0, bool secili = false, bool aktif = true)
    {
        bool e = GUI.enabled; GUI.enabled = e && aktif;
        bool r = w > 0 ? GUILayout.Button(t, secili ? ana : dugme, GUILayout.Width(w)) : GUILayout.Button(t, secili ? ana : dugme);
        GUI.enabled = e; return r;
    }
    static string KarYazi(double v) => Y((v >= 0 ? "+" : "") + Sirket.Para(v), v >= 0 ? Iyi : Kotu);
    Rect Alan(float x, float y, float w, float h) { var r = new Rect(x, y, w, h); uiAlanlari.Add(r); return r; }
    static void Boyali(Rect r, Color c) { var e = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = e; }
    // başlık + alt yazı + sağda değer; tıklanınca true
    bool Satir(string ust, string alt, string sag = "")
    {
        var r = GUILayoutUtility.GetRect(100, 54, satir, GUILayout.ExpandWidth(true), GUILayout.Height(54));
        bool tik = GUI.Button(r, GUIContent.none, satir);
        GUI.Label(new Rect(r.x + 12, r.y + 7, r.width - 120, 24), ust, kalin);
        GUI.Label(new Rect(r.x + 12, r.y + 29, r.width - 60, 20), alt, soluk);
        GUI.Label(new Rect(r.xMax - 150, r.y + 8, 138, 24), sag, sagYazi);
        return tik;
    }
    bool Geri(string yer) { GUILayout.BeginHorizontal(); bool t = B("‹  " + yer); GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); return t; }

    // ---------- ana çizim ----------
    bool yeniRota, gorunumAcik;
    int acikUcak;

    void OnGUI()
    {
        Stiller();
        float s = Screen.height / 900f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        float W = Screen.width / s, H = 900;
        if (Event.current.type == EventType.Repaint) uiAlanlari.Clear();

        bool pencere = secici || karar != null || sonuc != null || onay != null || kabin != null;
        if (baslangic) { Baslangic(W, H); if (secici) Secici(W, H); return; }
        var S = Sirket.S;

        GUI.enabled = !pencere;
        UstCubuk(W);
        SolMenu();
        AltDugmeler(W, H);
        if (panel != 2 && panel != 3) KalkisTablosu(W, H);
        Altyazi(W, H);
        KulePaneli(W, H);
        if (panel == 2) PazarPenceresi(W, H);
        else if (panel == 3) EkipPenceresi(W, H);
        else if (panel >= 0) SagPanel(W, H);
        GUI.enabled = true;

        if (duyuru != null && Time.unscaledTime < duyuruBitis)
        {
            float en = Mathf.Min(520, W - PanelGenislik - 140);
            if (panel == 2 || panel == 3) en = 520;
            var r = panel == 2 || panel == 3 ? new Rect(W / 2 - 260, H - 66, en, 52) : new Rect(112, 82, en, 52);
            GUI.Box(r, GUIContent.none, kutu);
            GUI.Label(new Rect(r.x + 14, r.y + 6, r.width - 28, 44), duyuru, yazi);
        }
        if (pencere || S.iflas) Boyali(new Rect(0, 0, W, H), new Color(0, 0, 0, karar != null && !karar.is_ ? .5f : .35f));
        if (secici) Secici(W, H);
        else if (karar != null) AcilEkrani(W, H);
        else if (kabin != null) KabinEkrani(W, H);
        else if (onay != null) OnayEkrani(W, H);
        else if (S.iflas) Iflas(W, H);
    }

    void PanelAc(int i) => Yap(() => { panel = panel == i ? -1 : i; yeniRota = false; acikHat = 0; acikUcak = 0; ayarDolu = false; gorunumAcik = false; });

    void Simge(Rect r, string kod, string renk) => GUI.DrawTexture(r, Logo.Sekil(kod, renk), ScaleMode.ScaleToFit);
    bool SimgeDugme(Rect r, string kod, bool secili)
    {
        bool t = GUI.Button(r, GUIContent.none, secili ? menuS : menuD);
        Simge(new Rect(r.x + (r.width - 20) / 2, r.y + (r.height - 20) / 2, 20, 20), kod, secili ? "#ffffff" : Soluk_);
        return t;
    }

    void UstCubuk(float W)
    {
        var S = Sirket.S;
        var r = Alan(14, 12, W - 28, 56);
        GUI.Box(r, GUIContent.none, kutu);
        float x = 28;
        if (Logo.Doku(S)) { GUI.DrawTexture(new Rect(x, 22, 36, 36), Logo.Dosya(S.logoDosya) ? Logo.Dosya(S.logoDosya) : Logo.Sekil(S.logo, S.kuyruk), ScaleMode.ScaleToFit); x += 46; }
        GUI.Label(new Rect(x, 20, 330, 22), S.ad, kalin);
        GUI.Label(new Rect(x, 42, 330, 20), $"{Meydan.Bul[Us].Ad} · itibar %{S.itibar:0}", soluk);
        var son = S.haftalar.LastOrDefault();
        GUI.Label(new Rect(W / 2 - 160, 13, 240, 32), Y(Sirket.Para(S.nakit), S.nakit >= 0 ? Iyi : Kotu), baslik);
        GUI.Label(new Rect(W / 2 - 160, 44, 200, 20), son == null ? "ilk hafta" : "haftalık " + KarYazi(son.kar), soluk);
        GUI.Label(new Rect(W / 2 + 60, 18, 190, 22), Sirket.Tarih(S.gun).ToString("d MMMM yyyy", Meydan.Tr), yazi);
        GUI.Label(new Rect(W / 2 + 60, 40, 190, 22), "Saat <b>" + SaatYazi(0) + "</b>", kalin);

        float bx = W - 246;
        if (SimgeDugme(new Rect(bx - 56, 21, 40, 38), "i_zil", panel == 7)) PanelAc(7);
        if (SimgeDugme(new Rect(bx, 21, 52, 38), "i_dur", hiz == 0)) hiz = 0;
        if (SimgeDugme(new Rect(bx + 56, 21, 52, 38), "i_oynat", hiz == 1)) hiz = 1;
        if (SimgeDugme(new Rect(bx + 112, 21, 52, 38), "i_hizli", hiz == 2)) hiz = 2;
        if (SimgeDugme(new Rect(bx + 168, 21, 52, 38), "i_cokhizli", hiz == 4)) hiz = 4;
        Boyali(new Rect(26, 65, (W - 52) * Mathf.Clamp01(gunSayac / GunSuresi), 2), Yapi.Hex(Vurgu));
    }

    void SolMenu()
    {
        (int no, string ad, string simge)[] m = { (0, "Rotalar", "i_rota"), (1, "Filo", "i_ucak"), (3, "Ekip", "i_ekip"), (4, "Üs", "i_bina"), (5, "Finans", "i_grafik"), (9, "VIP", "star"), (10, "Sponsor", "i_sponsor"), (8, "Ayarlar", "i_ayar") };
        GUI.Box(Alan(14, 78, 86, m.Length * 59 + 14), GUIContent.none, kutu);
        for (int i = 0; i < m.Length; i++)
        {
            int no = m[i].no;
            bool secili = panel == no || (no == 1 && panel == 2) || (no == 5 && panel == 6);
            var r = new Rect(21, 85 + i * 59, 72, 56);
            if (GUI.Button(r, m[i].ad, secili ? menuS : menuD)) PanelAc(no);
            Simge(new Rect(r.x + 24, r.y + 7, 24, 24), m[i].simge, secili ? "#ffffff" : Soluk_);
            if (no == 3 && Sirket.EkipEksik()) Simge(new Rect(r.xMax - 16, r.y + 4, 12, 12), "i_nokta", "#e0463f");
        }
    }

    void AltDugmeler(float W, float H)
    {
        float orta_ = Mathf.Max(500, panel >= 0 && panel != 2 && panel != 3 ? (W - PanelGenislik) / 2 : W / 2);
        var g = Alan(orta_ - 70, H - 62, 140, 46);
        if (panel == 2 || panel == 3) return;
        if (GUI.Button(g, "Görünüm", gorunumAcik ? ana : dugme)) Yap(() => gorunumAcik = !gorunumAcik);
        if (!gorunumAcik) return;
        GUILayout.BeginArea(Alan(orta_ - 190, H - 190, 400, 118), kutu);
        GUILayout.BeginHorizontal();
        if (B("Genel")) Gorunum(0);
        if (B("Kapılar")) Gorunum(1);
        if (B("Pist")) Gorunum(2);
        if (B("Tesisler")) Gorunum(3);
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (B("Gündüz")) saat = 13;
        if (B("Akşam")) saat = 17.6f;
        if (B("Gece")) saat = 22;
        if (Sirket.S.usler.Count > 1 && B("Sonraki üs")) Yap(() => { usNo = (usNo + 1) % Sirket.S.usler.Count; kirli = true; });
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    static readonly string[] PanelAdlari = { "Rotalar", "Filo", "Uçak al", "Ekip", "Üs", "Finans", "Rakipler", "Haberler", "Ayarlar", "VIP filo", "Sponsorluk" };
    void SagPanel(float W, float H)
    {
        GUILayout.BeginArea(Alan(W - PanelGenislik - 14, 78, PanelGenislik, H - 92), kutu);
        GUILayout.BeginHorizontal();
        GUILayout.Label(PanelAdlari[panel], baslik);
        GUILayout.FlexibleSpace();
        if (B("✕", 38)) Yap(() => panel = -1);
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        kaydirma[panel] = GUILayout.BeginScrollView(kaydirma[panel]);
        switch (panel)
        {
            case 0: Rotalar(); break;
            case 1: Filo(); break;
            case 4: UsEkrani(); break;
            case 5: Finans(); break;
            case 6: if (Geri("Finans")) Yap(() => panel = 5); RakipEkrani(); break;
            case 7: Haberler(); break;
            case 8: Ayarlar(); break;
            case 9: VipEkrani(); break;
            case 10: SponsorEkrani(); break;
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    // ---------- başlangıç ----------
    void Baslangic(float W, float H)
    {
        GUI.enabled = !secici;
        GUILayout.BeginArea(new Rect(W / 2 - 600, 40, 1200, 820), kutu);
        GUILayout.Label("Havayolu Simülatörü", orta);
        if (devamVar)
        {
            var S = Sirket.S;
            if (GUILayout.Button($"Devam et — {S.ad} · {Sirket.Para(S.nakit)} · {S.filo.Count} uçak", ana, GUILayout.Height(46))) Yap(() => { baslangic = false; Sirket.Yenile(); });
            Soluk("veya aşağıdan yeni bir havayolu kur (eski kayıt silinir)");
        }
        GUILayout.BeginHorizontal();
        GUILayout.BeginVertical(GUILayout.Width(560));
        Kalin("Havayolunun adı");
        adTaslak = GUILayout.TextField(adTaslak, 26, alan);
        GUILayout.Space(8); Kalin("Kod (2 harf)");
        kodTaslak = GUILayout.TextField(kodTaslak, 2, alan, GUILayout.Width(90)).ToUpperInvariant();
        GUILayout.Space(8); Kalin("Uçak kaplaması");
        for (int satir = 0; satir < 2; satir++)
        {
            GUILayout.BeginHorizontal();
            for (int i = satir * 3; i < satir * 3 + 3; i++)
                if (B($"{Y("█", Renkler[i, 1])}{Y("█", Renkler[i, 2])}  {Renkler[i, 0]}", 178, renkTaslak == i)) renkTaslak = i;
            GUILayout.EndHorizontal();
        }
        GUILayout.Space(8); Kalin("Ana üs: " + Meydan.Bul[usTaslak].Ad + " (" + usTaslak + ")");
        GUILayout.BeginHorizontal();
        foreach (var u in new[] { "IST", "SAW", "ESB", "ADB", "AYT" }) if (B(u, 66, usTaslak == u)) usTaslak = u;
        if (B("Başka…", 150)) Yap(() => SeciciAc(1));
        GUILayout.EndHorizontal();
        GUILayout.Space(8); Soluk("Başlangıç: $90 Mn nakit ve kiralık 3 uçak (A320neo, 737 MAX 8, A320).");
        GUILayout.EndVertical();
        GUILayout.Space(20);
        GUILayout.BeginVertical();
        Kalin("Logon");
        LogoSecici(logoTaslak, logoDosyaTaslak, (k, d) => { logoTaslak = k; logoDosyaTaslak = d; });
        GUILayout.Space(6);
        OnizlemeCiz(560);
        GUILayout.EndVertical();
        GUILayout.EndHorizontal();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Kur ve başla", ana, GUILayout.Height(52)))
            Yap(() =>
            {
                var t = Taslak();
                usNo = 0; Ucak.hepsi.Clear(); boyaImza = ""; meydanImza = "";
                Sirket.YeniOyun(t.ad, t.kod, t.kuyruk, t.serit, usTaslak, t.logo, t.logoDosya);
                baslangic = false; devamVar = false; panel = 0; plan.nereye = null;
            });
        if (GUILayout.Button("Oyundan çık", dugme)) Application.Quit();
        GUILayout.EndArea();
        GUI.enabled = true;
    }

    void OnizlemeCiz(float en)
    {
        var r = GUILayoutUtility.GetRect(en, en * .4f, GUILayout.Width(en), GUILayout.Height(en * .4f));
        if (onizleme) GUI.DrawTexture(r, onizleme, ScaleMode.ScaleToFit);
    }

    // hazır şekiller + bilgisayardan resim
    void LogoSecici(string kod, string dosya, Action<string, string> sec)
    {
        if (logoDosyalari == null) logoDosyalari = Logo.Dosyalar();
        for (int i = 0; i < Logo.Kodlar.Length; i++)
        {
            if (i % 5 == 0) GUILayout.BeginHorizontal();
            string k = Logo.Kodlar[i];
            var icerik = k == "txt" ? new GUIContent("Harfler") : new GUIContent(Logo.Sekil(k, dosya == "" && kod == k ? "#ffffff" : Koyu), Logo.Adlar[i]);
            if (GUILayout.Button(icerik, dosya == "" && kod == k ? ana : dugme, GUILayout.Width(72), GUILayout.Height(48))) Yap(() => sec(k, ""));
            if (i % 5 == 4 || i == Logo.Kodlar.Length - 1) GUILayout.EndHorizontal();
        }
        Soluk("Kendi logon:");
        GUILayout.BeginHorizontal();
        foreach (var d in logoDosyalari.Take(4))
        {
            var ad = d; var t = Logo.Dosya(d);
            if (t && GUILayout.Button(new GUIContent(t), dosya == d ? ana : dugme, GUILayout.Width(72), GUILayout.Height(56))) Yap(() => sec(kod, ad));
        }
        GUILayout.EndHorizontal();
        if (GUILayout.Button("Bilgisayardan resim seç…", dugme, GUILayout.Height(40)))
            Yap(() =>
            {
                var ad = Logo.BilgisayardanSec();
                if (ad == null) return;
                logoDosyalari = null; sec(kod, ad);
            });
    }

    // ---------- kabin ayarı ----------
    void KabinEkrani(float W, float H)
    {
        var k = kabin; var t = k.t;
        var alanR = new Rect(W / 2 - 500, 30, 1000, 840);
        GUI.Box(alanR, GUIContent.none, kutu); GUI.Box(alanR, GUIContent.none, kutu);
        GUILayout.BeginArea(alanR, kutu);
        GUILayout.BeginHorizontal();
        GUILayout.Label((k.ucak != null ? k.ucak.reg + " · " : "") + t.Ad + " — kabin düzeni", baslik);
        GUILayout.FlexibleSpace();
        if (B("Vazgeç ✕")) Yap(() => kabin = null);
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace(); OnizlemeCiz(560); GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();

        int maxBus = Sirket.EnCokBus(t), maxEko = Sirket.EnCokEko(t, k.bus);
        GUILayout.BeginHorizontal();
        if (B("En çok koltuk")) Yap(() => { k.bus = 0; k.eko = t.Yolcu; });
        if (maxBus > 0 && B("Standart")) Yap(() => { k.bus = Math.Min(maxBus, t.Genis ? 30 : 12); k.eko = Sirket.EnCokEko(t, k.bus); });
        if (B("Ferah")) Yap(() => { k.bus = Math.Min(maxBus, t.Genis ? 30 : 12); k.eko = Sirket.EnCokEko(t, k.bus) * 82 / 100; });
        if (maxBus > 0 && B("Business ağırlıklı")) Yap(() => { k.bus = maxBus * 3 / 4; k.eko = Sirket.EnCokEko(t, k.bus) * 9 / 10; });
        GUILayout.EndHorizontal();
        if (maxBus > 0)
            Adim("Business koltuk", k.bus + " / " + maxBus,
                () => { k.bus = Math.Max(0, k.bus - 4); },
                () => { k.bus = Math.Min(maxBus, k.bus + 4); k.eko = Math.Min(k.eko, Sirket.EnCokEko(t, k.bus)); });
        Adim("Ekonomi koltuk", k.eko + " / " + maxEko, () => k.eko = Math.Max(10, k.eko - 6), () => k.eko = Math.Min(Sirket.EnCokEko(t, k.bus), k.eko + 6));
        double f = Sirket.Ferahlik(t, k.eko, k.bus);
        L($"Toplam <b>{k.eko + k.bus}</b> koltuk · diz mesafesi {(f > .15 ? Y("çok ferah", Iyi) : f > .06 ? Y("ferah", Iyi) : Y("sıkışık düzen", Uyari))} · yolcu tercihine etkisi +%{Sirket.FerahlikPrimi(f) * 100:0}");

        GUILayout.BeginHorizontal();
        GUILayout.Label("Koltuk rengi", yazi, GUILayout.Width(100));
        for (int i = 0; i < KoltukRenkleri.Length; i++)
        {
            var c = KoltukRenkleri[i];
            if (B($"{Y("█", c)} {KoltukAdlari[i]}", 104, k.renk == c)) k.renk = c;
        }
        GUILayout.EndHorizontal();

        var plan = GUILayoutUtility.GetRect(970, 150, GUILayout.Width(970), GUILayout.Height(150));
        KoltukPlani(plan, k);
        GUILayout.FlexibleSpace();
        string dugmeYazi = k.ucak != null ? $"Kabini uygula · {Sirket.Para(Sirket.KabinBedeli(k.ucak, k.eko, k.bus))}"
            : k.teklif.kira ? $"Kirala · {Sirket.Para(k.teklif.fiyat)}/ay (peşin {Sirket.Para(k.teklif.fiyat * 2)})" : $"Satın al · {Sirket.Para(k.teklif.fiyat)}";
        if (GUILayout.Button(dugmeYazi, ana, GUILayout.Height(50)))
            Yap(() =>
            {
                if (k.ucak != null) Sirket.KabinDegistir(k.ucak, k.eko, k.bus, k.renk);
                else if (!Sirket.Al(k.teklif, k.eko, k.bus, k.renk)) return;
                kabin = null;
            });
        GUILayout.EndArea();
    }

    void Kare(float x, float y, float en, float boy, Color c)
    {
        var eski = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(x, y, en, boy), Texture2D.whiteTexture); GUI.color = eski;
    }
    // üstten kabin planı: burun solda
    void KoltukPlani(Rect r, Kabin k)
    {
        var t = k.t;
        Kare(r.x, r.y, r.width, r.height, Yapi.Hex("#dfe4e8"));
        Kare(r.x, r.y, 26, r.height, Yapi.Hex("#8fa4b3"));
        var renk = Yapi.Hex(k.renk);
        int busSira = t.Genis ? 6 : 4, ekoSira = t.Genis ? 9 : t.Yolcu < 60 ? 3 : t.Yolcu < 140 ? 4 : 6;
        int bSutun = Mathf.CeilToInt(k.bus / (float)busSira), eSutun = Mathf.CeilToInt(k.eko / (float)ekoSira);
        float en = r.width - 50;
        float birim = en / Mathf.Max(1, bSutun * 1.6f + eSutun + (bSutun > 0 ? .8f : 0));
        birim = Mathf.Min(birim, 26);
        float x = r.x + 36;
        void Bolum(int adet, int sira, float gen, bool bus)
        {
            int koridor = sira >= 8 ? 2 : 1;
            float h = Mathf.Min(bus ? 26 : 18, (r.height - 12 - koridor * 14) / sira);
            float ilkY = r.y + (r.height - sira * h - koridor * 14) / 2;
            for (int i = 0; i < adet; i++)
            {
                int s = i % sira;
                int bosluk = koridor == 1 ? (s >= (sira + 1) / 2 ? 1 : 0) : (s >= sira * 2 / 3 ? 2 : s >= sira / 3 ? 1 : 0);
                float px = x + (i / sira) * gen, py = ilkY + s * h + bosluk * 14;
                Kare(px + 1, py + 1, gen - 3, h - 2, renk);
                Kare(px + gen - 5, py + 1, 3, h - 2, renk * .65f + new Color(0, 0, 0, .35f));
            }
            x += Mathf.CeilToInt(adet / (float)sira) * gen;
        }
        if (k.bus > 0) { Bolum(k.bus, busSira, birim * 1.6f, true); x += birim * .4f; Kare(x, r.y + 4, 3, r.height - 8, Yapi.Hex("#6b7c89")); x += birim * .4f; }
        Bolum(k.eko, ekoSira, birim, false);
    }

    // ---------- rotalar ----------
    void PlanFiyat()
    {
        if (plan.nereye == null) return;
        var r = Sirket.S.hatlar.FirstOrDefault(x => Sirket.HatKodu(x.a, x.b) == Sirket.HatKodu(plan.nereden, plan.nereye));
        double d = Meydan.Mesafe(plan.nereden, plan.nereye);
        plan.eko = r?.eko ?? Math.Round(Sirket.RefFiyat(d) * 1.05); plan.bus = r?.bus ?? Math.Round(Sirket.RefBus(d));
        plan.oto = r?.oto ?? Sirket.S.otoFiyat;
    }

    static readonly string[] FiyatModlari = { "Elle", "Doluluk %90+", "En yüksek kâr" };
    void FiyatModu(string baslik, int secili, Action<int> sec)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(baslik, yazi, GUILayout.Width(110));
        for (int i = 0; i < 3; i++) { int k = i; if (B(FiyatModlari[i], 0, secili == i)) Yap(() => sec(k)); }
        GUILayout.EndHorizontal();
    }
    const string TutmuyorYazi = "Bu uçak ve sefer sayısıyla %90 doluluk tutmuyor; en kârlı fiyat kullanılıyor. Daha küçük uçak veya daha az sefer dene.";
    void Adim(string ad, string deger, Action eksi, Action arti)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(ad, yazi, GUILayout.Width(140));
        if (B("−", 44)) Yap(eksi);
        GUILayout.Label(deger, kalin, GUILayout.Width(110));
        if (B("+", 44)) Yap(arti);
        GUILayout.EndHorizontal();
    }
    void TahminYaz(Tahmin e, string a, string b)
    {
        L($"Haftalık tahmini kâr: <b>{KarYazi(e.kar)}</b>   gelir {Sirket.Para(e.gelir)} · gider {Sirket.Para(e.gider)}");
        L($"Doluluk %{e.doluluk * 100:0} · haftada {Sirket.Sayi(e.yolcuE + e.yolcuB)} yolcu · pazar payı %{e.pay * 100:0}");
        var rk = Sirket.Rakipler(a, b);
        Soluk("Rakipler: " + (rk.Count == 0 ? "yok" : string.Join(", ", rk.Select(x => x.ad + " " + x.sefer + "/hf"))));
        Soluk($"Piyasa bilet fiyatı: ekonomi ${e.refE:0}, business ${e.refB:0}");
    }
    void Rotalar()
    {
        var S = Sirket.S;
        if (plan.nereden == null || !S.usler.Contains(plan.nereden)) plan.nereden = S.usler[0];
        var hat = Sirket.HatBul(acikHat);
        if (hat != null) { RotaAyrinti(hat); return; }
        if (yeniRota) { RotaPlanla(); return; }

        if (GUILayout.Button("+  Yeni rota", ana, GUILayout.Height(46))) Yap(() => { yeniRota = true; plan.nereye = null; });
        GUILayout.Space(6);
        if (S.hatlar.Count > 0)
        {
            int ortak = S.hatlar.All(x => x.oto == S.hatlar[0].oto) ? S.hatlar[0].oto : -1;
            FiyatModu("Tüm rotalar", ortak, k => { S.otoFiyat = k; foreach (var x in S.hatlar) { x.oto = k; Sirket.OtoFiyat(x); } Sirket.Kaydet(); });
            GUILayout.Space(6);
        }
        foreach (var r in S.hatlar)
        {
            var h = r; var ucaklar = Sirket.Ucaklar(r).ToList();
            string alt = ucaklar.Count == 0 ? "uçak yok" : !r.veriVar ? $"{ucaklar.Sum(p => p.sefer)} sefer/hf · ilk hafta" : $"{ucaklar.Sum(p => p.sefer)} sefer/hf · doluluk %{Math.Min(1, r.sonLf) * 100:0}";
            if (Satir($"{Meydan.Bul[r.a].Ad} – {Meydan.Bul[r.b].Ad}", alt, r.veriVar ? KarYazi(r.sonKar) : "")) Yap(() => acikHat = h.id);
        }
        if (S.hatlar.Count == 0) Soluk("Henüz rotan yok. “Yeni rota” ile ilk seferini aç.");
    }

    void RotaPlanla()
    {
        var S = Sirket.S;
        if (Geri("Rotalar")) Yap(() => yeniRota = false);
        if (S.usler.Count > 1)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Kalkış", yazi, GUILayout.Width(70));
            foreach (var u in S.usler) if (B(u, 64, plan.nereden == u)) { var k = u; Yap(() => { plan.nereden = k; plan.nereye = null; }); }
            GUILayout.EndHorizontal();
        }
        if (B(plan.nereye == null ? "Varış havalimanı seç…" : Meydan.Bul[plan.nereden].Ad + " → " + Meydan.Bul[plan.nereye].Ad + "   (değiştir)", 0, plan.nereye == null)) Yap(() => SeciciAc(0));
        if (plan.nereye == null) return;
        double d = Meydan.Mesafe(plan.nereden, plan.nereye);
        Soluk($"{Sirket.Sayi(d)} km");
        var bos = S.filo.Where(p => p.rota == 0 && p.durum != "mx").ToList();
        var uygun = bos.Where(p => p.T.Menzil >= d).ToList();
        if (uygun.Count == 0)
        {
            L(Y(bos.Count == 0 ? "Boşta uçağın yok." : "Boştaki uçakların menzili yetmiyor.", Uyari));
            if (B("Uçak al")) Yap(() => panel = 2);
            return;
        }
        if (!uygun.Any(p => p.id == plan.ucak) && Event.current.type == EventType.Layout) { plan.ucak = uygun[0].id; plan.sefer = 0; }
        Kalin("Uçak");
        foreach (var p in uygun)
            if (B($"{p.T.Ad} · {(p.T.Kargo ? p.T.Yuk.ToString("0.#", Meydan.Tr) + " ton yük" : (Sirket.EkoKoltuk(p) + p.bus) + " koltuk")} · {p.reg}", 0, plan.ucak == p.id)) { var k = p.id; Yap(() => { plan.ucak = k; plan.sefer = 0; }); }
        var secili = uygun.FirstOrDefault(p => p.id == plan.ucak);
        if (secili == null) return;
        int max = Sirket.AzamiSefer(d, secili.T);
        if (plan.sefer <= 0) plan.sefer = max * 3 / 4;
        plan.sefer = Mathf.Clamp(plan.sefer, 1, Mathf.Max(1, max));
        GUILayout.Space(6);
        Adim("Haftalık sefer", plan.sefer + " / " + max, () => plan.sefer = Math.Max(1, plan.sefer - 1), () => plan.sefer = Math.Min(max, plan.sefer + 1));
        double ae = Math.Max(5, Math.Round(Sirket.RefFiyat(d) * .05)), ab = ae * 3;
        if (secili.T.Kargo) Soluk("Kargo uçağında bilet yok; gelir ton-kilometre tarifesinden gelir.");
        else
        {
            FiyatModu("Fiyat", plan.oto, k => { plan.oto = k; Sirket.S.otoFiyat = k; });
            if (plan.oto == 0)
            {
                Adim("Ekonomi bilet", "$" + plan.eko, () => plan.eko = Math.Max(10, plan.eko - ae), () => plan.eko += ae);
                Adim("Business bilet", "$" + plan.bus, () => plan.bus = Math.Max(20, plan.bus - ab), () => plan.bus += ab);
            }
            else
            {
                if (Event.current.type == EventType.Layout)
                    plan.tutar = Sirket.Kayitsiz(() => Sirket.FiyatBul(plan.nereden, plan.nereye, new List<(Plane, int)> { (secili, plan.sefer) }, plan.oto, ref plan.eko, ref plan.bus));
                L($"Otomatik fiyat: ekonomi <b>${plan.eko}</b> · business <b>${plan.bus}</b>");
                if (!plan.tutar) Soluk(TutmuyorYazi);
            }
        }
        TahminYaz(Sirket.Hesapla(plan.nereden, plan.nereye, plan.eko, plan.bus, new List<(Plane, int)> { (secili, plan.sefer) }), plan.nereden, plan.nereye);
        double ac = S.hatlar.Any(x => Sirket.HatKodu(x.a, x.b) == Sirket.HatKodu(plan.nereden, plan.nereye)) ? 0 : Sirket.AcilisBedeli(plan.nereden, plan.nereye);
        GUILayout.Space(6);
        if (GUILayout.Button("Seferi başlat" + (ac > 0 ? " · " + Sirket.Para(ac) : ""), ana, GUILayout.Height(46)))
            Yap(() =>
            {
                string nereye = plan.nereye;
                if (!Sirket.RotaAc(plan.nereden, nereye, secili, plan.sefer, plan.eko, plan.bus)) return;
                var yeni = Sirket.S.hatlar.FirstOrDefault(x => Sirket.HatKodu(x.a, x.b) == Sirket.HatKodu(plan.nereden, nereye));
                if (yeni != null) { yeni.oto = plan.oto; Sirket.OtoFiyat(yeni); Sirket.Kaydet(); }
                plan.nereye = null; plan.ucak = 0; yeniRota = false;
            });
    }

    void RotaAyrinti(Hat hat)
    {
        var S = Sirket.S;
        if (Geri("Rotalar")) Yap(() => acikHat = 0);
        Kalin($"{Meydan.Bul[hat.a].Ad} – {Meydan.Bul[hat.b].Ad}");
        double d = Meydan.Mesafe(hat.a, hat.b), ae = Math.Max(5, Math.Round(Sirket.RefFiyat(d) * .05)), ab = ae * 3;
        GUILayout.BeginVertical(kart);
        TahminYaz(Sirket.Hesapla(hat, true), hat.a, hat.b);
        GUILayout.EndVertical();
        FiyatModu("Fiyat", hat.oto, k => { hat.oto = k; Sirket.OtoFiyat(hat); Sirket.Kaydet(); });
        if (hat.oto == 0)
        {
            Adim("Ekonomi bilet", "$" + hat.eko, () => hat.eko = Math.Max(10, hat.eko - ae), () => hat.eko += ae);
            Adim("Business bilet", "$" + hat.bus, () => hat.bus = Math.Max(20, hat.bus - ab), () => hat.bus += ab);
        }
        else
        {
            if (Event.current.type == EventType.Layout) plan.tutar = Sirket.OtoFiyat(hat);
            L($"Otomatik fiyat: ekonomi <b>${hat.eko}</b> · business <b>${hat.bus}</b>");
            Soluk(plan.tutar ? "Her gün mevsime, rakibe ve uçaklara göre yeniden ayarlanır." : TutmuyorYazi);
        }
        GUILayout.Space(8); Kalin("Bu rotadaki uçaklar");
        foreach (var p in Sirket.Ucaklar(hat).ToList())
        {
            var u = p; int max = Sirket.AzamiSefer(d, p.T);
            GUILayout.BeginVertical(kart);
            L($"{p.T.Ad} · {p.reg}");
            Adim("Haftalık sefer", p.sefer + " / " + max, () => u.sefer = Math.Max(1, u.sefer - 1), () => u.sefer = Math.Min(max, u.sefer + 1));
            if (B("Rotadan çıkar")) Yap(() => Sirket.RotadanCikar(u));
            GUILayout.EndVertical();
        }
        foreach (var p in S.filo.Where(p => p.rota == 0 && p.durum != "mx" && p.T.Menzil >= d).Take(3))
        {
            var u = p;
            if (B($"+ Uçak ekle: {p.T.Ad} · {p.reg}")) Yap(() => Sirket.RotaAc(hat.a, hat.b, u, Math.Min(7, Sirket.AzamiSefer(d, u.T)), hat.eko, hat.bus));
        }
        GUILayout.Space(8);
        if (B("Rotayı kapat")) Yap(() => Sor("Rotayı kapat", hat.a + " – " + hat.b + " rotası kapatılsın mı? Uçaklar boşa çıkar.", () => { Sirket.RotaKapat(hat); acikHat = 0; }));
    }

    // ---------- filo ----------
    string DurumKisa(Plane p)
    {
        var r = Sirket.HatBul(p.rota); int gun = p.biter - Sirket.S.gun;
        if (p.durum == "mx") return Y($"{p.isAdi} · {gun} gün", Uyari);
        if (p.durum == "tes") return Y($"teslimata {gun} gün", Vurgu);
        return r == null ? Y("boşta", Uyari) : Y(r.a + " – " + r.b, Iyi);
    }
    void Filo()
    {
        var S = Sirket.S;
        var secili = S.filo.FirstOrDefault(p => p.id == acikUcak);
        if (secili != null) { UcakAyrinti(secili); return; }
        if (GUILayout.Button("+  Uçak al veya kirala", ana, GUILayout.Height(46))) Yap(() => panel = 2);
        GUILayout.Space(6);
        foreach (var p in S.filo)
        {
            var u = p;
            if (Satir(p.T.Ad, p.reg + " · " + DurumKisa(p), p.saglik < 62 ? Y("%" + p.saglik.ToString("0"), Kotu) : "%" + p.saglik.ToString("0"))) Yap(() => acikUcak = u.id);
        }
    }
    void UcakAyrinti(Plane p)
    {
        var S = Sirket.S;
        if (Geri("Filo")) Yap(() => acikUcak = 0);
        Kalin(p.T.Ad + " · " + p.reg);
        L(DurumKisa(p));
        GUILayout.BeginVertical(kart);
        L((p.T.Kargo ? $"Yük kapasitesi: {p.T.Yuk:0.#} ton" : $"Koltuk: {Sirket.EkoKoltuk(p)} ekonomi + {p.bus} business") + $"\nMenzil: {Sirket.Sayi(p.T.Menzil)} km · yaş {p.yas:0}\n" + (p.kira ? "Kira: " + Sirket.Para(p.aylik) + " / ay" : "Değeri: " + Sirket.Para(p.deger)));
        Soluk($"Teknik durum %{p.saglik:0} · A-bakım {p.saatA:0}/{Sirket.AINT} sa · C-bakım {Sirket.Sayi(p.saatC)}/{Sirket.Sayi(Sirket.CINT)} sa");
        GUILayout.EndVertical();
        if (B("Bakıma al", 0, false, p.durum == "ok" && p.saglik < 95)) Yap(() => { Sirket.Bakima(p); Sirket.Kaydet(); });
        if (!p.T.Kargo && B("Kabini düzenle (koltuk sayısı ve rengi)", 0, false, p.durum == "ok")) Yap(() => KabinAc(null, p));
        GUILayout.Space(8); Kalin("Geliştirmeler");
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            if (Sirket.UpVar(p, i)) L(Y("✓ " + Sirket.UpAdi[i], Iyi));
            else if (B($"{Sirket.UpAdi[i]} · {Sirket.Para(Sirket.UpBedel(p, i))}", 0, false, p.durum == "ok"))
                Yap(() => Sor(Sirket.UpAdi[k], p.reg + " uçağına takılsın mı? Maliyet " + Sirket.Para(Sirket.UpBedel(p, k)) + ", 5 gün hangarda kalır.", () => Sirket.Gelistir(p, k)));
        }
        GUILayout.Space(8);
        if (B(p.kira ? "Kiralayana iade et" : "Uçağı sat"))
            Yap(() => Sor(p.kira ? "Uçağı iade et" : "Uçağı sat", p.kira ? $"{p.reg} iade edilsin mi? Erken iade cezası {Sirket.Para(p.aylik * 3)}." : $"{p.reg} satılsın mı? Teklif {Sirket.Para(Sirket.ElCikarmaDegeri(p))}.", () => { Sirket.ElCikar(p); acikUcak = 0; }));
    }

    // ---------- üs ----------
    void UsEkrani()
    {
        var S = Sirket.S; string us = Us;
        GUILayout.BeginHorizontal();
        for (int i = 0; i < S.usler.Count; i++) { int k = i; if (B(S.usler[i], 66, usNo % S.usler.Count == i)) Yap(() => { usNo = k; kirli = true; }); }
        if (B("+ Yeni üs aç…")) Yap(() => SeciciAc(2));
        GUILayout.EndHorizontal();
        L($"<b>{Meydan.Bul[us].Ad}</b> · kapı {Sirket.Kapi(us)} · bağlı uçak {Sirket.Bagli(us)}" + (Sirket.KapiYetersiz(us) ? Y("  kapı yetersiz!", Kotu) : ""));
        var seviye = Sirket.Seviye(us);
        for (int i = 0; i < Tesis.Hepsi.Length; i++)
        {
            var t = Tesis.Hepsi[i]; int k = i, lv = seviye[i];
            var b = S.insaatlar.FirstOrDefault(x => x.us == us && x.tesis == i);
            GUILayout.BeginHorizontal(kart);
            GUILayout.BeginVertical();
            Kalin(t.Ad + "  " + (lv > 0 ? Y(t.Azami > 1 ? $"seviye {lv}/{t.Azami}" : "var", Iyi) : ""));
            Soluk(t.Aciklama);
            if (b != null) L(Y($"İnşaat sürüyor: %{100 * (S.gun - b.bas) / Math.Max(1, b.bit - b.bas)} · {b.bit - S.gun} gün kaldı", Uyari));
            GUILayout.EndVertical();
            if (b != null) { if (B("3D'de izle", 120)) Yap(() => { panel = -1; kirli = true; Gorunum(3); }); }
            else if (lv < t.Azami) { if (B($"İnşa et\n{Sirket.Para(t.Fiyat[lv])} · {t.Gun[lv]} gün", 150)) Yap(() => Sirket.Insa(us, k)); }
            GUILayout.EndHorizontal();
        }
    }

    // ---------- finans ----------
    void Finans()
    {
        var S = Sirket.S;
        double varlik = S.filo.Where(p => !p.kira).Sum(p => p.deger);
        L($"Nakit <b>{Sirket.Para(S.nakit)}</b>   Borç <b>{Sirket.Para(S.borc)}</b> (yıllık %8,5)   Şirket değeri <b>{Sirket.Para(S.nakit - S.borc + varlik)}</b>");
        Soluk($"Kredi limiti {Sirket.Para(Sirket.KrediLimiti())} · jet yakıtı ${Sirket.YakitFiyati * 1000:0}/ton · dakiklik %{S.dakiklik * 100:0}");
        GUILayout.BeginHorizontal();
        if (B("$10 Mn kredi çek")) Yap(Sirket.Kredi);
        if (B("$10 Mn öde", 0, false, S.borc > 0)) Yap(Sirket.Odeme);
        GUILayout.EndHorizontal();
        if (B("Rakipler ve pazar payı  ▸")) Yap(() => panel = 6);
        var h = S.haftalar.LastOrDefault();
        if (h == null) { Soluk("İlk haftalık rapor 7 günde gelir."); return; }
        GUILayout.Space(8); Kalin($"Son hafta: gelir {Sirket.Para(h.gelir)} · gider {Sirket.Para(h.gider)} · {KarYazi(h.kar)}");
        GUILayout.Space(8); Kalin("Haftalık kâr geçmişi");
        var son = S.haftalar.Skip(Math.Max(0, S.haftalar.Count - 14)).ToList();
        double en = Math.Max(1, son.Max(x => Math.Abs(x.kar)));
        foreach (var x in son)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Sirket.Tarih(x.gun).ToString("d MMM", Meydan.Tr), soluk, GUILayout.Width(70));
            var r = GUILayoutUtility.GetRect(200, 16, GUILayout.Width(200));
            var eski = GUI.color; GUI.color = Yapi.Hex(x.kar >= 0 ? Iyi : Kotu);
            GUI.DrawTexture(new Rect(r.x, r.y + 3, (float)(r.width * Math.Abs(x.kar) / en), 12), Texture2D.whiteTexture);
            GUI.color = eski;
            GUILayout.Label(KarYazi(x.kar), soluk, GUILayout.Width(110));
            GUILayout.EndHorizontal();
        }
    }

    // ---------- rakipler ----------
    void RakipEkrani()
    {
        var S = Sirket.S;
        Kalin("Rotalarımdaki rekabet");
        if (S.hatlar.Count == 0) Soluk("Henüz rotan yok.");
        foreach (var r in S.hatlar)
        {
            GUILayout.BeginVertical(kart);
            var rk = Sirket.Rakipler(r.a, r.b);
            Kalin($"{r.a} – {r.b} · bizim {Sirket.Ucaklar(r).Sum(p => p.sefer)} sefer/hf · pazar payı %{Sirket.Hesapla(r, true).pay * 100:0}");
            Soluk(rk.Count == 0 ? "Rakip yok" : string.Join("   ", rk.Select(x => x.ad + " " + x.sefer + "/hf")) + $"   · fiyat endeksi {Sirket.Rek(r.a, r.b).fiyat * 100:0}");
            GUILayout.EndVertical();
        }
        GUILayout.Space(8); Kalin("Dünyadaki büyük havayolları (yaklaşık)");
        foreach (var x in Rakip.Hepsi.OrderByDescending(x => x.Yolcu).Take(15))
            L($"{x.Ad} — {x.Filo} uçak · yılda {x.Yolcu} Mn yolcu");
        Soluk($"<b>{S.ad}</b> — {S.filo.Count} uçak");
    }

    void Haberler()
    {
        foreach (var h in Sirket.S.haberler)
            L(Y(Sirket.Tarih(h.gun).ToString("d MMM", Meydan.Tr), Soluk_) + "  " + (h.kotu ? Y(h.metin, Kotu) : h.metin));
    }

    // ---------- ayarlar ----------
    bool ayarDolu;
    void Ayarlar()
    {
        var S = Sirket.S;
        if (!ayarDolu) { adTaslak = S.ad; kodTaslak = S.kod; ayarDolu = true; }
        Kalin("Havayolu adı"); adTaslak = GUILayout.TextField(adTaslak, 26, alan);
        Kalin("Kod"); kodTaslak = GUILayout.TextField(kodTaslak, 2, alan, GUILayout.Width(90)).ToUpperInvariant();
        if (B("Adı ve kodu uçaklara yaz", 260))
            Yap(() => { if (!string.IsNullOrWhiteSpace(adTaslak)) S.ad = adTaslak.Trim(); if (!string.IsNullOrWhiteSpace(kodTaslak)) S.kod = kodTaslak.Trim(); Sirket.Kaydet(); Sirket.Yenile(); });
        Kalin("Kaplama");
        for (int satir = 0; satir < 2; satir++)
        {
            GUILayout.BeginHorizontal();
            for (int i = satir * 3; i < satir * 3 + 3; i++)
                if (B(Renkler[i, 0], 122, S.kuyruk == Renkler[i, 1])) { int k = i; Yap(() => { S.kuyruk = Renkler[k, 1]; S.serit = Renkler[k, 2]; Sirket.Kaydet(); Sirket.Yenile(); }); }
            GUILayout.EndHorizontal();
        }
        Kalin("Logo");
        OnizlemeCiz(370);
        LogoSecici(S.logo, S.logoDosya, (k, d) => { S.logo = k; S.logoDosya = d; Sirket.Kaydet(); Sirket.Yenile(); });
        Kalin("Konuşmalar");
        GUILayout.BeginHorizontal();
        if (B("Sesli", 110, Seslendirme.Acik)) Seslendirme.Acik = true;
        if (B("Kapalı", 110, !Seslendirme.Acik)) { Seslendirme.Acik = false; Seslendirme.Sustur(); }
        GUILayout.EndHorizontal();
        if (Seslendirme.Yok) Soluk("Bu bilgisayarda Türkçe Windows sesi bulunamadı.");
        Kalin("Ses");
        GUILayout.BeginHorizontal();
        for (int i = 0; i < 4; i++) if (B(Ses.SeviyeAdi[i], 90, Ses.Seviye == i)) { int k = i; Yap(() => { Ses.Seviye = k; Ses.Cal(Ses.Bildirim); }); }
        GUILayout.EndHorizontal();
        Kalin("Hizmet seviyesi");
        GUILayout.BeginHorizontal();
        for (int i = 0; i < 3; i++) if (B(Sirket.ServisAdi[i], 122, S.servis == i)) { int k = i; Yap(() => S.servis = k); }
        GUILayout.EndHorizontal();
        Kalin("Acil durum / olay sıklığı");
        GUILayout.BeginHorizontal();
        string[] olay = { "Kapalı", "Seyrek", "Sık" };
        for (int i = 0; i < 3; i++) if (B(olay[i], 122, S.olaySik == i)) { int k = i; Yap(() => S.olaySik = k); }
        GUILayout.EndHorizontal();
        if (B(S.otoBakim ? "Otomatik bakım: AÇIK" : "Otomatik bakım: KAPALI", 260)) Yap(() => S.otoBakim = !S.otoBakim);
        GUILayout.Space(10);
        if (B("Kaydet ve ana ekrana dön", 260)) Yap(() => { Sirket.Kaydet(); devamVar = true; baslangic = true; panel = -1; ayarDolu = false; });
        if (B("Kaydet ve oyundan çık", 260)) { Sirket.Kaydet(); Application.Quit(); }
        Soluk("Oyun her hafta ve çıkışta kendiliğinden kaydedilir.\nSol tuş: döndür · sağ tuş / WASD: gez · tekerlek: yakınlaş · F11: tam ekran");
    }

    // ---------- havalimanı seçici ----------
    void SeciciAc(int amac) { secici = true; seciciAmac = amac; ara = ""; bolge = ""; seciciImza = null; seciciKay = Vector2.zero; siralama = 0; }
    readonly Dictionary<string, string> tahminler = new Dictionary<string, string>();
    // rota açmadan: planlayıcının seçeceği uçakla (yoksa örnek bir uçakla) haftalık doluluk ve kâr
    Plane TahminUcagi(double d)
    {
        return Sirket.S.filo.FirstOrDefault(p => p.rota == 0 && p.durum != "mx" && p.T.Menzil >= d)
            ?? new Plane { tip = Tip.Bul["A20N"].Menzil >= d ? "A20N" : "B789", reg = "örnek" };
    }
    string DolulukTahmini(string a, string b)
    {
        string yazisi;
        if (tahminler.TryGetValue(b, out yazisi)) return yazisi;
        double d = Meydan.Mesafe(a, b); var u = TahminUcagi(d);
        int sefer = Math.Max(1, Sirket.AzamiSefer(d, u.T) * 3 / 4);
        if (u.T.Menzil < d) yazisi = "menzil yetmiyor";
        else
        {
            var e = Sirket.Kayitsiz(() =>
            {
                var r = Sirket.S.hatlar.FirstOrDefault(x => Sirket.HatKodu(x.a, x.b) == Sirket.HatKodu(a, b));
                double eko = r?.eko ?? Math.Round(Sirket.RefFiyat(d) * 1.05), bus = r?.bus ?? Math.Round(Sirket.RefBus(d));
                var l = new List<(Plane, int)> { (u, sefer) };
                Sirket.FiyatBul(a, b, l, r?.oto ?? Sirket.S.otoFiyat, ref eko, ref bus);
                return Sirket.Hesapla(a, b, eko, bus, l);
            });
            string renk = e.doluluk >= .8 ? "#1b8a4b" : e.doluluk >= .55 ? "#b7791f" : "#c0362c";
            yazisi = $"<color={renk}><b>%{e.doluluk * 100:0}</b></color>  {KarYazi(e.kar)}";
        }
        return tahminler[b] = yazisi;
    }

    void Secici(float W, float H)
    {
        string nereden = seciciAmac == 0 ? plan.nereden : null;
        string imza = ara + "|" + bolge + "|" + siralama + "|" + nereden;
        if (imza != seciciImza && Event.current.type == EventType.Layout)
        {
            seciciImza = imza; seciciKay = Vector2.zero; tahminler.Clear();
            var q = Meydan.Sade(ara.Trim());
            var l = Meydan.Hepsi.Where(m => (bolge == "" || m.Bolge == bolge) && (q == "" || m.Ara.Contains(q)) && m.Kod != nereden && (seciciAmac != 2 || m.Boyut >= 3 && !Sirket.S.usler.Contains(m.Kod)));
            l = siralama == 1 && nereden != null ? l.OrderBy(m => Meydan.Mesafe(nereden, m.Kod)) : siralama == 2 ? l.OrderBy(m => m.Ad, StringComparer.Create(Meydan.Tr, false)) : l.OrderByDescending(m => m.Nufus * (1 + m.Turizm * 2) + m.Boyut * 3);
            seciciListe = l.ToList();
            if (q.Length == 3) seciciListe = seciciListe.OrderByDescending(m => m.Kod.ToLowerInvariant() == q).ToList();
        }
        if (seciciListe == null) return;
        var alanR = new Rect(W / 2 - 360, 60, 720, 780);
        uiAlanlari.Add(alanR);
        GUI.Box(alanR, GUIContent.none, kutu); GUI.Box(alanR, GUIContent.none, kutu);
        GUILayout.BeginArea(alanR, kutu);
        GUILayout.BeginHorizontal();
        GUILayout.Label(seciciAmac == 0 ? "Varış havalimanı" : "Havalimanı seç", baslik);
        GUILayout.FlexibleSpace();
        if (B("Kapat ✕")) Yap(() => secici = false);
        GUILayout.EndHorizontal();
        Soluk(nereden == null ? "Şehir, ülke kodu veya havalimanı kodu yaz" : "Şehir veya kod yaz · sağda tahmini doluluk ve haftalık kâr (boştaki uçağınla, yoksa A320neo / 787-9 ile)");
        GUI.SetNextControlName("ara");
        ara = GUILayout.TextField(ara, 30, alan);
        GUILayout.BeginHorizontal();
        string[,] bl = { { "", "Tümü" }, { "TR", "Türkiye" }, { "EU", "Avrupa" }, { "ME", "Orta Doğu" }, { "AS", "Asya" }, { "AF", "Afrika" }, { "NA", "K. Amerika" }, { "SA", "G. Amerika" }, { "OC", "Okyanusya" } };
        for (int i = 0; i < 9; i++) { if (i == 5) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); } string k = bl[i, 0]; if (B(bl[i, 1], 132, bolge == k)) Yap(() => bolge = k); }
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        string[] sr = { "En büyük", "En yakın", "A’dan Z’ye" };
        for (int i = 0; i < 3; i++) { int k = i; if (i != 1 || nereden != null) if (B(sr[i], 120, siralama == i)) Yap(() => siralama = k); }
        GUILayout.FlexibleSpace(); Soluk(seciciListe.Count + " havalimanı");
        GUILayout.EndHorizontal();
        GUILayout.EndArea();

        // yalnızca görünen satırlar çizilir
        const float sy = 40;
        var gorunum = new Rect(alanR.x + 14, alanR.y + 244, alanR.width - 28, alanR.height - 260);
        seciciKay = GUI.BeginScrollView(gorunum, seciciKay, new Rect(0, 0, gorunum.width - 22, seciciListe.Count * sy));
        int ilk = Mathf.Max(0, (int)(seciciKay.y / sy));
        for (int i = ilk; i < Mathf.Min(seciciListe.Count, ilk + (int)(gorunum.height / sy) + 2); i++)
        {
            var m = seciciListe[i];
            string sag = m.Ulke + (nereden != null ? "  ·  " + Sirket.Sayi(Meydan.Mesafe(nereden, m.Kod)) + " km" : "") + (seciciAmac == 2 ? "  ·  " + Sirket.Para(Sirket.UsBedeli(m.Kod)) : "");
            if (GUI.Button(new Rect(0, i * sy, gorunum.width - 24, sy - 4), GUIContent.none, dugme))
            {
                var kod = m.Kod;
                Yap(() =>
                {
                    secici = false;
                    if (seciciAmac == 0) { plan.nereye = kod; plan.ucak = 0; plan.sefer = 0; PlanFiyat(); }
                    else if (seciciAmac == 1) usTaslak = kod;
                    else Sirket.UsAc(kod);
                });
            }
            GUI.Label(new Rect(12, i * sy + 7, 60, 26), "<b>" + m.Kod + "</b>", yazi);
            GUI.Label(new Rect(80, i * sy + 7, nereden != null ? 230 : 360, 26), m.Ad, yazi);
            GUI.Label(new Rect(nereden != null ? 315 : 450, i * sy + 8, nereden != null ? 185 : 220, 26), sag, soluk);
            if (nereden != null) GUI.Label(new Rect(505, i * sy + 7, 160, 26), DolulukTahmini(nereden, m.Kod), yazi);
        }
        GUI.EndScrollView();
    }

    void OnayEkrani(float W, float H)
    {
        GUILayout.BeginArea(new Rect(W / 2 - 260, 300, 520, 240), kutu);
        GUILayout.Label(onayBaslik, baslik); L(onayMetin); GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        if (B("Vazgeç", 200)) Yap(() => onay = null);
        if (B("Onayla", 0, true)) { var a = onay; Yap(() => { onay = null; a(); }); }
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    void Iflas(float W, float H)
    {
        GUILayout.BeginArea(new Rect(W / 2 - 260, 300, 520, 220), kutu);
        GUILayout.Label("İflas", orta);
        L($"{Sirket.S.ad} kredi limitini aştı. {Sirket.S.gun} gün ayakta kaldın.");
        if (GUILayout.Button("Yeniden başla", ana, GUILayout.Height(44))) Yap(() => { devamVar = false; baslangic = true; panel = -1; });
        GUILayout.EndArea();
    }
}
