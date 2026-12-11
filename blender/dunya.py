# Havalimanı binaları, şehir, ağaçlar, tepeler ve yeni yer araçları. uret.py içinden çalıştırılır.
# Ölçüler Havalimani.cs ile aynıdır (kapı aralığı 52 m, terminal ön yüzü z = 68).
import math, random

KAPI, ARALIK, TERMINAL_Z = 7, 52.0, 64.0


def duz_kutu(m, mat, merkez, boyut):
    kutu(m, mat, merkez, boyut, pah=0)


def terminal():
    m = Model()
    w, on = KAPI * ARALIK + 30, TERMINAL_Z + 4
    arka = on + 28
    duz_kutu(m, "Duvar", (0, 1.6, on + 14), (w, 3.2, 28))                       # zemin kat
    duz_kutu(m, "Duvar", (0, 9.7, on + 14), (w - 3, 13.4, 25))                    # iç hacim
    # giydirme cam cepheler, dikmeler ve kat çizgileri (hava ve kara tarafı)
    for z, yon in [(on + .7, -1), (arka - .7, 1)]:
        duz_kutu(m, "CamIsik", (0, 9.9, z), (w - 2, 13.4, .4))
        x = -w / 2 + 1
        while x <= w / 2 - 1:
            duz_kutu(m, "Celik", (x, 9.9, z + yon * .35), (.28, 13.6, .35))
            x += 3.9
        for y in (3.4, 6.6, 9.8, 13.0, 16.2):
            duz_kutu(m, "Koyu", (0, y, z + yon * .3), (w - 2, .2, .3))
    for s in (-1, 1):
        kutu(m, "Duvar", (s * (w / 2 - .5), 8, on + 14), (1.5, 16, 29), .4)
    # dalgalı çatı: x boyunca eğri, öne ve arkaya saçaklı
    halkalar = []
    adim = 130
    for i in range(adim + 1):
        x = -w / 2 - 3 + (w + 6) * i / adim
        y = 17.2 + math.sin(x / ARALIK * math.tau) * 1.1
        kesit = [(on - 6, y - .1), (on - 4, y + .5), (on + 6, y + 1.5), (on + 14, y + 1.9), (on + 24, y + 1.4), (arka + 4, y + .2),
                 (arka + 3, y - .5), (on + 14, y + .6), (on - 5, y - .7)]
        halkalar.append([(x, yy, zz) for zz, yy in kesit])
    dokum(m, "Cati", halkalar, True, 40)
    # saçağı taşıyan eğik kolonlar
    x = -w / 2 + 13
    while x < w / 2 - 10:
        y = 17.2 + math.sin(x / ARALIK * math.tau) * 1.1 - .6
        silindir(m, "Celik", (x, y / 2, on - 4.2), (0, 1, 0), .38, y, 10)
        for s in (-1, 1):
            fark = (s * 4.5, 4.5, 0)
            silindir(m, "Celik", (x + s * 2.25, y - 2.4, on - 4.2), fark, .2, 6.4, 8)
        x += 26
    # çatıda ışıklıklar ve klima üniteleri
    x = -w / 2 + 22
    while x < w / 2 - 14:
        y = 17.2 + math.sin(x / ARALIK * math.tau) * 1.1
        kutu(m, "CamIsik", (x, y + 1.75, on + 13), (9, .7, 4.5), .3)
        kutu(m, "Gri", (x + 12, y + 1.9, on + 21), (4, 1.5, 3), .2)
        silindir(m, "Koyu", (x + 12, y + 2.8, on + 21), (0, 1, 0), 1, .3, 14)
        x += 26
    # kapı numarası panoları ve isim levhası
    for i in range(KAPI):
        gx = (i - (KAPI - 1) / 2) * ARALIK - 13
        kutu(m, "Levha", (gx, 11.8, on - .2), (6, 3, .5), .15)
    kutu(m, "Levha", (0, 22.2, on + 4), (96, 4.8, .8), .25)
    for x in (-44, -15, 15, 44):
        duz_kutu(m, "Celik", (x, 19.4, on + 4.3), (.4, 2.6, .4))
    # kara tarafı giriş saçağı
    kutu(m, "Cati", (0, 6.2, arka + 4.2), (w * .72, .6, 9), .25)
    x = -w * .35
    while x <= w * .35:
        silindir(m, "Celik", (x, 3, arka + 7.8), (0, 1, 0), .32, 6, 8)
        x += 20
    for x in (-110, -45, 45, 110):
        kutu(m, "Koyu", (x, 2.2, arka + .1), (9, 4.4, .4), .1)
    return m


