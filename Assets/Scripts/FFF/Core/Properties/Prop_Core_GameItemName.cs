using System;
using Assets._Scripts.FFF.Core.Managers;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Properties
{
    [Title("GameItem Name")]
    [Category("FFF/Core/GameItem Name")]
    [Description("Returns the Name of GameItem")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Prop_Core_GameItemName : PropertyTypeGetString
    {
        #region SerializeField

        [SerializeField] private PropertyGetGameObject _gameItem = GetGameObjectNone.Create();

        #endregion

        #region Override

        public override string String => "GameItem Name";

        public override string Get(Args args)
        {
            return Manager_Core.GetGameItemName(_gameItem.Get(args));
        }

        public override string Get(GameObject gameObject)
        {
            return Manager_Core.GetGameItemName(_gameItem.Get(gameObject));
        } 

        #endregion
    }
}