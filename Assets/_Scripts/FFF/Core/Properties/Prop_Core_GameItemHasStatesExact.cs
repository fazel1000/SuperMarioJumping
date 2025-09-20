using System;
using System.Collections.Generic;
using Assets._Scripts.FFF.Core.Managers;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Properties
{
    [Title("GameItem Contains States (Exact)")]
    [Category("FFF/Core/GameItem Contains States (Exact)")]
    [Description("Returns true if GameObject has the exact given States.")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Prop_Core_GameItemHasStatesExact : PropertyTypeGetBool
    {
        #region SerializeField

        [SerializeField] private PropertyGetGameObject _gameObject = GetGameObjectNone.Create();
        [SerializeField] private List<GameItemStateScriptableObject> _states;

        #endregion

        #region Override

        public override string String => $"Has Exact State(s): {(_states == null ? "" : Manager_Core.GetStateNames(_states))}";

        public override bool Get(Args args)
        {
            var (gi, mono) = Manager_Core.GetGameItemFromGameObject(_gameObject.Get(args));
            return mono != null && Manager_Core.ContainsExactStates(mono.GetGameItemStates(), _states);
        }

        public override bool Get(GameObject gameObject)
        {
            var (gi, mono) = Manager_Core.GetGameItemFromGameObject(_gameObject.Get(gameObject));
            return mono != null && Manager_Core.ContainsExactStates(mono.GetGameItemStates(), _states);
        }

        #endregion
    }
}