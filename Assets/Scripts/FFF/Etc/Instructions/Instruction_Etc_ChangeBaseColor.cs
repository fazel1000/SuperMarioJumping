using System;
using System.Threading.Tasks;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.Etc.Instructions
{
    [Title("Change Base Color")]
    [Category("FFF/Etc/Materials/Change Base Color")]
    [Description("Change base color in the given GameObject.")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Etc_ChangeBaseColor : Instruction
    {
        [SerializeField] private PropertyGetGameObject _gameObject;
        [SerializeField] private PropertyGetColor _color;

        public override string Title => $"Set [{_gameObject}] color to {_color}";

        protected override Task Run(Args args)
        {
            var go = _gameObject.Get(args);
            var color = _color.Get(args);

            var renderer = go.GetComponent<Renderer>();
            if (renderer == null)
                throw new Exception($"{nameof(Instruction_Etc_ChangeBaseColor)} :: Invalid renderer");

            renderer.material.color = color;

            return DefaultResult;
        }
    }
}
