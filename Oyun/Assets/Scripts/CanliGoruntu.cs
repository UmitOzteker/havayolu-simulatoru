using System.Collections.Generic;
using UnityEngine;

// Havadaki bir uçaktan acil çağrı gelince o uçağın canlı görüntüsü (sahneden uzakta ayrı bir stüdyo).
public partial class Oyun
{
    class Zerre { public Transform t; public Renderer r; public Color renk; public Vector3 v; public float yas, omur, bas, son; }

    static readonly Vector3 CanliYer = new Vector3(0, 6000, 0);
    Camera canliKam;
    RenderTexture canliDoku;
    Transform canliKok, canliUcak;
    Karar canliOlay;
    readonly List<Zerre> zerreler = new List<Zerre>();
    readonly List<Transform> bulutlar = new List<Transform>();
    Material yumusak;                 // kenarları eriyen yuvarlak: duman, alev ve bulut
    MaterialPropertyBlock blok;
    static readonly Color duman = new Color(.16f, .17f, .19f, .55f), buhar = new Color(.95f, .97f, 1f, .45f), ates = new Color(1f, .5f, .08f, .95f), kivilcim = new Color(1f, .85f, .25f, 1f);
    Light simsek;
    float canliSure, zerreSayac, irtifa, surat;
    Vector3 motorYeri;
    Tip canliTip;

    // yerdeki olaylarda görüntü yok
    bool CanliVar => karar != null && !karar.is_ && karar.id != "aog";

    // rozet, kaptanın telsizde kullandığı çağrıyla aynı
    string CagriTuru => kaza || Telsiz.TryGetValue(karar.id, out var t) && t[0].IndexOf("Mayday", System.StringComparison.OrdinalIgnoreCase) >= 0 ? "MAYDAY" : "PAN-PAN";

    void CanliKapat()
    {
        if (canliKok) Destroy(canliKok.gameObject);
        if (canliKam) Destroy(canliKam.gameObject);
        zerreler.Clear(); bulutlar.Clear();
        canliKok = null; canliKam = null; canliOlay = null;
    }

    void CanliKur()
    {
        CanliKapat();
        canliOlay = karar;
        canliTip = baglam.p.T;
        canliSure = 0;
        irtifa = karar.id == "tyre" || karar.id == "drone" || karar.id == "fog" ? 1800 : 33000;
        surat = irtifa < 5000 ? 160 : 450;
        canliKok = new GameObject("canli").transform;
        canliKok.position = CanliYer;

        var u = Ucak.Olustur(canliKok, canliTip, 0, Sirket.S, baglam.p.reg);
        Ucak.hepsi.Remove(u); u.enabled = false;
        canliUcak = u.transform.parent;
        u.transform.localScale = Vector3.one;
        u.transform.localPosition = Vector3.zero;
        // havada iniş takımları kapalıdır
        if (karar.id != "tyre")
            foreach (var rr in u.GetComponentsInChildren<Renderer>()) if (rr.name.StartsWith("Takim_")) rr.enabled = false;
        motorYeri = new Vector3(canliTip.Kanat * .17f, canliTip.Boy * .055f, canliTip.Boy * .03f);

        if (!yumusak) yumusak = YumusakMalzeme();
        int adet = karar.id == "fog" || karar.id == "turb" || karar.id == "lightning" ? 90 : 60;
        for (int i = 0; i < adet; i++)
        {
            var b = Yapi.Obj("bulut", canliKok, Vector3.zero).transform;
            for (int k = 0; k < 7; k++)
            {
                float beyazlik = Random.Range(.86f, 1f);
                var p = Pul(b, new Color(beyazlik, beyazlik, Mathf.Min(1, beyazlik + .03f), .5f));
                p.localPosition = new Vector3(Random.Range(-28f, 28f), Random.Range(-4f, 5f), Random.Range(-18f, 18f));
                p.localScale = new Vector3(Random.Range(30f, 60f), Random.Range(14f, 26f), 1);
            }
            BulutYerlestir(b, Random.Range(-420f, 420f));
            bulutlar.Add(b);
        }
        if (karar.id == "lightning" || karar.id == "turb")
        {
            simsek = Yapi.Obj("simsek", canliKok, new Vector3(20, 25, 10)).AddComponent<Light>();
            simsek.type = LightType.Point; simsek.range = 160; simsek.color = new Color(.75f, .85f, 1f); simsek.intensity = 0;
        }

        if (!canliDoku) canliDoku = new RenderTexture(1208, 640, 24) { antiAliasing = 4 };
        canliKam = new GameObject("canliKam").AddComponent<Camera>();
        canliKam.targetTexture = canliDoku; canliKam.fieldOfView = 36; canliKam.farClipPlane = 900;
        canliKam.clearFlags = CameraClearFlags.SolidColor;
    }