def kule():
    m = Model()
    donel(m, "Duvar", (0, 0, 0), (0, 1, 0), [(0, 7), (3, 6.2), (6, 4.2), (30, 3.1), (40, 3.4), (43, 5.2), (44, 5.6)], 24)
    for y in (12, 20, 28, 36):
        kutu(m, "CamIsik", (0, y, -3.55), (1.1, 2.4, .5), .1)
    donel(m, "Cati", (0, 0, 0), (0, 1, 0), [(44, 7.6), (44.8, 8)], 24)
    donel(m, "Cam", (0, 0, 0), (0, 1, 0), [(44.8, 6.4), (49.6, 8.4)], 16, keskin=20)
    for k in range(16):
        t = k / 16 * math.tau
        alt = (math.cos(t) * 6.45, 44.8, math.sin(t) * 6.45)
        ust = (math.cos(t) * 8.45, 49.6, math.sin(t) * 8.45)
        fark = cik(ust, alt)
        silindir(m, "Celik", carp(top(alt, ust), .5), fark, .12, math.sqrt(sum(q * q for q in fark)), 6)
    donel(m, "Cati", (0, 0, 0), (0, 1, 0), [(49.6, 8.9), (50.4, 8.9), (51.4, 6), (52, 2)], 24)
    silindir(m, "Gri", (0, 55.5, 0), (0, 1, 0), .3, 8, 8)
    for y in (54, 57):
        kutu(m, "Gri", (0, y, 0), (3, .15, .15), .02)
    kutu(m, "Beyaz", (2.6, 53, 1), (3.4, .7, .5), .2)
    for k in range(24):
        t = k / 24 * math.tau
        silindir(m, "Gri", (math.cos(t) * 7.9, 45.5, math.sin(t) * 7.9), (0, 1, 0), .07, 1.2, 6)
    return m


def hangar():
    """60 x 40 m, kemer çatılı; ağzı -z yönünde."""
    m = Model()
    n = 24

    def kemer(r_x, r_y, z):
        dis = [(math.cos(math.pi * i / n) * r_x, 11 + math.sin(math.pi * i / n) * r_y, z) for i in range(n + 1)]
        ic = [(math.cos(math.pi * i / n) * (r_x - 1), 11 + math.sin(math.pi * i / n) * (r_y - 1), z) for i in range(n, -1, -1)]
        return dis + ic
    dokum(m, "Sac", [kemer(31, 12, -6), kemer(31, 12, 34)], True, 30)
    for z in range(-6, 35, 8):
        dokum(m, "Celik", [kemer(31.4, 12.4, z - .25), kemer(31.4, 12.4, z + .25)], True, 30)
    for s in (-1, 1):
        duz_kutu(m, "Sac", (s * 30, 5.5, 14), (2, 11, 40))
        for z in range(-2, 34, 7):
            duz_kutu(m, "CamIsik", (s * 31.05, 7, z), (.2, 2.4, 4))
        kutu(m, "Kirmizi", (s * 27, 5.5, -6.2), (6, 11, .8), .2)                 # açık sürme kapılar
    duz_kutu(m, "Sac", (0, 11, 33.4), (60, 22, .8))
    duz_kutu(m, "Koyu", (0, .15, 14), (58, .1, 40))
    kutu(m, "Sari", (0, 15, -6.4), (26, 2.2, .5), .15)
    for x in (-16, 0, 16):
        duz_kutu(m, "Celik", (x, 18.6, 12), (.5, .5, 34))
    return m


