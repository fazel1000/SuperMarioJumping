using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.Primitive.PickSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Instructions
{
    [Title("Place in Hand")]
    [Category("FFF/Primitive/Pick System/Place in Hand")]
    [Description("Instantiate from Prefab and place it under Parent using PickableItem data attached to GameItem.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Pick_PlaceInHand : Instruction
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _parent;
        [SerializeField] private PropertyGetGameObject _gameItem;
        #endregion

        #region Override
        public override string Title => "Place in Hand";

        protected override Task Run(Args args)
        {
            var parent = _parent.Get(args);
            var prefab = _gameItem.Get(args);

            Manager_Pick.PlaceInHand(parent, prefab);

            return DefaultResult;
        }
        #endregion
    }
}