    Material YumusakMalzeme()
    {
        const int n = 64;
        var d = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float r = new Vector2(x - n / 2 + .5f, y - n / 2 + .5f).magnitude / (n / 2f);
                d.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, 1 - r)));
            }
        d.Apply();
        return new Material(Shader.Find("Sprites/Default")) { mainTexture = d };
    }

    // her karede kameraya dönen yumuşak yuvarlak
    Transform Pul(Transform ata, Color renk)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(ata, false);
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = yumusak; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        Boya(r, renk);
        return g.transform;
    }
    void Boya(Renderer r, Color c)
    {
        if (blok == null) blok = new MaterialPropertyBlock();
        blok.SetColor("_Color", c); r.SetPropertyBlock(blok);
    }

    void BulutYerlestir(Transform b, float z)
    {
        float x = Random.Range(-300f, 300f), y = Random.Range(-95f, -35f);
        // bazıları uçağın hizasında, ama gövdenin içinden geçmeyecek kadar uzakta
        if (Random.value < .2f) { y = Random.Range(-10f, 40f); x = (Random.value < .5f ? -1 : 1) * Random.Range(120f, 300f); }
        b.localPosition = new Vector3(x, y, z);
    }

    void ZerreEkle(Color renk, Vector3 yer, float bas, float son, float omur, float hizi)
    {
        if (zerreler.Count > 260) return;
        var t = Pul(canliKok, renk);
        t.position = canliUcak.TransformPoint(yer) + Random.insideUnitSphere * bas * .3f;
        t.localScale = Vector3.one * bas;
        zerreler.Add(new Zerre { t = t, r = t.GetComponent<Renderer>(), renk = renk, bas = bas * 1.7f, son = son * 1.7f, omur = omur, v = new Vector3(Random.Range(-2f, 2f), Random.Range(-.5f, 2.5f), -hizi) });
    }

    void CanliGuncelle()
    {
        if (!CanliVar) { if (canliKok) CanliKapat(); return; }
        if (canliOlay != karar || !canliKok) CanliKur();
        float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
        // gece gündüze göre gökyüzü
        float gunduz = Mathf.Clamp01(Mathf.Sin((saat - 6) / 12f * Mathf.PI) * 2.2f + .25f);
        canliKam.backgroundColor = Color.Lerp(new Color(.03f, .05f, .11f), new Color(.34f, .55f, .82f), gunduz);
        canliSure += dt;
        string id = karar.id;
        bool sorun = sonuc == null || kaza;

        // uçağın hareketi: türbülansta sarsılır, kazada burnu aşağı düşer
        float sars = !sorun ? 0 : id == "turb" ? 1 : id == "lightning" ? .5f : kaza ? .8f : id == "eng" || id == "bird" ? .3f : .08f;
        float t = canliSure;
        float yun = (Mathf.PerlinNoise(t * 2.3f, 1) - .5f) * 2, yat = (Mathf.PerlinNoise(2, t * 1.9f) - .5f) * 2;
        float dalis = kaza ? Mathf.Min(34, t * 6) : sorun && id == "press" ? 9 : 0;
        canliUcak.localPosition = new Vector3(yat * sars * 1.6f, yun * sars * 2.2f + Mathf.Sin(t * .7f) * .5f, 0);
        canliUcak.localRotation = Quaternion.Euler(dalis + yun * sars * 5, yat * sars * 2, (kaza ? t * 14 : 0) + yat * sars * 11 + Mathf.Sin(t * .5f) * 2);

        irtifa = Mathf.Max(kaza ? 0 : 900, irtifa - dt * (kaza ? 2400 : sorun && id == "press" ? 900 : 0));
        surat = Mathf.Max(120, surat - dt * (kaza ? 18 : 0));

        float yukari = Mathf.Sin(dalis * Mathf.Deg2Rad) * 130;
        foreach (var b in bulutlar)
        {
            b.localPosition += new Vector3(0, yukari, -130) * dt;
            if (b.localPosition.z < -430 || b.localPosition.y > 120) BulutYerlestir(b, Random.Range(330f, 430f));
        }

        // duman, alev ve buhar
        if (sorun && (zerreSayac += dt) > .022f)
        {
            zerreSayac = 0;
            float boy = canliTip.Boy;
            var sol = new Vector3(-motorYeri.x, motorYeri.y, motorYeri.z - 2);
            var sag = new Vector3(motorYeri.x, motorYeri.y, motorYeri.z - 2);
            if (kaza)
            {
                ZerreEkle(ates, sol, 2.2f, .3f, .35f, 40); ZerreEkle(ates, sag, 1.8f, .3f, .3f, 40);
                ZerreEkle(duman, sol, 2, 9, 1.8f, 45); ZerreEkle(duman, new Vector3(0, 3, -boy * .2f), 1.5f, 7, 1.5f, 45);
            }
            else if (id == "eng") { ZerreEkle(ates, sol, 1.5f, .2f, .28f, 38); ZerreEkle(duman, sol + Vector3.back * 3, 1.1f, 5.5f, 1.5f, 42); }
            else if (id == "bird") { ZerreEkle(duman, sag, .8f, 4, 1.2f, 45); if (Random.value < .3f) ZerreEkle(kivilcim, sag, .7f, .1f, .25f, 30); }
            else if (id == "smoke") ZerreEkle(duman, new Vector3(Random.Range(-1f, 1f), motorYeri.y + 2.2f, boy * .32f), .5f, 3, 1, 40);
            else if (id == "battery") ZerreEkle(duman, new Vector3(Random.Range(-1f, 1f), motorYeri.y + 2.4f, -boy * .05f), .5f, 3, 1, 40);
            else if (id == "press") ZerreEkle(buhar, new Vector3(Random.value < .5f ? -2 : 2, motorYeri.y + 1.5f, boy * .05f), .4f, 2.4f, .8f, 44);
        }
        for (int i = zerreler.Count - 1; i >= 0; i--)
        {
            var z = zerreler[i];
            z.yas += dt;
            if (z.yas >= z.omur) { Destroy(z.t.gameObject); zerreler.RemoveAt(i); continue; }
            float k = z.yas / z.omur;
            z.t.position += z.v * dt;
            z.t.localScale = Vector3.one * Mathf.Lerp(z.bas, z.son, k);
            var c = z.renk; c.a *= 1 - k * k; Boya(z.r, c);
        }
        // kuş sürüsü ve şimşek
        if (sorun && id == "bird" && Random.value < dt * 5)
            ZerreEkle(duman, new Vector3(Random.Range(-14f, 14f), Random.Range(0f, 9f), canliTip.Boy * 1.4f), .8f, .8f, 1.1f, 70);
        if (simsek) simsek.intensity = sorun && Mathf.PerlinNoise(t * 9, 7) > .72f ? 7 : 0;

        // kamera uçağın çevresinde yavaşça döner
        float aci = 2.25f + Mathf.Sin(t * .12f) * .55f, uzak = Mathf.Max(canliTip.Boy, canliTip.Kanat) * 1.55f;
        var hedef = CanliYer + Vector3.up * canliTip.Boy * .08f;
        canliKam.transform.position = hedef + new Vector3(Mathf.Sin(aci) * uzak, uzak * .22f, Mathf.Cos(aci) * uzak);
        canliKam.transform.LookAt(hedef);
        var bakis = canliKam.transform.rotation;
        foreach (var z in zerreler) z.t.rotation = bakis;
        foreach (var b in bulutlar) foreach (Transform p in b) p.rotation = bakis;
    }

    void CanliCiz(Rect r)
    {
        GUI.Box(r, GUIContent.none, kutu);
        var g = new Rect(r.x + 8, r.y + 8, r.width - 16, r.height - 16);
        if (canliDoku) GUI.DrawTexture(g, canliDoku, ScaleMode.ScaleAndCrop, false);
        var eski = GUI.color; GUI.color = new Color(0, 0, 0, .55f);
        GUI.DrawTexture(new Rect(g.x, g.y, g.width, 30), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(g.x, g.yMax - 28, g.width, 28), Texture2D.whiteTexture);
        GUI.color = eski;
        bool yanik = Mathf.Repeat(Time.unscaledTime, 1) < .6f;
        GUI.Label(new Rect(g.x + 10, g.y + 4, 360, 22), $"<color=#ff5a4d><b>{(yanik ? "●" : "○")} CANLI</b></color>  <color=#ffffff><b>{baglam.fn}  ·  {baglam.p.reg}</b></color>", yazi);
        GUI.Label(new Rect(g.xMax - 110, g.y + 4, 100, 22), $"<color={(CagriTuru == "MAYDAY" ? "#ff5a4d" : "#ffb02e")}><b>{(sonuc != null && !kaza ? "" : CagriTuru)}</b></color>", yazi);
        string durum = kaza && irtifa <= 0 ? "SİNYAL KAYBOLDU" : $"İrtifa {Mathf.RoundToInt(irtifa / 100) * 100:N0} ft   ·   Hız {Mathf.RoundToInt(surat)} kt   ·   {baglam.A} → {baglam.B}";
        GUI.Label(new Rect(g.x + 10, g.yMax - 25, g.width - 20, 22), "<color=#ffffff>" + durum + "</color>", yazi);
    }
}
