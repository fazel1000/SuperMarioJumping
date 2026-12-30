using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class IronboundHatchSetup
{
    const string Action = "Fit ironbound hatch and wardrobe doors";
    const string Folder = "Assets/CellarSealMeshes/";

    [MenuItem("Tools/Shrek/Fit Hatch and Wardrobe Doors")]
    static void Apply()
    {
        var scene = SceneManager.GetSceneByPath("Assets/Scene/Shrek Play Room.unity");
        if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogWarning("Open Shrek Play Room in Edit Mode first.");
            return;
        }
        Transform panel = null;
        var doors = new System.Collections.Generic.List<Transform>();
        foreach (var obj in scene.GetRootGameObjects())
        {
            foreach (var t in obj.GetComponentsInChildren<Transform>(true))
                if (t.name == "Trapdoor1") panel = t.Find("Trapdoor");
            foreach (var w in obj.GetComponentsInChildren<WardrobeSceneLayout>(true))
            {
                if (!w.left || !w.right) { Debug.LogError("Missing door references.",w); return; }
                doors.Add(w.left);
                doors.Add(w.right);
            }
        }
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"IronboundHatch.asset");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Folder+"IronboundHatch.mat");
        if (!panel || !panel.TryGetComponent<MeshFilter>(out var filter) ||
            !panel.TryGetComponent<MeshRenderer>(out var renderer) ||
            !mesh || mesh.subMeshCount!=1 || mesh.GetIndexCount(0)>3000 ||
            !mat || !mat.GetTexture("_BaseMap") || doors.Count==0)
        {
            Debug.LogError("Missing hatch components, base color or wardrobes. Nothing changed.");
            return;
        }
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Action);
        Undo.RecordObject(filter,Action);
        Undo.RecordObject(renderer,Action);
        filter.sharedMesh=mesh;
        renderer.sharedMaterials=new[]{mat};
        foreach (var door in doors)
        {
            // Each closed panel reaches 58 cm from its original hinge, leaving 2 cm total.
            Undo.RecordObject(door,Action);
            var scale=door.localScale;
            scale.x=58f/55f;
            door.localScale=scale;
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Hatch fitted ({mesh.GetIndexCount(0)/3} triangles), {doors.Count/2} wardrobes adjusted. Save with Ctrl+S.",panel);
    }
}
