using UnityEngine;

namespace Assets._Scripts.FFF.Core.ScriptableObjects
{
    [CreateAssetMenu(fileName = "GameItemState_", menuName = "FFF/Core/Game Item State")]
    public class GameItemStateScriptableObject : ScriptableObject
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