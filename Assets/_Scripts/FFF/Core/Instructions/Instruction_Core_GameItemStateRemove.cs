using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.Core.Managers;
using Assets._Scripts.FFF.Core.ScriptableObjects;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Instructions
{
    [Title("Remove GameItem State")]
    [Category("FFF/Primitive/Core/Remove GameItem State")]
    [Description("Remove existing state from GameItem.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Core_GameItemStateRemove : Instruction
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _gameItem;
        [SerializeField] private GameItemStateScriptableObject _state;
        #endregion

        #region Override
        public override string Title => $"Remove GameItem State";

        protected override Task Run(Args args)
        {
            var go = _gameItem.Get(args);
            Manager_Core.GameItemStateRemove(go, _state);
            return DefaultResult;
        }
        #endregion
    }
}