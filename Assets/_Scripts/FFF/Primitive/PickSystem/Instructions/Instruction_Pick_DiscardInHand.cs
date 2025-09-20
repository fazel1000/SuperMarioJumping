using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.Primitive.PickSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Instructions
{
    [Title("Discard in Hand")]
    [Category("FFF/Primitive/Pick System/Discard in Hand")]
    [Description("Discards what you have in hand.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Pick_DiscardInHand : Instruction
    {
        #region Override
        public override string Title => "Discard in Hand";

        protected override Task Run(Args args)
        {
            Manager_Pick.DiscardInHand();
            return DefaultResult;
        }
        #endregion
    }
}