using Assets._Scripts.FFF.Core.MonoBehaviours;
using Assets._Scripts.FFF.Core.ScriptableObjects;

namespace Assets._Scripts.FFF.Primitive.PickSystem.DataObjects
{
    public class PickEventArgs
    {
        public GameItemScriptableObject GameItem;
        public Mono_Core_GameItem Mono { get; set; }
    }
}