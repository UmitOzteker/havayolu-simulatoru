using UnityEngine;

// Helikopterler: kendi pistinden şehre gidip gelen şirket helikopterleri ve şehrin üstünde tur atan haber helikopteri.
public class Helikopter : MonoBehaviour
{
    public enum Hal { Yerde, KalkisBekliyor, Cikis, Uzakta, Donus, InisBekliyor, Alcalma }
    public Hal hal;
    public string ad;
    public bool turda;                    // sadece tur atan (izin istemez)
    public Vector3 pad;
    public float sayac, bekleme;
    public bool soylendi;
    Transform rotor, kuyruk;
    AudioSource ses;
    float donusHizi, aci;
    const float Yukseklik = 42;

    public static Helikopter Olustur(Transform kok, Vector3 pad, Material boya, string ad, bool turda)
    {
        var g = Yapi.Obj(ad, kok, pad);
        var h = g.AddComponent<Helikopter>();
        h.pad = pad; h.ad = ad; h.turda = turda;
        System.Func<string, Material> ozel = m => m == "Boya" ? boya : null;
        ModelDosyasi.Ekle(g.transform, "heli", ozel);
        h.rotor = Yapi.Obj("rotor", g.transform, new Vector3(0, 4.35f, 0)).transform;
        ModelDosyasi.Ekle(h.rotor, "rotor");
        h.kuyruk = Yapi.Obj("kuyrukrotor", g.transform, new Vector3(.3f, 3.2f, -6.9f)).transform;
        ModelDosyasi.Ekle(h.kuyruk, "kuyrukrotor");
        g.transform.localScale = Vector3.one * 1.25f;
        g.transform.rotation = Quaternion.Euler(0, 180, 0);
        h.sayac = Random.Range(8f, 30f);
        h.aci = Random.value * 6;
        return h;
    }

    void Start()
    {
        ses = Ses.Kaynak(gameObject, Ses.Heli, true);
        ses.volume = 0; ses.maxDistance = 650; ses.Play();
    }

    public bool IzinIstiyor => !turda && Ucak.kuleElle && (hal == Hal.KalkisBekliyor || hal == Hal.InisBekliyor);

    public void IzinVer()
    {
        if (hal == Hal.KalkisBekliyor) hal = Hal.Cikis;
        else if (hal == Hal.InisBekliyor) hal = Hal.Alcalma;
        bekleme = 0; soylendi = false;
    }

    bool Git(Vector3 hedef, float v, bool bak = true)
    {
        var p = transform.position;
        var yon = hedef - p;
        float adim = v * Time.deltaTime;
        if (yon.magnitude <= adim + .05f) { transform.position = hedef; return true; }
        transform.position = p + yon.normalized * adim;
        var duz = new Vector3(yon.x, 0, yon.z);
        if (bak && duz.sqrMagnitude > 1)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(duz) * Quaternion.Euler(7, 0, 0), 55 * Time.deltaTime);
        return false;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bool donsun = turda || hal != Hal.Yerde;
        donusHizi = Mathf.MoveTowards(donusHizi, donsun ? 1600 : 0, 500 * dt);
        rotor.Rotate(0, donusHizi * dt, 0, Space.Self);
        kuyruk.Rotate(donusHizi * 1.7f * dt, 0, 0, Space.Self);
        if (ses)
        {
            ses.volume = Mathf.MoveTowards(ses.volume, Time.timeScale == 0 ? 0 : donusHizi / 1600 * .55f, Time.unscaledDeltaTime);
            ses.pitch = .6f + donusHizi / 4000;
        }
        if (turda)
        {
            aci += dt * .09f;
            var p = new Vector3(Mathf.Cos(aci) * 260, 95 + Mathf.Sin(aci * 2.3f) * 10, 300 + Mathf.Sin(aci) * 150);
            var ileri = new Vector3(-Mathf.Sin(aci) * 260, 0, Mathf.Cos(aci) * 150);
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(ileri) * Quaternion.Euler(6, 0, -8);
            return;
        }
        var ust = pad + Vector3.up * Yukseklik;
        var sehir = new Vector3(pad.x - 120, 90, 800);
        switch (hal)
        {
            case Hal.Yerde:
                if ((sayac -= dt) <= 0) hal = Hal.KalkisBekliyor;
                break;
            case Hal.KalkisBekliyor:
                if (!Ucak.kuleElle) hal = Hal.Cikis;
                break;
            case Hal.Cikis:
                bool yuksek = transform.position.y > Yukseklik - 1;
                if (Git(yuksek ? sehir : ust, yuksek ? 38 : 9, yuksek) && yuksek) { hal = Hal.Uzakta; sayac = Random.Range(25f, 55f); }
                break;
            case Hal.Uzakta:
                if ((sayac -= dt) <= 0) hal = Hal.Donus;
                break;
            case Hal.Donus:
                if (Git(ust, 36)) hal = Hal.InisBekliyor;
                break;
            case Hal.InisBekliyor:
                transform.position = ust + Vector3.up * Mathf.Sin(Time.time * 1.4f) * .8f;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, 180, 0), 30 * dt);
                if (!Ucak.kuleElle) hal = Hal.Alcalma;
                break;
            case Hal.Alcalma:
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, 180, 0), 45 * dt);
                if (Git(pad, 7, false)) { hal = Hal.Yerde; sayac = Random.Range(20f, 45f); }
                break;
        }
    }

    public string DurumYazi => hal == Hal.KalkisBekliyor ? "Kalkış izni bekliyor" : hal == Hal.InisBekliyor ? "Havada, iniş izni bekliyor" :
        hal == Hal.Cikis ? "Kalkıyor" : hal == Hal.Alcalma ? "İniyor" : hal == Hal.Yerde ? "Yerde" : "Seferde";
}
