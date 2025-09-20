using Assets._Scripts.FFF.Primitive.PickSystem.DataObjects;
using Assets._Scripts.FFF.Primitive.PickSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;
using Event = GameCreator.Runtime.VisualScripting.Event;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Events
{
    [Title("On Pick Any")]
    [Category("FFF/Primitive/Pick System/On Pick Any")]
    [Description("Executed when any item is picked")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Keywords("Event", "Command", "Fire", "Trigger", "Dispatch", "Execute")]
    public class Event_Pick_OnPickAny : Event
    {
        #region SerializeField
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
            _ = m_Trigger.Execute(_target.Get(m_Trigger.gameObject));
        }
        #endregion
    }
}