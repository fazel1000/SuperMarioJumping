using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.InGame.TapAwayPuzzle.Instructions
{
    [Title("Set Fill (TapAway Puzzle)")]
    [Category("FFF/In Game/TapAway Puzzle/Set Fill")]
    [Description("Set fill for the given cell in TapAway Puzzle.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_TapAway_SetFill : Instruction
    {
        [SerializeField] private PropertyGetGameObject _cellMono = new();
        [SerializeField] private PropertyGetBool _isFill = new(false);

        public override string Title => $"Set Fill for TapAway Puzzle";

        protected override Task Run(Args args)
        {
            var cell = _cellMono.Get(args);
            var isFill = _isFill.Get(args);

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

            Manager_TapAway.SetFill(cellComponent, isFill);
            return DefaultResult;
        }
    }
}