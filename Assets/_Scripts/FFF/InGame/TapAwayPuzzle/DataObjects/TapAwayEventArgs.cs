namespace Assets._Scripts.FFF.InGame.TapAwayPuzzle.DataObjects
{
    public class TapAwayEventArgs
    {
        public Mono_TapAway_Cell Mono { get; set; }
        // در صورت نیاز به استفاده مشابه اینجا هم اضافه کردم
        public bool IsForcedRemove { get; set; } = false;
    }
}