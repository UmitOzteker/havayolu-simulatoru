using System.Collections.Generic;
using UnityEngine;

public enum Durum { Bosta, Uzakta, Yaklasma, Inis, TaksiGelis, YolcuIniyor, Hizmet, Binis, Geriitme, TaksiGidis, Bekliyor, Kalkis }

public partial class Ucak : MonoBehaviour
{
    public Tip tip;
    public int id, rota;
    public float olcek = 1;
    public int kapi;
    public string tescil, ucusNo, sehir;
    public Durum durum;
    public float sayac, hiz;
    float irtifaTekerlek;
    readonly List<Vector3> yol = new List<Vector3>();
    int hedef;
    readonly List<Transform> yolcular = new List<Transform>();
    readonly List<float> yolcuT = new List<float>();
    Transform yakit, bagaj, itici;
    float yakitK, bagajK;
    Light flas;
    GameObject flasTop;

    public static Ucak pisttekI;   // aynı anda pistte tek uçak
    public static readonly List<Ucak> hepsi = new List<Ucak>();

    // ---------- model ----------
    // Her uçak kendi grubunda durur; yolcular ve yer araçları da bu grubun içindedir.
    public static Ucak Olustur(Transform kok, Tip tip, int kapi, Durumu marka, string tescil)
    {
        var grup = Yapi.Obj(tescil, kok, Vector3.zero);
        var g = Yapi.Obj("ucak", grup.transform, Vector3.zero);
        var u = g.AddComponent<Ucak>();
        u.tip = tip; u.kapi = kapi; u.tescil = tescil;
        u.olcek = Mathf.Min(1f, 46f / tip.Kanat);   // geniş gövdeler kapıya sığsın
        u.Model(marka);
        g.transform.localScale = Vector3.one * u.olcek;
        hepsi.Add(u);
        return u;
    }
    void OnDestroy() { hepsi.Remove(this); }

    // ---------- ses ----------
    public AudioSource motorSesi;
    AudioSource etkiSesi;
    bool gurledi;
    public string yabanci;      // başka havayolunun uçağıysa adı
    public bool ucusTamam;      // kalkıp gitti
    public float planSaat = -1; // panoda yazan saat
    public bool planInis;
    void Start()
    {
        motorSesi = Ses.Kaynak(gameObject, tip.Pervane ? Ses.Pervane : Ses.Jet, true);
        motorSesi.volume = 0; motorSesi.time = Random.value * motorSesi.clip.length; motorSesi.Play();
        etkiSesi = Ses.Kaynak(gameObject, null, false);
        etkiSesi.spatialBlend = .55f; etkiSesi.maxDistance = 1800;   // uzaktan da duyulsun
    }
    void MotorSesi()
    {
        if (!motorSesi) return;
        float guc = 0, perde = .8f;
        switch (durum)
        {
            case Durum.Yaklasma: guc = .65f; perde = .95f; break;
            case Durum.Inis: guc = .75f; perde = .75f + hiz / 200; break;
            case Durum.TaksiGelis:
            case Durum.TaksiGidis: guc = .3f; perde = .72f; break;
            case Durum.Geriitme: guc = .16f; perde = .65f; break;
            case Durum.Bekliyor: guc = .28f; perde = .7f; break;
            case Durum.Kalkis: guc = hedef < 3 ? .4f : 1; perde = hedef < 3 ? .78f : .85f + hiz / 220; break;
            case Durum.Hizmet:
            case Durum.Binis:
            case Durum.YolcuIniyor: guc = .05f; perde = 1.35f; break;     // yardımcı güç ünitesi
        }
        // ekran durduğunda motorlar geride kalsın
        if (Time.timeScale == 0) guc *= .15f;
        float boy = Mathf.Clamp(tip.Boy / 45f, .6f, 1.4f);
        motorSesi.volume = Mathf.MoveTowards(motorSesi.volume, guc * Mathf.Min(1, .6f + boy * .4f), Time.unscaledDeltaTime * .6f);
        motorSesi.pitch = Mathf.MoveTowards(motorSesi.pitch, perde * (tip.Pervane ? 1 : 1.15f - boy * .18f), Time.unscaledDeltaTime * .4f);
    }

