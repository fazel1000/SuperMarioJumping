using UnityEngine;

namespace Assets._Scripts.FFF.Core.ScriptableObjects
{
    [CreateAssetMenu(fileName = "ZoneType_", menuName = "FFF/Primitive/Zone System/Zone Type")]
    public class ZoneSystemTypeScriptableObject : ScriptableObject
    {
        #region Fields

        public string Title = "Zone 1";
        public GameItemScriptableObject SensitiveTo;
        #endregion

        #region Override

        public override string ToString()
        {
            return Title;
        }

        #endregion
    }
}