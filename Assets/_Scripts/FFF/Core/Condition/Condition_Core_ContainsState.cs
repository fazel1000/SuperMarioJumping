using System.Collections.Generic;
using Assets._Scripts.FFF.Core.Managers;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Condition
{
    [Category("FFF/Core/Contains State(s)")]
    [Title("Contains State(s)")]
    [Description("Returns true if the given GameObject has State(s)")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    public class Condition_Core_ContainsState : GameCreator.Runtime.VisualScripting.Condition
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _gameObject;
        [SerializeField] private PropertyGetBool _exact = new PropertyGetBool(false);
        [SerializeField] private List<GameItemStateScriptableObject> _states;
        #endregion

        protected override string Summary => "Contains State(s)";

        protected override bool Run(Args args)
        {
            var go = _gameObject.Get(args);
            var (gi, mono) = Manager_Core.GetGameItemFromGameObject(go);
            if (mono == null) return false;

            var exact = _exact.Get(args);
            return go != null &&
                   (exact
                       ? Manager_Core.ContainsExactStates(mono.GetGameItemStates(), _states)
                        : Manager_Core.ContainsStates(mono.GetGameItemStates(), _states));
        }
    }
}