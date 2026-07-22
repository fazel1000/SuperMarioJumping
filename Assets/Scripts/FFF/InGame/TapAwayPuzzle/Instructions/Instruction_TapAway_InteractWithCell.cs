using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.InGame.TapAwayPuzzle.Instructions
{
    [Title("Interact With Cell")]
    [Category("FFF/In Game/TapAway Puzzle/Interact With Cell")]
    [Description("Interact with TapAway Cell and raise events on success and failure.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_TapAway_InteractWithCell : Instruction
    {
        #region SerializeField
        [SerializeField] private PropertyGetGameObject _cellMono = new();
        #endregion

        #region Override
        public override string Title => $"Interact With Cell";
        protected override Task Run(Args args)
        {
            var cell = _cellMono.Get(args);

            if (cell == null)
            {
                Debug.LogWarning("The selected cell is not valid");
                return DefaultResult;
            }

            var cellComponent = cell.GetComponent<Mono_TapAway_Cell>();
            if (cellComponent == null)
            {
                Debug.LogWarning($"The selected cell does not have {nameof(Mono_TapAway_Cell)}");
                return DefaultResult;
            }

            Manager_TapAway.InteractWithCell(cellComponent);
            return DefaultResult;
        }
        #endregion
    }
}