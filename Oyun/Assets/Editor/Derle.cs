using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Derle
{
    public static void Windows()
    {
        Directory.CreateDirectory("Assets/Resources");
        Mat("Temel", "Standard", false);
        Mat("Isikli", "Standard", true);
        Mat("Gok", "Skybox/Procedural", false);

        const string sahne = "Assets/Ana.unity";
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(s, sahne);

        PlayerSettings.companyName = "Havayolu";
        PlayerSettings.productName = "Havayolu Simulatoru Unity";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;

        var r = BuildPipeline.BuildPlayer(new[] { sahne }, "D:/HavayoluSimulatoru/Oyna/HavayoluSimulatoru.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("DERLEME " + r.summary.result + " " + r.summary.totalErrors);
        EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    static void Mat(string ad, string shader, bool isikli)
    {
        string yol = "Assets/Resources/" + ad + ".mat";
        if (File.Exists(yol)) return;
        var m = new Material(Shader.Find(shader));
        if (isikli)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", Color.white);
        }
        AssetDatabase.CreateAsset(m, yol);
        AssetDatabase.SaveAssets();
    }
}
