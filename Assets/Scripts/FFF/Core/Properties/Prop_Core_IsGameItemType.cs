using System;
using Assets._Scripts.FFF.Core.Managers;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Properties
{
    [Title("Is GameItem Type")]
    [Category("FFF/Core/Is GameItem Type")]
    [Description("Returns true if GameObject has the given GameItem Type.")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Prop_Core_IsGameItemType : PropertyTypeGetBool
    {
        #region SerializeField

        [SerializeField] private PropertyGetGameObject _gameObject = GetGameObjectNone.Create();
        [SerializeField] private GameItemTypeScriptableObject _gameItemType;

        #endregion

        #region Override

        public override string String => "Is GameItem";

        public override bool Get(Args args)
        {
            return Manager_Core.IsGameItemType(_gameObject.Get(args), _gameItemType);
        }

        public override bool Get(GameObject gameObject)
        {
            return Manager_Core.IsGameItemType(_gameObject.Get(gameObject), _gameItemType);
        }

        #endregion
    }
}