    // ---------- hareket ----------
    float X => Havalimani.KapiX(kapi);
    Vector3 Park => new Vector3(X, 0, Havalimani.ParkZ);

    public void KapidaBaslat(float gecikme)
    {
        transform.position = Park;
        transform.rotation = Quaternion.identity;
        Gec(Durum.Hizmet);
        sayac = gecikme;
    }

    public void UzaktaBaslat(float gecikme) { Gec(Durum.Uzakta); sayac = gecikme; }
    public void BostaBaslat() { transform.position = Park; transform.rotation = Quaternion.identity; durum = Durum.Bosta; }

    void Gorunur(bool v) { foreach (var rr in GetComponentsInChildren<Renderer>()) rr.enabled = v; flas.enabled = v; }

    void Yol(params Vector3[] p) { yol.Clear(); yol.AddRange(p); hedef = 0; }

    void Gec(Durum d)
    {
        durum = d;
        float pz = Havalimani.PistZ, tz = Havalimani.TaksiZ;
        switch (d)
        {
            case Durum.Uzakta: Gorunur(false); sayac = Random.Range(18f, 45f); break;
            case Durum.Yaklasma:
                Gorunur(true); pisttekI = this; hiz = 68;
                transform.position = new Vector3(900, 130, pz);
                transform.rotation = Quaternion.Euler(0, -90, 0);
                break;
            case Durum.Inis: if (etkiSesi) { etkiSesi.PlayOneShot(Ses.Teker); etkiSesi.PlayOneShot(Ses.TersItki, .8f); } Yol(new Vector3(-250, 0, pz)); break;
            case Durum.TaksiGelis:
                Yol(new Vector3(-252, 0, pz + 12), new Vector3(-250, 0, tz - 12), new Vector3(-238, 0, tz), new Vector3(X - 14, 0, tz),
                    new Vector3(X - 4, 0, tz + 4), new Vector3(X, 0, tz + 16), Park);
                break;
            case Durum.YolcuIniyor: sayac = 16; YolcuKur(); break;
            case Durum.Hizmet: sayac = 14; Araclar(); break;
            case Durum.Binis: sayac = 28; YolcuKur(); if (etkiSesi) etkiSesi.PlayOneShot(Ses.Anons, .35f); break;
            case Durum.Geriitme:
                Yol(new Vector3(X, 0, tz + 20), new Vector3(X - 5, 0, tz + 7), new Vector3(X - 20, 0, tz));
                break;
            case Durum.TaksiGidis:
                Yol(new Vector3(258, 0, tz), new Vector3(269, 0, tz - 9), new Vector3(270, 0, pz + 26));
                break;
            case Durum.Kalkis:
                gurledi = false;
                pisttekI = this; hiz = 8;
                Yol(new Vector3(272, 0, pz + 8), new Vector3(286, 0, pz), new Vector3(255, 0, pz));
                break;
        }
    }

