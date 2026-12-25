using System.Collections.Generic;

namespace BOMComparisson.Models
{
    public class BomExtractionResult
    {
        public List<BomGroup> BomGroups { get; set; } = new List<BomGroup>();
        public List<BomValidationError> ValidationErrors { get; set; } = new List<BomValidationError>();
    }
}
