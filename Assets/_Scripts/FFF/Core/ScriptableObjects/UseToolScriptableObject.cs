using UnityEngine;

namespace Assets._Scripts.FFF.Core.ScriptableObjects
{
    [CreateAssetMenu(fileName = "UseSource_", menuName = "FFF/Primitive/Use System/Use Source")]
    public class UseSourceScriptableObject : ScriptableObject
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