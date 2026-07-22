using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.Primitive.InteractSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.Instructions
{
    [Title("Enable or Disable Interact System")]
    [Category("FFF/Primitive/Interact System/Enable or Disable Interact System")]
    [Description("Enable or Disable Interact System.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Interact_Enable : Instruction
    {
        #region SerializeField
        [SerializeField] private PropertyGetBool _enable = new(true);
        #endregion

        #region Override
        public override string Title => $"{(_enable.Get(Args.EMPTY) ? "Enable" : "Disable")} Interact System";
        protected override Task Run(Args args)
        {
            Manager_Interact.SetEnable(_enable.Get(args));
            return DefaultResult;
        }
        #endregion
    }
}