def koruk():
    """z boyunca uzanan, tavanı açık (yolcular görünsün) körük; boyu iki kapı noktası arası."""
    m = Model()
    boy = math.hypot(13 - 3.6, (TERMINAL_Z + 4) - (34 + 10))
    duz_kutu(m, "Gri", (0, -.05, 0), (2.9, .3, boy))
    for s in (-1, 1):
        kutu(m, "Beyaz", (s * 1.5, .55, 0), (.16, .9, boy), .05)
        kutu(m, "Beyaz", (s * 1.5, 2.55, 0), (.2, .2, boy), .05)
        z = -boy / 2
        while z <= boy / 2 + .1:
            duz_kutu(m, "Celik", (s * 1.5, 1.55, z), (.14, 2, .14))
            z += 3.22
    for z in (-boy / 6, boy / 6, boy / 2 - .5):
        kutu(m, "Beyaz", (0, 2.62, z), (3.2, .18, .35), .05)
    # uçak ucu: körüklü ağız ve tekerlekli ayak
    for k in range(4):
        kutu(m, "Koyu", (0, 1.3, boy / 2 + .15 + k * .22), (3.3 - k * .1, 3 - k * .1, .12), .04)
    for s in (-1, 1):
        silindir(m, "Gri", (s * .9, -1.5, boy / 2 - 3), (0, 1, 0), .22, 2.8, 10)
        teker(m, (s * 1.15, -2.75, boy / 2 - 3), .45, .4)
    kutu(m, "Sari", (0, -2.55, boy / 2 - 3), (2.2, .3, .6), .08)
    donel(m, "Beyaz", (0, 0, -boy / 2), (0, 1, 0), [(-.4, 2.2), (2.8, 2.2)], 16)      # terminal bağlantısı
    silindir(m, "Gri", (0, -1.7, -boy / 2), (0, 1, 0), .7, 2.9, 12)
    return m


def agac(tohum):
    m = Model()
    r = random.Random(tohum)
    silindir(m, "Govde", (0, 1.1, 0), (0, 1, 0), .24, 2.2, 8, pah=0)
    if tohum == 2:                                                                    # çam
        for k, (y, rr) in enumerate([(1.6, 1.7), (2.7, 1.35), (3.7, 1.0)]):
            donel(m, "Yaprak", (0, y, 0), (0, 1, 0), [(0, rr), (1.9, .05)], 12, keskin=30)
    else:
        for x, y, z, rr in [(0, 3.2, 0, 1.55), (.8, 2.7, .3, 1.05), (-.75, 2.9, -.25, 1.1), (.1, 4.1, -.2, 1.0), (-.2, 2.6, .8, .95)]:
            bm = bmesh.new()
            bmesh.ops.create_icosphere(bm, subdivisions=2, radius=rr)
            v = [(q.co.x * r.uniform(.85, 1.2) + x, q.co.z * r.uniform(.8, 1.1) + y, q.co.y * r.uniform(.85, 1.2) + z) for q in bm.verts]
            f = [[q.index for q in yz.verts] for yz in bm.faces]
            bm.free()
            m.ekle("Yaprak", v, f, True, 30)
    return m


def bina(tur):
    """Tabanı 16 x 16 m, yüksekliği türe göre; oyunda ölçeklenir."""
    m = Model()
    h = [34, 52, 22, 44][tur]

    def kat(y0, y1, g, d):
        duz_kutu(m, "Beton", (0, (y0 + y1) / 2, 0), (g, y1 - y0, d))
        y = y0 + 1.6
        while y < y1 - 1.5:
            duz_kutu(m, "SehirIsik", (0, y + .6, 0), (g + .16, 1.5, d - 2.2))
            duz_kutu(m, "SehirIsik", (0, y + .6, 0), (g - 2.2, 1.5, d + .16))
            y += 3.4
        kutu(m, "Cati", (0, y1 + .3, 0), (g + .6, .6, d + .6), .1)
    if tur == 0:
        kat(0, h, 16, 12)
    elif tur == 1:
        kat(0, h * .62, 16, 16)
        kat(h * .62 + .6, h, 11, 11)
        silindir(m, "Gri", (0, h + 4, 0), (0, 1, 0), .25, 7, 6)
    elif tur == 2:
        kat(0, h, 22, 10)
        for x in (-6, 5):
            kutu(m, "Gri", (x, h + 1.5, 0), (4, 1.8, 3), .3)
    else:
        donel(m, "Beton", (0, 0, 0), (0, 1, 0), [(0, 8), (h, 7)], 20)
        y = 3
        while y < h - 2:
            donel(m, "SehirIsik", (0, 0, 0), (0, 1, 0), [(y, 8.12 - y / h), (y + 1.5, 8.1 - (y + 1.5) / h)], 20, kapak=False)
            y += 3.4
        donel(m, "Cati", (0, 0, 0), (0, 1, 0), [(h, 7.4), (h + 1.6, 5), (h + 2.4, 1)], 20)
    return m


