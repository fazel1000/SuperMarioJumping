using System;
using Assets._Scripts.FFF.Core.MonoBehaviours;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.DataObjects
{
    [Serializable]
    public class TriggerData
    {
        public Collider ZoneCollider { get; set; }
        public GameItemScriptableObject ZoneGameItem { get; set; }
        public Mono_Core_GameItem ZoneMono { get; set; }


        public Collider OtherCollider { get; set; }
        public GameItemScriptableObject OtherGameItem { get; set; }
        public Mono_Core_GameItem OtherMono { get; set; }
    }
}