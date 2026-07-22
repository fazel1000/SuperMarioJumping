using Assets._Scripts.FFF.Primitive.PickSystem.DataObjects;
using Assets._Scripts.FFF.Primitive.PickSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;
using Event = GameCreator.Runtime.VisualScripting.Event;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Events
{
    [Title("On Pick GameObject")]
    [Category("FFF/Primitive/Pick System/On Pick GameObject")]
    [Description("Executed when you pick an item of given GameObject")]
    [Keywords("Event", "Command", "Fire", "Trigger", "Dispatch", "Execute")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    public class Event_Pick_OnPickGameObject : Event
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _gameObject;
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
            var go = _gameObject.Get(m_Trigger.gameObject);
            if (go == null)
                return;

            if (arg.Mono.gameObject != go) return;

            _ = m_Trigger.Execute(_target.Get(m_Trigger.gameObject));
        }
        #endregion
    }
}