def tepeler():
    """Ufukta yumuşak tepe halkası."""
    m = Model()
    r = random.Random(5)
    n, halkalar = 96, [(980, 0), (1130, 1), (1300, 1.25), (1520, .5), (1650, 0)]
    yuk = [30 + 45 * (math.sin(i / n * math.tau * 3) * .5 + .5) + r.uniform(0, 26) for i in range(n)]
    v = [(math.cos(i / n * math.tau) * rr, yuk[i] * k - 1, math.sin(i / n * math.tau) * rr) for rr, k in halkalar for i in range(n)]
    f = []
    for k in range(len(halkalar) - 1):
        for i in range(n):
            a, b = k * n + i, k * n + (i + 1) % n
            f.append((a, a + n, b + n, b))
    m.ekle("Tepe", v, f, False, 60)
    return m


def ikram():
    """Makaslı ikram kamyonu."""
    m = Model()
    camli_kabin(m, "Beyaz", (0, 2.0, 2.9), (2.4, 2.0, 1.7))
    kutu(m, "Koyu", (0, .95, 0), (2.2, .35, 7), .08)
    kutu(m, "Beyaz", (0, 4.4, -1), (2.7, 2.6, 4.8), .2)
    kutu(m, "Mavi", (0, 4.4, -1), (2.74, .5, 4.84), .02)
    kutu(m, "Gri", (0, 3.0, 1.9), (2.5, .15, 1.2), .03)
    for s in (-1, 1):
        for egim in (-1, 1):
            silindir(m, "Metal", (s * .95, 2.1, -1), (0, egim * 2.0, 3.8), .09, 4.3, 8)
    farlar(m, 2.4, 1.3, 3.77, -3.52)
    tekerlekler(m, 1.1, [-2.4, 2.7], .55, .45)
    return m


def temizlik():
    m = Model()
    camli_kabin(m, "Beyaz", (0, 1.9, 1.7), (2.2, 1.8, 1.7))
    kutu(m, "Beyaz", (0, 1.85, -.85), (2.25, 2.0, 3.2), .25)
    kutu(m, "Yesil", (0, 1.7, -.85), (2.29, .45, 3.24), .02)
    kutu(m, "Koyu", (0, .75, .2), (2.1, .3, 5), .08)
    silindir(m, "Sari", (0, 3.0, 1.7), (0, 1, 0), .13, .18, 10)
    farlar(m, 2.2, .9, 2.72, -2.47)
    tekerlekler(m, 1.0, [-1.6, 1.8], .45, .38)
    return m


def itici():
    m = Model()
    kutu(m, "Sari", (0, .85, 0), (3.1, .8, 5), .28)
    camli_kabin(m, "Sari", (0, 1.8, 1.45), (2.3, 1.2, 1.5))
    kutu(m, "Koyu", (0, 1.35, -.6), (2.6, .25, 2), .08)
    kutu(m, "Koyu", (0, .7, -2.65), (1.2, .35, .4), .08)
    silindir(m, "Sari", (0, 2.55, 1.45), (0, 1, 0), .14, .2, 10)
    farlar(m, 3, 1.0, 2.53, -2.53)
    tekerlekler(m, 1.4, [-1.6, 1.6], .6, .55)
    return m


SAHNE = [("terminal", terminal), ("kule", kule), ("hangar", hangar), ("koruk", koruk), ("tepeler", tepeler),
         ("agac0", lambda: agac(0)), ("agac1", lambda: agac(1)), ("agac2", lambda: agac(2)),
         ("bina0", lambda: bina(0)), ("bina1", lambda: bina(1)), ("bina2", lambda: bina(2)), ("bina3", lambda: bina(3))]
ARACLAR = [("ikram", ikram), ("temizlik", temizlik), ("itici", itici)]


# ---------- helikopter ----------
def heli():
    m = Model()
    # burun camı, gövde, kuyruk borusu
    donel(m, "Cam", (0, 2.0, 0), (0, 0, 1), [(1.4, 1.32), (2.2, 1.18), (2.9, .8), (3.35, .05)], 20, keskin=50)
    donel(m, "Beyaz", (0, 2.0, 0), (0, 0, 1), [(-2.4, .45), (-1.6, 1.05), (-.4, 1.33), (1.4, 1.34)], 20, keskin=50)
    donel(m, "Boya", (0, 2.0, 0), (0, 0, 1), [(-.2, 1.36), (.7, 1.38)], 20, kapak=False)
    donel(m, "Beyaz", (0, 2.4, 0), (0, 0, 1), [(-7.2, .16), (-2.0, .5)], 12)
    kutu(m, "Boya", (0, 3.2, -6.9), (.18, 1.9, 1.1), .08)
    kutu(m, "Boya", (0, 2.45, -5.9), (2.6, .12, .6), .05)
    kutu(m, "Beyaz", (0, 3.35, -.2), (1.4, .7, 2.6), .3)
    silindir(m, "Koyu", (0, 3.95, 0), (0, 1, 0), .16, .8, 10)
    for s in (-1, 1):
        silindir(m, "Gri", (s * 1.25, .18, .2), (0, 0, 1), .11, 4.4, 10)
        for z in (-.8, 1.2):
            silindir(m, "Gri", (s * 1.0, .75, z), (s * .5, -1.15, 0), .08, 1.3, 8)
    return m


