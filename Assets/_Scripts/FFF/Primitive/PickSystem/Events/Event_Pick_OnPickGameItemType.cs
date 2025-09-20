using Assets._Scripts.FFF.Core.ScriptableObjects;
using Assets._Scripts.FFF.Primitive.PickSystem.DataObjects;
using Assets._Scripts.FFF.Primitive.PickSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;
using Event = GameCreator.Runtime.VisualScripting.Event;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Events
{
    [Title("On Pick GameItemType")]
    [Category("FFF/Primitive/Pick System/On Pick GameItemType")]
    [Description("Executed when you pick an item of given GameItemType")]
    [Keywords("Event", "Command", "Fire", "Trigger", "Dispatch", "Execute")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    public class Event_Pick_OnPickGameItemType : Event
    {
        #region SerializeField
        [SerializeField] private GameItemTypeScriptableObject _gameItemType;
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
            if (arg.GameItem.Types != null && arg.GameItem.Types.Contains(_gameItemType))
            {
                _ = m_Trigger.Execute(_target.Get(m_Trigger.gameObject));
            }
        }
        #endregion
    }
}