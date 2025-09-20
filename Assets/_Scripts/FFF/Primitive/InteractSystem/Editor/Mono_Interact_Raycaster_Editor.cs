using Assets._Scripts.FFF.Primitive.InteractSystem.MonoBehaviours;
using UnityEditor;

namespace Assets._Scripts.FFF.Systems.InteractSystem.Editor
{
    [CustomEditor(typeof(Mono_Interact_Raycaster))]
    public class Mono_Interact_Raycaster_Editor : UnityEditor.Editor
    {
        protected override void OnHeaderGUI()
        {
            // This is intentionally empty to hide the script from the Inspector
        }

        public override void OnInspectorGUI()
        {
            // This is intentionally empty to hide the script from the Inspector
        }

    }
}