namespace BOMComparisson.Models
{
    public class BomValidationError
    {
        public string SourceBOM { get; set; }
        public int RowNumber { get; set; }
        public string PartNumber { get; set; }
        public string ReferenceDesignator { get; set; }
        public string ErrorMessage { get; set; }
    }
}
