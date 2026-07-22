using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.Primitive.InteractSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.Instructions
{
    [Title("Interact")]
    [Category("FFF/Primitive/Interact System/Interact")]
    [Description("Interact with the GameItem.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Interact_Interact : Instruction
    {
        #region Override
        public override string Title => $"Interact";

        protected override Task Run(Args args)
        {
            var item = Manager_Interact.LastEnter;
            if (item == null) return DefaultResult;
            Manager_Interact.RaiseOnInteract(item);
            return DefaultResult;
        } 
        #endregion
    }
}