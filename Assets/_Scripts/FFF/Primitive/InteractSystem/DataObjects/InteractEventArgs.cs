using Assets._Scripts.FFF.Core.MonoBehaviours;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.DataObjects
{
    public class InteractEventArgs
    {
        public RaycastHit RaycastHit;
        public Args Args;
        public GameItemScriptableObject GameItem;
        public Mono_Core_GameItem Mono;
    }
}
