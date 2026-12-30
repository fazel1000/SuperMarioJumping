using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class CellarSealBake
{
    const string Label = "Connect equipment saw and chain";
    const string Folder = "Assets/CellarSealMeshes/";
    static CellarSealBake()
    {
        EditorApplication.delayCall += Prepare;
        EditorSceneManager.sceneOpened += (scene, mode) => EditorApplication.delayCall += Prepare;
    }

    [MenuItem("Tools/Shrek/Connect Saw and Chain")]
    static void Run() => Connect(true);
    static void Prepare() => Connect(false);

    static void Connect(bool manual)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = SceneManager.GetSceneByPath("Assets/Scene/Shrek Play Room.unity");
        if (!scene.IsValid() || !scene.isLoaded)
        {
            if (manual) Debug.LogWarning("Open Shrek Play Room in Edit Mode first.");
            return;
        }
        Transform seal = null, saw = null;
        SmokeGrenadeInventory inventory = null;
        foreach (var obj in scene.GetRootGameObjects())
        {
            foreach (var t in obj.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Cellar seal" && t.parent && t.parent.name == "Trapdoor1") seal = t;
                if (t.name == "Saw" && t.parent && t.parent.name == "Props" &&
                    t.parent.parent && t.parent.parent.name == "Equipment Room")
                {
                    if (saw) { Debug.LogError("Multiple Equipment Room/Props/Saw objects."); return; }
                    saw = t;
                }
                if (t.name == "Player" && t.TryGetComponent<SmokeGrenadeInventory>(out var inv))
                    inventory = inv;
            }
        }
        if (!seal || !inventory || !saw || !saw.GetComponent<MeshFilter>() ||
            !saw.GetComponent<MeshFilter>().sharedMesh)
        {
            Debug.LogError("Check Trapdoor1/Cellar seal, Player inventory and Equipment Room/Props/Saw.");
            return;
        }
        var chain = seal.Find("Chain") ?? seal.Find("Link 0");
        var anchor = seal.Find("Floor staple");
        var sign = seal.Find("Warning");
        var links = AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"LinkedChain.asset");
        var staple = AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"ChainStaple.asset");
        var plate = AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"WarningPlate.asset");
        var icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Assets/3D Models/Saw/Saw Icon.png");
        var iron = AssetDatabase.LoadAssetAtPath<Material>("Assets/Puzzle And Mechanics/Smoke Grenade/Resources/Seal/ChainIron.mat");
        var paint = AssetDatabase.LoadAssetAtPath<Material>("Assets/Puzzle And Mechanics/Smoke Grenade/Resources/Seal/SealMetal.mat");
        if (!links || !staple || !plate || !icon || !iron || !paint || !Valid(chain) || !Valid(anchor) || !Valid(sign))
        {
            Debug.LogError("Saw setup: missing meshes, materials, sprite or seal parts. No changes made.");
            return;
        }
        var data = new SerializedObject(inventory);
        var tool = data.FindProperty("equipmentSaw");
        var sprite = data.FindProperty("sawIcon");
        if (tool == null || sprite == null) { Debug.LogError("Inventory fields missing."); return; }
        if (!manual && chain.name == "Chain" && tool.objectReferenceValue == saw &&
            sprite.objectReferenceValue == icon && saw.GetComponent<BoxCollider>() &&
            chain.GetComponent<MeshFilter>().sharedMesh == links && !seal.Find("Hacksaw") && !seal.Find("Tool rack")) return;

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Label);
        Undo.RecordObject(chain.gameObject, Label);
        Undo.RecordObject(chain, Label);
        chain.name = "Chain";
        var start = new Vector3(-2.027f,.202f,-1.2f);
        var delta = anchor.localPosition + Vector3.up*.073f - start;
        chain.localPosition = start;
        chain.localRotation = Quaternion.AngleAxis(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,Vector3.forward);
        chain.localScale = new Vector3(delta.magnitude/.28f,1,1);
        SetPart(chain,links,iron);
        SetPart(anchor,staple,iron);
        SetPart(sign,plate,paint);
        var box = saw.GetComponent<BoxCollider>();
        if (!box) box = Undo.AddComponent<BoxCollider>(saw.gameObject);
        Undo.RecordObject(box, Label);
        var bounds = saw.GetComponent<MeshFilter>().sharedMesh.bounds;
        box.enabled = true;
        box.isTrigger = true;
        box.center = bounds.center;
        box.size = bounds.size + new Vector3(.02f,.055f,.02f);
        tool.objectReferenceValue = saw;
        sprite.objectReferenceValue = icon;
        data.ApplyModifiedProperties();
        foreach (string name in new[]{"Hacksaw","Tool rack","Link 0","Link 1","Link 2","Link 3","Link 4","Link 5","Link 6","Link 7"})
        {
            var old = seal.Find(name);
            if (old && old != chain) Undo.DestroyObjectImmediate(old.gameObject);
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Saw and chain connected. Save Shrek Play Room (Ctrl+S).",saw);
    }

    static bool Valid(Transform t) => t && t.GetComponent<MeshFilter>() && t.GetComponent<MeshRenderer>();
    static void SetPart(Transform t, Mesh mesh, Material material)
    {
        var filter = t.GetComponent<MeshFilter>();
        var renderer = t.GetComponent<MeshRenderer>();
        Undo.RecordObject(filter, Label);
        Undo.RecordObject(renderer, Label);
        filter.sharedMesh = mesh;
        renderer.sharedMaterials = new[]{material};
    }
}
