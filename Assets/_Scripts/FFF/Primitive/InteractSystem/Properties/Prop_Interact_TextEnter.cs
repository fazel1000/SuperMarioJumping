using System;
using Assets._Scripts.FFF.Primitive.InteractSystem.Managers;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.Properties
{
    [Title("Interact Enter Text")]
    [Category("FFF/Primitive/Interact System/Interact Enter Text")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Description("Returns the Text which raycast is hit")]
    [Serializable]
    public class Prop_Interact_TextEnter : PropertyTypeGetString
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _source = GetGameObjectSelf.Create();
        #endregion

        public override string Get(Args args) => Manager_Interact.GetTextEnter(_source.Get(args));

        public override string Get(GameObject gameObject) => Manager_Interact.GetTextEnter(_source.Get(gameObject));

        public override string String => "Interact Enter Text";
    }
}