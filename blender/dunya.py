# Havalimanı binaları, şehir, ağaçlar, tepeler ve yeni yer araçları. uret.py içinden çalıştırılır.
# Ölçüler Havalimani.cs ile aynıdır (kapı aralığı 52 m, terminal ön yüzü z = 68).
import math, random

KAPI, ARALIK, TERMINAL_Z = 7, 52.0, 64.0


def duz_kutu(m, mat, merkez, boyut):
    kutu(m, mat, merkez, boyut, pah=0)


def terminal():
    """İstanbul Havalimanı'na benzer ana bina: kemerli cam bölmeler, ağaç gibi dallanan kolonlar, yelken gibi
    kıvrılan beyaz çatı ve ızgara ışıklıklar. Kolonlar kapı eksenlerinde (52 m) durur."""
    m = Model()
    w, on = KAPI * ARALIK + 30, TERMINAL_Z + 4
    arka = on + 28
    duz_kutu(m, "Duvar", (0, 1.6, on + 14), (w, 3.2, 28))                       # zemin kat
    duz_kutu(m, "Duvar", (0, 9.7, on + 14), (w - 3, 13.4, 25))                    # iç hacim
    BOY = 26.0
    bolme = 2 * KAPI

    def yuk(x):                                                                    # çatı yüksekliği: her bölmede yelken gibi kabarır
        return 16.6 + 2.6 * math.sin(math.pi * ((x % BOY) / BOY)) ** .7

    # hava tarafı: kemerli cam bölmeler
    for k in range(bolme):
        cx = (k - (bolme - 1) / 2) * BOY
        def kemer(z, rx, ry, y0=3.2):
            return [(cx + rx * math.cos(math.pi * i / 14), y0 + ry * math.sin(math.pi * i / 14), z) for i in range(15)]
        dokum(m, "CamIsik", [kemer(on + .55, 11.6, 12.8), kemer(on + 1.0, 11.6, 12.8)], True, 30)
        for dx in (-8, -4, 0, 4, 8):
            h = 12.8 * math.sqrt(max(0.0, 1 - (dx / 11.6) ** 2))
            duz_kutu(m, "Celik", (cx + dx, 3.2 + h / 2, on + 1.15), (.22, h, .3))
        for y in (7.0, 11.0):
            gen = 2 * 11.6 * math.sqrt(1 - ((y - 3.2) / 12.8) ** 2)
            duz_kutu(m, "Celik", (cx, y, on + 1.15), (gen, .2, .3))
    for k in range(bolme + 1):                                                    # kemerler arası beyaz ayaklar
        x = (k - bolme / 2) * BOY
        kutu(m, "Beyaz", (x, 9.3, on + .6), (1.9, 18.6, 1.5), .25)
    for s in (-1, 1):
        kutu(m, "Duvar", (s * (w / 2 - .5), 8, on + 14), (1.5, 16, 29), .4)
    # kara tarafı: düz giydirme cephe
    z = arka - .7
    duz_kutu(m, "CamIsik", (0, 9.9, z), (w - 2, 13.4, .4))
    x = -w / 2 + 1
    while x <= w / 2 - 1:
        duz_kutu(m, "Celik", (x, 9.9, z + .35), (.28, 13.6, .35))
        x += 3.9
    for y in (3.4, 6.6, 9.8, 13.0, 16.2):
        duz_kutu(m, "Koyu", (0, y, z + .3), (w - 2, .2, .3))
    # çatı: bölme başına bir yelken, hava tarafına uzun saçak
    halkalar = []
    adim = bolme * 10
    for i in range(adim + 1):
        x = -w / 2 - 3 + (w + 6) * i / adim
        y = yuk(x)
        kesit = [(on - 13, y - .2), (on - 10, y + .45), (on + 6, y + 1.3), (on + 14, y + 1.6), (on + 24, y + 1.2), (arka + 4, y + .1),
                 (arka + 3, y - .5), (on + 14, y + .5), (on - 10, y - .6)]
        halkalar.append([(x, yy, zz) for zz, yy in kesit])
    dokum(m, "Cati", halkalar, True, 40)
    # ağaç kolonlar: gövde yukarıda dört dala ayrılıp çatıyı tutar
    for k in range(-KAPI, KAPI + 1):
        x = k * BOY
        if abs(x) > w / 2 - 12:
            continue
        zc = on - 5.0
        ust = yuk(x) - .9
        silindir(m, "Beyaz", (x, 6.2, zc), (0, 1, 0), .5, 12.4, 12)
        for dx, dz in ((5.4, 0), (-5.4, 0), (0, 5.4), (0, -5.4)):
            fark = (dx, ust - 12.0, dz)
            boy = math.sqrt(sum(q * q for q in fark))
            silindir(m, "Beyaz", (x + dx / 2, 12.0 + (ust - 12.0) / 2, zc + dz / 2), fark, .22, boy, 8)
    # çatıda ızgara ışıklıklar
    for k in range(bolme):
        cx = (k - (bolme - 1) / 2) * BOY
        for dx in (-7.5, 0, 7.5):
            for zz in (on + 8, on + 16):
                kutu(m, "CamIsik", (cx + dx, yuk(cx + dx) + 1.55, zz), (5.6, .35, 5.6), .08)
    x = -w / 2 + 22
    while x < w / 2 - 14:
        kutu(m, "Gri", (x + 12, yuk(x + 12) + 1.9, on + 22), (4, 1.4, 2.6), .2)
        silindir(m, "Koyu", (x + 12, yuk(x + 12) + 2.8, on + 22), (0, 1, 0), 1, .3, 14)
        x += 52
    # kapı numarası panoları ve isim levhası
    for i in range(KAPI):
        gx = (i - (KAPI - 1) / 2) * ARALIK - 13
        kutu(m, "Levha", (gx, 15.6, on - .6), (6, 2.6, .5), .15)
    kutu(m, "Levha", (0, 23.0, on + 4), (96, 4.8, .8), .25)
    for x in (-44, -15, 15, 44):
        duz_kutu(m, "Celik", (x, 20.2, on + 4.3), (.4, 2.6, .4))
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


