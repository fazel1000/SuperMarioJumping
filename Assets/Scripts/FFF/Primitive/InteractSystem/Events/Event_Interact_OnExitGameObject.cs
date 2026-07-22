using Assets._Scripts.FFF.Primitive.InteractSystem.DataObjects;
using Assets._Scripts.FFF.Primitive.InteractSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;
using Event = GameCreator.Runtime.VisualScripting.Event;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.Events
{
    [Title("On Interact Exit GameObject")]
    [Category("FFF/Primitive/Interact System/On Interact Exit GameObject")]
    [Description("Executed when interact raycast enters an object with the given GameObject")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    public class Event_Interact_OnExitGameObject : Event
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _gameObject;
        [SerializeField] private PropertyGetGameObject _target = GetGameObjectSelf.Create();
        #endregion

        #region Override
        protected override void OnEnable(Trigger trigger)
        {
            Manager_Interact.OnExit += InteractSystem_OnExit;
        }
        protected override void OnDisable(Trigger trigger)
        {
            Manager_Interact.OnExit -= InteractSystem_OnExit;
        }
        #endregion

        #region Methods
        private void InteractSystem_OnExit(InteractEventArgs arg)
        {
            try
            {
                var go = _gameObject.Get(m_Trigger.gameObject);
                if (go == null)
                    return;

                if (arg.Mono.gameObject != go) return;

                _ = m_Trigger.Execute(_target.Get(m_Trigger.gameObject));
            }
            catch
            {
                //ignore
            }
        }
        #endregion
    }
}