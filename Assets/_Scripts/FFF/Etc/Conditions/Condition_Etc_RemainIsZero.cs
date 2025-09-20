using System;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.Etc.Conditions
{
    [Title("Remain Is Zero")]
    [Category("FFF/Etc/Math/Remain Is Zero")]
    [Description("Returns true if divided by 3 and the remain is zero.")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Condition_Etc_RemainIsZero : Condition
    {
        [SerializeField] private PropertyGetDecimal _number;

        protected override string Summary => "Remain Is Zero";

        protected override bool Run(Args args)
        {
            var number = _number.Get(args);

            return number % 3 == 0;
        }
    }
}
