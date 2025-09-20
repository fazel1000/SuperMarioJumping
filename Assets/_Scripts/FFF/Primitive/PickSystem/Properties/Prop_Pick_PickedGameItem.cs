using System;
using Assets._Scripts.FFF.Primitive.PickSystem.Managers;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Properties
{
    [Title("Picked GameItem")]
    [Category("FFF/Primitive/Pick System/Picked GameItem")]
    [Description("Returns the picked GameObject (prefab), if nothing is picked then null is returned.")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Prop_Pick_PickedGameItem : PropertyTypeGetGameObject
    {
        #region Override
        public override GameObject Get(Args args) => Manager_Pick.PickedGameObject();
        public override GameObject Get(GameObject gameObject) => Manager_Pick.PickedGameObject();

        public override string String => "Picked GameItem"; 
        #endregion
    }
}