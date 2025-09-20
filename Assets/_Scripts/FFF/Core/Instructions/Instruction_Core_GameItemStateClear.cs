using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.Core.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.Core.Instructions
{
    [Title("Clear all State from GameItem")]
    [Category("FFF/Primitive/Core/Clear all State")]
    [Description("Remove all existing states from GameItem.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_Core_GameItemStateClear : Instruction
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _gameItem;
        #endregion

        #region Override
        public override string Title => $"Clear all GameItem State";

        protected override Task Run(Args args)
        {
            var go = _gameItem.Get(args);
            Manager_Core.GameItemStateClear(go);
            return DefaultResult;
        }
        #endregion
    }
}