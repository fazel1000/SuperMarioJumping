using Assets._Scripts.FFF.Core.ScriptableObjects;
using UnityEditor;

namespace Assets._Scripts.FFF.Core.Editor
{
    [CustomEditor(typeof(SingleLayerScriptableObject))]
    public class SingleLayerScriptableObjectEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var config = (SingleLayerScriptableObject)target;

            EditorGUI.BeginChangeCheck();
            var layer = EditorGUILayout.LayerField("Layer", config.Layer);
            if (!EditorGUI.EndChangeCheck()) 
                return;

            Undo.RecordObject(config, "Change Selected Layer");
            config.Layer = layer;
            EditorUtility.SetDirty(config);
        }
    }
}