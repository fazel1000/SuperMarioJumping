using UnityEngine;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.DataObjects;

public class Mono_TapAway_Cell : MonoBehaviour
{
    [SerializeField] private int _virtualX;
    [SerializeField] private int _virtualY;
    [SerializeField] private int _virtualZ;

    public TapAwayDirection Direction { get; set; }
    public bool IsFilled { get; set; } = true;

    public void SetVirtualIndex(int x, int y, int z)
    {
        _virtualX = x;
        _virtualY = y;
        _virtualZ = z;
    }

    public (int x, int y, int z) GetVirtualIndex() => (_virtualX, _virtualY, _virtualZ);
}
