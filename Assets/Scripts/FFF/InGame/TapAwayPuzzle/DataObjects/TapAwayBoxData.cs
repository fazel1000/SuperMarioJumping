namespace Assets._Scripts.FFF.InGame.TapAwayPuzzle.DataObjects
{
    public class TapAwayBoxData
    {
        public TapAwayDirection Direction { get; set; }
        public bool IsFilled { get; set; }

        public int VirtualX { get; set; }
        public int VirtualY { get; set; }
        public int VirtualZ { get; set; }

        public bool IsCenter => VirtualX == 0 && VirtualY == 0 && VirtualZ == 0;
    }
}