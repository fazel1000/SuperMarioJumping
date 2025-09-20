using UnityEngine;

namespace Assets._Scripts.FFF.Core.ScriptableObjects
{
    [CreateAssetMenu(fileName = "GameItemType_", menuName = "FFF/Core/Game Item Type")]
    public class GameItemTypeScriptableObject : ScriptableObject
    {
        #region Fields
        public string Name;
        #endregion

        #region Override

        public override string ToString()
        {
            return Name;
        }

        #endregion
    }
}