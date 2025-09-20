using Assets._Scripts.FFF.Core.MonoBehaviours;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Condition
{
    [Category("FFF/Core/Is GameItem Name")]
    [Title("Is GameItem Name")]
    [Description("Returns true if the given GameObject has GameItem Name")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    public class Condition_Core_IsGameItemName : GameCreator.Runtime.VisualScripting.Condition
    {
        protected override bool Run(Args args)
        {
            var go = _gameObject.Get(args);
            if (go == null) return false;

            var mono = go.GetComponent<Mono_Core_GameItem>();
            if (mono == null) return false;

            var gameItem = mono.GetGameItem();
            if (gameItem == null) return false;

            return gameItem.Name == _gameItemName.Get(args);
        }

        #region SerializeField

        [SerializeField] private PropertyGetGameObject _gameObject;
        [SerializeField] private PropertyGetString _gameItemName;

        #endregion
    }
}