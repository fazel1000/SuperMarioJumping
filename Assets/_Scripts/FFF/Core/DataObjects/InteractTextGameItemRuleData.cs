using System;
using System.Collections.Generic;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.DataObjects
{
    [Serializable]
    public class InteractTextGameItemRuleData
    {
        public string Text = "Something";

        public int Priority;

        [Header("Source")]
        public bool AnySource = true;
        public GameItemScriptableObject Source;

        [Header("Type")]
        public bool AnyType = true;
        public GameItemTypeScriptableObject Type;

        [Header("State")]
        public bool AnyState = true;
        public bool Exact = true;
        public List<GameItemStateScriptableObject> ContainsStates = new ();
    }
}