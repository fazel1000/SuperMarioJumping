using UnityEngine;

namespace Assets._Scripts.FFF.Core.ScriptableObjects
{
    [CreateAssetMenu(fileName = "UseTarget_", menuName = "FFF/Primitive/Use System/Use Target")]
    public class UseTargetScriptableObject : ScriptableObject
    {
        #region Fields

        public string Title;

        #endregion

        #region Override

        public override string ToString()
        {
            return Title;
        }

        #endregion
    }
}