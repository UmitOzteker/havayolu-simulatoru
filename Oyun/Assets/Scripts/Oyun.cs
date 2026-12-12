using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Sahneyi kurar; zaman, kamera, gün-gece ve 3D ile şirketi eşler.
public partial class Oyun : MonoBehaviour
{
    const float GunSuresi = 20f;
    Camera cam;
    Light gunes;
    Transform ucakKok, meydanKok, hangarKok;
    float yaw = 20, pitch = 24, uzaklik = 210, saat = 13f, gunSayac, hiz = 1;
    Vector3 odak = new Vector3(0, 4, 14);
    Ucak takip;
    int usNo;
    string meydanImza = "", boyaImza = "", hangarImza = "";
    bool kirli, test, suruklemeUi;

    [RuntimeInitializeOnLoadMethod]
    static void Basla() { new GameObject("Oyun").AddComponent<Oyun>(); }

    string Us => Sirket.S == null ? "IST" : Sirket.S.usler[usNo % Sirket.S.usler.Count];

    void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 900;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowCascades = 4;
        QualitySettings.antiAliasing = 4;

        test = Environment.GetCommandLineArgs().Contains("-cekim");
        Meydan.Yukle();
        OzelTip.Yukle();
        Sirket.KayitYolu = Path.GetFullPath(Path.Combine(Application.dataPath, "../..", test ? "kayit-test.json" : "kayit.json"));
        Logo.Klasor = Path.GetFullPath(Path.Combine(Application.dataPath, "../..", "logolar"));
        Sirket.Bildir = Duyur;
        Sirket.Degisti += () => kirli = true;

        cam = new GameObject("Kamera").AddComponent<Camera>();
        cam.gameObject.tag = "MainCamera";
        cam.gameObject.AddComponent<AudioListener>();
        cam.fieldOfView = 42; cam.farClipPlane = 3500; cam.nearClipPlane = 1f; cam.allowMSAA = true;

        gunes = new GameObject("Gunes").AddComponent<Light>();
        gunes.type = LightType.Directional; gunes.shadows = LightShadows.Soft; gunes.shadowStrength = .75f;
        RenderSettings.sun = gunes;
        RenderSettings.skybox = new Material(Resources.Load<Material>("Gok"));
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 600; RenderSettings.fogEndDistance = 2600;

