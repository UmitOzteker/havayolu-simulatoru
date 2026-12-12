# Uçak ve yer aracı modellerini Blender'da üretir, oyunun okuduğu .bytes dosyalarına yazar.
#   blender -b -P blender/uret.py              -> hepsi
#   blender -b -P blender/uret.py -- A320 B77W -> yalnız bunlar
# Koordinatlar oyundaki gibi yazılır: x sağ, y yukarı, z ileri (burun). Blender'a y/z yer değiştirerek geçer.
import bpy, bmesh, math, os, re, struct, sys

KOK = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CIKTI = os.path.join(KOK, "Oyun", "Assets", "Resources", "Modeller")
KAYIT = os.path.join(KOK, "blender", "modeller")   # elle düzenlemek için .blend kopyaları
OLCEK = 200.0                                      # 5 mm hassasiyet


# ---------------------------------------------------------------- ağ toplama
class Model:
    """Malzeme adına göre parça biriktirir; en sonda her malzeme bir Blender nesnesi olur."""
    def __init__(self):
        self.gruplar = {}
        self.on_ek = ""          # iniş takımı parçaları ayrı tutulur ki havada gizlenebilsin

    def ekle(self, mat, noktalar, yuzler, kapali=True, keskin=40.0):
        self.gruplar.setdefault((self.on_ek + mat, keskin), []).append((noktalar, yuzler, kapali))

    def nesneler(self):
        for (mat, keskin), parcalar in self.gruplar.items():
            toplam = bmesh.new()
            for noktalar, yuzler, kapali in parcalar:
                bm = bmesh.new()
                vs = [bm.verts.new((p[0], p[2], p[1])) for p in noktalar]
                for y in yuzler:
                    try:
                        bm.faces.new([vs[i] for i in reversed(y)])
                    except ValueError:
                        pass
                if kapali:
                    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
                    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
                gecici = bpy.data.meshes.new("g")
                bm.to_mesh(gecici)
                bm.free()
                toplam.from_mesh(gecici)
                bpy.data.meshes.remove(gecici)
            bmesh.ops.triangulate(toplam, faces=toplam.faces)
            me = bpy.data.meshes.new(mat)
            toplam.to_mesh(me)
            toplam.free()
            for f in me.polygons:
                f.use_smooth = True
            me.set_sharp_from_angle(angle=math.radians(keskin))
            me.materials.append(bpy.data.materials.get(mat) or bpy.data.materials.new(mat))
            nesne = bpy.data.objects.new(mat, me)
            bpy.context.collection.objects.link(nesne)
            yield mat, me

    def yaz(self, ad, meta, olcek=OLCEK):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        parcalar = []
        for mat, me in self.nesneler():
            koseler, sira, ucgen = {}, [], []
            normaller = me.corner_normals
            for f in me.polygons:
                idx = []
                for li in f.loop_indices:
                    v = me.vertices[me.loops[li].vertex_index].co
                    n = normaller[li].vector
                    anahtar = (round(v.x * olcek), round(v.z * olcek), round(v.y * olcek),
                               round(n.x * 127), round(n.z * 127), round(n.y * 127))
                    i = koseler.get(anahtar)
                    if i is None:
                        i = koseler[anahtar] = len(sira)
                        sira.append(anahtar)
                    idx.append(i)
                ucgen += [idx[0], idx[2], idx[1]]      # y/z yer değişimi sarım yönünü çevirir
            parcalar.append((mat, sira, ucgen))
        with open(os.path.join(CIKTI, ad + ".bytes"), "wb") as d:
            d.write(b"HVM2")
            d.write(struct.pack("<f", olcek))
            d.write(struct.pack("<i", len(meta)))
            for k, v in meta.items():
                yazi(d, k)
                d.write(struct.pack("<f", v))
            d.write(struct.pack("<i", len(parcalar)))
            for mat, sira, ucgen in parcalar:
                yazi(d, mat)
                d.write(struct.pack("<i", len(sira)))
                for s in sira:
                    d.write(struct.pack("<3h3b", *s))
                d.write(struct.pack("<i", len(ucgen)))
                genis = len(sira) > 65535
                d.write(struct.pack("<%d%s" % (len(ucgen), "i" if genis else "H"), *ucgen))
        return sum(len(p[1]) for p in parcalar)


def yazi(d, s):
    b = s.encode("utf-8")
    d.write(struct.pack("<i", len(b)))
    d.write(b)


