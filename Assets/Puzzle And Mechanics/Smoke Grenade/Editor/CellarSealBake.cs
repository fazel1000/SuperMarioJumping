using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class CellarSealBake
{
    const string Folder="Assets/CellarSealMeshes";
    static CellarSealBake()
    {
        EditorApplication.delayCall+=Prepare;
        EditorSceneManager.sceneOpened+=(scene,mode)=>EditorApplication.delayCall+=Prepare;
    }

    static Mesh Persist(string part)
    {
        string path=Folder+"/"+part+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh)return mesh;
        mesh=CellarSealArt.ReadMesh(part);
        AssetDatabase.CreateAsset(mesh,path);
        return mesh;
    }

    const string Source="Assets/Puzzle And Mechanics/Smoke Grenade/Resources/Seal/";
    static Texture2D LoadColor(string label)
    {
        string file=Source+label+".png";
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        if(tex && tex.width==1024 && tex.height==1024)return tex;
        string recovered=Folder+"/"+label+"Recovered.asset";
        tex=AssetDatabase.LoadAssetAtPath<Texture2D>(recovered);
        if(tex && tex.width==1024 && tex.height==1024)return tex;
        var copy=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
        if(!ImageConversion.LoadImage(copy,System.IO.File.ReadAllBytes(file),false) ||
            copy.width!=1024 || copy.height!=1024)
            throw new System.IO.InvalidDataException("Invalid cellar base color: "+file);
        copy.name=label+"Recovered";
        AssetDatabase.CreateAsset(copy,recovered);
        return copy;
    }

    static bool Repair(Transform root)
    {
        bool touched=false;
        var dirty=false;
        void Bind(string texture,string surface,params string[] names)
        {
            var map=LoadColor(texture);
            var material=AssetDatabase.LoadAssetAtPath<Material>(Source+surface+".mat");
            if(!material || !material.HasProperty("_BaseMap"))
            {
                var lit=Shader.Find("Universal Render Pipeline/Lit");
                if(!lit)throw new System.InvalidOperationException("URP/Lit is unavailable.");
                var path=Folder+"/"+surface+"Lit.mat";
                material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!material)
                {
                    material=new Material(lit){name=surface+"Lit"};
                    AssetDatabase.CreateAsset(material,path);
                }
            }
            if(CellarSealArt.BindColor(material,map))
            {EditorUtility.SetDirty(material);dirty=true;}
            foreach(string name in names)
            {
                var part=root.Find(name);
                if(!part || !part.TryGetComponent<MeshRenderer>(out var renderer))
                {Debug.LogError("Missing cellar part: "+name,root);continue;}
                if(renderer.sharedMaterial==material && renderer.sharedMaterials.Length==1)continue;
                renderer.sharedMaterials=new[]{material};
                EditorUtility.SetDirty(renderer);touched=true;
            }
        }
        Bind("Patina","SealMetal","Warning");
        Bind("SawOak","SawOak","Hacksaw");
        Bind("ChainIron","ChainIron","Floor staple","Tool rack","Link 0","Link 1","Link 2","Link 3","Link 4","Link 5","Link 6","Link 7");
        if(dirty)AssetDatabase.SaveAssets();
        Debug.Log("Cellar seal: checked Patina, SawOak and ChainIron on 12 renderers.",root);
        return touched;
    }

    [MenuItem("Tools/Shrek/Prepare cellar seal")]
    static void Prepare()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var scene=SceneManager.GetSceneByPath("Assets/Scene/Shrek Play Room.unity");
        if(!scene.IsValid() || !scene.isLoaded)return;
        foreach(var obj in scene.GetRootGameObjects())
        {
            if(obj.name!="Trapdoor1" || !obj.transform.Find("Trapdoor"))continue;
            var existing=obj.transform.Find(CellarSealArt.RootName);
            bool rebuild=!existing || CellarSealArt.NeedsUpgrade(existing);
            bool dirty=scene.isDirty;
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets","CellarSealMeshes");
            var root=CellarSealArt.Install(obj.transform,Persist);
            if(!Repair(root) && !rebuild)return;
            EditorSceneManager.MarkSceneDirty(scene);
            if(!dirty)EditorSceneManager.SaveScene(scene);
            return;
        }
    }
}
