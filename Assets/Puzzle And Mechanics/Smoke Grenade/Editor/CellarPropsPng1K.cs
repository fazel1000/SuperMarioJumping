using UnityEditor;
using UnityEngine;
using System.IO;

internal static class CellarPropsPng1K
{
    const string Folder = "Assets/Scene/Shrek Play Room/HiddenEnvironmentAssets/";
    const string FileName = Folder + "CellarProps_Detail.png";
    const string Marker = "Library/CellarPropsPng1K-v1.done";

    [InitializeOnLoadMethod]
    static void Schedule()
    {
        if (!File.Exists(Marker)) EditorApplication.delayCall += Install;
    }

    [MenuItem("Tools/Cellar/Connect Props PNG 1K")]
    static void Install()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += Install;
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Folder + "CellarProps.mat");
        if (!mat || !mat.HasProperty("_BaseMap"))
        {
            Debug.LogWarning("CellarProps.mat or its Base Map is missing. The material was left unchanged.");
            return;
        }
        var png = AssetDatabase.LoadAssetAtPath<Texture2D>(FileName);
        if (!png || png.width != 1024 || png.height != 1024)
        {
            AssetDatabase.ImportAsset(FileName, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            png = AssetDatabase.LoadAssetAtPath<Texture2D>(FileName);
        }
        if (!png || png.width != 1024 || png.height != 1024)
        {
            Debug.LogError("CellarProps_Detail.png failed to import at 1024 x 1024. Existing texture retained.");
            return;
        }
        Texture previous = mat.GetTexture("_BaseMap");
        if (previous && previous != png && AssetDatabase.GetAssetPath(previous) != Folder + "CellarProps_Detail.asset")
        {
            Debug.LogWarning("CellarProps uses a different atlas. Kept the current map to avoid a UV mismatch.", mat);
            return;
        }
        if (previous != png || (mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != png))
        {
            Undo.RecordObject(mat, "Connect CellarProps PNG 1K");
            mat.SetTexture("_BaseMap", png);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", png);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
        }
        if (mat.GetTexture("_BaseMap") != png) return;
        File.WriteAllText(Marker, "CellarProps_Detail.png");
        Debug.Log("CellarProps: PNG 1024x1024 connected.", mat);
    }
}