# ---------------------------------------------------------------- temel şekiller
def top(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def cik(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def carp(a, k): return (a[0] * k, a[1] * k, a[2] * k)
def birim(a):
    u = math.sqrt(sum(x * x for x in a)) or 1
    return carp(a, 1 / u)
def capraz(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def ara(a, b, t): return a + (b - a) * t
def kistir(v, a, b): return max(a, min(b, v))


def dokum(m, mat, halkalar, kapak=True, keskin=40.0):
    """Aynı sayıda noktalı kesit halkalarını birbirine bağlar."""
    n = len(halkalar[0])
    v = [p for h in halkalar for p in h]
    y = []
    for k in range(len(halkalar) - 1):
        for i in range(n):
            a, b = k * n + i, k * n + (i + 1) % n
            y.append((a, b, b + n, a + n))
    if kapak:
        y.append(tuple(range(n))[::-1])
        y.append(tuple((len(halkalar) - 1) * n + i for i in range(n)))
    m.ekle(mat, v, y, True, keskin)


def eksen_tabani(eksen):
    e = birim(eksen)
    yardim = (0, 1, 0) if abs(e[1]) < .9 else (1, 0, 0)
    a = birim(capraz(yardim, e))
    return e, a, capraz(e, a)


def donel(m, mat, merkez, eksen, profil, n=32, yassi=1.0, kapak=True, keskin=40.0):
    """profil: (eksen boyunca konum, yarıçap) listesi."""
    e, a, b = eksen_tabani(eksen)
    halkalar = []
    for z, r in profil:
        h = []
        for i in range(n):
            t = i / n * math.tau
            x, yy = math.cos(t) * r, math.sin(t) * r
            nokta = top(carp(a, x), carp(b, yy))
            if nokta[1] < 0:
                nokta = (nokta[0], nokta[1] * yassi, nokta[2])
            h.append(top(merkez, top(nokta, carp(e, z))))
        halkalar.append(h)
    dokum(m, mat, halkalar, kapak, keskin)


def silindir(m, mat, merkez, eksen, r, boy, n=16, pah=None):
    p = min(r, boy) * .12 if pah is None else pah
    donel(m, mat, merkez, eksen, [(-boy / 2, r - p), (-boy / 2 + p, r), (boy / 2 - p, r), (boy / 2, r - p)], n)


def kutu(m, mat, merkez, boyut, pah=.08, donus=0.0):
    """Kenarları pahlı kutu. donus: y ekseni etrafında derece."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        v.co.x *= boyut[0]
        v.co.y *= boyut[1]
        v.co.z *= boyut[2]
    p = min(pah, min(boyut) * .45)
    if p > .001:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=p, segments=2, profile=.5, affect="EDGES")
    bm.verts.index_update()
    c, s = math.cos(math.radians(donus)), math.sin(math.radians(donus))
    v = []
    for q in bm.verts:
        x, yy, z = q.co
        v.append(top(merkez, (x * c + z * s, yy, -x * s + z * c)))
    y = [[q.index for q in f.verts] for f in bm.faces]
    bm.free()
    m.ekle(mat, v, y, True, 35.0)


def teker(m, merkez, r, en, jant="Metal"):
    """Yanakları yuvarlak lastik ve içe çökük jant (aks x ekseninde)."""
    donel(m, "Lastik", merkez, (1, 0, 0), [(-en * .38, r * .58), (-en * .5, r * .76), (-en * .42, r * .93), (-en * .2, r),
                                           (en * .2, r), (en * .42, r * .93), (en * .5, r * .76), (en * .38, r * .58)], 20, kapak=False, keskin=60)
    donel(m, jant, merkez, (1, 0, 0), [(-en * .42, .02), (-en * .34, r * .2), (-en * .22, r * .26), (-en * .4, r * .6),
                                       (en * .4, r * .6), (en * .22, r * .26), (en * .34, r * .2), (en * .42, .02)], 16)


# ---------------------------------------------------------------- uçak biçimleri
def bicim(kod, aile):
    b = dict(burun="airbus", uc="kucuk", burunB=1.55, kuyrukB=2.7, ok=28, kokKord=.17, ucKord=.25, dihedral=5, esneme=0,
             fin=6.2, ovallik=1, kuyrukEni=1, ucNokta=.1, tKuyruk=False, arkaMotor=False, ustKanat=False, sirtYuzgeci=False,
             tirtik=False, yassiMotor=False, maske=False, buyukCam=False, kambur=False, ciftKat=False, dingil=1)
    neo = kod in ("A338", "A339")
    t = {
        "ATR": dict(burun="pervane", burunB=1.35, ustKanat=True, tKuyruk=True, ok=3, kokKord=.1, ucKord=.6, dihedral=1, uc="duz", fin=4.6, sirtYuzgeci=True),
        "ATR 72": dict(burun="pervane", burunB=1.35, ustKanat=True, tKuyruk=True, ok=3, kokKord=.1, ucKord=.6, dihedral=1, uc="duz", fin=4.6, sirtYuzgeci=True),
        "Dash 8": dict(burun="sivri", burunB=1.8, kuyrukB=3, ustKanat=True, tKuyruk=True, ok=4, kokKord=.095, ucKord=.5, dihedral=2, uc="duz", fin=5, sirtYuzgeci=True),
        "CRJ": dict(burun="sivri", burunB=2.3, kuyrukB=3.2, tKuyruk=True, arkaMotor=True, ok=29, dihedral=3, fin=4.4),
        "E-Jet": dict(burun="sivri", burunB=1.8, ok=27, uc="blended" if kod == "E175" else "rake", fin=5.8),
        "SSJ": dict(burun="sivri", burunB=1.65, ok=29, uc="kilic", fin=6),
        "A220": dict(burun="a220", burunB=1.6, ok=29, uc="blended", buyukCam=True, fin=6.6, kuyrukEni=.6),
        "A320 ailesi": dict(uc="cit" if kod == "A320" else "sharklet"),
        "737": dict(burun="737", burunB=1.6, uc="blended", fin=7, sirtYuzgeci=True, yassiMotor=True, ucNokta=.05),
        "737 MAX": dict(burun="737", burunB=1.6, uc="max", fin=7, sirtYuzgeci=True, yassiMotor=True, tirtik=True, ucNokta=.05, kuyrukEni=.45),
        "C919": dict(burun="a220", burunB=1.6, uc="blended", fin=6.4),
        "757": dict(burun="sivri", burunB=2, ok=27, uc="blended", fin=7.8),
        "767": dict(burun="737", ok=33, kokKord=.18, uc="blended", fin=9, dingil=2),
        "A330": dict(ok=31, kokKord=.18, ucKord=.2, uc="egik" if neo else "kucuk", maske=neo, fin=9.5, dingil=2, dihedral=6, esneme=1.5 if neo else .5),
        "787": dict(burun="787", burunB=1.85, kuyrukB=3, ok=34, kokKord=.18, ucKord=.18, uc="rake", esneme=3, buyukCam=True, tirtik=True, fin=10, dingil=2, kuyrukEni=.6),
        "A350": dict(burun="a350", burunB=1.75, kuyrukB=2.9, ok=33, kokKord=.18, ucKord=.2, uc="egik", esneme=2.4, maske=True, fin=10.2, dingil=3 if kod == "A35K" else 2),
        "777": dict(burun="kunt", burunB=1.45, ok=33, kokKord=.18, ucKord=.2, uc="duz" if kod == "B772" else "rake", esneme=2.6 if kod == "B779" else 1, tirtik=kod == "B779", fin=11, dingil=3, kuyrukEni=.3, ucNokta=.16),
        "747": dict(burun="kunt", burunB=1.5, ok=37, kokKord=.19, ucKord=.22, dihedral=7, uc="rake", esneme=1.5, kambur=True, tirtik=True, fin=11, dingil=2, kuyrukB=3.2),
        "A380": dict(burun="a380", burunB=1.35, ok=34, kokKord=.22, ucKord=.2, dihedral=7, uc="cit", ciftKat=True, ovallik=1.18, fin=14, dingil=3, kuyrukB=2.8),
    }
    if aile.startswith("Jet"):                  # iş jetleri: T kuyruk, arkada motor
        buyuk = kod in ("GL55", "GL65", "GL75", "G500", "G600", "G650", "G700", "F6X", "F8X", "F10X")
        t[aile] = dict(burun="sivri", burunB=2.1, kuyrukB=3.1, tKuyruk=True, arkaMotor=True, ok=31, kokKord=.165, ucKord=.3, dihedral=4,
                       uc="blended", buyukCam=True, kucukJet=True, trijet=aile == "Jet3", vKuyruk=aile == "JetV", fin=2.6 if aile == "JetV" else 4.6 if buyuk else 3.4)
    b.update(t.get(aile, {}))
    return b


# burun: (uçtan uzaklık oranı, yarıçap oranı, merkez yüksekliği oranı)
BURUN = {
    "737": [(0, .02, -.26), (.05, .2, -.23), (.18, .43, -.16), (.4, .69, -.09), (.68, .9, -.03), (1, 1, 0)],
    "787": [(0, .02, -.3), (.07, .23, -.25), (.22, .48, -.17), (.48, .76, -.08), (.75, .93, -.02), (1, 1, 0)],
    "a350": [(0, .02, -.2), (.06, .25, -.17), (.2, .5, -.12), (.45, .77, -.06), (.73, .94, -.01), (1, 1, 0)],
    "kunt": [(0, .02, -.14), (.05, .32, -.12), (.16, .57, -.09), (.38, .81, -.04), (.68, .96, -.01), (1, 1, 0)],
    "a380": [(0, .02, -.22), (.05, .38, -.2), (.16, .62, -.15), (.38, .85, -.07), (.68, .97, -.01), (1, 1, 0)],
    "sivri": [(0, .02, -.32), (.1, .2, -.26), (.3, .45, -.17), (.6, .77, -.07), (.82, .93, -.02), (1, 1, 0)],
    "pervane": [(0, .02, -.24), (.07, .38, -.21), (.25, .63, -.13), (.55, .88, -.04), (1, 1, 0)],
    "a220": [(0, .02, -.2), (.06, .27, -.17), (.2, .51, -.12), (.43, .76, -.06), (.7, .92, -.02), (1, 1, 0)],
    "airbus": [(0, .02, -.16), (.05, .29, -.14), (.17, .53, -.1), (.4, .79, -.05), (.68, .95, -.01), (1, 1, 0)],
}


def yumusat(halkalar, adim=4):
    """(z, rx, ry, yc) anahtar kesitlerinin arasını eğriyle doldurur (monoton, taşmasız)."""
    cikti = []
    for i in range(len(halkalar) - 1):
        for k in range(adim):
            t = k / adim
            q = []
            for j in range(4):
                p0, p1 = halkalar[max(i - 1, 0)][j], halkalar[i][j]
                p2, p3 = halkalar[i + 1][j], halkalar[min(i + 2, len(halkalar) - 1)][j]
                v = .5 * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3)
                q.append(ara(p1, p2, t) if j == 0 else kistir(v, min(p1, p2), max(p1, p2)))
            cikti.append(tuple(q))
    cikti.append(halkalar[-1])
    return cikti


class Yuzey:
    def __init__(self, h):
        self.h = h

    def bul(self, z):
        h = self.h
        if z <= h[0][0]:
            return h[0]
        for i in range(1, len(h)):
            if z <= h[i][0]:
                a, b = h[i - 1], h[i]
                k = (z - a[0]) / ((b[0] - a[0]) or 1)
                return tuple(ara(a[j], b[j], k) for j in range(4))
        return h[-1]

    def nokta(self, s, z, teta, dis, pay=.012):
        _, rx, ry, yc = self.bul(z)
        a = math.radians(teta)
        return (s * math.sin(a) * (rx * dis + pay), yc + math.cos(a) * (ry * dis + pay), z)

    def yama(self, m, mat, s, dis, a, b, c, d, nz=3, nt=5):
        """Yüzeye yapışık dörtgen; köşeler (z, teta)."""
        def p(u, w):
            q0 = (ara(a[0], b[0], u), ara(a[1], b[1], u))
            q1 = (ara(d[0], c[0], u), ara(d[1], c[1], u))
            return self.nokta(s, ara(q0[0], q1[0], w), ara(q0[1], q1[1], w), dis)
        v = [p(j / nt, i / nz) for i in range(nz + 1) for j in range(nt + 1)]
        y = []
        for i in range(nz):
            for j in range(nt):
                k = i * (nt + 1) + j
                y.append(yonlu(v, (k, k + 1, k + nt + 2, k + nt + 1), self))
        m.ekle(mat, v, y, False)

    def pencere(self, m, mat, s, z0, teta0, boy, aci, dis):
        """Köşeleri yuvarlak yolcu penceresi."""
        n = 10
        v = []
        for i in range(n):
            t = (i + .5) / n * math.tau
            cx, cy = math.cos(t), math.sin(t)
            kx = math.copysign(abs(cx) ** .6, cx)
            ky = math.copysign(abs(cy) ** .6, cy)
            v.append(self.nokta(s, z0 + kx * boy / 2, teta0 + ky * aci / 2, dis))
        m.ekle(mat, v, [yonlu(v, tuple(range(n)), self)], False)


def yonlu(v, yuz, yuzey):
    """Açık yüzeyin yüzünü gövde ekseninden dışarı bakacak sıraya sokar (oyun koordinatında)."""
    a, b, c = v[yuz[0]], v[yuz[1]], v[yuz[len(yuz) // 2 + 1]]
    nrm = capraz(cik(b, a), cik(c, a))
    orta = [sum(v[i][j] for i in yuz) / len(yuz) for j in range(3)]
    dis = (orta[0], orta[1] - yuzey.bul(orta[2])[3], 0)
    ic = sum(nrm[j] * dis[j] for j in range(3))
    # oyunda ön yüz: (b-a)x(c-a) dışarı bakar
    return yuz if ic > 0 else tuple(reversed(yuz))


def govde(m, mat, yuzey, n=48):
    halkalar = []
    for z, rx, ry, yc in yuzey.h:
        halkalar.append([(math.sin(i / n * math.tau) * rx, yc + math.cos(i / n * math.tau) * ry, z) for i in range(n)])
    dokum(m, mat, halkalar, True, 50)


PROFIL = [0, .012, .04, .1, .2, .32, .48, .65, .82, 1]


def kalinlik(u):
    return max(.03, (1.4845 * math.sqrt(u) - .63 * u - 1.758 * u * u + 1.4215 * u ** 3 - .5075 * u ** 4) / .5)


def kanat(m, mat, kesitler, keskin=50.0):
    """kesit: (hücum kenarı noktası, veter, kalınlık, kalınlık yönü). Gerçek kanat profili kullanır."""
    halkalar = []
    for p, veter, kal, yon in kesitler:
        yon = birim(yon)
        ust = [top(p, top((0, 0, -veter * u), carp(yon, kal * kalinlik(u)))) for u in PROFIL]
        alt = [top(p, top((0, 0, -veter * u), carp(yon, -kal * kalinlik(u) * .6))) for u in PROFIL[-2:0:-1]]
        halkalar.append(ust + alt)
    dokum(m, mat, halkalar, True, keskin)


def egri_kanat(m, mat, kesitler, adim=3):
    """Kanat ucu: kesitlerin arasını eğriyle yumuşatır."""
    cikti = []
    for i in range(len(kesitler) - 1):
        for k in range(adim):
            t = k / adim

            def cr(vals):
                p0, p1 = vals[max(i - 1, 0)], vals[i]
                p2, p3 = vals[i + 1], vals[min(i + 2, len(vals) - 1)]
                return .5 * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3)
            p = tuple(cr([q[0][j] for q in kesitler]) for j in range(3))
            yon = tuple(cr([q[3][j] for q in kesitler]) for j in range(3))
            cikti.append((p, ara(kesitler[i][1], kesitler[i + 1][1], t), ara(kesitler[i][2], kesitler[i + 1][2], t), yon))
    cikti.append(kesitler[-1])
    kanat(m, mat, cikti)


def fan_motor(m, c, mr, boy, b):
    """İçi açık hava alığı, kanatlı fan, göbek konisi, egzoz."""
    yassi = .82 if b["yassiMotor"] else 1.0
    z = (0, 0, 1)
    donel(m, "Kanat", c, z, [(-boy * .22, mr * .8), (-boy * .22, mr * .87), (-boy * .08, mr * .96), (boy * .1, mr), (boy * .3, mr * .995), (boy * .43, mr * .965)], 40, yassi, False)
    # yuvarlak dudak ve içeri giren kanal
    donel(m, "Metal", c, z, [(boy * .43, mr * .965), (boy * .485, mr * .945), (boy * .505, mr * .9), (boy * .49, mr * .855), (boy * .44, mr * .83)], 40, yassi, False)
    donel(m, "Koyu", c, z, [(boy * .44, mr * .83), (boy * .27, mr * .81), (boy * .25, mr * .3)], 40, yassi, False)
    for k in range(20):
        t = k / 20 * math.tau

        def p(r, aci, zz):
            x, y = math.cos(t + aci) * r, math.sin(t + aci) * r
            return (c[0] + x, c[1] + y * (yassi if y < 0 else 1), c[2] + zz)
        v = [p(mr * .22, -.06, boy * .3), p(mr * .22, .12, boy * .36), p(mr * .52, .17, boy * .355),
             p(mr * .795, .26, boy * .35), p(mr * .795, .07, boy * .28), p(mr * .52, 0, boy * .29)]
        m.ekle("Metal", v, [(0, 1, 2, 5), (5, 2, 3, 4)], False, 60)
        m.ekle("Metal", v, [(5, 2, 1, 0), (4, 3, 2, 5)], False, 60)
    donel(m, "Metal", c, z, [(boy * .27, mr * .26), (boy * .36, mr * .25), (boy * .46, mr * .17), (boy * .54, mr * .02)], 24)
    donel(m, "Metal", c, z, [(-boy * .4, mr * .5), (-boy * .3, mr * .62), (-boy * .2, mr * .72)], 32, kapak=False)
    donel(m, "Koyu", c, z, [(-boy * .54, mr * .03), (-boy * .42, mr * .3), (-boy * .34, mr * .46)], 24)
    if b["tirtik"]:
        n = 16
        for k in range(n):
            def p(a, zz, rr):
                t = a / n * math.tau
                x, y = math.cos(t) * rr, math.sin(t) * rr
                return (c[0] + x, c[1] + y * (yassi if y < 0 else 1), c[2] + zz)
            v = [p(k, -boy * .218, mr * .87), p(k + 1, -boy * .218, mr * .87), p(k + .5, -boy * .36, mr * .8)]
            m.ekle("Kuyruk", v, [(0, 1, 2)], False, 30)
            m.ekle("Kuyruk", v, [(2, 1, 0)], False, 30)


def pervane_motor(m, c, mr, uzun):
    z = (0, 0, 1)
    donel(m, "Govde", c, z, [(-5.4 if uzun else -3.4, .08), (-3.4 if uzun else -2.6, mr * .42), (-1.6, mr * .75), (.2, mr * .95), (1.3, mr * .92), (2.1, mr * .55)], 32)
    donel(m, "Koyu", (c[0], c[1] - mr * .62, c[2] + .9), z, [(-.5, mr * .2), (.6, mr * .3), (.85, mr * .22)], 16)
    donel(m, "Metal", c, z, [(2.1, mr * .52), (2.4, mr * .43), (2.7, mr * .24), (2.9, .02)], 24)
    for k in range(6):
        t = math.radians(k * 60 + 15)
        e, y = (-math.sin(t), math.cos(t), 0), (math.cos(t), math.sin(t), 0)
        halkalar, uclar = [], []
        for r, g, burgu in [(.35, .1, 55), (.7, .26, 46), (1.2, .3, 36), (1.7, .25, 28), (2.0, .2, 25), (2.14, .08, 24)]:
            a = math.radians(burgu)
            yon = top(carp(y, math.cos(a)), (0, 0, math.sin(a)))
            nrm = top(carp(y, -math.sin(a)), (0, 0, math.cos(a)))
            o = top(c, top(carp(e, r), (0, 0, 2.3)))
            h = [top(o, carp(yon, g / 2)), top(o, carp(nrm, .035)), top(o, carp(yon, -g / 2)), top(o, carp(nrm, -.02))]
            (halkalar if r <= 1.7 else uclar).append(h)
        dokum(m, "Koyu", halkalar, True, 50)
        dokum(m, "Sari", [halkalar[-1]] + uclar, True, 50)


# ---------------------------------------------------------------- uçak
def ucak(t):
    kod, aile = t["kod"], t["aile"]
    b = bicim(kod, aile)
    m = Model()
    L, D, kanatB, motor = t["boy"], t["cap"], t["kanat"], t["motor"]
    r, h, yari, mr = D / 2, L / 2, kanatB / 2, motor / 2
    ov = b["ovallik"]
    burunL = b["burunB"] * D
    kuyrukL = min(b["kuyrukB"] * D, L * .34)
    tanOk = math.tan(math.radians(b["ok"]))
    tanDh = math.tan(math.radians(b["dihedral"]))
    cr = kanatB * b["kokKord"]
    ct = cr * b["ucKord"]
    x0 = r * .8
    yk = r * .86 if b["ustKanat"] else -r * .52 * ov
    z0 = cr * .62 - (L * .07 if b["arkaMotor"] else 0)
    xk = x0 + (yari - x0) * (.5 if b["ustKanat"] else .3)

    def ZH(x): return z0 - (x - x0) * tanOk
    def KY(x):
        k = kistir((x - x0) / (yari - x0), 0, 1)
        return yk + (x - x0) * tanDh + b["esneme"] * k ** 3
    ck = ara(cr, ct, .2) if b["ustKanat"] else max(ct * 1.6, cr - (xk - x0) * tanOk * .92)
    oranlar = [.3, .56] if t["dort"] else [.31] if t["pervane"] else [.32]
    alt = r * ov + 1.9
    if not b["arkaMotor"] and not t["pervane"]:
        alt = max(alt, -(KY(yari * oranlar[0]) - mr * 2.25) + .7)
    irtifa = max(r + 2.4, alt)
    if b.get("kucukJet"):
        irtifa = r + .3 + D * .24

    # ---------- gövde ----------
    anahtar = []
    for kk, oran, yc in [(0, b["ucNokta"], .66), (.18, .31, .52), (.42, .58, .31), (.7, .86, .1)]:
        en = ara(b["kuyrukEni"], 1, kistir(kk * 2, 0, 1))
        anahtar.append((-h + kk * kuyrukL, r * oran * en, r * oran * ov, r * yc * ov))
    anahtar.append((-h + kuyrukL, r, r * ov, 0))
    for p in reversed(BURUN[b["burun"]]):
        anahtar.append((h - p[0] * burunL, r * p[1], r * p[1] * ov, r * p[2] * ov))
    # silindirik orta bölümü bozmamak için üç parça ayrı yumuşatılır
    y = Yuzey(yumusat(anahtar[:5]) + yumusat(anahtar[5:]))
    govde(m, "Govde", y)
    # APU egzozu ve burun ucu
    donel(m, "Metal", (0, anahtar[0][3], -h - .12), (0, 0, 1), [(-.05, anahtar[0][2] * .62), (.2, anahtar[0][2] * .85)], 20)

    hump = None
    if b["kambur"]:
        k = [(h - d * L, r * rx, r * ry, r * yc) for d, rx, ry, yc in
             [(.44, .2, .12, .85), (.37, .55, .42, .78), (.28, .74, .66, .68), (.17, .74, .68, .62), (.1, .66, .62, .54), (.055, .46, .44, .48), (.035, .2, .18, .36)]]
        hump = Yuzey(yumusat(k, 3))
        govde(m, "Govde", hump)

    # kanat-gövde karnı
    if not b["ustKanat"]:
        on, arka, rx, ry, yc = z0 + cr * .25, z0 - cr * 1.3, r * 1.05, r * .62, -r * .5 * ov
        halkalar = []
        for u, s in [(0, .05), (.05, .5), (.12, .8), (.25, .95), (.35, 1), (.65, 1), (.78, .94), (.88, .78), (.95, .5), (1, .05)]:
            halkalar.append([(math.sin(j / 32 * math.tau) * rx * (.7 + .3 * s), yc + math.cos(j / 32 * math.tau) * ry * s, ara(arka, on, u)) for j in range(32)])
        dokum(m, "Govde", halkalar)

    # ---------- camlar, kapılar, şerit ----------
    def P(d, teta): return (h - d * D, teta)
    for s in (-1, 1):
        if b["kambur"]:
            def Q(d, teta): return (h - L * .052 - d * D, teta)
            hump.yama(m, "Cam", s, 1.02, Q(0, 2), Q(.05, 36), Q(.3, 40), Q(.27, 2))
            hump.yama(m, "Cam", s, 1.02, Q(.07, 40), Q(.18, 66), Q(.42, 62), Q(.33, 43))
        else:
            k, a = b["burunB"] / 1.55, 22 if b["ciftKat"] else 0
            def Q(d, teta): return P(d * k, teta + a)
            cam = "Cam" if b["maske"] else "Koyu"
            if b["maske"]:
                y.yama(m, "Maske", s, 1.006, Q(.34, 0), Q(.5, 60), Q(1.12, 66), Q(.98, 0), 8, 10)
            if b["burun"] == "737":
                camlar = [((.5, 2), (.55, 32), (.82, 38), (.8, 2)), ((.57, 36), (.7, 66), (.92, 64), (.84, 40)),
                          ((.74, 68), (.95, 74), (1.05, 64), (.95, 66)), ((.86, 41), (.95, 60), (1.07, 56), (1.05, 42))]
            elif b["burun"] in ("787", "a220", "sivri"):
                camlar = [((.48, 2), (.58, 38), (.88, 44), (.82, 2)), ((.62, 42), (.86, 70), (1.12, 58), (.92, 46))]
            else:
                camlar = [((.46, 2), (.52, 34), (.8, 38), (.76, 2)), ((.55, 38), (.7, 68), (.93, 66), (.84, 42)), ((.74, 70), (.98, 70), (1.08, 55), (.97, 66))]
            for c in camlar:
                y.yama(m, cam, s, 1.018, *[Q(*q) for q in c], 5, 6)

        on = h - burunL - (.2 if b["kambur"] else .5)
        arka = -h + kuyrukL * .75
        pe, pb = (.36, .54) if b["buyukCam"] else (.27, .38)
        ara_ = .85 if t["pervane"] else .92
        if b.get("kucukJet"):                  # iş jetlerinde pencereler seyrek ve iri
            pe, pb, ara_ = .42, .52, 1.12
        for teta in ([60, 100] if b["ciftKat"] else [80]):
            da = math.degrees(pb / (r * ov))
            z = arka
            while z < on and not t["kargo"]:                 # kargo uçağında yolcu penceresi yok
                y.pencere(m, "Metal", s, z + pe / 2, teta, pe * 1.35, da * 1.28, 1.006)
                y.pencere(m, "Koyu", s, z + pe / 2, teta, pe, da, 1.011)
                z += ara_
        if b["kambur"]:
            z = h - L * .31
            while z < h - L * .12 and not t["kargo"]:
                hump.pencere(m, "Koyu", s, z + pe / 2, 69, pe, 14, 1.012)
                z += ara_

        kapilar = [h - burunL * .86, -h + kuyrukL * .86]
        if L > 44:
            kapilar.append(z0 + cr * .25)
        if L > 60:
            kapilar += [h - L * .3, -h + L * .3]
        ust = 82 if b["ciftKat"] else 56
        alt_ = 108 if t["pervane"] else 112
        for z in kapilar:
            g = 1.15 if t["genis"] else .9
            y.yama(m, "Metal", s, 1.012, (z - g / 2, ust), (z - g / 2, alt_), (z + g / 2, alt_), (z + g / 2, ust), 3, 10)
            y.yama(m, "Govde", s, 1.02, (z - g / 2 + .1, ust + 2), (z - g / 2 + .1, alt_ - 2), (z + g / 2 - .1, alt_ - 2), (z + g / 2 - .1, ust + 2), 3, 10)
            y.pencere(m, "Koyu", s, z, ara(ust, alt_, .3), .24, (alt_ - ust) * .13, 1.028)
            y.yama(m, "Koyu", s, 1.028, (z + g * .08, ara(ust, alt_, .55)), (z + g * .08, ara(ust, alt_, .6)), (z + g * .3, ara(ust, alt_, .6)), (z + g * .3, ara(ust, alt_, .55)), 1, 2)
        if not t["genis"] and not t["pervane"] and L > 30:
            for z in (z0 - cr * .32, z0 - cr * .32 - 1):
                y.yama(m, "Metal", s, 1.012, (z, 64), (z, 92), (z + .55, 92), (z + .55, 64), 1, 6)
        if t["kargo"] and b["kambur"]:                                      # 747F: yukarı açılan burun kapısının çizgileri
            zn = h - burunL * .62
            y.yama(m, "Koyu", s, 1.03, (zn - .12, 12), (zn - .12, 112), (zn + .12, 112), (zn + .12, 12), 1, 14)
            y.yama(m, "Koyu", s, 1.03, (zn, 111), (zn, 113.5), (h - burunL * .08, 113.5), (h - burunL * .08, 111), 14, 1)
        if t["kargo"] and s == -1:                                         # ana güverte kargo kapısı
            zk = h - L * .27
            y.yama(m, "Metal", s, 1.012, (zk - 2.0, 40), (zk - 2.0, 104), (zk + 2.0, 104), (zk + 2.0, 40), 3, 10)
            y.yama(m, "Govde", s, 1.02, (zk - 1.85, 43), (zk - 1.85, 101), (zk + 1.85, 101), (zk + 1.85, 43), 3, 10)
            y.yama(m, "Koyu", s, 1.028, (zk - 1.7, 52), (zk - 1.7, 56), (zk + 1.7, 56), (zk + 1.7, 52), 1, 2)
        y.yama(m, "Serit", s, 1.004, (-h + kuyrukL * .7, 96), (-h + kuyrukL * .7, 104), (h - burunL * .6, 104), (h - burunL * .6, 96), 48, 2)

    # antenler, pitot tüpleri
    for z, boyu in [(h - burunL - L * .06, .75), (z0 - cr * .2, .6), (-h + kuyrukL + L * .06, .5)]:
        ust = y.bul(z)[2] + y.bul(z)[3]
        kanat(m, "Metal", [((0, ust - .05, z), boyu * .9, .035, (1, 0, 0)), ((0, ust + boyu * .7, z - boyu * .55), boyu * .35, .015, (1, 0, 0))])
    for s in (-1, 1):
        for teta in (96, 112):
            p = y.nokta(s, h - burunL * .55, teta, 1, .09)
            silindir(m, "Metal", p, (0, 0, 1), .025, .45, 6)

    # ---------- kanatlar ----------
    for s in (-1, 1):
        def Yon(derece): return (-s * math.sin(math.radians(derece)), math.cos(math.radians(derece)), 0)
        def K(x, veter, kal): return ((s * x, KY(x), ZH(x)), veter, kal, Yon(0))
        kal = cr * .062
        x1, x2 = ara(xk, yari, .4), ara(xk, yari, .72)
        kanat(m, "Kanat", [K(x0 * .4, cr * 1.03, kal), K(x0, cr, kal), K(ara(x0, xk, .5), ara(cr, ck, .5), kal * .86), K(xk, ck, kal * .72),
                           K(x1, ara(ck, ct, .4), kal * .52), K(x2, ara(ck, ct, .72), kal * .4), K(ara(x2, yari, .6), ara(ck, ct, .88), kal * .32), K(yari, ct, kal * .26)])
        # kumanda yüzeyi derzleri
        for xa, xb, o in [(x0 + .3, xk, .74), (xk + .2, x2, .74), (x2 + .2, yari * .97, .72)]:
            pts = []
            for i in range(7):
                x = ara(xa, xb, i / 6)
                if x <= xk:
                    k = (x - x0) / ((xk - x0) or 1)
                    veter, kk = ara(cr, ck, k), ara(kal, kal * .72, k)
                else:
                    k = (x - xk) / ((yari - xk) or 1)
                    veter, kk = ara(ck, ct, k), ara(kal * .72, kal * .26, k)
                yy = KY(x) + kk * kalinlik(o) + .012
                zz = ZH(x) - veter * o
                pts += [(s * x, yy, zz + .045), (s * x, yy, zz - .045)]
            yuz = [(i + 2, i + 3, i + 1, i) if s > 0 else (i, i + 1, i + 3, i + 2) for i in range(0, 12, 2)]
            m.ekle("Metal", pts, yuz, False)

        uc = (s * yari, KY(yari), ZH(yari))

        def T(dx, dy, dz, veter, egim, kalin=.06): return (top(uc, (s * dx, dy, -dz)), veter, kalin, Yon(egim))
        kok0 = (uc, ct, cr * .016, Yon(0))
        o = kistir(kanatB / 36, .7, 1.7)
        u = b["uc"]
        if u == "rake":
            egri_kanat(m, "Kanat", [kok0, T(1.2 * o, .15 * o, 1.3 * o, ct * .62, 4), T(2.2 * o, .32 * o, 2.8 * o, ct * .34, 5), T(2.9 * o, .45 * o, 4.1 * o, ct * .1, 6, .02)])
        elif u == "egik":
            egri_kanat(m, "Kuyruk", [kok0, T(.8 * o, .25 * o, .7 * o, ct * .82, 22), T(1.4 * o, .9 * o, 1.6 * o, ct * .62, 48), T(1.8 * o, 2 * o, 3 * o, ct * .2, 66, .02)])
        elif u == "sharklet":
            egri_kanat(m, "Kuyruk", [kok0, T(.3, .15, .2, ct * .9, 30), T(.55, .6, .6, ct * .78, 66), T(.9, 2.5, 1.95, ct * .32, 80, .025)])
        elif u == "blended":
            egri_kanat(m, "Kuyruk", [kok0, T(.45 * o, .18, .35, ct * .86, 28), T(.8 * o, .8 * o, .95 * o, ct * .66, 62), T(1.15 * o, 2.5 * o, 2.2 * o, ct * .26, 76, .025)])
        elif u == "max":
            egri_kanat(m, "Kuyruk", [kok0, T(.35, .2, .25, ct * .86, 35), T(.65, .8, .8, ct * .64, 66), T(1.05, 2.7, 2.4, ct * .2, 78, .02)])
            egri_kanat(m, "Kuyruk", [(top(uc, (0, 0, -ct * .25)), ct * .7, .08, Yon(0)), T(.55, -.45, ct * .7, ct * .48, -55), T(.95, -1.35, ct * 1.35, ct * .12, -68, .02)])
        elif u == "cit":
            for yon_ in (1.05, -.95):
                kanat(m, "Kuyruk", [T(0, 0, .2, ct * .9, 90), T(.1, yon_ * o, 1.1 * o, ct * .3, 90, .02)])
        elif u == "kilic":
            egri_kanat(m, "Kuyruk", [kok0, T(.6, .3, .7, ct * .7, 35), T(1, 1.5, 2.3, ct * .12, 70, .02)])
        elif u == "kucuk":
            egri_kanat(m, "Kuyruk", [kok0, T(.25, .35, .55, ct * .75, 62), T(.65, 1.75 * o, 1.8 * o, ct * .28, 70, .025)])
        else:
            egri_kanat(m, "Kanat", [kok0, T(.3, .02, .25, ct * .8, 0, .04), T(.45, .03, .55, ct * .45, 0, .015)])

        # flap mekanizması kaportaları
        if not t["pervane"]:
            for oran in (.2, .45, .64):
                x, veter = ara(x0, yari, oran), ara(cr, ct, oran)
                c = (s * x, KY(x) - veter * .075, ZH(x) - veter * .8)
                donel(m, "Kanat", c, (0, 0, 1), [(-veter * .42, .02), (-veter * .28, .12), (-veter * .12, .2), (veter * .08, .23), (veter * .22, .16), (veter * .32, .02)], 16)

        # ---------- motorlar ----------
        if b.get("vKuyruk"):
            pass
        elif b["arkaMotor"]:
            c = (s * (r + mr * 1.15), r * .3, -h + L * .25)
            fan_motor(m, c, mr, motor * 2.3, b)
            kanat(m, "Kanat", [((s * r * .8, c[1], c[2] + .9), 2.4, .16, (0, 1, 0)), ((c[0] - s * mr * .7, c[1], c[2] + .4), 1.8, .12, (0, 1, 0))])
        else:
            for oran in oranlar:
                x = yari * oran
                if t["pervane"]:
                    pervane_motor(m, (s * x, KY(x) - mr * .35, ZH(x)), mr, aile == "Dash 8")
                    continue
                boy = motor * (1.75 if b["uc"] == "rake" or b["yassiMotor"] else 1.9)
                c = (s * x, KY(x) - mr * 1.18, ZH(x) + boy * .28)
                fan_motor(m, c, mr, boy, b)
                kanat(m, "Kanat", [((s * x, c[1] + mr * .85, c[2] + boy * .12), boy * .75, .13, (1, 0, 0)),
                                   ((s * x, KY(x) + .02, ZH(x) - .3), ara(cr, ct, oran) * .55, .13, (1, 0, 0))])

    # ---------- kuyruk ----------
    if b.get("trijet"):                          # üçüncü motor kuyruk dibinde, sırtta
        fan_motor(m, (0, r * ov + mr * .55, -h + L * .2), mr, motor * 2.3, b)
        kutu(m, "Govde", (0, r * ov * .8, -h + L * .19), (mr * .8, mr * .9, motor * 1.5), .1)
    fh, taban = b["fin"], r * .82 * ov
    kokV = fh * (1.05 if b["tKuyruk"] else .98)
    ucV = fh * (.55 if b["tKuyruk"] else .36)
    arkaZ = -h + kuyrukL * .22
    onZ = arkaZ + kokV
    tepeOn = onZ - fh * (.82 if b["tKuyruk"] else .93)
    yanF = (1, 0, 0)

    def F(k, kal): return ((0, taban + fh * k, ara(onZ, tepeOn, k)), ara(kokV, ucV, k), kal, yanF)
    if b.get("vKuyruk"):
        fan_motor(m, (0, r + mr * .95, -h + L * .34), mr, motor * 2.4, b)
        kutu(m, "Govde", (0, r * .9, -h + L * .34), (mr * .7, mr * .8, motor * 1.6), .1)
        for s in (-1, 1):
            yan = (s * .75, .66, 0)
            kanat(m, "Kuyruk", [((s * r * .3, r * .5, -h + L * .17), fh * .55, .12, yan), ((s * (r + fh * .62), r + fh * .72, -h + L * .05), fh * .3, .05, yan)])
    else:
        kanat(m, "Kuyruk", [((0, r * .25 * ov, onZ + fh * .08), kokV * 1.06, .24, yanF), F(0, .22), F(.25, .2), F(.5, .17), F(.75, .13), F(.96, .09),
                            ((0, taban + fh * 1.02, tepeOn - ucV * .18), ucV * .72, .03, yanF)])
        if b["sirtYuzgeci"]:
            kanat(m, "Kuyruk", [((0, r * .96, onZ + fh * .85), fh * .9, .05, yanF), ((0, taban + fh * .27, ara(onZ, tepeOn, .27) - .1), .4, .05, yanF)])

        yy = kanatB * (.17 if b["tKuyruk"] else .18)
        hv = yy * .36
        for s in (-1, 1):
            if b["tKuyruk"]:
                kk0 = (0, taban + fh, tepeOn + .3)
                kk1 = (s * yy * .92, taban + fh + .15, tepeOn - yy * .3)
                hv = max(ucV * .85, 1.6)
            else:
                z = -h + kuyrukL * .5 + hv * .55
                yu = y.bul(z - hv * .5)[3] + r * .15
                kk0 = (s * r * .15, yu, z)
                kk1 = (s * yy, yu + yy * .1, z - yy * max(.2, tanOk))
            orta = tuple(ara(kk0[j], kk1[j], .5) for j in range(3))
            kanat(m, "Kanat", [(kk0, hv, .16, (0, 1, 0)), (orta, hv * .71, .11, (0, 1, 0)), (kk1, hv * .42, .06, (0, 1, 0)),
                               (top(kk1, (s * .25, 0, -hv * .15)), hv * .22, .02, (0, 1, 0))])

    # ---------- iniş takımı ----------
    m.on_ek = "Takim_"
    tk = .72 if t["genis"] else .42 if t["pervane"] else .55
    if b.get("kucukJet"):
        tk = kistir(D * .155, .24, .5)
    gz = z0 - cr * .8

    def takim(x, z, dingil, ustY):
        alt_ = -irtifa + tk
        kalin_ = .21 if t["genis"] else .14
        orta = ara(alt_, ustY, .45)
        silindir(m, "Metal", (x, ara(orta, ustY, .5), z), (0, 1, 0), kalin_ * 1.25, ustY - orta, 16)
        silindir(m, "Krom", (x, ara(alt_, orta, .5), z), (0, 1, 0), kalin_ * .8, orta - alt_, 12)
        # payanda ve makas
        for dz, uz in [(1.0, .62), (-.9, .5)]:
            a, c = (x, orta, z), (x, ara(orta, ustY, uz + .3), z + dz)
            fark = cik(c, a)
            silindir(m, "Metal", carp(top(a, c), .5), fark, kalin_ * .45, math.sqrt(sum(q * q for q in fark)), 8)
        kutu(m, "Metal", (x, orta - .25, z - kalin_ * 1.4), (kalin_, .5, kalin_ * 1.6), .03)
        aralik = tk * 2.15
        if dingil > 1:
            kutu(m, "Metal", (x, alt_, z), (.26, .24, (dingil - 1) * aralik + .3), .06)
        for i in range(dingil):
            zz = z + (i - (dingil - 1) / 2) * aralik
            silindir(m, "Metal", (x, alt_, zz), (1, 0, 0), kalin_ * .55, tk * 1.5, 8)
            for s_ in (-1, 1):
                teker(m, (x + s_ * tk * .55, alt_, zz), tk, tk * .7)
        # takım kapağı
        kutu(m, "Govde", (x + math.copysign(tk * 1.15, x), ara(orta, ustY, .72), z), (.08, max(.4, (ustY - alt_) * .38), tk * 1.9), .03)

    for s in (-1, 1):
        if aile == "Dash 8":
            takim(s * yari * oranlar[0], z0 - cr * .75, 1, KY(yari * oranlar[0]) - mr)
        elif b["ustKanat"]:
            donel(m, "Govde", (s * r * .92, -r * .7, z0 - cr * .6), (0, 0, 1), [(-2.4, .08), (-1.7, r * .24), (-1.2, r * .34), (0, r * .37), (1, r * .36), (1.7, r * .26), (2.2, .08)], 20)
            takim(s * r * 1.15, z0 - cr * .6, 1, -r * .7)
        elif b["kambur"] or b["ciftKat"]:
            takim(s * r * 1.75, gz + 1.5, 2, KY(r * 1.75))
            takim(s * r * .75, gz - 2, b["dingil"], -r * .8)
        else:
            x = max(r * 1.3, kanatB * .095)
            takim(s * x, gz, b["dingil"], KY(x))
    nz = h - burunL * .8
    na = -irtifa + tk * .75
    silindir(m, "Metal", (0, (na - r * .7) / 2, nz), (0, 1, 0), .15, -r * .7 - na, 14)
    silindir(m, "Metal", (0, na, nz), (1, 0, 0), .07, tk * 1.4, 8)
    for s in (-1, 1):
        teker(m, (s * tk * .5, na, nz), tk * .75, tk * .55)
        kutu(m, "Govde", (s * tk * 1.05, -r * ov - .35, nz + .55), (.06, .75, 1.1), .02)
    silindir(m, "Cam", (0, (na - r * .7) / 2, nz + .2), (0, 0, 1), .1, .14, 10)   # taksi farı
    m.on_ek = ""

    k = .45 if b["tKuyruk"] else .5
    veter = ara(kokV, ucV, k)
    meta = dict(irtifa=irtifa, ciftKat=1.0 if b["ciftKat"] else 0.0, ovallik=ov,
                logoY=taban + fh * k, logoZ=ara(onZ, tepeOn, k) - veter * .5, logoBoy=min(veter * .82, fh * .55),
                ucY=KY(yari), ucZ=ZH(yari))
    return m, meta


# ---------------------------------------------------------------- yer araçları (ileri yön +z, zemin y=0)
def tekerlekler(m, x, zler, r, en):
    for z in zler:
        for s in (-1, 1):
            teker(m, (s * x, r, z), r, en)


def camli_kabin(m, mat, merkez, boyut):
    x, y, z = merkez
    g, yk, d = boyut
    kutu(m, mat, (x, y - yk * .28, z), (g, yk * .44, d), .12)
    kutu(m, "Cam", (x, y + yk * .1, z), (g * .96, yk * .4, d * .94), .22)
    kutu(m, mat, (x, y + yk * .36, z), (g * .98, yk * .14, d * .88), .09)
    for sx in (-1, 1):
        for sz in (-1, 1):
            kutu(m, mat, (x + sx * g * .45, y + yk * .1, z + sz * d * .43), (.12, yk * .42, .12), .03)
        kutu(m, "Koyu", (x + sx * (g / 2 + .22), y, z + d * .42), (.18, .28, .12), .03)


def farlar(m, g, y, on, arka):
    for s in (-1, 1):
        kutu(m, "Sari", (s * g * .34, y, on), (.32, .18, .06), .02)
        kutu(m, "Kirmizi", (s * g * .34, y, arka), (.28, .16, .06), .02)


def araba():
    m = Model()
    kutu(m, "Boya", (0, .78, 0), (2, .62, 4.5), .22)
    kutu(m, "Boya", (0, 1.1, 1.55), (1.9, .22, 1.3), .1)
    kutu(m, "Cam", (0, 1.42, -.28), (1.82, .56, 2.35), .27)
    kutu(m, "Boya", (0, 1.7, -.38), (1.68, .12, 1.55), .05)
    for s in (-1, 1):
        kutu(m, "Boya", (s * .86, 1.4, -.3), (.08, .5, .14), .02)
        kutu(m, "Koyu", (s * 1.1, 1.18, .82), (.2, .14, .12), .03)
    kutu(m, "Koyu", (0, .52, 2.24), (1.7, .22, .12), .04)
    kutu(m, "Koyu", (0, .52, -2.24), (1.7, .22, .12), .04)
    farlar(m, 2, .86, 2.26, -2.26)
    tekerlekler(m, .93, [-1.45, 1.45], .42, .34)
    return m


def tanker():
    m = Model()
    kutu(m, "Koyu", (0, .95, 0), (2.2, .35, 8), .08)
    camli_kabin(m, "Kirmizi", (0, 2.2, 3.1), (2.5, 2.2, 1.9))
    donel(m, "Beyaz", (0, 2.25, -1), (0, 0, 1), [(-3.05, .3), (-2.95, .95), (-2.65, 1.25), (2.65, 1.25), (2.95, .95), (3.05, .3)], 36)
    for z in (-2.2, -.2, 1.8):
        donel(m, "Metal", (0, 2.25, z - 1), (0, 0, 1), [(-.07, 1.27), (.07, 1.27)], 36, kapak=False)
    kutu(m, "Metal", (0, 3.55, -1), (.5, .12, 5.2), .03)
    for s in (-1, 1):
        kutu(m, "Metal", (s * 1.12, 1.15, -1.2), (.12, .12, 4.6), .03)
        silindir(m, "Koyu", (s * 1.15, 1.15, 1.4), (1, 0, 0), .38, .25, 20)
    farlar(m, 2.5, 1.35, 4.07, -4.02)
    silindir(m, "Sari", (0, 3.42, 3.1), (0, 1, 0), .14, .18, 10)
    tekerlekler(m, 1.12, [-2.8, -1.4, 3.1], .6, .45)
    return m


def bagaj():
    m = Model()
    kutu(m, "Sari", (0, .85, 4), (1.9, .55, 2.7), .16)
    kutu(m, "Sari", (0, 1.2, 4.85), (1.7, .35, .95), .14)
    kutu(m, "Cam", (0, 1.62, 4.38), (1.65, .55, .08), .02)
    kutu(m, "Koyu", (0, 1.25, 3.3), (1.2, .55, .16), .06)
    for s in (-1, 1):
        for z in (3.05, 4.4):
            silindir(m, "Koyu", (s * .84, 1.65, z), (0, 1, 0), .05, 1.1, 8)
    kutu(m, "Sari", (0, 2.2, 3.72), (1.85, .1, 1.55), .04)
    silindir(m, "Sari", (0, 2.36, 3.72), (0, 1, 0), .13, .18, 10)
    farlar(m, 1.9, 1.0, 5.37, 2.63)
    tekerlekler(m, .92, [3.1, 4.9], .42, .34)
    renk = ["Mavi", "Kirmizi", "Koyu", "Gri"]
    for n in range(3):
        z = 1 - n * 2.7
        kutu(m, "Gri", (0, .72, z), (1.9, .18, 2.3), .05)
        silindir(m, "Koyu", (0, .7, z + 1.35), (0, 0, 1), .05, .45, 6)
        for sx in (-1, 1):
            for sz in (-1, 1):
                silindir(m, "Metal", (sx * .9, 1.35, z + sz * 1.08), (0, 1, 0), .045, 1.1, 8)
        kutu(m, "Gri", (0, 1.92, z), (1.95, .09, 2.35), .03)
        for k, (dx, dz) in enumerate([(-.42, -.55), (.42, -.45), (-.38, .55), (.45, .5)]):
            kutu(m, renk[(n + k) % 4], (dx, 1.07 + (k % 2) * .04, dz + z), (.7, .5, .88), .13, (k - 1.5) * 7)
        tekerlekler(m, .95, [z - .75, z + .75], .28, .22)
    return m


# ---------------------------------------------------------------- çalıştır
def tipler():
    with open(os.path.join(KOK, "Oyun", "Assets", "Scripts", "Veri.cs"), encoding="utf-8-sig") as d:
        veri = re.search(r'const string Veriler = @"(.*?)";', d.read(), re.S).group(1)
    for satir in veri.strip().splitlines():
        f = satir.strip().split("|")
        yield dict(kod=f[0], aile=f[2], genis=f[11] == "1", boy=float(f[12]), kanat=float(f[13]), cap=float(f[14]),
                   motor=float(f[15]), pervane=len(f) > 16 and f[16] == "p", dort=len(f) > 16 and f[16] == "4",
                   kargo=len(f) > 17 and f[17] != "")


def kaydet(m, ad, meta, olcek=OLCEK):
    kose = m.yaz(ad, meta, olcek)
    if ad in ("A320", "B77W", "AT76", "tanker", "bagaj", "araba", "terminal", "kule", "hangar"):      # örnek .blend dosyaları
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(KAYIT, ad + ".blend"), compress=True)
    print("MODEL", ad, kose)


os.makedirs(CIKTI, exist_ok=True)
os.makedirs(KAYIT, exist_ok=True)
istenen = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for t in tipler():
    if not istenen or t["kod"] in istenen:
        m, meta = ucak(t)
        kaydet(m, t["kod"], meta)
for ad, f in [("araba", araba), ("tanker", tanker), ("bagaj", bagaj)]:
    if not istenen or ad in istenen:
        kaydet(f(), ad, {})

exec(open(os.path.join(KOK, "blender", "ozel.py"), encoding="utf-8").read())
exec(open(os.path.join(KOK, "blender", "dunya.py"), encoding="utf-8").read())
for ad, f in SAHNE:
    if not istenen or ad in istenen:
        kaydet(f(), ad, {}, 40.0 if ad not in ("tepeler", "metro") else 18.0 if ad == "tepeler" else 55.0)
for ad, f in ARACLAR:
    if not istenen or ad in istenen:
        kaydet(f(), ad, {})
