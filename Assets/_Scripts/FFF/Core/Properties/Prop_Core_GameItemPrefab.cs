using System;
using Assets._Scripts.FFF.Core.Managers;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Properties
{
    [Title("GameItem Prefab")]
    [Category("FFF/Core/GameItem Prefab")]
    [Description("Returns the Prefab of GameItem")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Prop_Core_GameItemPrefab : PropertyTypeGetGameObject
    {
        #region SerializeField

        [SerializeField] private GameItemScriptableObject _gameItem;

        #endregion

        #region Override

        public override string String => "GameItem Prefab";

        public override GameObject Get(Args args)
        {
            return Manager_Core.GetGameItemPrefab(_gameItem);
        }

        public override GameObject Get(GameObject gameObject)
        {
            return Manager_Core.GetGameItemPrefab(_gameItem);
        } 

        #endregion
    }
}