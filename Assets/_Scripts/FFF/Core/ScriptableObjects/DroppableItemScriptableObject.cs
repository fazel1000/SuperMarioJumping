using UnityEngine;

namespace Assets._Scripts.FFF.Core.ScriptableObjects
{
    [CreateAssetMenu(fileName = "DroppableItem_", menuName = "FFF/Primitive/Pick System/Droppable Item")]
    public class DroppableItemScriptableObject : ScriptableObject
    {
        #region Fields
        
        public string Title;

        [Header("Transform")]
        public Vector3 Position = Vector3.zero;
        public Vector3 Rotation = Vector3.zero;
        public Vector3 Scale = Vector3.one;

        [Header("Collider")]
        public bool EnableCollider = true;

        [Header("Rigidbody")]
        public bool EnableKinematics = true;
        public bool DetectCollisions = false;
        public float Force = 0;
        public Vector3 ForceDirection = Vector3.forward;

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