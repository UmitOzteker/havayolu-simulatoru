# Helikopterler ve iş jetleri. uret.py içinden çalıştırılır; ölçüler OzelVeri.cs tablosundan okunur.
import math, re


def ozel_tipler():
    with open(os.path.join(KOK, "Oyun", "Assets", "Scripts", "OzelVeri.cs"), encoding="utf-8-sig") as d:
        veri = re.search(r'const string OzelVeriler = @"(.*?)";', d.read(), re.S).group(1)
    for satir in veri.strip().splitlines():
        f = satir.strip().split("|")
        yield dict(kod=f[0], heli=f[3] == "h", koltuk=int(f[4]), boy=float(f[8]), aciklik=float(f[9]), cap=float(f[10]), motor=float(f[11]), ayar=f[12])


def kol(m, mat, a, b, r, n=8):
    """a'dan b'ye boru."""
    fark = cik(b, a)
    silindir(m, mat, carp(top(a, b), .5), fark, r, math.sqrt(sum(q * q for q in fark)), n)


def pala(m, mat, y, aci, bas, son, veter, kalin=.05):
    c, s = math.cos(aci), math.sin(aci)

    def p(u, v, h): return (c * u - s * v, y + h, s * u + c * v)
    v = [p(bas, -veter / 2, 0), p(son, -veter / 2, 0), p(son, veter / 2, 0), p(bas, veter / 2, 0),
         p(bas, -veter / 2, kalin), p(son, -veter / 2, kalin), p(son, veter / 2, kalin), p(bas, veter / 2, kalin)]
    f = [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    m.ekle(mat, v, f, True, 30)


def helikopter(t):
    """Burnu +z, rotor mili z = 0, zemin y = 0. Gövde, rotor ve kuyruk rotoru ayrı döner."""
    m = Model()
    n, tip, inis = int(t["ayar"][0]), t["ayar"][1], t["ayar"][2]
    L, R, w = t["boy"], t["aciklik"] / 2, t["cap"]
    lc = L * .56                              # kabin boyu
    a, b = w / 2, min(w * .56, w / 2 + .12)   # yarım genişlik / yükseklik
    taban = .62 + w * .12
    cy = taban + b
    burun = lc * .55
    kesit = [(burun, .04, .04, cy - b * .3), (burun - lc * .06, a * .5, b * .45, cy - b * .24), (burun - lc * .18, a * .86, b * .82, cy - b * .08),
             (burun - lc * .36, a, b, cy), (-lc * .12, a, b, cy), (-lc * .3, a * .88, b * .9, cy + b * .06),
             (-lc * .45, a * .55, b * .6, cy + b * .28), (-lc * .56, a * .22, b * .26, cy + b * .45)]
    y = Yuzey(yumusat(list(reversed(kesit))))
    govde(m, "Govde", y, 40)
    for s in (-1, 1):
        # ön camlar ve kapı camları
        y.yama(m, "Cam", s, 1.012, (burun - lc * .05, 4), (burun - lc * .07, 78), (burun - lc * .3, 80), (burun - lc * .33, 4), 8, 8)
        adet = 1 if t["koltuk"] <= 4 else 2 if t["koltuk"] <= 8 else 3 if t["koltuk"] <= 14 else 5
        z0, z1 = burun - lc * .38, -lc * .3
        boy = (z0 - z1) / adet
        for k in range(adet):
            zz = z0 - boy * (k + .5)
            y.yama(m, "Cam", s, 1.014, (zz + boy * .38, 52), (zz + boy * .38, 92), (zz - boy * .38, 92), (zz - boy * .38, 52), 3, 5)
        y.yama(m, "Serit", s, 1.008, (-lc * .5, 100), (-lc * .5, 116), (burun - lc * .12, 116), (burun - lc * .12, 100), 24, 2)
        y.yama(m, "Kuyruk", s, 1.007, (-lc * .5, 118), (-lc * .5, 178), (burun - lc * .1, 178), (burun - lc * .1, 118), 24, 4)

    # motor kaportası, egzoz ve rotor mili
    ust = cy + b
    kutu(m, "Govde", (0, ust + .18, -lc * .13), (a * 1.25, .55, lc * .5), .24)
    for s in (-1, 1) if t["koltuk"] > 5 else (1,):
        silindir(m, "Metal", (s * a * .38, ust + .24, -lc * .4), (0, .12, -1), .16, .5, 12)
        kutu(m, "Koyu", (s * a * .64, ust + .2, -lc * .02), (.06, .26, lc * .16), .02)
    rotorY = ust + .45 + R * .07
    silindir(m, "Metal", (0, (ust + rotorY) / 2, 0), (0, 1, 0), .13 + R * .008, rotorY - ust, 12)

    # kuyruk
    zk = -(L - burun)                        # kuyruk ucu
    ky0, ky1 = cy + b * .42, cy + b * .62
    kr = (0, 0, 0)
    krR = R * .19
    if tip != "k":
        kalin_ = a * (.36 if tip == "n" else .24)
        halkalar = []
        for u in (0, .35, .7, 1):
            z = ara(-lc * .45, zk, u)
            rr = ara(kalin_ * 1.35, kalin_ * .5 if tip != "n" else kalin_ * .8, u)
            yy = ara(ky0, ky1, u)
            halkalar.append([(math.sin(i / 20 * math.tau) * rr, yy + math.cos(i / 20 * math.tau) * rr, z) for i in range(20)])
        dokum(m, "Govde", halkalar, True, 50)
        fin = R * (.25 if tip == "f" else .2)
        kanat(m, "Kuyruk", [((0, ky1, zk + fin * 1.15), fin * 1.05, .12, (1, 0, 0)), ((0, ky1 + fin * 1.3, zk + fin * .45), fin * .6, .07, (1, 0, 0))])
        kanat(m, "Kuyruk", [((0, ky1, zk + fin * .85), fin * .55, .08, (1, 0, 0)), ((0, ky1 - fin * .62, zk + fin * .4), fin * .35, .05, (1, 0, 0))])
        zs = ara(-lc * .45, zk, .68)
        for s in (-1, 1):
            kanat(m, "Govde", [((s * .08, ara(ky0, ky1, .68), zs), R * .11, .07, (0, 1, 0)), ((s * R * .24, ara(ky0, ky1, .68), zs - R * .04), R * .07, .04, (0, 1, 0))])
        if tip == "r":
            kr = (a * .24 + .2, ky1 + fin * .55, zk + fin * .45)
            silindir(m, "Metal", (kr[0] / 2, kr[1], kr[2]), (1, 0, 0), .08, kr[0], 8)
        elif tip == "f":
            kr = (0, ky1 + fin * .42, zk + fin * .62)
            krR = fin * .42
            for s in (-1, 1):
                donel(m, "Metal", (s * .1, kr[1], kr[2]), (s, 0, 0), [(0, krR * 1.18), (.03, krR * 1.1), (.04, krR)], 24, kapak=False)
                donel(m, "Koyu", (s * .095, kr[1], kr[2]), (s, 0, 0), [(0, krR), (.005, .01)], 24, kapak=False)
        else:
            donel(m, "Koyu", (0, ky1, zk), (0, 0, -1), [(0, kalin_ * .8), (.25, kalin_ * .5)], 16)
    else:                                    # eş eksenli: kuyruk rotoru yok, çift dikey yüzey
        zt = zk + .6
        for s in (-1, 1):
            kol(m, "Govde", (s * a * .4, ky0, -lc * .4), (s * a * .7, ky1, zt), a * .16)
            kanat(m, "Kuyruk", [((s * a * .9, ky1 - .5, zt + .6), 1.2, .1, (1, 0, 0)), ((s * a * .9, ky1 + 1.2, zt + .2), .8, .07, (1, 0, 0))])
        kutu(m, "Govde", (0, ky1, zt), (a * 1.9, .12, .8), .05)

    # iniş düzeni
    if inis == "s":
        for s in (-1, 1):
            x = s * a * 1.08
            on, arka = burun - lc * .3, -lc * .34
            kol(m, "Koyu", (x, .12, on), (x, .12, arka), .07, 10)
            kol(m, "Koyu", (x, .12, on), (x, .34, on + .45), .07, 10)
            for z in (on - lc * .12, arka + lc * .12):
                kol(m, "Metal", (x, .14, z), (s * a * .6, taban + b * .25, z), .06)
    else:
        tr = .22 + R * .018
        for s in (-1, 1):
            x, z = s * a * 1.12, -lc * .2
            kol(m, "Metal", (s * a * .7, taban + b * .3, z), (x, tr, z), .09)
            teker(m, (x, tr, z), tr, tr * .7)
            if w > 2:
                kutu(m, "Govde", (s * a * 1.02, taban + b * .28, z), (a * .34, b * .34, lc * .24), .16)
        z = burun - lc * .24
        kol(m, "Metal", (0, taban + b * .2, z), (0, tr * .8, z), .08)
        teker(m, (0, tr * .8, z), tr * .8, tr * .5)
    silindir(m, "Cam", (0, cy - b * .62, burun - lc * .2), (0, 0, 1), .1, .12, 10)

    # rotor (kendi merkezinde)
    rm = Model()
    silindir(rm, "Metal", (0, 0, 0), (0, 1, 0), .18 + R * .012, .24, 14)
    veter = .16 + R * .028
    katlar = (0, 1.15) if tip == "k" else (0,)
    for kat, yy in enumerate(katlar):
        for k in range(n):
            aci = k / n * math.tau + kat * math.pi / n + .3
            pala(rm, "Metal", yy, aci, .2, R * .16, veter * .4, .08)
            pala(rm, "Koyu", yy, aci, R * .16, R * .93, veter)
            pala(rm, "Sari", yy, aci, R * .93, R, veter)
    if tip == "k":
        silindir(rm, "Metal", (0, .6, 0), (0, 1, 0), .13, 1.2, 12)
        silindir(rm, "Metal", (0, 1.15, 0), (0, 1, 0), .24, .2, 14)

    km = None
    if tip in "rf":
        km = Model()
        silindir(km, "Metal", (0, 0, 0), (1, 0, 0), .09, .16, 10)
        adet = 8 if tip == "f" else 2 if n <= 3 else 4
        for k in range(adet):
            aci = k / adet * math.tau
            c, s_ = math.cos(aci), math.sin(aci)

            def p(u, v, h): return (h, c * u - s_ * v, s_ * u + c * v)
            vet = krR * (.18 if tip == "f" else .2)
            v = [p(.06, -vet / 2, -.02), p(krR * .96, -vet / 2, -.02), p(krR * .96, vet / 2, -.02), p(.06, vet / 2, -.02),
                 p(.06, -vet / 2, .02), p(krR * .96, -vet / 2, .02), p(krR * .96, vet / 2, .02), p(.06, vet / 2, .02)]
            km.ekle("Gri" if tip == "f" else "Koyu", v, [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], True, 30)
    meta = dict(rotorY=rotorY, krX=kr[0], krY=kr[1], krZ=kr[2], kuyrukVar=1.0 if km else 0.0, ucZ=zk)
    return m, meta, rm, km


def jet(t):
    d = dict(kod=t["kod"], aile="JetV" if t["ayar"] == "v" else "Jet3" if t["ayar"] == "3" else "Jet",
             genis=False, boy=t["boy"], kanat=t["aciklik"], cap=t["cap"], motor=t["motor"], pervane=False, dort=False)
    return ucak(d)


for t in ozel_tipler():
    if istenen and t["kod"] not in istenen:
        continue
    if t["heli"]:
        m, meta, rm, km = helikopter(t)
        kaydet(m, t["kod"], meta)
        kaydet(rm, t["kod"] + "_rotor", {})
        if km:
            kaydet(km, t["kod"] + "_kr", {})
    elif len(t["ayar"]) <= 2:                  # diğerleri yolcu uçağı gövdesini kullanır
        m, meta = jet(t)
        kaydet(m, t["kod"], meta)
