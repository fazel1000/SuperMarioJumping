using Assets._Scripts.FFF.Primitive.PickSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;
using Event = GameCreator.Runtime.VisualScripting.Event;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Events
{
    [Title("On Clear Picked GameItem")]
    [Category("FFF/Primitive/Pick System/On Clear Picked GameItem")]
    [Description("Executed when you clear a valid picked GameItem")]
    [Keywords("Event", "Command", "Fire", "Trigger", "Dispatch", "Execute")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    public class Event_Pick_OnClearPickedGameItem : Event
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _target = GetGameObjectSelf.Create();
        #endregion

        #region Override
        protected override void OnEnable(Trigger trigger)
        {
            Manager_Pick.OnClearPickedGameItem += PickSystem_OnClearPickedGameItem;
        }
        protected override void OnDisable(Trigger trigger)
        {
            Manager_Pick.OnClearPickedGameItem -= PickSystem_OnClearPickedGameItem;
        }
        #endregion

        #region Methods
        private void PickSystem_OnClearPickedGameItem()
        {
            _ = m_Trigger.Execute(_target.Get(m_Trigger.gameObject));
        }
        #endregion
    }
}