using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Re-bind the conventional imported atlas after script/domain reload and scene
// open. The saved layout is kept intact; only its one material is repaired.
// If an importer cannot produce a Texture2D, decode the same PNG bytes in Unity
// and persist the recovered color texture. No runtime asset creation is needed.
[InitializeOnLoad]
public static class WardrobeAtlasRepair
{
    const string PngPath = "Assets/Puzzle And Mechanics/Smoke Grenade/Wardrobe Base Color Atlas.png";
    const string RecoveredPath = "Assets/Puzzle And Mechanics/Smoke Grenade/Wardrobe Base Color Atlas recovered.asset";
    const string Folder = "Assets/Scene/Shrek Play Room/HiddenEnvironmentAssets/";
    const string MaterialPath = Folder + "Wardrobe Material 0.mat";
    static bool busy;
    static readonly string[] ExtraMaps = {
        "_BumpMap","_DetailAlbedoMap","_DetailMask","_DetailNormalMap",
        "_EmissionMap","_MetallicGlossMap","_OcclusionMap","_ParallaxMap","_SpecGlossMap"};
    static readonly string[] ExtraKeywords = {
        "_NORMALMAP","_PARALLAXMAP","_METALLICSPECGLOSSMAP","_OCCLUSIONMAP",
        "_DETAIL_MULX2","_DETAIL_SCALED","_EMISSION"};

