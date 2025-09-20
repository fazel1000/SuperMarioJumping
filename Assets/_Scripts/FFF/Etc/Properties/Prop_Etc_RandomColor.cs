using GameCreator.Runtime.Common;
using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Assets._Scripts.FFF.Etc.Properties
{
    [Title("Get Random Color")]
    [Category("FFF/Etc/Materials/Get Random Color")]
    [Description("Get a random Color.")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Prop_Etc_RandomColor : PropertyTypeGetColor
    {
        public override string String => "Get a random color";
        public override Color Get(Args args) => GetRandomColor();
        public override Color Get(GameObject gameObject) => GetRandomColor();
        
        private Color GetRandomColor()
        {
            var r = Random.Range(0f, 1f);
            var g = Random.Range(0f, 1f);
            var b = Random.Range(0f, 1f);

            return new Color(r, g, b);
        }
    }
}
