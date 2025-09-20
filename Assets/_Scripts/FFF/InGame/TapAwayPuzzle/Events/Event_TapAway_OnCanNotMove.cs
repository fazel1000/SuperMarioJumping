using System;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.DataObjects;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.Managers;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using UnityEngine;

namespace Assets._Scripts.FFF.InGame.TapAwayPuzzle.Events
{
    [Title("On TapAway Can't Move")]
    [Category("FFF/In Game/TapAway Puzzle/On Can't Move")]
    [Image(typeof(IconGear), ColorTheme.Type.Purple)]
    [Serializable]
    public class Event_TapAway_OnCanNotMove : GameCreator.Runtime.VisualScripting.Event
    {
        [SerializeField] private PropertyGetGameObject _cellMono = new();

        protected override void OnEnable(Trigger trigger)
        {
            Manager_TapAway.OnCanNotMove += OnCellCannotMove;
        }

        protected override void OnDisable(Trigger trigger)
        {
            Manager_TapAway.OnCanNotMove -= OnCellCannotMove;
        }

        private void OnCellCannotMove(TapAwayEventArg arg)
        {
            var (x1, y1, z1) = arg.Mono.GetVirtualIndex();
            var go = _cellMono.Get(Args.EMPTY);
            if (go == null) return;

            var mono = go.GetComponent<Mono_TapAway_Cell>();
            var (x2, y2, z2) = mono.GetVirtualIndex();

            if (x1 == x2 && y1 == y2 && z1 == z2)
            {
                _ = m_Trigger.Execute(Args.EMPTY);
            }
        }
    }
}