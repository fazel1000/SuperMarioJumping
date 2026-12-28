using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

internal static class PlayRoomProbeLighting
{
    const string Action = "Prepare baked room probes";

    [MenuItem("Tools/Shrek/Prepare baked room probes")]
    static void Prepare()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || Lightmapping.isRunning ||
            scene.path != "Assets/Scene/Shrek Play Room.unity" || SceneManager.sceneCount != 1)
        {
            Debug.LogWarning("Open only Shrek Play Room in Edit Mode and wait for any bake to finish.");
            return;
        }
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (!urp || urp.lightProbeSystem != LightProbeSystem.ProbeVolumes)
        {
            Debug.LogError("Enable Adaptive Probe Volumes on the active URP asset first.");
            return;
        }

        Transform room = null;
        int volumes = 0;
        var receivers = new List<Renderer>();
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "-- Light") room = root.transform.Find("Room");
            foreach (var v in root.GetComponentsInChildren<ProbeVolume>(true))
                if (v.isActiveAndEnabled) volumes++;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly ||
                    r.lightProbeUsage != LightProbeUsage.Off ||
                    r.GetComponentInParent<Canvas>(true)) continue;
                if (GameObjectUtility.AreStaticEditorFlagsSet(r.gameObject, StaticEditorFlags.ContributeGI))
                    continue;
                receivers.Add(r);
            }
        }
        if (!room || !room.gameObject.activeInHierarchy || volumes == 0)
        {
            Debug.LogError("Missing active -- Light/Room or active Adaptive Probe Volume. No changes made.");
            return;
        }
        var lights = new List<Light>();
        foreach (var light in room.GetComponentsInChildren<Light>(true))
        {
            var mode = new SerializedObject(light).FindProperty("m_Lightmapping");
            if (light.transform.parent != room || mode == null || mode.intValue != (int)LightmapBakeType.Baked ||
                light.intensity <= 0 || (light.type != LightType.Point && light.type != LightType.Spot))
                continue;
            lights.Add(light);
        }
        if (lights.Count == 0)
        {
            Debug.LogError("No positive-intensity baked room lights found. Check the room hierarchy.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Action);
        int activated = 0;
        foreach (var light in lights)
        {
            var go = light.gameObject;
            if (go.activeSelf && light.enabled) continue;
            if (!go.activeSelf)
            {
                Undo.RecordObject(go, Action);
                go.SetActive(true);
                Record(go);
            }
            if (!light.enabled)
            {
                Undo.RecordObject(light, Action);
                light.enabled = true;
                Record(light);
            }
            activated++;
        }
        foreach (var r in receivers)
        {
            Undo.RecordObject(r, Action);
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
            Record(r);
        }
        Undo.CollapseUndoOperations(group);
        if (activated + receivers.Count > 0) EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Room ready: {lights.Count} baked lights ({activated} activated), " +
            $"{volumes} active APVs, {receivers.Count} mesh probe settings repaired. " +
            "Save scene. Lighting > Adaptive Probe Volumes > Generate Lighting dropdown > " +
            "Bake Probe Volumes to keep current lightmaps, or Generate Lighting for a full bake. Save again.");
    }

    static void Record(Object obj)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(obj))
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
    }
}
