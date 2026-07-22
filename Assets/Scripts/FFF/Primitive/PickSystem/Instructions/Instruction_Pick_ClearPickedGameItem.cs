using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.Primitive.PickSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Instructions
{
    [Title("Clear Picked GameItem")]
    [Category("FFF/Primitive/Pick System/Clear Picked GameItem")]
    [Description("Clear GameItem if any is Picked.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Pick_ClearPickedGameItem : Instruction
    {
        #region Override
        public override string Title => $"Clear Picked GameItem";
        protected override Task Run(Args args)
        {
            Manager_Pick.ClearPickedGameItem();
            return DefaultResult;
        }
        #endregion
    }
}