# ---------------------------------------------------------------- İstanbul Havalimanı'na benzer kule ve yeni yer araçları
def kule():
    """Kıvrımlı, yukarı doğru açılan beyaz gövde, üstte iki katlı çıkıntılı cam kabin; altta geniş yuvarlak yapı."""
    m = Model()
    donel(m, "Duvar", (0, 0, 0), (0, 1, 0), [(0, 14), (.8, 14.3), (5.2, 12.6), (6.4, 10.8), (6.8, 8)], 40)
    for k in range(14):
        t = k / 14 * math.tau
        kutu(m, "CamIsik", (math.cos(t) * 13.4, 2.9, math.sin(t) * 13.4), (3.4, 1.5, .4), .1, -(math.degrees(t) + 90))
    halkalar = []
    n = 40
    for k in range(17):
        t = k / 16
        h = 6.8 + t * 39.2
        r = 4.8 * (1 - .3 * math.sin(math.pi * min(1.0, t * 1.1))) + 3.4 * t ** 3.2
        cx = 1.3 * math.sin(math.pi * t * 1.35) - 1.6 * t ** 2
        halka = []
        for i in range(n):
            a = i / n * math.tau
            s = 1 + .07 * max(0, math.cos(a - .8 - t * 1.2)) ** 4          # gövde boyunca kıvrılan sırt
            halka.append((cx + r * 1.12 * s * math.cos(a), h, r * .92 * s * math.sin(a)))
        halkalar.append(halka)
    dokum(m, "Beyaz", halkalar, True, 28)
    y0 = 46.0
    donel(m, "Beyaz", (0, 0, 0), (0, 1, 0), [(y0 - .6, 6.6), (y0, 8.9), (y0 + .8, 8.7), (y0 + 1.1, 7.2)], 40)
    donel(m, "Cam", (0, 0, 0), (0, 1, 0), [(y0 + 1.1, 6.6), (y0 + 4.3, 7.3)], 40)
    donel(m, "Beyaz", (0, 0, 0), (0, 1, 0), [(y0 + 4.3, 7.9), (y0 + 4.7, 8.1), (y0 + 5.4, 7.4)], 40)
    donel(m, "Cam", (0, 0, 0), (0, 1, 0), [(y0 + 5.4, 5.9), (y0 + 8.2, 6.4)], 40)
    donel(m, "Cati", (0, 0, 0), (0, 1, 0), [(y0 + 8.2, 7.2), (y0 + 8.7, 7.2), (y0 + 9.5, 6), (y0 + 10, 2)], 40)
    for k in range(20):
        t = k / 20 * math.tau
        silindir(m, "Celik", (math.cos(t) * 7.0, y0 + 2.7, math.sin(t) * 7.0), (0, 1, 0), .07, 3.2, 6)
        silindir(m, "Celik", (math.cos(t) * 6.2, y0 + 6.8, math.sin(t) * 6.2), (0, 1, 0), .07, 2.8, 6)
    for k in range(10):
        t = k / 10 * math.tau
        kutu(m, "CamIsik", (math.cos(t) * 7.05, y0 + 2.7, math.sin(t) * 7.05), (1.8, .5, .12), .03, -(math.degrees(t) + 90))
    silindir(m, "Gri", (0, y0 + 13, 0), (0, 1, 0), .25, 6, 8)
    for y in (y0 + 11.5, y0 + 13.6):
        kutu(m, "Gri", (0, y, 0), (3.4, .14, .14), .02)
    for s in (-1, 1):
        silindir(m, "Gri", (s * 3.0, y0 + 11.2, 0), (0, 1, 0), .07, 2.4, 6)
    return m


