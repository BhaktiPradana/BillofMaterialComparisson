using System.Collections.Generic;

namespace BOMComparisson.Models
{
    public class FlattenedComponent
    {
        public string MainPartNumber { get; set; }
        public string RefDes { get; set; }
        public decimal Quantity { get; set; }
        public List<string> AlternateMpns { get; set; } = new List<string>();

        public bool IsRefDesMissing { get; set; } = false;
        public string UniqueKey
        {
            get
            {
                string refDesKey = !string.IsNullOrWhiteSpace(RefDes)
                    ? RefDes.Trim().ToUpper()
                    : $"__NO_REFDES_FOR_{MainPartNumber?.Trim().ToUpper()}__";

                return $"{MainPartNumber?.Trim().ToUpper()}_{refDesKey}";
            }
        }

    }
}
