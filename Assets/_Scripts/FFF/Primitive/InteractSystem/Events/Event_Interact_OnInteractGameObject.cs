using Assets._Scripts.FFF.Primitive.InteractSystem.DataObjects;
using Assets._Scripts.FFF.Primitive.InteractSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;
using Event = GameCreator.Runtime.VisualScripting.Event;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.Events
{
    [Title("On Interact GameObject")]
    [Category("FFF/Primitive/Interact System/On Interact GameObject")]
    [Description("Executed when interact with the given GameObject, GameObject must have GameItem component.")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    public class Event_Interact_OnInteractGameObject : Event
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _gameObject;
        [SerializeField] private PropertyGetGameObject _target = GetGameObjectSelf.Create();
        #endregion

        #region Override
        protected override void OnEnable(Trigger trigger)
        {
            Manager_Interact.OnInteract += InteractSystem_OnInteract;
        }
        protected override void OnDisable(Trigger trigger)
        {
            Manager_Interact.OnInteract -= InteractSystem_OnInteract;
        }
        #endregion

        #region Methods
        private void InteractSystem_OnInteract(InteractEventArgs arg)
        {
            var go = _gameObject.Get(m_Trigger.gameObject);
            if (go == null)
                return;

            if(arg == null || arg.Mono == null || arg.GameItem == null)
                return;

            if (arg.Mono.gameObject != go) return;

            _ = m_Trigger.Execute(_target.Get(m_Trigger.gameObject));
        }
        #endregion
    }
}