using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.Core.Managers;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Instructions
{
    [Title("Replace GameItem State")]
    [Category("FFF/Primitive/Core/Replace GameItem State")]
    [Description("Replace one state with another, if one state is not valid then the whole process fails.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Core_GameItemStateReplace : Instruction
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _gameItem;
        [SerializeField] private GameItemStateScriptableObject _fromState;
        [SerializeField] private GameItemStateScriptableObject _toState;
        #endregion

        #region Override
        public override string Title => $"Swap GameItem State";

        protected override Task Run(Args args)
        {
            var go = _gameItem.Get(args);
            Manager_Core.GameItemStateReplace(go,_fromState,_toState);
            return DefaultResult;
        }
        #endregion
    }
}