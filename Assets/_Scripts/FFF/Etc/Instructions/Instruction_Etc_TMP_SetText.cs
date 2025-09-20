using System;
using System.Threading.Tasks;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using TMPro;
using UnityEngine;

namespace Assets._Scripts.FFF.Etc.Instructions
{
    [Title("Set Text (TMP)")]
    [Category("FFF/Etc/TextMeshPro/Set Text (TMP)")]
    [Description("Change text for the given TextMeshPro.")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Etc_TMP_SetText : Instruction
    {
        [SerializeField] private TextMeshProUGUI _textMeshPro;
        [SerializeField] private PropertyGetString _text;

        public override string Title => $"Set [{_textMeshPro}] text to [{_text}]";

        protected override Task Run(Args args)
        {
            if (_textMeshPro == null)
                return DefaultResult;

            _textMeshPro.text = _text.Get(args);

            return DefaultResult;
        }
    }
}
