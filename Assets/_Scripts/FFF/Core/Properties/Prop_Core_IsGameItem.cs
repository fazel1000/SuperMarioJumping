using System;
using Assets._Scripts.FFF.Core.Managers;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Properties
{
    [Title("Is GameItem")]
    [Category("FFF/Core/Is GameItem")]
    [Description("Returns true if gameObject has the given GameItem.")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Prop_Core_IsGameItem : PropertyTypeGetBool
    {
        #region SerializeField

        [SerializeField] private PropertyGetGameObject _gameObject = GetGameObjectNone.Create();
        [SerializeField] private GameItemScriptableObject _gameItem;

        #endregion

        #region Override

        public override string String => "Is GameItem";

        public override bool Get(Args args)
        {
            return Manager_Core.IsGameItem(_gameObject.Get(args), _gameItem);
        }

        public override bool Get(GameObject gameObject)
        {
            return Manager_Core.IsGameItem(_gameObject.Get(gameObject), _gameItem);
        }

        #endregion
    }
}