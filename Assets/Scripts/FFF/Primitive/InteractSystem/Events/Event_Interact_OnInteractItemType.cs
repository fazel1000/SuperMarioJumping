using Assets._Scripts.FFF.Core.ScriptableObjects;
using Assets._Scripts.FFF.Primitive.InteractSystem.DataObjects;
using Assets._Scripts.FFF.Primitive.InteractSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;
using Event = GameCreator.Runtime.VisualScripting.Event;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.Events
{
    [Title("On Interact GameItemType")]
    [Category("FFF/Primitive/Interact System/On Interact GameItemType")]
    [Description("Executed when interact raycast enters an object with the given GameItemType")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    public class Event_Interact_OnInteractItemType : Event
    {
        #region SerializeField
        [SerializeField] private GameItemTypeScriptableObject _gameItemType;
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
            if (arg.GameItem.Types != null && arg.GameItem.Types.Contains(_gameItemType))
            {
                _ = m_Trigger.Execute(_target.Get(m_Trigger.gameObject));
            }
        }
        #endregion
    }
}