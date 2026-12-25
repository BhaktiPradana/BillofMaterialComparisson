using System.Collections.Generic;

namespace BOMComparisson.Models
{
    public class ComparisonResponse
    {
        public Dictionary<string, int> Summary { get; set; } = new();
        public List<ComparisonResult> Details { get; set; } = new();
    }
}
