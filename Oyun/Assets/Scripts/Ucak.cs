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
    Transform itici;
    Light flas;
    GameObject flasTop;

    public static readonly Ucak[] pistte = new Ucak[5];   // her pistte aynı anda tek uçak
    public int pist;
    public static int BosPist()
    {
        for (int i = 0; i < Havalimani.PistSayisi; i++) if (!pistte[i]) return i;
        return -1;
    }
    public void PistiBirak() { for (int i = 0; i < pistte.Length; i++) if (pistte[i] == this) pistte[i] = null; }
    float PZ => Havalimani.PistKonum(pist);

    // ---------- kule ve yer hizmeti ----------
    public static bool kuleElle, yerElle;      // izinler / araçlar oyuncuda mı
    public enum Izin { Yok, Inis, GeriItme, Taksi, Kalkis }
    public Izin sonIstek;
    public float bekleme, sustur, ekSure;
    public bool gecikti, pasGeciyor, yakitSorusu, soruIstegi;
    public int soru = -1;
    public readonly int[] hizmet = new int[4];          // 0 bekliyor, 1 sürüyor, 2 tamam
    public readonly float[] hizmetKalan = new float[4];
    static readonly float[] HizmetSuresi = { 28, 22, 18, 14 };
    bool taksiIzni, kalkisIzni, geriIzni;
    bool Bizim => yabanci == null;

    public Izin Istek
    {
        get
        {
            if (!kuleElle) return Izin.Yok;
            if (durum == Durum.Uzakta) return sayac <= 0 && !ucusTamam ? Izin.Inis : Izin.Yok;
            if (durum == Durum.Bekliyor) return Izin.Kalkis;
            if (durum == Durum.Kalkis) return kalkisIzni ? Izin.Yok : Izin.Kalkis;
            if (!Bizim) return Izin.Yok;
            if (durum == Durum.Binis) return sayac <= 0 && !geriIzni ? Izin.GeriItme : Izin.Yok;
            return durum == Durum.TaksiGidis && !taksiIzni ? Izin.Taksi : Izin.Yok;
        }
    }
    public bool YerdeBekliyor => yerElle && Bizim && durum == Durum.Hizmet;

    public void InisIzni(int i) { if (durum != Durum.Uzakta || pistte[i]) return; pist = i; Gec(Durum.Yaklasma); }
    public void GeriItmeIzni() { geriIzni = true; }
    public void TaksiIzni(int i) { pist = i; taksiIzni = true; YolKur(); }
    public void PisteGir() { if (durum == Durum.Bekliyor && !pistte[pist]) Gec(Durum.Kalkis); }
    public void KalkisIzni() { if (durum == Durum.Bekliyor) { if (pistte[pist]) return; Gec(Durum.Kalkis); } kalkisIzni = true; }
    public void PasGec() { pasGeciyor = true; }
    public void HizmetBaslat(int i)
    {
        if (durum != Durum.Hizmet || hizmet[i] != 0) return;
        hizmet[i] = 1; hizmetKalan[i] = HizmetSuresi[i];
        AracEkle(i);
    }
    public void BinisBaslat() { if (durum == Durum.Hizmet) Gec(Durum.Binis); }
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
    void OnDestroy() { hepsi.Remove(this); PistiBirak(); }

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
    public bool ozel;                 // VIP iş jeti: kapı yerine kendi apronunda durur
    public Vector3 ozelPark;
    public bool Uydu => !ozel && Havalimani.Uydude(kapi);          // uydu terminal kapısı: burun öbür yöne bakar
    float Dz => !ozel && Havalimani.Uydu2de(kapi) ? Havalimani.Uydu2Dz : 0;     // ikinci iskelenin kaydırması
    float TZ => Havalimani.TaksiZ + Dz;
    float X => ozel ? ozelPark.x : Havalimani.KapiX(kapi);
    Vector3 Park => ozel ? ozelPark : new Vector3(X, 0, (Uydu ? Havalimani.UyduParkZ : Havalimani.ParkZ) + Dz);
    Quaternion ParkYon => Quaternion.Euler(0, Uydu ? 180 : 0, 0);
    public void OzelGonder() { if (durum == Durum.Bosta) Gec(Durum.TaksiGidis); }
    public void Gorevde() { Gec(Durum.Uzakta); ucusTamam = true; sayac = 0; }
    public void Don() { if (durum == Durum.Uzakta && ucusTamam) { ucusTamam = false; sayac = 3; } }

    public void KapidaBaslat(float gecikme)
    {
        transform.position = Park;
        transform.rotation = ParkYon;
        Gec(Durum.Hizmet);
        sayac = gecikme;
    }

    public void UzaktaBaslat(float gecikme) { Gec(Durum.Uzakta); sayac = gecikme; }
    public void BostaBaslat() { transform.position = Park; transform.rotation = ParkYon; durum = Durum.Bosta; }

    void Gorunur(bool v) { foreach (var rr in GetComponentsInChildren<Renderer>()) rr.enabled = v; flas.enabled = v; }

    void Yol(params Vector3[] p) { yol.Clear(); yol.AddRange(p); hedef = 0; }

    void Gec(Durum d)
    {
        durum = d;
        float pz = PZ, tz = TZ, s = Uydu ? -1 : 1;
        switch (d)
        {
            case Durum.Uzakta: Gorunur(false); sayac = Random.Range(30f, 70f); break;
            case Durum.Yaklasma:
                Gorunur(true); pistte[pist] = this; hiz = 68; pasGeciyor = false;
                pz = PZ;
                transform.position = new Vector3(900, 130, pz);
                transform.rotation = Quaternion.Euler(0, -90, 0);
                break;
            case Durum.Inis: if (etkiSesi) { etkiSesi.PlayOneShot(Ses.Teker); etkiSesi.PlayOneShot(Ses.TersItki, .8f); } Yol(new Vector3(-250, 0, pz)); break;
            case Durum.TaksiGelis when ozel:
                Yol(new Vector3(-252, 0, pz + 12), new Vector3(-250, 0, tz - 12), new Vector3(-238, 0, tz), new Vector3(X - 18, 0, tz), new Vector3(X - 2, 0, tz - 8), Park);
                break;
            case Durum.TaksiGelis:
                Yol(new Vector3(-252, 0, pz + 12), new Vector3(-250, 0, tz - 12), new Vector3(-238, 0, tz), new Vector3(X - 14, 0, tz),
                    new Vector3(X - 4, 0, tz + 4 * s), new Vector3(X, 0, tz + 16 * s), Park);
                break;
            case Durum.YolcuIniyor: sayac = 22; YolcuKur(); break;
            case Durum.Hizmet:
                sayac = 20; AraclariKaldir(); soru = -1; ekSure = 0; yakitSorusu = false;
                for (int i = 0; i < 4; i++) hizmet[i] = 0;
                if (yerElle && Bizim) soruIstegi = Random.value < .45f;
                else for (int i = 0; i < 4; i++) AracEkle(i);
                break;
            case Durum.Binis: AraclariKaldir(); geriIzni = false; sayac = 34; YolcuKur(); if (etkiSesi) etkiSesi.PlayOneShot(Ses.Anons, .35f); break;
            case Durum.Geriitme:
                Yol(new Vector3(X, 0, tz + 20 * s), new Vector3(X - 5, 0, tz + 7 * s), new Vector3(X - 20, 0, tz));
                break;
            case Durum.TaksiGidis:
                taksiIzni = !kuleElle || !Bizim; YolKur();
                break;
            case Durum.Kalkis:
                gurledi = false; kalkisIzni = !kuleElle;
                pistte[pist] = this; hiz = 8;
                Yol(new Vector3(272, 0, pz + 8), new Vector3(286, 0, pz), new Vector3(255, 0, pz));
                break;
        }
    }

    void YolKur()
    {
        Yol(new Vector3(258, 0, TZ), new Vector3(269, 0, TZ - 9), new Vector3(270, 0, PZ + 19 + tip.Boy * olcek * .5f));     // burun pist kenarının dışında bekler
        // jet önce apronundan taksi yoluna çıkar
        if (ozel && transform.position.z < Havalimani.TaksiZ - 5) yol.Insert(0, new Vector3(transform.position.x + 12, 0, Havalimani.TaksiZ));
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
            if (Mathf.Abs(d.z) < 9 && d.x > 0 && d.x < 48 && Mathf.Abs(transform.position.z - TZ) < 6) return true;
        }
        return false;
    }

    // Yerde ilerlerken burnun önünde başka bir uçak varsa bekler (gövde ve kanat izine bakılır).
    float engelSure;
    bool Engelli()
    {
        Vector3 nokta = transform.position + transform.forward * (tip.Boy * olcek * .5f + 6f);
        Vector3 kanat = transform.right * (tip.Kanat * olcek * .5f), govdeOrta = transform.position + transform.forward * 3f;
        bool var_ = false;
        foreach (var u in hepsi)
        {
            if (u == this || u.durum == Durum.Uzakta || u.durum == Durum.Yaklasma || u.durum == Durum.Inis || (u.durum == Durum.Kalkis && u.hedef >= 3)) continue;
            if (u.transform.position.y > 2) continue;
            Vector3 l = Quaternion.Inverse(u.transform.rotation) * (nokta - u.transform.position);
            float uz = u.tip.Boy * u.olcek * .5f + 2, uk = u.tip.Kanat * u.olcek * .5f;
            if ((Mathf.Abs(l.x) < 5 && Mathf.Abs(l.z) < uz) || (Mathf.Abs(l.x) < uk && Mathf.Abs(l.z) < 7)) { var_ = true; break; }
            // kanat uçları başka bir uçağın gövdesine değmesin
            foreach (var uc in new[] { govdeOrta + kanat, govdeOrta - kanat })
            {
                Vector3 w = Quaternion.Inverse(u.transform.rotation) * (uc - u.transform.position);
                if (Mathf.Abs(w.x) < 4 && Mathf.Abs(w.z) < uz) { var_ = true; break; }
            }
            if (var_) break;
        }
        if (!var_) { engelSure = 0; return false; }
        engelSure += Time.deltaTime;
        return engelSure < 10;               // çok beklerse geçer, kilitlenme olmasın
    }

    void Update()
    {
        float dt = Time.deltaTime;
        float pz = PZ;
        MotorSesi();
        if (flasTop) flas.intensity = durum != Durum.Bosta && (durum >= Durum.Geriitme || durum <= Durum.TaksiGelis) && Mathf.Repeat(Time.time, 1.1f) < .12f ? 3 : 0;
        Vector3 p = transform.position;
        switch (durum)
        {
            case Durum.Uzakta:
                if (ozel && ucusTamam) break;           // görevi bitene kadar dönmez
                sayac -= dt;
                // kendi uçaklarımız kalktıktan sonra geri döner
                if (sayac <= 0 && yabanci == null) ucusTamam = false;
                if (sayac <= 0 && !kuleElle && BosPist() >= 0) { pist = BosPist(); Gec(Durum.Yaklasma); }
                break;
            case Durum.Yaklasma:
                {
                    float x = p.x - hiz * dt;
                    if (pasGeciyor)
                    {
                        transform.position = new Vector3(x, p.y + 17 * dt, pz);
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(-11, -90, 0), 20 * dt);
                        if (x < 0) PistiBirak();
                        if (x < -700) { PistiBirak(); Gec(Durum.Uzakta); sayac = 15; }
                        break;
                    }
                    float k = Mathf.InverseLerp(270, 900, x);
                    transform.position = new Vector3(x, 130 * k * Mathf.SmoothStep(0, 1, Mathf.Min(1, k * 4)), pz);
                    transform.rotation = Quaternion.Euler(x < 310 ? -5 : 2, -90, 0);
                    if (x <= 270) Gec(Durum.Inis);
                    break;
                }
            case Durum.Inis:
                hiz = Mathf.Max(16, hiz - 6f * dt);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, -90, 0), 6 * dt);
                if (Surus(hiz, 6)) { PistiBirak(); Gec(Durum.TaksiGelis); }
                break;
            case Durum.TaksiGelis:
                if (!OndeUcakVar() && !Engelli() && Surus(hedef >= 5 ? 7 : 17, 60)) { transform.rotation = ParkYon; if (ozel) durum = Durum.Bosta; else Gec(Durum.YolcuIniyor); }
                break;
            case Durum.YolcuIniyor:
                sayac -= dt; Yolcular(false);
                if (sayac <= 0) Gec(Durum.Hizmet);
                break;
            case Durum.Hizmet:
                AracHareket(dt);
                ekSure = Mathf.Max(0, ekSure - dt);
                if (yerElle && Bizim)
                {
                    for (int i = 0; i < 4; i++)
                        if (hizmet[i] == 1 && (hizmetKalan[i] -= dt) <= 0) hizmet[i] = 2;
                    break;
                }
                sayac -= dt;
                if (sayac <= 0) Gec(Durum.Binis);
                break;
            case Durum.Binis:
                sayac -= dt; Yolcular(true);
                if (sayac <= 0 && (!kuleElle || !Bizim || geriIzni) && TaksiBos()) { Temizle(); Gec(Durum.Geriitme); }
                break;
            case Durum.Geriitme:
                if (itici) itici.position = transform.position + transform.forward * (tip.Boy * olcek / 2 + 2);
                if (itici) itici.rotation = transform.rotation;
                if (Surus(5, 28, true)) { if (itici) Destroy(itici.gameObject); transform.rotation = Quaternion.Euler(0, 90, 0); Gec(Durum.TaksiGidis); }
                break;
            case Durum.TaksiGidis:
                if ((taksiIzni || !kuleElle) && !OndeUcakVar() && !Engelli() && Surus(18, 60)) Gec(Durum.Bekliyor);
                break;
            case Durum.Bekliyor:
                if (!kuleElle && !pistte[pist]) Gec(Durum.Kalkis);
                break;
            case Durum.Kalkis:
                if (hedef < 3) { if (Surus(10, 50)) { transform.rotation = Quaternion.Euler(0, -90, 0); } }
                else if (kalkisIzni || !kuleElle)
                {
                    if (!gurledi && etkiSesi) { gurledi = true; etkiSesi.PlayOneShot(Ses.Kalkis); }
                    hiz = Mathf.Min(86, hiz + 8.5f * dt);
                    float x = p.x - hiz * dt;
                    float y = p.y, burun = 0;
                    if (hiz > 52) { burun = Mathf.Lerp(0, 13, (hiz - 52) / 12); if (hiz > 58) y += (hiz - 52) * .75f * dt; }
                    transform.position = new Vector3(x, y, pz);
                    transform.rotation = Quaternion.Euler(-burun, -90, 0);
                    if (x < -250) PistiBirak();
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
    Vector3 KorukBas => Uydu ? new Vector3(X + 13, 3.4f, Havalimani.UyduIskeleZ + Dz) : new Vector3(X - 13, 3.4f, Havalimani.TerminalZ + 4);
    Vector3 KorukSon => Uydu ? new Vector3(X + 3.6f, 3.4f, Havalimani.UyduParkZ + Dz - 10) : new Vector3(X - 3.6f, 3.4f, Havalimani.ParkZ + 10);

    void YolcuKur()
    {
        Temizle();
        if (tip.Kargo) return;                 // kargo uçağında yolcu yok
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
        if (durum == Durum.Binis)
        {
            itici = Yapi.Obj("itici", transform.parent, Vector3.zero).transform;
            ModelDosyasi.Ekle(itici, "itici");
        }
    }

    // ---------- yer araçları ----------
    class Arac_ { public Transform t; public int is_; public float k; }
    readonly List<Arac_> araclar = new List<Arac_>();

    void AraclariKaldir() { foreach (var a in araclar) if (a.t) Destroy(a.t.gameObject); araclar.Clear(); }
    void AracEkle(int i)
    {
        string[] model = { "tanker", "bagaj", "ikram", "temizlik" };
        var a = new Arac_ { is_ = i, t = Yapi.Obj(model[i], transform.parent, Vector3.zero).transform };
        ModelDosyasi.Ekle(a.t, model[i]);
        araclar.Add(a);
        AracHareket(0);
    }

    void AracHareket(float dt)
    {
        float pz = Havalimani.ParkZ;
        foreach (var a in araclar)
        {
            // iş bitince araç geldiği yere döner
            bool gidiyor = yerElle && Bizim ? hizmet[a.is_] == 2 : sayac <= 5;
            a.k = Mathf.MoveTowards(a.k, gidiyor ? 0 : 1, dt / 4f);
            a.t.gameObject.SetActive(a.k > 0 || !gidiyor);
            Vector3 bas, son; float yon;
            switch (a.is_)
            {
                case 0: bas = new Vector3(X + 24, 0, 6); son = new Vector3(X + 11, 0, pz - 7); yon = -12; break;
                case 1: bas = new Vector3(X + 24, 0, 52); son = new Vector3(X + 6.5f, 0, pz + 9); yon = 190; break;
                case 2: bas = new Vector3(X - 30, 0, 12); son = new Vector3(X - 7, 0, pz - 3); yon = 55; break;
                default: bas = new Vector3(X - 32, 0, 38); son = new Vector3(X - 10, 0, pz + 5); yon = 95; break;
            }
            if (Uydu)
            {
                Vector3 Ay(Vector3 v) => new Vector3(2 * X - v.x, 0, Havalimani.UyduParkZ - (v.z - Havalimani.ParkZ) + Dz);
                bas = Ay(bas); son = Ay(son); yon += 180;
            }
            a.t.position = Vector3.Lerp(bas, son, a.k);
            a.t.rotation = Quaternion.Euler(0, yon, 0);
        }
    }

    // sıradaki olay (iniş mi, kalkış mı) ve yaklaşık kaç saniye sonra
    public (bool inis, float sn) Sonraki()
    {
        float s = Mathf.Max(0, sayac);
        switch (durum)
        {
            case Durum.Uzakta: return (!ucusTamam, s + 9);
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
                case Durum.Bosta: return ozel ? "Apronda" : "Rota bekliyor";
                case Durum.Uzakta: return Istek == Izin.Inis ? "Beklemede, iniş izni istiyor" : "Seyirde";
                case Durum.Yaklasma: return pasGeciyor ? "Pas geçiyor" : "Yaklaşmada";
                case Durum.Inis: return "İniş yaptı";
                case Durum.TaksiGelis: return "Kapıya geliyor";
                case Durum.YolcuIniyor: return "Yolcu iniyor";
                case Durum.Hizmet: return YerdeBekliyor ? "Yer hizmeti bekliyor" : "Yakıt ve bagaj";
                case Durum.Binis: return "Biniş";
                case Durum.Geriitme: return "Geri itiliyor";
                case Durum.TaksiGidis: return "Piste gidiyor";
                case Durum.Bekliyor: return "Pist bekliyor";
                case Durum.Kalkis when Istek == Izin.Kalkis: return "Pistte bekliyor";
                default: return "Kalkış";
            }
        }
    }
}
