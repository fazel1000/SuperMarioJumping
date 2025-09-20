using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.Primitive.PickSystem.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Instructions
{
    [Title("Enable or Disable Pick System")]
    [Description("Enable or Disable Pick System.")]
    [Category("FFF/Primitive/Pick System/Enable or Disable Pick System")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Pick_Enable : Instruction
    {
        #region SerializeField
        [SerializeField] private PropertyGetBool _enable = new(true);
        #endregion

        #region Override
        public override string Title => $"{(_enable.Get(Args.EMPTY) ? "Enable" : "Disable")} Pick System";
        protected override Task Run(Args args)
        {
            Manager_Pick.SetEnable(_enable.Get(args));
            return DefaultResult;
        }
        #endregion
    }
}