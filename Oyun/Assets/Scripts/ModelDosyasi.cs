using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Blender'da üretilen modelleri (blender/uret.py) Resources/Modeller altından yükler.
public static class ModelDosyasi
{
    public class Parca { public string malzeme; public Mesh ag; }
    public class Model
    {
        public readonly Dictionary<string, float> olcu = new Dictionary<string, float>();
        public readonly List<Parca> parcalar = new List<Parca>();
    }

    static readonly Dictionary<string, Model> onbellek = new Dictionary<string, Model>();

    public static Model Yukle(string ad)
    {
        if (onbellek.TryGetValue(ad, out var m)) return m;
        var dosya = Resources.Load<TextAsset>("Modeller/" + ad);
        if (!dosya) { Debug.LogError("model yok: " + ad); return onbellek[ad] = new Model(); }
        using (var d = new BinaryReader(new MemoryStream(dosya.bytes)))
        {
            d.ReadBytes(4);
            float olcek = d.ReadSingle();
            m = new Model();
            for (int n = d.ReadInt32(); n > 0; n--) { string k = Yazi(d); m.olcu[k] = d.ReadSingle(); }
            for (int n = d.ReadInt32(); n > 0; n--)
            {
                var p = new Parca { malzeme = Yazi(d), ag = new Mesh() };
                int kose = d.ReadInt32();
                var v = new Vector3[kose]; var nrm = new Vector3[kose];
                for (int i = 0; i < kose; i++)
                {
                    v[i] = new Vector3(d.ReadInt16(), d.ReadInt16(), d.ReadInt16()) / olcek;
                    nrm[i] = new Vector3(d.ReadSByte(), d.ReadSByte(), d.ReadSByte()).normalized;
                }
                int adet = d.ReadInt32();
                var t = new int[adet];
                bool genis = kose > 65535;
                for (int i = 0; i < adet; i++) t[i] = genis ? d.ReadInt32() : d.ReadUInt16();
                if (genis) p.ag.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                p.ag.vertices = v; p.ag.normals = nrm; p.ag.triangles = t;
                p.ag.RecalculateBounds();
                m.parcalar.Add(p);
            }
        }
        return onbellek[ad] = m;
    }

    static string Yazi(BinaryReader d) => System.Text.Encoding.UTF8.GetString(d.ReadBytes(d.ReadInt32()));

    // sabit renkli malzemeler; Govde, Kuyruk, Serit ve Boya çağırandan gelir
    static Material Ortak(string ad)
    {
        switch (ad)
        {
            case "Metal": return Yapi.Mat("#aeb9c1", .6f, .6f);
            case "Krom": return Yapi.Mat("#dfe6ea", .85f, .85f);
            case "Kanat": return Yapi.Mat("#c3ccd3", .55f, .45f);
            case "Koyu": return Yapi.Mat("#12202c", .85f, .3f);
            case "Cam": return Yapi.Mat("#2b4256", .92f, .4f);
            case "Maske": return Yapi.Mat("#0d0f12", .6f, .2f);
            case "Lastik": return Yapi.Mat("#15171a", .1f);
            case "Sari": return Yapi.Mat("#e8b923", .45f);
            case "Kirmizi": return Yapi.Mat("#c0392b", .5f, .1f);
            case "Mavi": return Yapi.Mat("#2f6fb4", .45f);
            case "Gri": return Yapi.Mat("#6b7783", .4f, .3f);
            case "Beyaz": return Yapi.Mat("#eef1f3", .65f, .3f);
            case "Duvar": return Yapi.Mat("#d9dde1", .3f);
            case "Cati": return Yapi.Mat("#eef1f3", .5f, .1f);
            case "Celik": return Yapi.Mat("#b8c0c7", .55f, .55f);
            case "Sac": return Yapi.Mat("#aab4bc", .45f, .5f);
            case "Levha": return Yapi.Mat("#17222c", .4f);
            case "Beton": return Yapi.Mat("#7b848d", .25f);
            case "Yesil": return Yapi.Mat("#2f8f5a", .4f);
            case "Govde": return Yapi.Mat("#5a3d28", .05f);
            case "Yaprak": return Yapi.Mat("#37662f", .05f);
            case "Tepe": return Yapi.Mat("#46603a", .02f);
            case "CamIsik": return Havalimani.CamMat;
            case "SehirIsik": return Havalimani.SehirMat;
            default: return Yapi.Mat("#9aa3ab", .3f);
        }
    }

    public static Model Ekle(Transform kok, string ad, System.Func<string, Material> ozel = null)
    {
        var m = Yukle(ad);
        foreach (var p in m.parcalar)
        {
            var g = Yapi.Obj(p.malzeme, kok, Vector3.zero);
            var ad_ = p.malzeme.StartsWith("Takim_") ? p.malzeme.Substring(6) : p.malzeme;
            g.AddComponent<MeshFilter>().sharedMesh = p.ag;
            g.AddComponent<MeshRenderer>().sharedMaterial = ozel?.Invoke(ad_) ?? Ortak(ad_);
        }
        return m;
    }
}
