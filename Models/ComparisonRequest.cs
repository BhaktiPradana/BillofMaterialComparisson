using Microsoft.AspNetCore.Http;
using System.Collections.Generic;

namespace BOMComparisson.Models
{
    public class ComparisonRequest
    {
        public IFormFile InternalFile { get; set; }
        public int InternalStartRow { get; set; }
        public string? InternalPNHeader { get; set; }
        public string InternalRefDesHeader { get; set; }
        public string InternalQtyHeader { get; set; }
        public string InternalMPNHeader { get; set; }
        public string? InternalRefDesFallbackHeader { get; set; }
        public IFormFile CustomerFile { get; set; }
        public int CustomerStartRow { get; set; }
        public string? CustomerPNHeader { get; set; }
        public string CustomerRefDesHeader { get; set; }
        public string CustomerQtyHeader { get; set; }
        public List<string> CustomerMpnHeaders { get; set; } = new();
    }
}
