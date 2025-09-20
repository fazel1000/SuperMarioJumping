using System;
using Assets._Scripts.FFF.Core.Managers;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Properties
{
    [Title("GameItem Sprite")]
    [Category("FFF/Core/GameItem Sprite")]
    [Description("Returns the Sprite of GameItem")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Prop_Core_GameItemSprite : PropertyTypeGetSprite
    {
        #region SerializeField

        [SerializeField] private PropertyGetGameObject _gameItem = GetGameObjectNone.Create();

        #endregion

        #region Override

        public override string String => "GameItem Sprite";

        public override Sprite Get(Args args)
        {
            return Manager_Core.GetGameItemSprite(_gameItem.Get(args));
        }

        public override Sprite Get(GameObject gameObject)
        {
            return Manager_Core.GetGameItemSprite(_gameItem.Get(gameObject));
        } 

        #endregion
    }
}