def merdiven():
    """Yolcu merdiven aracı."""
    m = Model()
    kutu(m, "Koyu", (0, .95, .6), (2.3, .35, 8), .08)
    camli_kabin(m, "Beyaz", (0, 2.0, 3.6), (2.4, 1.9, 1.7))
    kutu(m, "Beyaz", (0, 2.1, .6), (2.3, 2.0, 3.0), .2)
    kutu(m, "Mavi", (0, 1.6, .6), (2.34, .4, 3.04), .02)
    for k in range(9):
        z = -3.8 + k * .46
        kutu(m, "Gri", (0, 1.15 + k * .24, z), (1.3, .1, .44), .02)
    for s in (-1, 1):
        silindir(m, "Metal", (s * .72, 2.6, -1.9), (0, 2.2, 3.6), .045, 4.4, 6)
        silindir(m, "Metal", (s * .72, 3.15, -1.9), (0, 2.2, 3.6), .03, 4.4, 6)
    kutu(m, "Gri", (0, 3.35, .55), (2.2, .14, 1.9), .03)
    for s in (-1, 1):
        kutu(m, "Metal", (s * 1.05, 3.75, .55), (.06, .9, 1.9), .02)
        silindir(m, "Metal", (s * 1.0, 4.9, -.2), (0, 1, 0), .05, 3.4, 6)
        silindir(m, "Metal", (s * 1.0, 4.9, 1.3), (0, 1, 0), .05, 3.4, 6)
    kutu(m, "Beyaz", (0, 6.65, .55), (2.4, .12, 2.1), .04)
    farlar(m, 2.4, 1.3, 4.5, -3.4)
    tekerlekler(m, 1.1, [-2.2, 3.4], .55, .42)
    return m


