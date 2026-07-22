using Assets._Scripts.FFF.Core.MonoBehaviours;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Condition
{
    [Title("Is GameItem")]
    [Category("FFF/Core/Is GameItem")]
    [Description("Returns true if the given GameObject has GameItem")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    public class Condition_Core_IsGameItem : GameCreator.Runtime.VisualScripting.Condition
    {
        protected override bool Run(Args args)
        {
            if (_gameItem == null) return false;

            var go = _gameObject.Get(args);
            if (go == null) return false;

            var mono = go.GetComponent<Mono_Core_GameItem>();
            if (mono == null) return false;

            var gameItem = mono.GetGameItem();
            if (gameItem == null) return false;

            return gameItem == _gameItem;
        }

        #region SerializeField

        [SerializeField] private PropertyGetGameObject _gameObject;
        [SerializeField] private GameItemScriptableObject _gameItem;

        #endregion
    }
}