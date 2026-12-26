using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Applied once to the already saved cellar as well as to a newly created cellar.
// Never changes the rest of the scene's existing lights or materials.
internal static class CellarLightingOptimization
{
    const int Version=1;
    const int MaxTextureSize=1024;
    const string AssetFolder="Assets/Scene/Shrek Play Room/HiddenEnvironmentAssets";
    static readonly Color[] BrighterTint={
        new Color(.87f,.82f,.72f), new Color(.79f,.77f,.73f),
        new Color(.97f,.92f,.85f), new Color(.65f,.61f,.59f)
    };
    static readonly string[] MaterialNames={
        "Cellar Material 0 Weathered wood walls",
        "Cellar Material 1 Stone floor",
        "Cellar Material 2 Timber furnishings",
        "Cellar Material 3 Dark beams and trim"
    };
    static bool busy;

    [MenuItem("Tools/Shrek/Prepare cellar baked lighting")]
    static void UpgradeOpenScene()
    {
        var scene=SceneManager.GetSceneByPath(HidingEnvironmentBaker.ScenePath);
        if(!scene.IsValid() || !scene.isLoaded)
        { Debug.LogWarning("Open Shrek Play Room first.");return; }
        TryUpgrade(scene,true);
    }

    internal static void TryUpgrade(Scene scene,bool force=false)
    {
        if(busy || !scene.IsValid() || !scene.isLoaded ||
           EditorApplication.isPlayingOrWillChangePlaymode) return;
        bool wasDirty=scene.isDirty, changed=false;
        busy=true;
        try
        {
            foreach(var sceneRoot in scene.GetRootGameObjects())
            foreach(var layout in sceneRoot.GetComponentsInChildren<CellarSceneLayout>(true))
            {
                if(!layout || (!force && layout.optimizationVersion>=Version))continue;
                Prepare(layout);
                layout.optimizationVersion=Version;
                EditorUtility.SetDirty(layout);
                changed=true;
            }
            if(!changed)return;
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!wasDirty)EditorSceneManager.SaveScene(scene);
            Debug.Log("Shrek cellar: 1024 textures, baked lights, geometry UV2 and local probe volume prepared. Generate Lighting in the Lighting window, then save the scene.");
        }
        catch(Exception e)
        {
            // Optional optimization cannot break the existing gameplay or
            // destroy a saved layout, and an interrupted operation can retry.
            Debug.LogWarning("Shrek cellar optimization incomplete. Use Tools/Shrek/Prepare cellar baked lighting to retry: "+e);
        }
        finally {busy=false;}
    }

    static void Prepare(CellarSceneLayout layout)
    {
        var materials=new HashSet<Material>();
        var meshes=new Dictionary<Mesh,bool>();
        var textures=new Dictionary<Texture2D,Texture2D>();
        // All these renderers belong to the fixed cellar, not the moving hatch.
        foreach(var renderer in layout.GetComponentsInChildren<MeshRenderer>(true))
        {
            var filter=renderer.GetComponent<MeshFilter>();
            if(filter && filter.sharedMesh)
            {
                var mesh=filter.sharedMesh;
                if(!meshes.TryGetValue(mesh,out bool uvReady))
                {
                    try
                    {
                        uvReady=mesh.uv2!=null && mesh.uv2.Length==mesh.vertexCount;
                        if(!uvReady)
                        {
                            uvReady=Unwrapping.GenerateSecondaryUVSet(mesh);
                            if(uvReady)EditorUtility.SetDirty(mesh);
                        }
                    }
                    catch(Exception e)
                    {
                        uvReady=false;
                        Debug.LogWarning("Shrek: UV2 unavailable for "+mesh.name+": "+e.Message);
                    }
                    meshes[mesh]=uvReady;
                    if(!uvReady)Debug.LogWarning("Shrek: "+mesh.name+" will receive baked light through probes.");
                }
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(renderer.gameObject)|StaticEditorFlags.ContributeGI);
                renderer.receiveGI=uvReady?ReceiveGI.Lightmaps:ReceiveGI.LightProbes;
                EditorUtility.SetDirty(renderer);
            }
            foreach(var mat in renderer.sharedMaterials)
            {
                if(!mat || !materials.Add(mat))continue;
                // Only optimize the cellar's own generated materials. A custom
                // shared material from elsewhere is not modified.
                string matPath=AssetDatabase.GetAssetPath(mat);
                if(!matPath.StartsWith(AssetFolder+"/",StringComparison.Ordinal) ||
                   !mat.name.StartsWith("Cellar Material ",StringComparison.Ordinal))continue;
                for(int i=0;i<MaterialNames.Length;i++)
                    if(mat.name==MaterialNames[i] && mat.HasProperty("_BaseColor"))
                    {
                        var tint=BrighterTint[i];tint.a=mat.GetColor("_BaseColor").a;
                        mat.SetColor("_BaseColor",tint);
                    }
                KeepBaseColorOnly(mat);
                OptimizeMap(mat,"_BaseMap",textures);
                EditorUtility.SetDirty(mat);
            }
        }
        foreach(var light in layout.GetComponentsInChildren<Light>(true))
        {
            if(!light)continue;
            light.lightmapBakeType=LightmapBakeType.Baked;
            EditorUtility.SetDirty(light);
        }
        // The original hallway APV stops above the cellar floor. Add a small
        // local APV so dynamic Shrek/player/props can receive the baked light.
        var probe=layout.GetComponentInChildren<ProbeVolume>(true);
        if(!probe)
        {
            var o=new GameObject("Cellar Adaptive Probe Volume");
            o.transform.SetParent(layout.transform,false);
            o.transform.localPosition=new Vector3(0,1.85f,7.45f);
            probe=o.AddComponent<ProbeVolume>();
        }
        probe.mode=ProbeVolume.Mode.Local;
        probe.size=new Vector3(10.8f,4.5f,15.7f);
        probe.objectLayerMask=~0;
        EditorUtility.SetDirty(probe);
    }

    // Keep scalar URP/Lit lighting and emissive colors, but eliminate every
    // optional surface texture and the corresponding shader variants.
    internal static void KeepBaseColorOnly(Material mat)
    {
        foreach (string property in new[] { "_BumpMap", "_DetailAlbedoMap", "_DetailMask",
            "_DetailNormalMap", "_MetallicGlossMap", "_SpecGlossMap", "_OcclusionMap",
            "_ParallaxMap", "_EmissionMap", "_ClearCoatMap" })
            if (mat.HasProperty(property)) mat.SetTexture(property, null);
        foreach (string keyword in new[] { "_NORMALMAP", "_DETAIL_MULX2", "_DETAIL_SCALED",
            "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP", "_PARALLAXMAP", "_CLEARCOATMAP",
            "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A" })
            mat.DisableKeyword(keyword);
        if (mat.HasProperty("_SmoothnessTextureChannel")) mat.SetFloat("_SmoothnessTextureChannel", 0f);
    }

    static bool Compressed(Texture2D t)
    {
        switch(t.format)
        {
            case TextureFormat.DXT1:case TextureFormat.DXT5:
            case TextureFormat.DXT1Crunched:case TextureFormat.DXT5Crunched:
            case TextureFormat.BC5:case TextureFormat.BC7:return true;
            default:return false;
        }
    }

    static void OptimizeMap(Material mat,string property,Dictionary<Texture2D,Texture2D> cache)
    {
        if(!mat.HasProperty(property))return;
        var input=mat.GetTexture(property) as Texture2D;
        if(!input)return;
        if(cache.TryGetValue(input,out var saved))
        {if(saved)mat.SetTexture(property,saved);return;}
        if(input.width<=MaxTextureSize && input.height<=MaxTextureSize && Compressed(input))
        {cache[input]=input;return;}
        try
        {
            var chosen=OptimizeTexture(input);
            cache[input]=chosen;
            if(chosen)mat.SetTexture(property,chosen);
        }
        catch(Exception e)
        {
            cache[input]=input;
            Debug.LogWarning("Shrek: could not compress "+input.name+". Keeping its original texture. "+e.Message);
        }
    }

    static Texture2D OptimizeTexture(Texture2D input)
    {
        const TextureFormat format=TextureFormat.DXT1;
        string sourcePath=AssetDatabase.GetAssetPath(input);
        // Recompress a generated readable asset in place, preserving its GUID
        // and reducing the saved project size rather than duplicating it.
        if(input.width<=MaxTextureSize && input.height<=MaxTextureSize &&
           input.isReadable && sourcePath.StartsWith(AssetFolder+"/",StringComparison.Ordinal) &&
           sourcePath.EndsWith(".asset",StringComparison.OrdinalIgnoreCase))
        {
            EditorUtility.CompressTexture(input,format,TextureCompressionQuality.Best);
            EditorUtility.SetDirty(input);
            return input;
        }
        // Imported or non-readable source: make a small persistent compressed
        // copy without triggering the TextureImporter reimport that previously
        // interrupted the cellar migration. Use the source aspect ratio.
        float scale=Mathf.Min(1f,MaxTextureSize/(float)Mathf.Max(input.width,input.height));
        int width=Mathf.Max(4,Mathf.RoundToInt(input.width*scale/4f)*4);
        int height=Mathf.Max(4,Mathf.RoundToInt(input.height*scale/4f)*4);
        string stem=Path.GetFileNameWithoutExtension(sourcePath);
        if(string.IsNullOrEmpty(stem))stem=input.name;
        string path=AssetFolder+"/"+stem+" color 1024 BC1"+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(old && old.width<=MaxTextureSize && old.height<=MaxTextureSize && Compressed(old))return old;
        // Use a unique file if an artist already created something at this path.
        if(old)path=AssetDatabase.GenerateUniqueAssetPath(path);
        var target=new Texture2D(width,height,TextureFormat.RGBA32,true,false);
        var previous=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,
            RenderTextureReadWrite.sRGB);
        try
        {
            Graphics.Blit(input,rt);
            RenderTexture.active=rt;
            target.ReadPixels(new Rect(0,0,width,height),0,0);
            target.Apply(true,false);
        }
        catch
        {
            Object.DestroyImmediate(target);throw;
        }
        finally {RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);}
        target.wrapMode=input.wrapMode;
        target.filterMode=FilterMode.Trilinear;
        target.anisoLevel=4;
        try
        {
            EditorUtility.CompressTexture(target,format,TextureCompressionQuality.Best);
            target.name=Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(target,path);
            return target;
        }
        catch {if(target)Object.DestroyImmediate(target);throw;}
    }
}
