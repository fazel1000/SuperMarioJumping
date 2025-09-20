using System;
using Assets._Scripts.FFF.Primitive.InteractSystem.Managers;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.Properties
{
    [Title("Interact Exit GameObject")]
    [Category("FFF/Primitive/Interact System/Interact Exit GameObject")]
    [Description("Returns the GameObject which raycast is hit")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Prop_Interact_GameObjectExit : PropertyTypeGetGameObject
    {
        public override GameObject Get(Args args) => Manager_Interact.GetGameObjectExit();
        public override GameObject Get(GameObject gameObject) => Manager_Interact.GetGameObjectExit();

        public override string String => "Interact Exit GameObject";
    }
}