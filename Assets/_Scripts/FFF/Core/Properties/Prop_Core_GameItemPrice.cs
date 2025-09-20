using System;
using Assets._Scripts.FFF.Core.Managers;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Properties
{
    [Title("GameItem Price")]
    [Category("FFF/Core/GameItem Price")]
    [Description("Returns the Price of GameItem")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Prop_Core_GameItemPrice : PropertyTypeGetDecimal
    {
        #region SerializeField

        [SerializeField] private PropertyGetGameObject _gameItem = GetGameObjectNone.Create();

        #endregion

        #region Override

        public override string String => "GameItem Price";

        public override double Get(Args args)
        {
            return Manager_Core.GetGameItemPrice(_gameItem.Get(args));
        }

        public override double Get(GameObject gameObject)
        {
            return Manager_Core.GetGameItemPrice(_gameItem.Get(gameObject));
        } 

        #endregion
    }
}