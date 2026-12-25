using System.Collections.Generic;

namespace BOMComparisson.Models
{
    public class BomGroup
    {
        public string PartNumber { get; set; }
        public HashSet<string> OriginalPartNumbers { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public decimal TotalQuantity { get; set; }
        public HashSet<string> ReferenceDesignators { get; set; } = new HashSet<string>();
        public List<string> AlternateMpns { get; set; } = new List<string>();
        public bool IsRefDesMissing => ReferenceDesignators.Count == 0 || (ReferenceDesignators.Count == 1 && ReferenceDesignators.Contains(""));
    }
}
