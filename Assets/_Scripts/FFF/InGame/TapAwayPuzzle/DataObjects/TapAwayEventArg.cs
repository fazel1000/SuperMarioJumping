namespace Assets._Scripts.FFF.InGame.TapAwayPuzzle.DataObjects
{
    public class TapAwayEventArg
    {
        public Mono_TapAway_Cell Mono { get; set; }
        // نشان‌دهنده این است که این فراخوانی از یک حذف اجباری (free remove) آمده یا حذف عادی
        public bool IsForcedRemove { get; set; } = false;
    }
}