def rotor():
    m = Model()
    silindir(m, "Gri", (0, 0, 0), (0, 1, 0), .3, .22, 12)
    kutu(m, "Koyu", (0, .05, 0), (11.4, .07, .34), .02)
    kutu(m, "Koyu", (0, .05, 0), (.34, .07, 11.4), .02)
    return m


def kuyrukrotor():
    m = Model()
    silindir(m, "Gri", (0, 0, 0), (1, 0, 0), .12, .2, 10)
    kutu(m, "Koyu", (0, 0, 0), (.05, 1.9, .16), .01)
    kutu(m, "Koyu", (0, 0, 0), (.05, .16, 1.9), .01)
    return m


# ---------- terminalin gelişme aşamaları ----------
def terminal_kucuk():
    m = Model()
    w, on = KAPI * ARALIK + 30, TERMINAL_Z + 4
    arka = on + 28
    duz_kutu(m, "Duvar", (0, 1.6, on + 14), (w, 3.2, 28))
    duz_kutu(m, "Duvar", (0, 6.2, on + 14), (w - 3, 6.2, 25))
    for z, yon in [(on + .7, -1), (arka - .7, 1)]:
        duz_kutu(m, "CamIsik", (0, 6.2, z), (w - 2, 3.6, .4))
        x = -w / 2 + 1
        while x <= w / 2 - 1:
            duz_kutu(m, "Duvar", (x, 6.2, z + yon * .3), (.9, 3.8, .35))
            x += 7.8
    kutu(m, "Gri", (0, 9.7, on + 14), (w + 1, 1.0, 29), .2)
    for i in range(KAPI):
        gx = (i - (KAPI - 1) / 2) * ARALIK - 13
        kutu(m, "Levha", (gx, 8.1, on - .2), (5.4, 2.2, .5), .15)
    x = -w / 2 + 25
    while x < w / 2 - 15:
        kutu(m, "Gri", (x, 10.8, on + 18), (4, 1.4, 3), .2)
        x += 52
    kutu(m, "Levha", (0, 12.4, on + 3), (80, 3.6, .7), .2)
    for x in (-34, 34):
        duz_kutu(m, "Celik", (x, 10.6, on + 3.3), (.4, 1.2, .4))
    kutu(m, "Cati", (0, 5.4, arka + 4), (w * .5, .5, 8), .2)
    x = -w * .24
    while x <= w * .24:
        silindir(m, "Celik", (x, 2.7, arka + 7.4), (0, 1, 0), .3, 5.4, 8)
        x += 20
    return m


def kubbe():
    """Ana binanın çatısına eklenen camlı büyük hol."""
    m = Model()
    n = 20

    def kemer(x, rz, ry, y0=18.4, zc=TERMINAL_Z + 20):
        return [(x, y0 + math.sin(math.pi * i / n) * ry, zc - math.cos(math.pi * i / n) * rz) for i in range(n + 1)]
    dokum(m, "CamIsik", [kemer(-80, 10.5, 10), kemer(80, 10.5, 10)], True, 30)
    for k in range(-10, 11):
        x = k * 8
        dokum(m, "Cati", [kemer(x - .4, 11, 10.5), kemer(x + .4, 11, 10.5)], True, 30)
    for s in (-1, 1):
        dokum(m, "Cati", [kemer(s * 80, 11.4, 11), kemer(s * 83, 11.4, 11)], True, 30)
    return m


