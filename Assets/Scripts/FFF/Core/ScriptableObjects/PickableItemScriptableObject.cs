using UnityEngine;

namespace Assets._Scripts.FFF.Core.ScriptableObjects
{
    [CreateAssetMenu(fileName = "PickableItem_", menuName = "FFF/Primitive/Pick System/Pickable Item")]
    public class PickableItemScriptableObject : ScriptableObject
    {
        #region Fields

        public string Title;

        [Header("Transform")]
        public Vector3 Position = Vector3.zero;
        public Vector3 Rotation = Vector3.zero;
        public Vector3 Scale = Vector3.one;
        public bool CreateShell = false;

        [Header("Collider")]
        public bool EnableCollider = false;

        [Header("Rigidbody")]
        public bool EnableKinematics = true;
        public bool DetectCollisions = false;

        [Header("Layer")]
        public SingleLayerScriptableObject Layer;
        #endregion

        #region Override
        public override string ToString()
        {
            return Title;
        }
        #endregion
    }
}