        Ses.Kur(cam.gameObject); Seslendirme.Kur(cam.gameObject);
        Ucak.kuleElle = !test && PlayerPrefs.GetInt("kuleElle", 1) == 1;
        Ucak.yerElle = !test && PlayerPrefs.GetInt("yerElle", 1) == 1;
        devamVar = !test && Sirket.Yukle();
        if (!devamVar) Sirket.S = null;
        Esle();
        if (test) StartCoroutine(Cekim());
    }

    // 3D sahneyi şirketin durumuna göre günceller.
    void Esle()
    {
        kirli = false;
        var S = Sirket.S;
        string us = Us;
        var seviye = S == null ? new int[Tesis.Hepsi.Length] : Sirket.Seviye(us);
        var insaat = S == null ? new List<Insaat>() : S.insaatlar.Where(x => x.us == us).ToList();
        Havalimani.SponsorAdlari = S == null ? new List<string>() : S.sponsorlar.Select(x => x.ad).ToList();
        string imza = us + string.Join(",", seviye) + string.Join(",", Havalimani.SponsorAdlari) + "|" + string.Join(",", insaat.Select(x => x.tesis + ":" + (S.gun - x.bas) * 10 / Mathf.Max(1, x.bit - x.bas)));
        if (imza != meydanImza)
        {
            meydanImza = imza;
            if (meydanKok) Destroy(meydanKok.gameObject);
            meydanKok = new GameObject("Havalimani").transform;
            Havalimani.Kur(meydanKok, Meydan.Bul[us].Ad, seviye, insaat);
        }

        var marka = S ?? Taslak();
        string boya = (S == null ? "vitrin" : us) + marka.ad + marka.kod + marka.kuyruk + marka.serit + marka.logo + marka.logoDosya;
        if (boya != boyaImza || !ucakKok)
        {
            boyaImza = boya;
            if (ucakKok) Destroy(ucakKok.gameObject);
            if (hangarKok) Destroy(hangarKok.gameObject);
            hangarKok = null;
            TrafikTemizle();
            Ucak.hepsi.Clear(); System.Array.Clear(Ucak.pistte, 0, Ucak.pistte.Length); takip = null;
            ucakKok = new GameObject("Ucaklar").transform;
        }
        OzelSahneKur(marka);
        if (S == null) { Vitrin(marka); return; }

        // kapıda gösterilecek uçaklar: bu üsse bağlı hatlardakiler, sonra boştakiler
        bool Burada(Plane p) { var r = Sirket.HatBul(p.rota); return r != null ? (r.a == us || r.b == us) : usNo % S.usler.Count == 0; }
        var liste = S.filo.Where(p => p.durum == "ok" && Burada(p)).OrderBy(p => p.rota == 0 ? 1 : 0).Take(Havalimani.ToplamKapi).ToList();

        foreach (var u in Ucak.hepsi.Where(x => x.yabanci == null && !x.ozel).ToList())
            if (!liste.Any(p => p.id == u.id && p.rota == u.rota)) { Ucak.hepsi.Remove(u); if (takip == u) takip = null; Destroy(u.transform.parent.gameObject); }

        var dolu = new HashSet<int>(Ucak.hepsi.Where(u => u.yabanci == null && !u.ozel).Select(u => u.kapi));
        int yeni = 0;
        foreach (var p in liste)
        {
            if (Ucak.hepsi.Any(u => u.id == p.id && u.yabanci == null && !u.ozel)) continue;
            int kapi = Enumerable.Range(0, Havalimani.ToplamKapi).First(i => !dolu.Contains(i)); dolu.Add(kapi);
            TrafikKapiBosalt(kapi);
            var u = Ucak.Olustur(ucakKok, p.T, kapi, S, p.reg);
            u.id = p.id; u.rota = p.rota; u.ucusNo = Sirket.SeferNo(p);
            var r = Sirket.HatBul(p.rota);
            if (r == null) { u.sehir = "—"; u.BostaBaslat(); }
            else
            {
                u.sehir = Meydan.Bul[r.a == us ? r.b : r.a].Ad;
                if (yeni % 3 == 2) u.UzaktaBaslat(5 + yeni * 6); else u.KapidaBaslat(3 + yeni * 8);
            }
            yeni++;
        }

        // bakımdaki bir uçak hangarda durur
        var bakim = usNo % S.usler.Count == 0 ? S.filo.Where(p => p.durum == "mx").Take(1).ToList() : new List<Plane>();
        string hi = string.Join(",", bakim.Select(p => p.id));
        if (hi != hangarImza || !hangarKok)
        {
            hangarImza = hi;
            if (hangarKok) Destroy(hangarKok.gameObject);
            hangarKok = new GameObject("Hangar").transform;
            foreach (var p in bakim)
            {
                var u = Ucak.Olustur(hangarKok, p.T, 0, S, p.reg);
                Ucak.hepsi.Remove(u);
                u.transform.localScale = Vector3.one * Mathf.Min(1, 50f / p.T.Kanat);
                u.transform.position = new Vector3(318, 0, 117);
                u.enabled = false;
            }
        }
    }

    // başlangıç ekranının arkasında örnek uçaklar
    void Vitrin(Durumu marka)
    {
        if (Ucak.hepsi.Count > 0) return;
        string[] tipler = { "A20N", "B38M", "A321", "A223", "A20N" };
        for (int i = 0; i < tipler.Length; i++)
        {
            var u = Ucak.Olustur(ucakKok, Tip.Bul[tipler[i]], i + 1, marka, "TC-ORN" + i);
            u.ucusNo = marka.kod + " " + (101 + i); u.sehir = "—"; u.BostaBaslat();
        }
    }

    float alarmZamani;
    bool Duraklatildi => baslangic || karar != null || sonuc != null || secici || onay != null || kabin != null || (Sirket.S != null && Sirket.S.iflas);

    void Update()
    {
        while (isler.Count > 0) isler.Dequeue()();
        Time.timeScale = Duraklatildi && !baslangic ? 0 : hiz;
        if (!test && !Duraklatildi && Sirket.S != null)
        {
            gunSayac += Time.deltaTime;
            if (gunSayac >= GunSuresi)
            {
                gunSayac -= GunSuresi;
                Sirket.Gun();
                if (Sirket.S.insaatlar.Count > 0 && Sirket.S.gun % 5 == 0) kirli = true;
                var o = Sirket.OlayDene();
                if (o != null) OlayAc(o.Value.Item1, o.Value.Item2);
            }
        }
        if (baslangic && Sirket.S == null && Taslak().Imza() != boyaImza.Replace("vitrin", "")) kirli = true;
        if (kirli) Esle();
        OnizlemeGuncelle();
        KucukResimler();
        OzelResimler();
        TrafikGuncelle();
        OzelSahneGuncelle();
        KonusmaGuncelle();
        CanliGuncelle();
        Seslendirme.Guncelle();
        AnonsGuncelle();
        KuleGuncelle();
        // düğme tıklamaları ve acil durum alarmı
        if (Input.GetMouseButtonUp(0) && suruklemeUi) Ses.Cal(Ses.Tik, .6f);
        if (karar != null && !karar.is_ && sonuc == null && Time.unscaledTime >= alarmZamani) { Ses.Cal(Ses.Alarm); alarmZamani = Time.unscaledTime + 5; }
        if (karar == null) alarmZamani = 0;
        saat = Mathf.Repeat(saat + Time.deltaTime / 40f, 24f);
        Isik();
        Kamera();
        if (Input.GetKeyDown(KeyCode.Escape)) { takip = null; if (secici) secici = false; else if (kabin != null) kabin = null; else if (onay != null) onay = null; else if (gorunumAcik) gorunumAcik = false; else panel = -1; }
        if (Input.GetKeyDown(KeyCode.F11)) Screen.fullScreen = !Screen.fullScreen;
    }

    void OnApplicationQuit() { Seslendirme.Kapat(); if (!baslangic) Sirket.Kaydet(); }

    void Isik()
    {
        float yuk = Mathf.Sin((saat - 6) / 12f * Mathf.PI);           // güneş yüksekliği
        float gun = Mathf.Clamp01(yuk * 2.2f + .25f);
        gunes.transform.rotation = Quaternion.Euler(Mathf.Max(6, yuk * 55), (saat - 12) * 12 - 20, 0);
        gunes.intensity = Mathf.Lerp(.12f, 1.15f, gun);
        gunes.color = Color.Lerp(new Color(.55f, .65f, 1f), Color.Lerp(new Color(1f, .62f, .36f), new Color(1f, .96f, .9f), Mathf.Clamp01(yuk * 2.5f)), gun);
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(.10f, .13f, .22f), new Color(.55f, .66f, .82f), gun);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.07f, .09f, .14f), new Color(.46f, .5f, .52f), gun);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(.04f, .04f, .05f), new Color(.2f, .2f, .17f), gun);
        RenderSettings.fogColor = Color.Lerp(new Color(.04f, .06f, .11f), new Color(.68f, .79f, .9f), gun);
        RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(.12f, 1.1f, gun));
        float gece = 1 - gun;
        Havalimani.CamMat.SetColor("_EmissionColor", new Color(1f, .78f, .45f) * gece * 1.1f);
        Havalimani.SehirMat.SetColor("_EmissionColor", new Color(1f, .78f, .42f) * gece * .9f);
        Havalimani.PistLambaMat.SetColor("_EmissionColor", new Color(1f, .8f, .5f) * (.25f + gece * 1.6f));
    }

    void Kamera()
    {
        float h = Screen.height / 900f;
        var m = new Vector2(Input.mousePosition.x / h, (Screen.height - Input.mousePosition.y) / h);
        bool panelde = Duraklatildi || uiAlanlari.Any(r => r.Contains(m));
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)) suruklemeUi = panelde;
        if (!suruklemeUi && !panelde)
        {
            if (Input.GetMouseButton(0)) { yaw += Input.GetAxisRaw("Mouse X") * 3.2f; pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2.4f, 4, 85); }
            if (Input.GetMouseButton(1) || Input.GetMouseButton(2))
            {
                takip = null;
                var sag = cam.transform.right; var ileri = Vector3.Cross(sag, Vector3.up);
                odak -= (sag * Input.GetAxisRaw("Mouse X") + ileri * Input.GetAxisRaw("Mouse Y")) * uzaklik * .02f;
            }
        }
        if (!panelde) uzaklik = Mathf.Clamp(uzaklik * (1 - Input.mouseScrollDelta.y * .1f), 28, 900);
        float dt = Time.unscaledDeltaTime;
        if (GUIUtility.keyboardControl == 0 && !baslangic && !secici)
        {
            float kx = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            float kz = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
            if (kx != 0 || kz != 0) { takip = null; odak += Quaternion.Euler(0, yaw, 0) * new Vector3(kx, 0, kz) * uzaklik * .7f * dt; }
        }
        if (takip) odak = takip.transform.position + Vector3.up * 5;
        var rot = Quaternion.Euler(pitch, yaw, 0);
        var pos = odak - rot * Vector3.forward * uzaklik;
        pos.y = Mathf.Max(2, pos.y);
        cam.transform.position = pos;
        cam.transform.LookAt(odak);
        // panel açıkken görüntüyü sağa kaydır
        cam.ResetProjectionMatrix();
        if (panel >= 0 && !baslangic) { var pm = cam.projectionMatrix; pm.m02 = -(PanelGenislik * h) / Screen.width; cam.projectionMatrix = pm; }
    }

    void Gorunum(int i)
    {
        takip = null;
        if (i == 0) { odak = new Vector3(0, 4, 14); yaw = 20; pitch = 24; uzaklik = 210; }
        if (i == 1) { odak = new Vector3(Havalimani.KapiX(2) - 6, 4, 36); yaw = 42; pitch = 17; uzaklik = 78; }
        if (i == 2) { odak = new Vector3(190, 6, Havalimani.PistZ + 10); yaw = -52; pitch = 10; uzaklik = 140; }
        if (i == 3) { odak = new Vector3(0, 6, 90); yaw = 4; pitch = 52; uzaklik = 560; }
    }

    // test: bütün tipleri adlarıyla yan yana çizer
    void Galeri(string klasor, string ad, Vector3 bakis, int bas, int adet)
    {
        var kam = new GameObject("galeriKam").AddComponent<Camera>();
        var rt = new RenderTexture(2400, 1500, 24) { antiAliasing = 4 };
        kam.targetTexture = rt; kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = Yapi.Hex("#6c93b3");
        kam.orthographic = true; kam.orthographicSize = 112; kam.farClipPlane = 900;
        kam.transform.rotation = Quaternion.LookRotation(-bakis.normalized);
        var merkez = new Vector3(0, 5000, 0);
        kam.transform.position = merkez + bakis.normalized * 400;
        var kok = new GameObject("galeri").transform;
        var marka = Sirket.S;
        for (int i = 0; i < adet && bas + i < Tip.Hepsi.Count; i++)
        {
            var t = Tip.Hepsi[bas + i];
            var u = Ucak.Olustur(kok, t, 0, marka, "G" + i);
            Ucak.hepsi.Remove(u); u.enabled = false;
            u.transform.localScale = Vector3.one;
            var yer = merkez + kam.transform.right * ((i % 4 - 1.5f) * 89) + kam.transform.up * ((2 - i / 4) * 43);
            u.transform.position = yer - Vector3.up * 5;
            Yapi.Yazi(kok, yer - kam.transform.up * 17 + bakis.normalized * 80, kam.transform.rotation, t.Ad, 4.2f, Color.white);
        }
        kam.Render();
        var eski = RenderTexture.active; RenderTexture.active = rt;
        var doku = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        doku.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); doku.Apply();
        RenderTexture.active = eski;
        File.WriteAllBytes(Path.Combine(klasor, ad + ".png"), doku.EncodeToPNG());
        kok.gameObject.SetActive(false);
        Destroy(kok.gameObject); Destroy(kam.gameObject);
    }

    // -model KOD,KOD: her uçağı yan, önden ve arkadan yakın çeker (model incelemesi için)
    void YakinCek(string klasor, string kod, Durumu marka, string dosya = null)
    {
        var t = Tip.Bul[kod];
        var kam = new GameObject("yakinKam").AddComponent<Camera>();
        var rt = new RenderTexture(2400, 800, 24) { antiAliasing = 4 };
        kam.targetTexture = rt; kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = Yapi.Hex("#8fb0cc");
        kam.orthographic = true; kam.orthographicSize = t.Boy * .62f; kam.farClipPlane = 1500;
        var bakis = new Vector3(0, .42f, 1).normalized;
        var merkez = new Vector3(0, 5000, 0);
        kam.transform.rotation = Quaternion.LookRotation(-bakis);
        kam.transform.position = merkez + bakis * 600;
        var kok = new GameObject("yakin").transform;
        float[] yaw = { 90, 35, -145 };
        for (int i = 0; i < 3; i++)
        {
            var u = Ucak.Olustur(kok, t, 0, marka, "Y" + i);
            Ucak.hepsi.Remove(u); u.enabled = false;
            u.transform.localScale = Vector3.one;
            u.transform.position = merkez + new Vector3((i - 1) * t.Boy * 1.18f, -t.Boy * .08f, 0);
            u.transform.rotation = Quaternion.Euler(0, yaw[i], 0);
        }
        kam.Render();
        var eski = RenderTexture.active; RenderTexture.active = rt;
        var doku = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        doku.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); doku.Apply();
        RenderTexture.active = eski;
        File.WriteAllBytes(Path.Combine(klasor, "model_" + (dosya ?? kod) + ".png"), doku.EncodeToPNG());
        kok.gameObject.SetActive(false); Destroy(kok.gameObject); Destroy(kam.gameObject);
    }

    // ---------- otomatik test: -cekim <klasör> ----------
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr sonra, int x, int y, int w, int hh, uint bayrak);

    IEnumerator Cekim()
    {
        // test sessiz olsun ve ekranını kullanıcının görmediği bir yere taşınsın
        AudioListener.volume = 0;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        yield return null;
        try { SetWindowPos(GetActiveWindow(), IntPtr.Zero, 20000, 20000, 0, 0, 0x15); } catch { }
#endif
        var args = Environment.GetCommandLineArgs();
        string d = args[Array.IndexOf(args, "-cekim") + 1];
        Directory.CreateDirectory(d);
        IEnumerator Al(string ad)
        {
            AudioListener.volume = 0;
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(Path.Combine(d, ad + ".png"));
            yield return new WaitForSecondsRealtime(.25f);
        }
        if (args.Contains("-maks"))
        {
            // bütün tesisleri sonuna kadar yükseltilmiş havalimanının fotoğrafları
            Sirket.YeniOyun("Ayasofya Hava Yolları", "AY", "#13294b", "#c9a227", "IST", "star", "");
            baslangic = false; var Sm = Sirket.S;
            Sm.nakit += 2e9;
            var svm = Sirket.Seviye("IST");
            for (int i = 0; i < svm.Length; i++) svm[i] = Tesis.Hepsi[i].Azami;
            Sirket.OzelAl(OzelTip.Bul["H145"]); Sirket.OzelAl(OzelTip.Bul["AW139"]); Sirket.OzelAl(OzelTip.Bul["G650"]);
            kirli = true; panel = -1; Time.timeScale = 10; saat = 12.5f;
            yield return new WaitForSecondsRealtime(25);
            Time.timeScale = 1; Ucak.kuleElle = false;
            odak = new Vector3(0, 6, 20); yaw = 20; pitch = 32; uzaklik = 760; yield return Al("maks_1_genel");
            odak = new Vector3(0, 8, 70); yaw = 200; pitch = 26; uzaklik = 520; yield return Al("maks_2_kara_tarafi");
            odak = new Vector3(0, 5, -130); yaw = 160; pitch = 24; uzaklik = 600; yield return Al("maks_3_uydu");
            odak = new Vector3(60, 8, 60); yaw = 35; pitch = 16; uzaklik = 210; yield return Al("maks_4_terminal");
            odak = new Vector3(0, 0, -300); yaw = 15; pitch = 48; uzaklik = 1000; yield return Al("maks_10_pistler");
            odak = new Vector3(-495, 6, 30); yaw = 35; pitch = 16; uzaklik = 190; yield return Al("maks_11_kargo");
            odak = new Vector3(-30, 8, 66); yaw = 8; pitch = 9; uzaklik = 230; yield return Al("maks_8_hava_cephe");
            odak = new Vector3(120, 10, 70); yaw = -35; pitch = 20; uzaklik = 150; yield return Al("maks_9_cephe_yakin");
            odak = new Vector3(215, 30, 190); yaw = 180; pitch = 6; uzaklik = 170; yield return Al("maks_6_kule");
            odak = new Vector3(215, 30, 190); yaw = 60; pitch = 6; uzaklik = 170; yield return Al("maks_6b_kule");
            odak = new Vector3(-190, 3, 40); yaw = 40; pitch = 18; uzaklik = 80; yield return Al("maks_7_araclar");
            saat = 21.5f; odak = new Vector3(0, 6, 20); yaw = 20; pitch = 30; uzaklik = 700; yield return new WaitForSecondsRealtime(1); yield return Al("maks_5_gece");
            Application.Quit(); yield break;
        }
        if (args.Contains("-markalar"))
        {
            string kl = args[Array.IndexOf(args, "-cekim") + 1]; Directory.CreateDirectory(kl);
            int n = 0;
            foreach (var ad in Markalar.Adlar()) { YakinCek(kl, "A320", Markalar.Boya(ad), "marka_" + (++n).ToString("000")); yield return null; }
            Debug.Log("TEST markalar=" + n);
            Application.Quit(); yield break;
        }
        if (args.Contains("-model"))
        {
            Sirket.YeniOyun("Ayasofya Hava Yolları", "AY", "#e9edf1", "#c0392b", "IST", "star", "");
            Sirket.S.govde = "#eef1f4"; Sirket.S.kuyruk = "#13294b"; Sirket.S.serit = "#c9a227";
            baslangic = false; yield return new WaitForSecondsRealtime(1);
            foreach (var kod in args[Array.IndexOf(args, "-model") + 1].Split(',')) { YakinCek(d, kod, Sirket.S); yield return null; }
            Application.Quit(); yield break;
        }
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Al("01_baslangic");
        logoTaslak = "star"; yield return new WaitForSecondsRealtime(.5f);
        yield return Al("01b_logo");
        logoDosyaTaslak = "ayasofya-amblem.png"; yield return new WaitForSecondsRealtime(.5f);
        yield return Al("01c_kendi_logom");
        Sirket.YeniOyun("Ayasofya Hava Yolları", "AY", "#13294b", "#c9a227", "IST", "star", "ayasofya-amblem.png");
        baslangic = false;
        var S = Sirket.S;
        panel = 0; yeniRota = true; plan.nereden = "IST"; plan.nereye = "LHR"; plan.ucak = S.filo[0].id; PlanFiyat();
        yield return Al("02_rota_plan");
        SeciciAc(0); ara = "izm";
        yield return Al("03_varis_secimi");
        secici = false; ara = "";
        string[] hedef = { "LHR", "AYT", "ESB" };
        for (int i = 0; i < 3; i++)
        {
            var p = S.filo[i]; double mes = Meydan.Mesafe("IST", hedef[i]);
            Sirket.RotaAc("IST", hedef[i], p, Sirket.AzamiSefer(mes, p.T) * 2 / 3, Math.Round(Sirket.RefFiyat(mes) * 1.05), Math.Round(Sirket.RefBus(mes)));
        }
        Sirket.EkibiTamamla(); plan.nereye = null;
        for (int i = 0; i < 35; i++) Sirket.Gun();
        Debug.Log($"TEST 35gun nakit={Sirket.Para(S.nakit)} haftaKar={Sirket.Para(S.haftalar.Last().kar)} " + string.Join(" ", S.hatlar.Select(h => $"{h.b}:kar={Sirket.Para(h.sonKar)},doluluk={h.sonLf:0.00}")));
        yeniRota = false; acikHat = 0;
        {
            foreach (var h in S.hatlar)
            {
                string satir = "";
                for (int m = 0; m < 3; m++)
                {
                    double e0 = h.eko, b0 = h.bus; h.oto = m; bool tutar = Sirket.OtoFiyat(h); var t = Sirket.Hesapla(h);
                    satir += $" mod{m}:eko={h.eko} bus={h.bus} doluluk={t.doluluk:0.00} kar={t.kar / 1e3:0}B tutar={tutar}";
                    h.eko = e0; h.bus = b0; h.oto = 0;
                }
                Debug.Log($"TEST fiyat {h.a}-{h.b}{satir}");
            }
            var sw = System.Diagnostics.Stopwatch.StartNew(); foreach (var h in S.hatlar) { double e0 = h.eko, b0 = h.bus; h.oto = 1; Sirket.OtoFiyat(h); h.oto = 0; h.eko = e0; h.bus = b0; } sw.Stop();
            int kayit0 = S.rekabet.Count;
            yeniRota = true; plan.nereye = null; panel = 0; SeciciAc(0); yield return Al("04c_secici_doluluk");
            Debug.Log($"TEST fiyat-sure ms={sw.Elapsed.TotalMilliseconds:0} rotaSayisi={S.hatlar.Count} rekabetBuyume={S.rekabet.Count - kayit0}");
            secici = false; plan.nereye = "CDG"; plan.ucak = 0; plan.sefer = 0; PlanFiyat(); plan.oto = 1; var bp = S.filo.First(p => p.rota != 0); int br = bp.rota, bs = bp.sefer; bp.rota = 0; yield return Al("04d_planla_oto"); bp.rota = br; bp.sefer = bs;
            plan.nereye = null; yeniRota = false; plan.oto = 0; S.otoFiyat = 0;
            S.hatlar[0].oto = 2; acikHat = S.hatlar[0].id; yield return Al("04e_rota_oto"); S.hatlar[0].oto = 0; acikHat = 0;
        }
        yield return Al("04_rotalar");
        acikHat = S.hatlar[0].id; yield return Al("04b_rota_ayrinti"); acikHat = 0;
        panel = 1; yield return Al("05_filo");
        acikUcak = S.filo[0].id; yield return Al("05b_ucak_ayrinti"); acikUcak = 0;
        panel = -1; gorunumAcik = true; yield return Al("05d_gorunum"); gorunumAcik = false;
        panel = 2; yield return Al("06_pazar");
        var teklif = S.pazar.First(x => x.tip == "A20N"); KabinAc(teklif, null);
        kabin.bus = 16; kabin.eko = 138; kabin.renk = KoltukRenkleri[2];
        yield return Al("06b_kabin");
        int once = S.filo.Count; Sirket.Al(teklif, kabin.eko, kabin.bus, kabin.renk); kabin = null;
        var yeni = S.filo.Last();
        Debug.Log($"TEST kabin eko={Sirket.EkoKoltuk(yeni)} bus={yeni.bus} renk={yeni.renk} filo={once}->{S.filo.Count}");
        {
            int ci = Array.FindIndex(Tesis.Hepsi, t => t.Kod == "cargo"); var svc = Sirket.Seviye(Us); int eskiC = svc[ci]; svc[ci] = 1;
            var kt = S.pazar.First(x => x.tip == "B77F"); S.nakit += 3e8;
            pazarSuzgec = 4; seciliTeklif = kt.id; panel = 2; yield return Al("06e_kargo_pazar");
            bool alindi = Sirket.Al(kt, 0, 0, KoltukRenkleri[0]); var kp = S.filo.Last();
            var ts = Sirket.Hesapla("IST", "DXB", 100, 300, new List<(Plane p, int sefer)> { (kp, 4) });
            Debug.Log($"TEST kargo alindi={alindi} tip={kp.T.Kod} gelir={Sirket.Para(ts.gelir)} kargo={Sirket.Para(ts.kargo)} gider={Sirket.Para(ts.gider)} kar={Sirket.Para(ts.kar)} nan={double.IsNaN(ts.kar)}");
            svc[ci] = 0; Debug.Log("TEST kargo-kilit pazarda=" + Sirket.S.pazar.Count(x => Tip.Bul[x.tip].Kargo) + " alinabilir=" + Sirket.Al(kt, 0, 0, KoltukRenkleri[0]));
            pazarSuzgec = 0; S.filo.Remove(kp); svc[ci] = eskiC; panel = -1;
        }
        panel = 8; yield return Al("06c_ayarlar");
        panel = -1; takip = Ucak.hepsi.FirstOrDefault(u => u.yabanci == null); uzaklik = 42; yaw = 62; pitch = 10; saat = 13;
        yield return Al("06d_kuyruk_logo");
        takip = null; Gorunum(0);
        panel = 3; ekipSekme = 0; yield return Al("07_ekip");
        ekipSekme = 1; yield return Al("07b_basvurular");
        ekipSekme = 2; yield return Al("07c_kadro");
        ekipSekme = 0;
        panel = -1; Gorunum(0); Time.timeScale = 8; yield return new WaitForSecondsRealtime(5); Time.timeScale = 1; yield return Al("07d_trafik");
        Debug.Log($"TEST trafik yabanci={Ucak.hepsi.Count(u => u.yabanci != null)} bizim={Ucak.hepsi.Count(u => u.yabanci == null)} {string.Join(" ", Ucak.hepsi.Where(u => u.yabanci != null).Select(u => u.ucusNo + ":" + u.tip.Kod + ":" + u.durum))}");
        Sirket.Insa("IST", 3); Sirket.Insa("IST", 4); for (int i = 0; i < 40; i++) Sirket.Gun();
        // kule ve yer hizmeti elle: istekleri bir "oyuncu" gibi yanıtlayarak tam bir tur
        {
            Ucak.kuleElle = Ucak.yerElle = true; panel = -1; Gorunum(0); Time.timeScale = 8;
            var verilen = new Dictionary<string, int>();
            void Say(string k) { verilen.TryGetValue(k, out var n); verilen[k] = n + 1; }
            float bit = Time.unscaledTime + 40; int kare = 0; float sonraki = Time.unscaledTime + 3;
            while (Time.unscaledTime < bit)
            {
                Time.timeScale = 8;
                foreach (var u in Ucak.hepsi.ToList())
                {
                    if (u.bekleme > 4 || u.Istek == Ucak.Izin.Yok)
                        switch (u.Istek)
                        {
                            case Ucak.Izin.Inis: if (Ucak.BosPist() >= 0) { u.InisIzni(Ucak.BosPist()); Say("inis"); } break;
                            case Ucak.Izin.GeriItme: u.GeriItmeIzni(); Say("geriitme"); break;
                            case Ucak.Izin.Taksi: u.TaksiIzni(0); Say("taksi"); break;
                            case Ucak.Izin.Kalkis: if (u.durum == Durum.Kalkis || !Ucak.pistte[u.pist]) { u.KalkisIzni(); Say("kalkis"); } break;
                        }
                    if (!u.YerdeBekliyor) continue;
                    if (u.soru >= 0) { Cevapla(u, 0); Say("soru"); }
                    if (u.hizmet[0] == 0 && !u.yakitSorusu) { u.yakitSorusu = true; }
                    else if (u.yakitSorusu && Time.unscaledTime > sonraki - 2) { YakitVer(u, 1); Say("yakit"); }
                    for (int i = 1; i < 4; i++) u.HizmetBaslat(i);
                    if (u.hizmet.All(h => h == 2) && u.soru < 0 && u.ekSure <= 0) { u.BinisBaslat(); Say("binis"); }
                }
                if (Time.unscaledTime > sonraki && kare < 4) { yield return Al("30_kule_" + kare++); sonraki = Time.unscaledTime + 9; }
                yield return null;
            }
            Debug.Log("TEST kule " + string.Join(" ", verilen.Select(x => x.Key + "=" + x.Value)) + " rotar=" + kuleRotar + " durumlar=" + string.Join(",", Ucak.hepsi.Select(u => u.durum)));
            Ucak.kuleElle = Ucak.yerElle = false; Time.timeScale = 1;
        }
        // ikinci pist: inşaat, sonra hazır
        S.nakit += 200e6; Sirket.Insa("IST", 9); for (int i = 0; i < 50; i++) Sirket.Gun();
        panel = -1; kirli = true; Gorunum(3); yield return Al("31_pist_insaat");
        for (int i = 0; i < 70; i++) Sirket.Gun();
        kirli = true; yield return new WaitForSecondsRealtime(1); yield return Al("32_iki_pist");
        Time.timeScale = 8; yield return new WaitForSecondsRealtime(7); yield return Al("33_iki_pist_trafik");
        Debug.Log($"TEST pist sayisi={Havalimani.PistSayisi} pistte={string.Join(",", Ucak.pistte.Select(u => u ? u.ucusNo : "-"))}"); Time.timeScale = 1;
        yaw = 25; pitch = 14; uzaklik = 150; odak = new Vector3(40, 6, 50); saat = 13; yield return Al("34_yakin");
        yaw = -140; pitch = 20; uzaklik = 340; yield return Al("35_kara_tarafi");
        saat = 22; yaw = 25; pitch = 18; uzaklik = 280; yield return Al("36_gece"); saat = 13;
        // terminal aşamaları ve helikopter
        {
            var sv = Sirket.Seviye("IST"); var eski = (int[])sv.Clone();
            int heli = Array.FindIndex(Tesis.Hepsi, t => t.Kod == "heli");
            panel = -1; Time.timeScale = 1;
            for (int a = 0; a < 4; a++)
            {
                Array.Clear(sv, 0, sv.Length); sv[0] = 1;
                if (a >= 1) { sv[2] = 1; sv[heli] = 2; }
                if (a >= 2) { sv[3] = 1; sv[4] = 1; }
                if (a >= 3) { sv[5] = 1; sv[6] = 1; sv[8] = 1; }
                kirli = true; yield return new WaitForSecondsRealtime(.5f);
                takip = null; odak = new Vector3(0, 6, 80); yaw = 18; pitch = 20; uzaklik = 330; saat = 13;
                yield return Al("40_asama_" + a);
                Debug.Log($"TEST asama={Havalimani.Asama} heli={helikopterler.Count}");
            }
            yaw = 205; pitch = 24; uzaklik = 400; yield return Al("41_kara");
            Time.timeScale = 8; yield return new WaitForSecondsRealtime(4);
            saat = 22; odak = new Vector3(0, 8, 80); yaw = 20; pitch = 18; uzaklik = 300; yield return Al("43_asama_gece"); saat = 13;
            foreach (int g in new[] { 3, 2 })
            {
                Array.Clear(sv, 0, sv.Length); sv[0] = g; sv[heli] = 2; sv[2] = sv[3] = sv[4] = sv[5] = sv[6] = sv[8] = 1;
                kirli = true; Time.timeScale = 6; yield return new WaitForSecondsRealtime(3);
                odak = new Vector3(0, 6, 80); yaw = 12; pitch = 24; uzaklik = 470; saat = 13; yield return Al("44_kapi_" + Havalimani.KapiSayisi);
                Debug.Log($"TEST kapi seviye={g} kapi={Havalimani.KapiSayisi} ucak=" + string.Join(",", Ucak.hepsi.Where(u => !u.ozel).Select(u => u.tip.Kod + (u.yabanci != null ? "*" : "")).Distinct()));
            }
            {
                int uy = Array.FindIndex(Tesis.Hepsi, t => t.Kod == "uydu");
                Array.Clear(sv, 0, sv.Length); sv[0] = 2; sv[heli] = 2; sv[2] = sv[3] = sv[4] = sv[5] = sv[6] = sv[8] = 1; sv[uy] = 2; sv[Array.FindIndex(Tesis.Hepsi, t => t.Kod == "uydu2")] = 2;
                kirli = true; Time.timeScale = 10; yield return new WaitForSecondsRealtime(18);
                odak = new Vector3(0, 6, -110); yaw = 15; pitch = 30; uzaklik = 760; saat = 13; yield return Al("46_uydu");
                odak = new Vector3(60, 4, -60); yaw = 160; pitch = 22; uzaklik = 240; yield return Al("47_uydu_yakin");
                odak = new Vector3(40, 4, -230); yaw = 160; pitch = 24; uzaklik = 260; yield return Al("48_uydu2");
                Debug.Log($"TEST uydu kapi={Havalimani.UyduKapi} uydudaki={Ucak.hepsi.Count(u => !u.ozel && u.kapi >= Havalimani.KapiSayisi)} uydu2dekiler={Ucak.hepsi.Count(u => !u.ozel && Havalimani.Uydu2de(u.kapi))} durumlar={string.Join(",", Ucak.hepsi.Where(u => !u.ozel && u.kapi >= Havalimani.KapiSayisi).Select(u => u.durum))}");
            }
            Array.Copy(eski, sv, eski.Length); kirli = true; Time.timeScale = 1; Gorunum(0);
        }
        // VIP filo: al, göreve gönder, kuleden yönet, sponsorluk
        {
            S.nakit += 600e6; S.itibar = 80; usNo = 0;
            foreach (var kod in new[] { "R66", "H145", "AW139", "MI17", "KA32", "G650", "SF50", "F8X" }) Sirket.OzelAl(OzelTip.Bul[kod]);
            panel = 9; vipSekme = 2; vipTur = 0; yield return new WaitForSecondsRealtime(1); yield return Al("50_vip_al_heli");
            vipTur = 1; yield return new WaitForSecondsRealtime(1); yield return Al("51_vip_al_jet");
            vipSekme = 0; yield return Al("52_vip_isler");
            vipSekme = 1; yield return new WaitForSecondsRealtime(1); yield return Al("53_vip_filo");
            panel = -1; kirli = true; Time.timeScale = 1; takip = null; odak = new Vector3(330, 4, -45); yaw = 8; pitch = 30; uzaklik = 330; saat = 13; yield return Al("54_apron");
            odak = new Vector3(345, 4, -45); yaw = -25; pitch = 18; uzaklik = 110; yield return Al("55_helikopterler");
            odak = new Vector3(-335, 4, -55); yaw = 25; pitch = 20; uzaklik = 140; yield return Al("56_jetler");
            int gonderilen = 0;
            foreach (var a in S.ozelFilo) { var i = S.isler.FirstOrDefault(x => Sirket.Uygun(a, x)); if (i != null) { Sirket.IseGonder(a, i); if (a.bitis > 0) { gonderilen++; a.bitis = S.gun + 3; } } }
            Ucak.kuleElle = true; var izinler = new Dictionary<string, int>(); var haller = new HashSet<string>();
            void Say(string k) { izinler.TryGetValue(k, out var n); izinler[k] = n + 1; }
            float bit = Time.unscaledTime + 26; bool dondu = false; int kare = 0;
            while (Time.unscaledTime < bit)
            {
                Time.timeScale = 8;
                if (!dondu && Time.unscaledTime > bit - 18) { for (int i = 0; i < 4; i++) Sirket.Gun(); dondu = true; }
                foreach (var h in helikopterler) { haller.Add(h.hal.ToString()); if (h.IzinIstiyor && h.bekleme > 4) { h.IzinVer(); Say("heli"); } }
                foreach (var u in Ucak.hepsi.ToList())
                {
                    if (u.ozel) haller.Add("jet-" + u.durum);
                    if (u.Istek == Ucak.Izin.Yok || u.bekleme < 3) continue;
                    if (u.Istek == Ucak.Izin.Inis) { if (Ucak.BosPist() >= 0) { u.InisIzni(Ucak.BosPist()); if (u.ozel) Say("jet-inis"); } }
                    else if (u.Istek == Ucak.Izin.GeriItme) u.GeriItmeIzni();
                    else if (u.Istek == Ucak.Izin.Taksi) { u.TaksiIzni(0); if (u.ozel) Say("jet-taksi"); }
                    else if (u.durum == Durum.Kalkis || !Ucak.pistte[u.pist]) { u.KalkisIzni(); if (u.ozel) Say("jet-kalkis"); }
                }
                if (Time.unscaledTime > bit - 26 + 4 + kare * 6 && kare < 2) yield return Al("57_gorev_" + kare++);
                yield return null;
            }
            Ucak.kuleElle = false; Time.timeScale = 1;
            Debug.Log($"TEST vip arac={S.ozelFilo.Count} gonderilen={gonderilen} bosta={S.ozelFilo.Count(a => a.bitis == 0)} ilan={S.isler.Count} " + string.Join(" ", izinler.Select(x => x.Key + "=" + x.Value)) + " haller=" + string.Join(",", haller));
            Sirket.TeklifYenile(); panel = 10; yield return Al("58_sponsor");
            foreach (var t in S.teklifler.ToList()) Sirket.SponsorKabul(t);
            Sirket.Destekle(0);
            double once_ = S.nakit; for (int i = 0; i < 7; i++) Sirket.Gun();
            Debug.Log($"TEST sponsor adet={S.sponsorlar.Count} destek={S.destekler.Count} teklif={S.teklifler.Count}");
            panel = -1; kirli = true; Gorunum(0); yield return new WaitForSecondsRealtime(1); yield return Al("59_tabelalar");
        }
        panel = 4; yield return Al("08_us");
        panel = 5; yield return Al("09_finans");
        panel = 6; yield return Al("10_rakipler");
        panel = -1; Gorunum(3); yield return Al("11_insaat_3d");
        Gorunum(0); Time.timeScale = 1; yield return new WaitForSecondsRealtime(2); yield return Al("12_genel");
        var o = Sirket.Baglam(Sirket.Kararlar[0], S.filo.First(p => p.rota != 0));
        OlayAc(o.Value.Item1, o.Value.Item2); Sorgula("kaptan"); Sorgula("kabin");
        yield return new WaitForSecondsRealtime(8); yield return Al("13_acil");
        foreach (var kimlik in new[] { "eng", "smoke", "turb", "bird" })
        {
            var cb = Sirket.Baglam(Sirket.Kararlar.First(k => k.id == kimlik), S.filo.First(p => p.rota != 0));
            sonuc = null; OlayAc(cb.Value.Item1, cb.Value.Item2); yield return new WaitForSecondsRealtime(1.5f); yield return Al("13_canli_" + kimlik);
        }
        OlayAc(o.Value.Item1, o.Value.Item2); yield return new WaitForSecondsRealtime(1);
        KararVer(karar.sec[0]); yield return Al("13b_sonuc");
        Debug.Log($"TEST konusma hazir={Seslendirme.Hazir} yok={Seslendirme.Yok} sesli={konusma.Count(r => r.ses != null && r.ses.klip)}/{konusma.Count} sure={konusma.Where(r => r.ses != null && r.ses.klip).Sum(r => r.ses.klip.length):0.0}sn");
        sonuc = null; karar = null;
        var kb = Sirket.Baglam(Sirket.Kararlar.First(k => k.id == "eng"), S.filo.First(p => p.rota != 0));
        OlayAc(kb.Value.Item1, kb.Value.Item2); int kazaOnce = S.filo.Count; KazaYasandi(baglam);
        yield return new WaitForSecondsRealtime(5); yield return Al("13c_kaza");
        Debug.Log($"TEST kaza filo={kazaOnce}->{S.filo.Count} olasilik={Sirket.KazaOlasiligi(karar, 1, baglam.p):0.000}/{Sirket.KazaOlasiligi(karar, 0, baglam.p):0.000}");
        sonuc = null; karar = null; kaza = false; bekleyen.Clear();
        Gorunum(0); anonsAra = 0; AnonsYap(Ucak.hepsi.First(u => u.yabanci == null), Durum.Binis);
        yield return new WaitForSecondsRealtime(2); yield return Al("14_anons");
        Debug.Log($"TEST anons klip={(anonsIs?.klip ? anonsIs.klip.length.ToString("0.0") : "yok")}");

        for (int i = 0; i < 2; i++)
        {
            Galeri(d, "20_yan_" + i, new Vector3(1, .04f, 0), i * 20, 20);
            yield return null;
            Galeri(d, "21_capraz_" + i, new Vector3(1, .75f, .8f), i * 20, 20);
            yield return null;
        }

        var sesli = Ucak.hepsi.Where(u => u.motorSesi).ToList();
        Debug.Log($"TEST ses klip={new[] { Ses.Jet, Ses.Pervane, Ses.Ortam, Ses.Tik, Ses.Bildirim, Ses.Anons, Ses.Alarm, Ses.Teker, Ses.Kalkis, Ses.TersItki, Ses.Telsiz }.Count(c => c && c.samples > 0)}/11 motor={sesli.Count} calan={sesli.Count(u => u.motorSesi.isPlaying)} enYuksek={(sesli.Count > 0 ? sesli.Max(u => u.motorSesi.volume) : 0):0.00}");

        // kural testi: bütün olayların bütün seçenekleri + iki yıl
        karar = null; sonuc = null;
        int hata = 0;
        foreach (var k in Sirket.Kararlar)
            foreach (var sec in k.sec)
            {
                try { var c = Sirket.Baglam(k, S.filo.First(p => p.rota != 0)); if (c != null) { k.metin(c.Value.Item2); sec.sonuc(c.Value.Item2); } }
                catch (Exception e) { hata++; Debug.LogError(k.id + ": " + e); }
                foreach (var p in S.filo) p.durum = "ok";
            }
        for (int i = 0; i < 730 && !S.iflas; i++) { Sirket.Gun(); if (Sirket.EkipEksik()) Sirket.EkibiTamamla(); }
        Debug.Log($"TEST olaySayisi={Sirket.Kararlar.Length} hata={hata} gun={S.gun} iflas={S.iflas} nakit={Sirket.Para(S.nakit)} borc={Sirket.Para(S.borc)} itibar={S.itibar:0} sonHaftaKar={Sirket.Para(S.haftalar.Last().kar)} filo={S.filo.Count}");
        Sirket.Kaydet();
        bool ok = Sirket.Yukle();
        Debug.Log($"TEST kayit={ok} gun={Sirket.S.gun} ucak={Sirket.S.filo.Count} hat={Sirket.S.hatlar.Count}");
        File.Delete(Sirket.KayitYolu);
        Application.Quit();
    }
}