def taht():
    """En üst aşama: ortadaki büyük kubbe ve iki yanındaki cam kuleler."""
    m = Model()
    zc = TERMINAL_Z + 20
    donel(m, "Cati", (0, 24, zc), (0, 1, 0), [(0, 15), (5, 15)], 32)
    donel(m, "CamIsik", (0, 29, zc), (0, 1, 0), [(0, 14), (5, 12), (9, 8), (11, 3)], 32, keskin=40)
    donel(m, "Celik", (0, 40, zc), (0, 1, 0), [(0, 3.2), (1.4, 1), (9, .15)], 16)
    for s in (-1, 1):
        donel(m, "Cati", (s * 188, 15, zc), (0, 1, 0), [(0, 7.5), (2, 7.5)], 20)
        donel(m, "CamIsik", (s * 188, 17, zc), (0, 1, 0), [(0, 6.6), (22, 6.6)], 20, keskin=20)
        for y in range(21, 40, 4):
            donel(m, "Celik", (s * 188, y, zc), (0, 1, 0), [(0, 6.9), (.35, 6.9)], 20)
        donel(m, "Cati", (s * 188, 39, zc), (0, 1, 0), [(0, 8), (1, 8), (3.4, 2)], 20)
    return m


def katotopark():
    """Çok katlı otopark; tabanı 120 x 50 m."""
    m = Model()
    for k in range(5):
        y = .3 + k * 3.6
        duz_kutu(m, "Beton", (0, y, 0), (120, .5, 50))
        if k < 4:
            for x in range(-58, 59, 12):
                for z in (-24, 0, 24):
                    duz_kutu(m, "Beton", (x, y + 1.8, z), (.8, 3.6, .8))
        for z in (-25, 25):
            duz_kutu(m, "Gri", (0, y + .8, z), (120, 1.0, .3))
        for x in (-60, 60):
            duz_kutu(m, "Gri", (x, y + .8, 0), (.3, 1.0, 50))
    r = random.Random(9)
    for k in range(30):
        x = -55 + (k % 15) * 7.8
        z = -18 if k < 15 else 18
        if r.random() < .75:
            renk = r.choice(["Beyaz", "Kirmizi", "Mavi", "Koyu", "Sari"])
            kutu(m, renk, (x, 15.4, z), (3.2, 1.0, 5.6), .4)
            kutu(m, "Maske", (x, 16.2, z - .3), (2.9, .8, 2.8), .35)
    return m


def metro():
    """Yükseltilmiş metro hattı (x boyunca) ve istasyonu."""
    m = Model()
    duz_kutu(m, "Beton", (0, 7, 0), (1100, 1.0, 8))
    for s in (-1, 1):
        duz_kutu(m, "Celik", (0, 7.7, s * 1.5), (1100, .25, .3))
        duz_kutu(m, "Beton", (0, 8, s * 3.9), (1100, 1.0, .3))
    for x in range(-540, 541, 36):
        kutu(m, "Beton", (x, 3.3, 0), (2.4, 6.6, 3), .4)
    n = 16

    def kemer(x):
        return [(x, 8 + math.sin(math.pi * i / n) * 7, -math.cos(math.pi * i / n) * 6.5) for i in range(n + 1)]
    dokum(m, "CamIsik", [kemer(-30), kemer(30)], True, 30)
    for x in range(-30, 31, 10):
        dokum(m, "Cati", [kemer(x - .35), kemer(x + .35)], True, 30)
    return m


def vagon():
    m = Model()
    for k in (-1, 0, 1):
        x = k * 15.5
        kutu(m, "Beyaz", (x, 1.7, 0), (14.8, 2.8, 3.1), .7)
        kutu(m, "Kirmizi", (x, 1.0, 0), (14.84, .5, 3.14), .02)
        kutu(m, "SehirIsik", (x, 2.2, 0), (13, 1.0, 3.18), .02)
    return m


def kapili(n, fn):
    """Terminali n kapılık üretir (tesis seviyesine göre 7, 9, 11)."""
    global KAPI
    eski = KAPI
    KAPI = n
    try:
        return fn()
    finally:
        KAPI = eski


SAHNE += [("terminal_9", lambda: kapili(9, terminal)), ("terminal_11", lambda: kapili(11, terminal)),
          ("terminal_kucuk_9", lambda: kapili(9, terminal_kucuk)), ("terminal_kucuk_11", lambda: kapili(11, terminal_kucuk))]
SAHNE += [("terminal_kucuk", terminal_kucuk), ("kubbe", kubbe), ("taht", taht), ("katotopark", katotopark), ("metro", metro), ("vagon", vagon)]
ARACLAR += [("heli", heli), ("rotor", rotor), ("kuyrukrotor", kuyrukrotor)]
