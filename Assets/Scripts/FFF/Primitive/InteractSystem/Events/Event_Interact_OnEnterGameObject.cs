using Assets._Scripts.FFF.Primitive.InteractSystem.DataObjects;
using Assets._Scripts.FFF.Primitive.InteractSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;
using Event = GameCreator.Runtime.VisualScripting.Event;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.Events
{
    [Title("On Interact Enter GameObject")]
    [Category("FFF/Primitive/Interact System/On Interact Enter GameObject")]
    [Description("Executed when interact raycast enters an object with the given GameObject")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    public class Event_Interact_OnEnterGameObject : Event
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _gameObject;
        [SerializeField] private PropertyGetGameObject _target = GetGameObjectSelf.Create();
        #endregion

        #region Override
        protected override void OnEnable(Trigger trigger)
        {
            Manager_Interact.OnEnter += InteractSystem_OnEnter;
        }
        protected override void OnDisable(Trigger trigger)
        {
            Manager_Interact.OnEnter -= InteractSystem_OnEnter;
        }
        #endregion

        #region Methods
        private void InteractSystem_OnEnter(InteractEventArgs arg)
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