    static WardrobeAtlasRepair()
    {
        EditorApplication.delayCall += RepairOpenScene;
        EditorSceneManager.sceneOpened += (scene, mode) => {
            if(scene.path==HidingEnvironmentBaker.ScenePath) EditorApplication.delayCall += RepairOpenScene;
        };
        EditorApplication.playModeStateChanged += state => {
            if(state==PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += RepairOpenScene;
            if(state!=PlayModeStateChange.ExitingEditMode)return;
            var scene=SceneManager.GetSceneByPath(HidingEnvironmentBaker.ScenePath);
            if(!scene.IsValid() || !scene.isLoaded || Layouts(scene).Length==0 || Ready(scene))return;
            // Import and save only in stable Edit Mode, never while entering Play.
            EditorApplication.isPlaying=false;
            EditorApplication.delayCall += RepairOpenScene;
            Debug.LogWarning("Shrek: repairing wardrobe atlas in Edit Mode. Press Play again when complete.");
        };
    }

    static bool Usable(Texture2D tex) => tex && tex.width==1024 && tex.height==1024 && tex.mipmapCount>1;
    static bool IsAtlas(Texture2D tex) => Usable(tex) && (AssetDatabase.GetAssetPath(tex)==PngPath || AssetDatabase.GetAssetPath(tex)==RecoveredPath);

    public static Texture2D LoadAtlas()
    {
        // The PNG is the single source of truth and normally uses Unity's own
        // 1024 BC1 TextureImporter. The native-serialized atlas is no longer used.
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(PngPath);
        if(Usable(tex))return tex;
        try
        {
            if(File.Exists(PngPath))
            {
                AssetDatabase.ImportAsset(PngPath,ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                tex=AssetDatabase.LoadAssetAtPath<Texture2D>(PngPath);
                if(Usable(tex))return tex;
            }
        }
        catch(Exception e){Debug.LogWarning("Shrek: wardrobe PNG import unavailable; trying direct image recovery. "+e.Message);}
        var existing=AssetDatabase.LoadAssetAtPath<Texture2D>(RecoveredPath);
        if(Usable(existing))return existing;
        if(!File.Exists(PngPath))return null;
        Texture2D recovered=null;
        try
        {
            recovered=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
            if(!ImageConversion.LoadImage(recovered,File.ReadAllBytes(PngPath),false) || recovered.width!=1024 || recovered.height!=1024)
                throw new InvalidDataException("Wardrobe PNG did not decode to 1024 x 1024.");
            recovered.name="Wardrobe Base Color Atlas recovered";
            recovered.wrapMode=TextureWrapMode.Clamp;
            recovered.filterMode=FilterMode.Trilinear;
            recovered.anisoLevel=4;
            recovered.Apply(true,false);
            try{EditorUtility.CompressTexture(recovered,TextureFormat.DXT1,TextureCompressionQuality.Best);}
            catch(Exception e){Debug.LogWarning("Shrek: recovered wardrobe atlas remains uncompressed: "+e.Message);}
            if(!Usable(recovered))throw new InvalidDataException("Recovered wardrobe atlas is invalid.");
            // Leave readable: this is a Unity-created persistent asset, not a
            // manually serialized texture. If a stale invalid asset exists, keep
            // its GUID while replacing its decoded content.
            if(existing)
            {
                EditorUtility.CopySerialized(recovered,existing);
                Object.DestroyImmediate(recovered);
                recovered=null;
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                return existing;
            }
            AssetDatabase.CreateAsset(recovered,RecoveredPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Shrek: wardrobe atlas recovered directly from the 1024 color PNG.");
            return recovered;
        }
        catch(Exception e)
        {
            if(recovered && !AssetDatabase.Contains(recovered))Object.DestroyImmediate(recovered);
            Debug.LogError("Shrek: could not recover wardrobe base color atlas: "+e);
            return null;
        }
    }

    static WardrobeSceneLayout[] Layouts(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(r=>r.GetComponentsInChildren<WardrobeSceneLayout>(true)).ToArray();

    static Renderer[] Renderers(Scene scene) => Layouts(scene).SelectMany(w=>w.GetComponentsInChildren<MeshRenderer>(true))
        .Where(r=>{
            var filter=r.GetComponent<MeshFilter>();
            if(!filter || !filter.sharedMesh || filter.sharedMesh.subMeshCount!=1)return false;
            string p=AssetDatabase.GetAssetPath(filter.sharedMesh);
            return p.StartsWith(Folder+"Wardrobe mesh ") || p.StartsWith(Folder+"Wardrobe Lite ");
        }).Cast<Renderer>().ToArray();

    static bool Bound(Material mat, Texture2D texture) => mat && mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap")==texture &&
        (!mat.HasProperty("_MainTex") || mat.GetTexture("_MainTex")==texture);

    public static bool Ready(Scene scene)
    {
        var layouts=Layouts(scene);
        if(layouts.Length==0)return false;
        var renderers=Renderers(scene);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if(renderers.Length!=layouts.Length*3 || !mat || !mat.HasProperty("_BaseMap"))return false;
        var texture=mat.GetTexture("_BaseMap") as Texture2D;
        return IsAtlas(texture) && Bound(mat,texture) && renderers.All(r=>r.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Wardrobe Lite ") && r.sharedMaterials.Length==1 && r.sharedMaterial==mat);
    }

    [MenuItem("Tools/Shrek/Repair wardrobe base color")]
    static void RepairOpenScene()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || busy)return;
        var scene=SceneManager.GetSceneByPath(HidingEnvironmentBaker.ScenePath);
        if(scene.IsValid() && scene.isLoaded && Layouts(scene).Length>0)TryRepair(scene);
    }

    public static bool TryRepair(Scene scene)
    {
        if(busy || !scene.IsValid() || !scene.isLoaded || scene.path!=HidingEnvironmentBaker.ScenePath)return false;
        busy=true;
        try
        {
            var layouts=Layouts(scene);
            var renderers=Renderers(scene);
            if(layouts.Length==0 || renderers.Length!=layouts.Length*3)
            {
                Debug.LogError("Shrek: expected three optimized wardrobe mesh renderers per saved wardrobe. Check the optimization patch.");
                return false;
            }
            var texture=LoadAtlas();
            if(!IsAtlas(texture))throw new InvalidOperationException("Wardrobe color atlas is missing or invalid.");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if(!mat || !mat.HasProperty("_BaseMap"))throw new InvalidOperationException("Missing wardrobe atlas material or incompatible shader.");
            bool changed=false;
            foreach(string p in new[]{"_BaseMap","_MainTex"})
            {
                if(!mat.HasProperty(p))continue;
                if(mat.GetTexture(p)!=texture){mat.SetTexture(p,texture);changed=true;}
                if(mat.GetTextureScale(p)!=Vector2.one){mat.SetTextureScale(p,Vector2.one);changed=true;}
                if(mat.GetTextureOffset(p)!=Vector2.zero){mat.SetTextureOffset(p,Vector2.zero);changed=true;}
            }
            foreach(string p in new[]{"_BaseColor","_Color"})
                if(mat.HasProperty(p) && mat.GetColor(p)!=Color.white){mat.SetColor(p,Color.white);changed=true;}
            foreach(var p in ExtraMaps)
                if(mat.HasProperty(p) && mat.GetTexture(p)){mat.SetTexture(p,null);changed=true;}
            foreach(var k in ExtraKeywords)
                if(mat.IsKeywordEnabled(k)){mat.DisableKeyword(k);changed=true;}
            if(changed){EditorUtility.SetDirty(mat);AssetDatabase.SaveAssets();}
            bool wasDirty=scene.isDirty, sceneChanged=false;
            var pieces=HidingEnvironmentBaker.LightWardrobe();
            foreach(var layout in layouts)
            {
                var parts=new[]{layout.transform.Find("Carcass"),layout.left,layout.right};
                for(int i=0;i<parts.Length;i++)
                {
                    var filter=parts[i].GetComponent<MeshFilter>();
                    if(filter.sharedMesh==pieces[i])continue;
                    filter.sharedMesh=pieces[i];
                    EditorUtility.SetDirty(filter);
                    sceneChanged=true;
                }
            }
            foreach(var renderer in renderers)
                if(renderer.sharedMaterials.Length!=1 || renderer.sharedMaterial!=mat)
                {
                    renderer.sharedMaterials=new[]{mat};
                    EditorUtility.SetDirty(renderer);sceneChanged=true;
                }
            if(sceneChanged)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if(!wasDirty)EditorSceneManager.SaveScene(scene);
                else Debug.Log("Shrek: wardrobe material repaired. Save the scene with your other edits.");
            }
            bool ready=Ready(scene);
            if(ready && (changed || sceneChanged))Debug.Log("Shrek: wardrobe color atlas repaired on "+renderers.Length+" renderers.");
            return ready;
        }
        catch(Exception e){Debug.LogError("Shrek: wardrobe color repair failed: "+e);return false;}
        finally{busy=false;}
    }
}

// The baker runs at order -100; repair afterward so a clean batch build also
// gets the atlas even when the scene has not been opened interactively.
public sealed class WardrobeAtlasBuildCheck : IPreprocessBuildWithReport
{
    public int callbackOrder=>-99;
    public void OnPreprocessBuild(BuildReport report)
    {
        if(!EditorBuildSettings.scenes.Any(s=>s.enabled && s.path==HidingEnvironmentBaker.ScenePath))return;
        var scene=SceneManager.GetSceneByPath(HidingEnvironmentBaker.ScenePath);
        bool opened=!scene.IsValid() || !scene.isLoaded;
        if(opened)scene=EditorSceneManager.OpenScene(HidingEnvironmentBaker.ScenePath,OpenSceneMode.Additive);
        try
        {
            if(!WardrobeAtlasRepair.TryRepair(scene))throw new BuildFailedException("Wardrobe base color atlas is not ready. Open Shrek Play Room, use Tools/Shrek/Repair wardrobe base color, and save.");
        }
        finally{if(opened && scene.IsValid() && scene.isLoaded && !scene.isDirty)EditorSceneManager.CloseScene(scene,true);}
    }
}
