using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.Primitive.PickSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Instructions
{
    [Title("Pick GameItem")]
    [Category("FFF/Primitive/Pick System/Pick GameItem")]
    [Description("Only fill One of the inputs, GameItem has higher priority over GameObject if both have been filled.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Pick_PickGameItem : Instruction
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _gameItem;
        #endregion

        #region Override
        public override string Title
        {
            get
            {
                var result = "Pick: ";
                if (_gameItem != null) return result + _gameItem;
                return result + "[Nothing]";
            }
        }

        protected override Task Run(Args args)
        {
            var go = _gameItem.Get(args);
            if (go != null)
            {
                Manager_Pick.PickGameObject(go);
                return DefaultResult;
            }

            return DefaultResult;
        }
        #endregion
    }
}