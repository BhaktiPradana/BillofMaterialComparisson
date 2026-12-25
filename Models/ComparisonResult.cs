using System.Collections.Generic;
using System.Linq;

namespace BOMComparisson.Models
{
    public class ComparisonResult
    {
        public string PartNumber { get; set; }
        public string DisplayPartNumber { get; set; }
        public string Status { get; set; }
        public decimal? InternalQty { get; set; }
        public List<string> InternalRefDes { get; set; } = new List<string>();
        public List<string> InternalMpns { get; set; } = new List<string>();
        public decimal? CustomerQty { get; set; }
        public List<string> CustomerRefDes { get; set; } = new List<string>();
        public List<string> CustomerMpns { get; set; } = new List<string>();
        public List<string> CommonMpns { get; set; } = new List<string>();
        public List<string> MissingFromCustomer { get; set; } = new List<string>();
        public List<string> MissingFromInternal { get; set; } = new List<string>();
        public ComparisonResult(string partNumber)
        {
            PartNumber = partNumber;
        }
    }
}