def gpu():
    """Yer güç ünitesi: uçağa kablo ile elektrik verir."""
    m = Model()
    kutu(m, "Sari", (0, 1.15, 0), (1.35, 1.3, 2.3), .14)
    kutu(m, "Koyu", (0, 1.2, 1.2), (1.1, .9, .05), .02)
    kutu(m, "Gri", (0, 1.9, 0), (1.2, .12, 2.1), .03)
    for s in (-1, 1):
        silindir(m, "Koyu", (s * .5, 1.0, -1.17), (0, 0, 1), .17, .1, 10)
    donel(m, "Koyu", (0, 1.4, -1.25), (0, 0, 1), [(0, .3), (.18, .38), (.36, .3)], 12)
    silindir(m, "Metal", (0, .5, 1.9), (0, 0, 1), .05, 1.9, 6)
    tekerlekler(m, .62, [-.7, .7], .3, .22)
    return m


def itfaiye():
    """Havalimanı itfaiye aracı (üç akslı, çatı topu ve ışıkla)."""
    m = Model()
    kutu(m, "Koyu", (0, 1.0, 0), (2.4, .4, 9.2), .08)
    camli_kabin(m, "Kirmizi", (0, 2.5, 3.7), (2.6, 2.3, 2.2))
    kutu(m, "Kirmizi", (0, 2.5, -1.3), (2.6, 2.7, 6.4), .2)
    kutu(m, "Beyaz", (0, 2.0, -1.3), (2.64, .4, 6.44), .02)
    for k in range(4):
        kutu(m, "Metal", (0, 2.5, -3.3 + k * 1.6), (2.66, 1.4, .06), .02)
    kutu(m, "Gri", (0, 4.0, -1.3), (.8, .12, 6.0), .02)
    for s in (-1, 1):
        silindir(m, "Metal", (s * .5, 4.2, -1.3), (0, 0, 1), .06, 6.0, 6)
    silindir(m, "Sari", (0, 4.3, 1.6), (0, 1, 0), .2, .45, 10)
    silindir(m, "Sari", (0, 4.75, 1.9), (0, 0, 1), .1, .9, 8)
    kutu(m, "Mavi", (0, 3.85, 4.1), (1.5, .16, .35), .04)
    for s in (-1, 1):
        kutu(m, "Kirmizi", (s * .5, 3.95, 4.1), (.5, .1, .3), .03)
    kutu(m, "Gri", (0, 1.4, 5.1), (2.5, .5, .35), .08)
    farlar(m, 2.5, 1.4, 4.85, -4.62)
    tekerlekler(m, 1.2, [-3.0, -1.7, 3.2], .65, .5)
    return m


def otobus():
    """Apronda yolcu taşıyan körüklü otobüs."""
    m = Model()
    for z0 in (-3.2, 4.0):
        kutu(m, "Beyaz", (0, 1.75, z0), (2.95, 2.3, 6.6 if z0 > 0 else 6.0), .22)
    kutu(m, "Koyu", (0, 1.7, .5), (2.4, 2.1, 1.4), .15)                         # körük
    for s in (-1, 1):
        for z0, boy in ((-3.2, 5.6), (4.0, 6.2)):
            kutu(m, "Cam", (s * 1.48, 2.05, z0), (.06, 1.0, boy), .03)
        for z in (-5.0, -3.4, 3.0, 4.6):
            kutu(m, "Mavi", (s * 1.49, 1.25, z), (.05, 1.5, 1.1), .03)
    kutu(m, "Cam", (0, 2.1, 7.35), (2.7, 1.2, .08), .04)
    kutu(m, "Mavi", (0, 1.15, 0), (2.97, .35, 13.6), .02)
    kutu(m, "Gri", (0, 2.95, 0), (2.5, .12, 13.2), .04)
    farlar(m, 2.9, .8, 7.35, -6.3)
    tekerlekler(m, 1.15, [-4.6, -1.8, 5.2], .5, .38)
    return m


ARACLAR += [("merdiven", merdiven), ("gpu", gpu), ("itfaiye", itfaiye), ("otobus", otobus)]
SAHNE = [(a, f) if a != "kule" else (a, kule) for a, f in SAHNE]
