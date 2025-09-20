using Assets._Scripts.FFF.Core.ScriptableObjects;
using Assets._Scripts.FFF.Primitive.PickSystem.DataObjects;
using Assets._Scripts.FFF.Primitive.PickSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;
using Event = GameCreator.Runtime.VisualScripting.Event;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Events
{
    [Title("On Pick GameItem")]
    [Category("FFF/Primitive/Pick System/On Pick GameItem")]
    [Description("Executed when you pick an item of given GameItem")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Keywords("Event", "Command", "Fire", "Trigger", "Dispatch", "Execute")]
    public class Event_Pick_OnPickGameItem : Event
    {
        #region SerializeField
        [SerializeField] private GameItemScriptableObject _gameItem;
        [SerializeField] private PropertyGetGameObject _target = GetGameObjectSelf.Create();
        #endregion

        #region Override
        protected override void OnEnable(Trigger trigger)
        {
            Manager_Pick.OnPickItem += PickSystem_OnPickItem;
        }
        protected override void OnDisable(Trigger trigger)
        {
            Manager_Pick.OnPickItem -= PickSystem_OnPickItem;
        }
        #endregion

        #region Methods
        private void PickSystem_OnPickItem(PickEventArgs arg)
        {
            if (_gameItem == null) return;
            if (arg.GameItem != _gameItem) return;

            _ = m_Trigger.Execute(_target.Get(m_Trigger.gameObject));
        }
        #endregion
    }
}
