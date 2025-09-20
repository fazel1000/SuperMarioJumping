using System.Collections.Generic;
using Assets._Scripts.FFF.Core.DataObjects;
using Assets._Scripts.FFF.Core.Managers;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;
using Event = GameCreator.Runtime.VisualScripting.Event;

namespace Assets._Scripts.FFF.Core.Events
{
    [Title("On GameItem State Change To")]
    [Category("FFF/Core/On GameItem State Change To")]
    [Description("Executed when a GameItem State changes to the given State List.")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    public class Event_Core_OnStateChangeTo : Event
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _gameItem;
        [SerializeField] private List<GameItemStateScriptableObject> _states;
        #endregion

        #region Override
        protected override void OnEnable(Trigger trigger)
        {
            Manager_Core.OnGameItemStateChanged += Core_OnGameItemStateChanged;
        }
        protected override void OnDisable(Trigger trigger)
        {
            Manager_Core.OnGameItemStateChanged -= Core_OnGameItemStateChanged;
        }
        #endregion

        #region Methods
        private void Core_OnGameItemStateChanged(GameItemStateEventArgs arg)
        {
            var go = _gameItem.Get(Args.EMPTY);

            var (filterGameItem, filterMono) = Manager_Core.GetGameItemFromGameObject(go);
            if (filterGameItem == arg.GameItem && filterMono == arg.Mono)
            {
                if (arg.States.Count == _states.Count)
                {
                    foreach (var state in _states)
                    {
                        if (!arg.States.Contains(state))
                            return;

                    }
                    _ = m_Trigger.Execute(m_Trigger.gameObject);
                }
            }
        }
        #endregion
    }
}