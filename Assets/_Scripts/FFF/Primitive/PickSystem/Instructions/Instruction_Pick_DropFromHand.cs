using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.Primitive.PickSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Instructions
{
    [Title("Drop from Hand")]
    [Category("FFF/Primitive/Pick System/Drop from Hand")]
    [Description("Instantiate from PickedInHand Prefab and place it under Parent using DroppableItem data attached to GameItem.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Pick_DropFromHand : Instruction
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _dropPosition;
        [SerializeField] private PropertyGetGameObject _gameItem;
        #endregion

        #region Override
        public override string Title => "Drop from Hand";

        protected override Task Run(Args args)
        {
            var dropPosition = _dropPosition.Get(args);
            var prefab = _gameItem.Get(args);

            Manager_Pick.DropFromHand(dropPosition, prefab);

            return DefaultResult;
        }
        #endregion
    }
}