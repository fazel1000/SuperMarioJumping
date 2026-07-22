using System;
using Assets._Scripts.FFF.Core.Managers;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Properties
{
    [Title("GameItem MaxStack")]
    [Category("FFF/Core/GameItem MaxStack")]
    [Description("Returns the MaxStack of GameItem")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Prop_Core_GameItemMaxStack : PropertyTypeGetDecimal
    {
        #region SerializeField

        [SerializeField] private PropertyGetGameObject _gameItem = GetGameObjectNone.Create();

        #endregion

        #region Override

        public override string String => "GameItem MaxStack";

        public override double Get(Args args)
        {
            return Manager_Core.GetGameItemMaxStack(_gameItem.Get(args));
        }

        public override double Get(GameObject gameObject)
        {
            return Manager_Core.GetGameItemMaxStack(_gameItem.Get(gameObject));
        }

        #endregion
    }
}