using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.Core.Managers;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Instructions
{
    [Title("Toggle GameItem State")]
    [Category("FFF/Primitive/Core/Toggle GameItem State")]
    [Description("If state does not exist the it would be added and if it does exist then it would be removed.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Core_GameItemStateToggle : Instruction
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _gameItem;
        [SerializeField] private GameItemStateScriptableObject _state;
        
        #endregion

        #region Override
        public override string Title => $"Toggle GameItem State";

        protected override Task Run(Args args)
        {
            var go = _gameItem.Get(args);
            Manager_Core.GameItemStateToggle(go, _state);
            return DefaultResult;
        }
        #endregion
    }
}