    // noktaları sırayla izler; bitince true
    bool Surus(float v, float donus, bool geri = false)
    {
        if (hedef >= yol.Count) return true;
        Vector3 p = transform.position, t = yol[hedef];
        Vector3 yon = t - p;
        float adim = v * Time.deltaTime;
        if (yon.magnitude <= adim + .05f) { transform.position = t; hedef++; return hedef >= yol.Count; }
        transform.position = p + yon.normalized * adim;
        var rot = Quaternion.LookRotation(geri ? -yon : yon);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, donus * Time.deltaTime);
        return false;
    }

    bool OndeUcakVar()
    {
        foreach (var u in hepsi)
        {
            if (u == this || (u.durum != Durum.TaksiGelis && u.durum != Durum.TaksiGidis && u.durum != Durum.Geriitme && u.durum != Durum.Bekliyor)) continue;
            Vector3 d = u.transform.position - transform.position;
            if (Mathf.Abs(d.z) < 9 && d.x > 0 && d.x < 48 && Mathf.Abs(transform.position.z - Havalimani.TaksiZ) < 6) return true;
        }
        return false;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        float pz = Havalimani.PistZ;
        MotorSesi();
        if (flasTop) flas.intensity = durum != Durum.Bosta && (durum >= Durum.Geriitme || durum <= Durum.TaksiGelis) && Mathf.Repeat(Time.time, 1.1f) < .12f ? 3 : 0;
        Vector3 p = transform.position;
        switch (durum)
        {
            case Durum.Uzakta:
                sayac -= dt;
                if (sayac <= 0 && pisttekI == null) Gec(Durum.Yaklasma);
                break;
            case Durum.Yaklasma:
                {
                    float x = p.x - hiz * dt;
                    float k = Mathf.InverseLerp(270, 900, x);
                    transform.position = new Vector3(x, 130 * k * Mathf.SmoothStep(0, 1, Mathf.Min(1, k * 4)), pz);
                    transform.rotation = Quaternion.Euler(x < 310 ? -5 : 2, -90, 0);
                    if (x <= 270) Gec(Durum.Inis);
                    break;
                }
            case Durum.Inis:
                hiz = Mathf.Max(16, hiz - 6f * dt);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, -90, 0), 6 * dt);
                if (Surus(hiz, 6)) { pisttekI = null; Gec(Durum.TaksiGelis); }
                break;
            case Durum.TaksiGelis:
                if (!OndeUcakVar() && Surus(hedef >= 5 ? 7 : 17, 60)) { transform.rotation = Quaternion.identity; Gec(Durum.YolcuIniyor); }
                break;
            case Durum.YolcuIniyor:
                sayac -= dt; Yolcular(false);
                if (sayac <= 0) Gec(Durum.Hizmet);
                break;
            case Durum.Hizmet:
                sayac -= dt; AracHareket(sayac > 5);
                if (sayac <= 0) Gec(Durum.Binis);
                break;
            case Durum.Binis:
                sayac -= dt; Yolcular(true); AracHareket(false);
                if (sayac <= 0 && TaksiBos()) { Temizle(); Gec(Durum.Geriitme); }
                break;
            case Durum.Geriitme:
                if (itici) itici.position = transform.position + transform.forward * (tip.Boy * olcek / 2 + 2);
                if (itici) itici.rotation = transform.rotation;
                if (Surus(5, 28, true)) { if (itici) Destroy(itici.gameObject); transform.rotation = Quaternion.Euler(0, 90, 0); Gec(Durum.TaksiGidis); }
                break;
            case Durum.TaksiGidis:
                if (!OndeUcakVar() && Surus(18, 60)) Gec(Durum.Bekliyor);
                break;
            case Durum.Bekliyor:
                if (pisttekI == null) Gec(Durum.Kalkis);
                break;
            case Durum.Kalkis:
                if (hedef < 3) { if (Surus(10, 50)) { transform.rotation = Quaternion.Euler(0, -90, 0); } }
                else
                {
                    if (!gurledi && etkiSesi) { gurledi = true; etkiSesi.PlayOneShot(Ses.Kalkis); }
                    hiz = Mathf.Min(86, hiz + 8.5f * dt);
                    float x = p.x - hiz * dt;
                    float y = p.y, burun = 0;
                    if (hiz > 52) { burun = Mathf.Lerp(0, 13, (hiz - 52) / 12); if (hiz > 58) y += (hiz - 52) * .75f * dt; }
                    transform.position = new Vector3(x, y, pz);
                    transform.rotation = Quaternion.Euler(-burun, -90, 0);
                    if (x < -250 && pisttekI == this) pisttekI = null;
                    if (x < -950) { ucusTamam = true; Gec(Durum.Uzakta); }
                }
                break;
        }
    }

    bool TaksiBos()
    {
        foreach (var u in hepsi)
            if (u != this && (u.durum == Durum.TaksiGelis || u.durum == Durum.TaksiGidis || u.durum == Durum.Geriitme)
                && u.transform.position.z < 8 && u.transform.position.x > X - 90 && u.transform.position.x < X + 30) return false;
        return true;
    }

    // ---------- yolcular ----------
    Vector3 KorukBas => new Vector3(X - 13, 3.4f, Havalimani.TerminalZ + 4);
    Vector3 KorukSon => new Vector3(X - 3.6f, 3.4f, Havalimani.ParkZ + 10);

    void YolcuKur()
    {
        Temizle();
        string[] ust = { "#c0392b", "#2471a3", "#1e8449", "#8e44ad", "#d68910", "#17202a", "#f2f3f4", "#e75480", "#117a65" };
        string[] ten = { "#f1c9a5", "#d9a066", "#a9714b", "#7a4a2e" };
        for (int i = 0; i < 22; i++)
        {
            var g = Yapi.Obj("yolcu", transform.parent, Vector3.zero).transform;
            var kiyafet = Yapi.Mat(ust[Random.Range(0, ust.Length)]);
            Yapi.Kutu(g, new Vector3(0, .95f, 0), new Vector3(.55f, .75f, .35f), kiyafet);
            Yapi.Kutu(g, new Vector3(0, .3f, 0), new Vector3(.42f, .6f, .25f), Yapi.Mat("#2c3e50"));
            Yapi.Kure(g, new Vector3(0, 1.58f, 0), .42f, Yapi.Mat(ten[Random.Range(0, ten.Length)]));
            if (i % 3 == 0) Yapi.Kutu(g, new Vector3(.55f, .35f, -.2f), new Vector3(.32f, .55f, .45f), Yapi.Mat(ust[Random.Range(0, ust.Length)]));
            g.gameObject.SetActive(false);
            yolcular.Add(g);
            yolcuT.Add(-i * .85f);
        }
    }

    void Yolcular(bool binis)
    {
        Vector3 a = binis ? KorukBas : KorukSon, b = binis ? KorukSon : KorukBas;
        float sure = Vector3.Distance(a, b) / 4.2f;
        for (int i = 0; i < yolcular.Count; i++)
        {
            yolcuT[i] += Time.deltaTime;
            float k = yolcuT[i] / sure;
            bool gor = k >= 0 && k <= 1;
            yolcular[i].gameObject.SetActive(gor);
            if (!gor) continue;
            Vector3 yan = Vector3.right * ((i % 3 - 1) * .45f);
            yolcular[i].position = Vector3.Lerp(a, b, k) + yan + Vector3.up * Mathf.Abs(Mathf.Sin(yolcuT[i] * 8)) * .08f;
            yolcular[i].rotation = Quaternion.LookRotation(b - a);
        }
    }

    void Temizle()
    {
        foreach (var y in yolcular) if (y) Destroy(y.gameObject);
        yolcular.Clear(); yolcuT.Clear();
        if (yakit && durum != Durum.YolcuIniyor) { Destroy(yakit.gameObject); yakit = null; }
        if (bagaj && durum != Durum.YolcuIniyor) { Destroy(bagaj.gameObject); bagaj = null; }
        if (durum == Durum.Binis)
        {
            itici = Yapi.Obj("itici", transform.parent, Vector3.zero).transform;
            Yapi.Kutu(itici, new Vector3(0, .8f, 0), new Vector3(3, 1.1f, 4.6f), Yapi.Mat("#e8b923", .4f));
            Yapi.Kutu(itici, new Vector3(0, 1.8f, 1.2f), new Vector3(2.4f, 1, 1.6f), Yapi.Mat("#17222c", .7f));
        }
    }

    // ---------- yer araçları ----------
    void Araclar()
    {
        if (yakit) Destroy(yakit.gameObject);
        if (bagaj) Destroy(bagaj.gameObject);
        var kok = transform.parent;
        var teker = Yapi.Mat("#15171a", .1f);
        yakit = Yapi.Obj("tanker", kok, Vector3.zero).transform;
        Yapi.Silindir(yakit, new Vector3(0, 2, -1), 2.6f, 6, Yapi.Mat("#eef1f3", .5f, .3f), Vector3.forward);
        Yapi.Kutu(yakit, new Vector3(0, 1.8f, 3), new Vector3(2.6f, 2.4f, 2), Yapi.Mat("#c0392b", .4f));
        foreach (float z in new[] { -3f, 0f, 3f }) Yapi.Silindir(yakit, new Vector3(0, .6f, z), 1.2f, 3, teker, Vector3.right);
        bagaj = Yapi.Obj("bagaj", kok, Vector3.zero).transform;
        Yapi.Kutu(bagaj, new Vector3(0, 1.1f, 4), new Vector3(2, 1.4f, 2.6f), Yapi.Mat("#e8b923", .4f));
        for (int n = 0; n < 3; n++)
        {
            Yapi.Kutu(bagaj, new Vector3(0, .8f, 1 - n * 2.7f), new Vector3(2, .35f, 2.3f), Yapi.Mat("#5d6d7e"));
            Yapi.Kutu(bagaj, new Vector3(0, 1.4f, 1 - n * 2.7f), new Vector3(1.7f, .9f, 1.9f), Yapi.Mat(n % 2 == 0 ? "#2471a3" : "#6e4b2a"));
            Yapi.Silindir(bagaj, new Vector3(0, .35f, 1 - n * 2.7f), .6f, 2.2f, teker, Vector3.right);
        }
        yakitK = bagajK = 0;
        AracHareket(true);
    }

    void AracHareket(bool geliyor)
    {
        if (!yakit || !bagaj) return;
        float hedefK = geliyor ? 1 : 0;
        yakitK = Mathf.MoveTowards(yakitK, hedefK, Time.deltaTime / 3.5f);
        bagajK = Mathf.MoveTowards(bagajK, hedefK, Time.deltaTime / 4.5f);
        yakit.position = Vector3.Lerp(new Vector3(X + 24, 0, 6), new Vector3(X + 11, 0, Havalimani.ParkZ - 7), yakitK);
        yakit.rotation = Quaternion.Euler(0, -12, 0);
        bagaj.position = Vector3.Lerp(new Vector3(X + 24, 0, 52), new Vector3(X + 6.5f, 0, Havalimani.ParkZ + 9), bagajK);
        bagaj.rotation = Quaternion.Euler(0, 190, 0);
    }

    // sıradaki olay (iniş mi, kalkış mı) ve yaklaşık kaç saniye sonra
    public (bool inis, float sn) Sonraki()
    {
        float s = Mathf.Max(0, sayac);
        switch (durum)
        {
            case Durum.Uzakta: return (true, s + 9);
            case Durum.Yaklasma: return (true, Mathf.Max(0, (transform.position.x - 270) / 68));
            case Durum.Inis: return (true, 0);
            case Durum.TaksiGelis: return (false, 95);
            case Durum.YolcuIniyor: return (false, s + 72);
            case Durum.Hizmet: return (false, s + 58);
            case Durum.Binis: return (false, s + 30);
            case Durum.Geriitme: return (false, 26);
            case Durum.TaksiGidis: return (false, 14);
            case Durum.Bekliyor: return (false, 8);
            default: return (false, 0);
        }
    }

    public string DurumYazi
    {
        get
        {
            switch (durum)
            {
                case Durum.Bosta: return "Rota bekliyor";
                case Durum.Uzakta: return "Seyirde";
                case Durum.Yaklasma: return "Yaklaşmada";
                case Durum.Inis: return "İniş yaptı";
                case Durum.TaksiGelis: return "Kapıya geliyor";
                case Durum.YolcuIniyor: return "Yolcu iniyor";
                case Durum.Hizmet: return "Yakıt ve bagaj";
                case Durum.Binis: return "Biniş";
                case Durum.Geriitme: return "Geri itiliyor";
                case Durum.TaksiGidis: return "Piste gidiyor";
                case Durum.Bekliyor: return "Pist bekliyor";
                default: return "Kalkış";
            }
        }
    }
}
