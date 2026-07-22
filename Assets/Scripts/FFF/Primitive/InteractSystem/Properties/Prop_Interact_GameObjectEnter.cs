using System;
using Assets._Scripts.FFF.Primitive.InteractSystem.Managers;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.Properties
{
    [Title("Interact Enter GameObject")]
    [Category("FFF/Primitive/Interact System/Interact Enter GameObject")]
    [Description("Returns the GameObject which raycast is hit")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Prop_Interact_GameObjectEnter : PropertyTypeGetGameObject
    {
        public override GameObject Get(Args args) => Manager_Interact.GetGameObjectEnter();
        public override GameObject Get(GameObject gameObject) => Manager_Interact.GetGameObjectEnter();

        public override string String => "Interact Enter GameObject";
    }
}