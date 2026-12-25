namespace BOMComparisson.Models
{
    public static class ComparisonStatuses
    {
        public const string MatchOk = "Match (OK)";
        public const string MatchWithPnVariant = "Match (PN Variant)";
        public const string QtyMismatch = "QTY Mismatch (Check!)";
        public const string LocationMismatch = "Location Mismatch (Check RefDes!)";
        public const string PnMismatch = "PN/Alternate Mismatch (Check!)";
        public const string CriticalMismatch = "Critical Mismatch (Check All!)";
        public const string OnlyInInternal = "Only in Internal (To Remove)";
        public const string OnlyInCustomer = "Only in Customer (New Component)";
    }
}
