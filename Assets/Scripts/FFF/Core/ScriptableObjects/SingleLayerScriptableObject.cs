using UnityEngine;

namespace Assets._Scripts.FFF.Core.ScriptableObjects
{
    [CreateAssetMenu(fileName = "SingleLayer_", menuName = "FFF/Core/Single Layer")]
    public class SingleLayerScriptableObject : ScriptableObject
    {
        [SerializeField]
        private int layer;

        public int Layer
        {
            get => layer;
            set => layer = Mathf.Clamp(value, 0, 31); // Unity supports 32 layers (0-31)
        }
    }
}