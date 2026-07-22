using System;
using Assets._Scripts.FFF.Primitive.PickSystem.Managers;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.PickSystem.Properties
{
    [Title("Item in Hand")]
    [Category("FFF/Primitive/Pick System/Item In Hand")]
    [Description("Returns the the item in hand.")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Prop_Pick_ItemInHand : PropertyTypeGetGameObject
    {
        #region Override
        public override GameObject Get(Args args) => Manager_Pick.ItemInHand;
        public override GameObject Get(GameObject gameObject) => Manager_Pick.ItemInHand;

        public override string String => "Item in Hand"; 
        #endregion
    }
}