using System;
using System.Collections.Generic;
using Assets._Scripts.FFF.Core.MonoBehaviours;
using Assets._Scripts.FFF.Core.ScriptableObjects;

namespace Assets._Scripts.FFF.Core.DataObjects
{
    [Serializable]
    public class GameItemStateEventArgs
    {
        public GameItemStateScriptableObject AffectedState { get; set; }
        public List<GameItemStateScriptableObject> States { get; set; }
        public GameItemScriptableObject GameItem { get; set; }
        public Mono_Core_GameItem Mono { get; set; }
    }
}