using UnityEngine;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using UnityEditor;

namespace Assets._Scripts.FFF.Core.Editor
{
    [CustomEditor(typeof(InteractTextRuleScriptableObject), true)]
    public class InteractTextRuleScriptableObjectEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.BeginVertical();
            DrawDefaultInspector();
            EditorGUILayout.EndVertical();

            if (Event.current.type != EventType.Repaint) 
                return;
            
            GUIUtility.GetControlID(FocusType.Passive);
        }
    }
}