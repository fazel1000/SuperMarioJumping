using System.Collections.Generic;
using Assets._Scripts.FFF.Core.DataObjects;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.ScriptableObjects
{
    [CreateAssetMenu(fileName = "InteractTextRule_", menuName = "FFF/Primitive/Interact System/Interact Text Rule")]
    public class InteractTextRuleScriptableObject : ScriptableObject
    {
        #region Fields
        public string DefaultInteractText = "[E] to Interact";

        public List<InteractTextGameItemRuleData> Rules = new();
        #endregion
    }
}