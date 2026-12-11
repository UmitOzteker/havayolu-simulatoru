using System.Collections.Generic;
using UnityEngine;

// Sahne parçalarını kodla üreten yardımcılar.
public static class Yapi
{
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    public static Material Mat(string hex, float smooth = .2f, float metal = 0f)
    {
        string key = hex + "|" + smooth + "|" + metal;
        if (mats.TryGetValue(key, out var m)) return m;
        m = new Material(Resources.Load<Material>("Temel")) { color = Hex(hex) };
        m.SetFloat("_Glossiness", smooth);
        m.SetFloat("_Metallic", metal);
        return mats[key] = m;
    }

    public static Material Isik(string hex)
    {
        var m = new Material(Resources.Load<Material>("Isikli")) { color = Hex(hex) };
        m.SetColor("_EmissionColor", Hex(hex));
        return m;
    }

    public static GameObject Obj(string ad, Transform parent, Vector3 pos)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        return g;
    }

    static GameObject Prim(PrimitiveType t, Transform p, Vector3 pos, Vector3 scale, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        Object.Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    public static GameObject Kutu(Transform p, Vector3 pos, Vector3 size, Material m) => Prim(PrimitiveType.Cube, p, pos, size, m);
    public static GameObject Kure(Transform p, Vector3 pos, float d, Material m) => Prim(PrimitiveType.Sphere, p, pos, Vector3.one * d, m);

    // axis: silindirin uzandığı yön
    public static GameObject Silindir(Transform p, Vector3 pos, float d, float len, Material m, Vector3 axis)
    {
        var g = Prim(PrimitiveType.Cylinder, p, pos, new Vector3(d, len / 2f, d), m);
        g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
        return g;
    }

    static GameObject MeshObj(Transform p, Mesh mesh, Material m, Vector3 pos)
    {
        var g = Obj("mesh", p, pos);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    // Gövde gibi dönel yüzey. profil: (z, yarıçap, y kayması)
    public static GameObject Govde(Transform p, Vector3[] profil, Material m, Vector3 pos, int n = 28)
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        foreach (var s in profil)
            for (int i = 0; i <= n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(a) * s.y, Mathf.Sin(a) * s.y + s.z, s.x));
            }
        int w = n + 1;
        for (int k = 0; k < profil.Length - 1; k++)
            for (int i = 0; i < n; i++)
            {
                int a = k * w + i, b = a + 1, c = a + w, d = c + 1;
                t.AddRange(new[] { a, b, c, b, d, c });
            }
        var mesh = new Mesh();
        mesh.SetVertices(v);
        mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals();
        return MeshObj(p, mesh, m, pos);
    }

    // 4 köşeli plaka (kanat, dümen). üst köşeler a,b,c,d sırayla çevresel; kalınlık yönü th.
    public static GameObject Plaka(Transform p, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 th, Material m)
    {
        var o = new[] { a, b, c, d };
        var v = new List<Vector3>();
        var t = new List<int>();
        Vector3 merkez = (a + b + c + d) / 4f;
        void Yuz(Vector3 q, Vector3 r, Vector3 s, Vector3 u)
        {
            Vector3 fm = (q + r + s + u) / 4f;
            if (Vector3.Dot(Vector3.Cross(r - q, s - q), fm - merkez) < 0) { var x = r; r = u; u = x; }
            int i = v.Count;
            v.AddRange(new[] { q, r, s, u });
            t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        Vector3 h = th / 2f;
        Yuz(a + h, b + h, c + h, d + h);
        Yuz(a - h, b - h, c - h, d - h);
        for (int i = 0; i < 4; i++) Yuz(o[i] + h, o[(i + 1) % 4] + h, o[(i + 1) % 4] - h, o[i] - h);
        var mesh = new Mesh();
        mesh.SetVertices(v);
        mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals();
        return MeshObj(p, mesh, m, Vector3.zero);
    }

    static readonly Dictionary<Texture, Material> resimler = new Dictionary<Texture, Material>();
    // Saydam zeminli resim levhası; en uzun kenarı "boy" kadardır.
    public static GameObject Resim(Transform p, Vector3 pos, Quaternion rot, Texture2D doku, float boy)
    {
        if (!resimler.TryGetValue(doku, out var m)) resimler[doku] = m = new Material(Resources.Load<Shader>("Logo")) { mainTexture = doku };
        float en = Mathf.Max(doku.width, doku.height);
        var g = Prim(PrimitiveType.Quad, p, pos, new Vector3(boy * doku.width / en, boy * doku.height / en, 1), m);
        g.transform.localRotation = rot;
        g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    // Derinlik testli 3D yazı (uçağın arkasından görünmez).
    public static TextMesh Yazi(Transform p, Vector3 pos, Quaternion rot, string text, float yukseklik, Color col)
    {
        var g = Obj("yazi", p, pos);
        g.transform.localRotation = rot;
        var tm = g.AddComponent<TextMesh>();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = font;
        tm.fontSize = 96;
        tm.fontStyle = FontStyle.Bold;
        tm.characterSize = yukseklik * 10f / 96f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = col;
        tm.text = text;
        var r = g.GetComponent<MeshRenderer>();
        var mat = new Material(Resources.Load<Shader>("Yazi3D")) { mainTexture = font.material.mainTexture };
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        g.AddComponent<YaziAtlas>().font = font;
        return tm;
    }
}

// Dinamik font atlası yeniden oluşunca dokuyu tazeler.
public class YaziAtlas : MonoBehaviour
{
    public Font font;
    Renderer r;
    void Start() { r = GetComponent<Renderer>(); }
    void LateUpdate() { if (r.sharedMaterial.mainTexture != font.material.mainTexture) r.sharedMaterial.mainTexture = font.material.mainTexture; }
}
