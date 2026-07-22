using System.Collections.Generic;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.ScriptableObjects
{
    [CreateAssetMenu(fileName = "GameItem_", menuName = "FFF/Core/Game Item")]
    public class GameItemScriptableObject : ScriptableObject
    {
        #region Fields

        [Header("Game Item")] public string Name;

        public List<GameItemTypeScriptableObject> Types;
        public GameObject Prefab;
        public Sprite Sprite;

        [Header("Inventory System")]
        public int MaxStack = 1;
        public double Price;
        public double Weight;

        [Header("Interact System")]
        public InteractTextRuleScriptableObject InteractTextRule;

        [Header("Pick System")]
        public PickableItemScriptableObject PickableItem;
        public DroppableItemScriptableObject DroppableItem;

        [Header("Use System")]
        public UseSourceScriptableObject UseSource;
        public UseTargetScriptableObject UseTarget;

        [Header("Zone System")]
        public List<ZoneSystemTypeScriptableObject> Zones = new();
        #endregion

        #region Override

        public override string ToString()
        {
            return Name;
        }

        #endregion
    }
}