using Assets._Scripts.FFF.Core.MonoBehaviours;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Condition
{
    [Category("FFF/Core/Is GameItem Type")]
    [Title("Is GameItem Type")]
    [Description("Returns true if the given GameObject has GameItem Type")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    public class Condition_Core_IsGameItemType : GameCreator.Runtime.VisualScripting.Condition
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _gameObject;
        [SerializeField] private GameItemTypeScriptableObject _gameItemType;
        #endregion

        protected override bool Run(Args args)
        {
            var go = _gameObject.Get(args);
            if (go == null) return false;

            var mono = go.GetComponent<Mono_Core_GameItem>();
            if (mono == null) return false;

            var gameItem = mono.GetGameItem();
            if (gameItem == null) return false;

            return gameItem.Types.Contains(_gameItemType);
        }
    }
}