using System;
using System.Threading.Tasks;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.InGame.TapAwayPuzzle.Instructions
{
    [Title("Initialise TapAway Puzzle")]
    [Category("FFF/In Game/TapAway Puzzle/Initialise TapAway Puzzle")]
    [Description("Initialise TapAway Puzzle.")]
    [Image(typeof(IconCog), ColorTheme.Type.Purple)]
    [Serializable]
    public class Instruction_TapAway_Init : Instruction
    {
        #region SerializeField
        [SerializeField] private PropertyGetDecimal _puzzleSize = new(1);
        [SerializeField] private PropertyGetGameObject _cellPrefab = new();
        [SerializeField] private PropertyGetDecimal _cellDistance = new(1);
        [SerializeField] private PropertyGetGameObject _parentGameObject = new();
        [SerializeField] private PropertyGetGameObject _onionObject = new(); // 🔹 اضافه شد
        #endregion

        #region Override
        public override string Title => $"Initialise TapAway Puzzle";
        protected override Task Run(Args args)
        {
            var puzzleSize = (int)_puzzleSize.Get(args);
            var cellPrefab = _cellPrefab.Get(args);
            var parentGameObject = _parentGameObject.Get(args);
            var cellDistance = (float)_cellDistance.Get(args);
            var onionObject = _onionObject.Get(args); // 🔹 اضافه شد

            //todo: validate values

            Manager_TapAway.Init(puzzleSize, parentGameObject, cellPrefab, cellDistance, onionObject); // 🔹 اضافه شد
            return DefaultResult;
        }
        #endregion
    }
}