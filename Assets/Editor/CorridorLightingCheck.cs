using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using System.Text;

static class CorridorLightingCheck
{
    [MenuItem("Tools/Shrek/Check Corridor Lighting")]
    static void Check()
    {
        var selected = Selection.activeGameObject;
        if (!selected || !selected.scene.isLoaded)
        {
            EditorUtility.DisplayDialog("Lighting", "Select a corridor wall or Point Light in Hierarchy.", "OK");
            return;
        }
        var light = selected.GetComponent<Light>();
        var wall = selected.GetComponentInChildren<MeshRenderer>(true);
        float best = float.PositiveInfinity;
        int count = 0, mapped = 0, baked = 0, realtime = 0, inactive = 0;
        var maps = LightmapSettings.lightmaps;
        bool Mapped(Renderer r) => r.lightmapIndex >= 0 && r.lightmapIndex < maps.Length &&
            maps[r.lightmapIndex] != null && maps[r.lightmapIndex].lightmapColor != null;
        foreach (var root in selected.scene.GetRootGameObjects())
        {
            foreach (var l in root.GetComponentsInChildren<Light>(true))
            {
                if (!l.transform.parent || l.transform.parent.name != "Exit Corridor Lights") continue;
                if (!l.isActiveAndEnabled) inactive++;
                else if (l.lightmapBakeType == LightmapBakeType.Baked) baked++;
                else if (l.lightmapBakeType == LightmapBakeType.Realtime) realtime++;
            }
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool corridorWall = false;
                for (var p = r.transform; p; p = p.parent)
                    if (p.name.StartsWith("Wall") && p.name.Contains("Corridor")) { corridorWall = true; break; }
                if (!corridorWall || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                count++;
                if (Mapped(r)) mapped++;
                if (!light) continue;
                float distance = r.bounds.SqrDistance(light.transform.position);
                if (distance < best) { best = distance; wall = r; }
            }
        }
        var s = new StringBuilder();
        var view = SceneView.lastActiveSceneView;
        Lightmapping.TryGetLightingSettings(out var settings);
        s.AppendLine("Scene Lighting: " + (view ? view.sceneLighting.ToString() : "no Scene view"));
        s.AppendLine("Pipeline: " + (GraphicsSettings.currentRenderPipeline ? GraphicsSettings.currentRenderPipeline.name : "Built-in"));
        if (settings) s.AppendLine($"Baked GI: {settings.bakedGI}   Lightmapper: {settings.lightmapper}");
        s.AppendLine($"Bake running: {Lightmapping.isRunning}   Loaded maps: {maps.Length}");
        s.AppendLine($"Exit lights: {baked} baked, {realtime} realtime, {inactive} inactive");
        s.AppendLine($"Mapped corridor wall renderers: {mapped}/{count}");
        if (light)
        {
            s.AppendLine($"{light.name}: {light.lightmapBakeType}, power {light.intensity}, range {light.range}");
            s.AppendLine($"Enabled in scene: {light.isActiveAndEnabled}, hidden: {SceneVisibilityManager.instance.IsHidden(light.gameObject)}");
        }
        if (wall)
        {
            var go = wall.gameObject;
            var flags = GameObjectUtility.GetStaticEditorFlags(go);
            s.AppendLine("Wall: " + AnimationUtility.CalculateTransformPath(wall.transform, null));
            s.AppendLine($"Contribute GI: {(flags & StaticEditorFlags.ContributeGI) != 0}, Receive GI: {wall.receiveGI}");
            var scale = new SerializedObject(wall).FindProperty("m_ScaleInLightmap")?.floatValue;
            s.AppendLine($"Scale: {scale}, index: {wall.lightmapIndex}, map assigned: {Mapped(wall)}");
            if (wall.sharedMaterial) s.AppendLine("Shader: " + wall.sharedMaterial.shader.name);
            if (light) s.AppendLine($"Bounds distance: {Mathf.Sqrt(best):F2}, culling mask matches: {(light.cullingMask & (1 << go.layer)) != 0}");
        }
        else s.AppendLine("No matching wall. Select a wall MeshRenderer directly.");
        Debug.Log(s.ToString(), wall ? wall.gameObject : selected);
        EditorUtility.DisplayDialog("Corridor lighting", s.ToString(), "OK");
    }
}
