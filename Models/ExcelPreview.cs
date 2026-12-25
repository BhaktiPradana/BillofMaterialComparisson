using System.Collections.Generic;

namespace BOMComparisson.Models
{
    public class ExcelPreview
    {
        public List<string> Headers { get; set; } = new List<string>();
        public List<List<string>> SampleData { get; set; } = new List<List<string>>();
        public int TotalRows { get; set; }
    }
}
