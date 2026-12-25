using BOMComparisson.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BOMComparisson.Services
{
    public class BomComparisonService
    {
        private readonly ILogger<BomComparisonService> _logger;

        public BomComparisonService(ILogger<BomComparisonService> logger)
        {
            _logger = logger;
        }

        public ComparisonResponse Compare(List<BomGroup> internalBom, List<BomGroup> customerBom)
        {
            _logger.LogInformation("Memulai proses perbandingan BOM untuk {InternalCount} item internal dan {CustomerCount} item customer.", internalBom.Count, customerBom.Count);

            try
            {
                var finalResults = new List<ComparisonResult>();
                var internalDict = internalBom.ToDictionary(g => g.PartNumber, g => g, StringComparer.OrdinalIgnoreCase);
                var customerDict = customerBom.ToDictionary(g => g.PartNumber, g => g, StringComparer.OrdinalIgnoreCase);

                var allKeys = internalDict.Keys.Union(customerDict.Keys, StringComparer.OrdinalIgnoreCase).ToList();

                foreach (var key in allKeys)
                {
                    internalDict.TryGetValue(key, out var internalGroup);
                    customerDict.TryGetValue(key, out var customerGroup);
                    var result = new ComparisonResult(key);

                    if (internalGroup != null && customerGroup != null)
                    {
                        bool pnVariantsDiffer = !internalGroup.OriginalPartNumbers.SetEquals(customerGroup.OriginalPartNumbers);
                        bool qtyMatch = internalGroup.TotalQuantity == customerGroup.TotalQuantity;
                        bool refDesMatch = internalGroup.ReferenceDesignators.SetEquals(customerGroup.ReferenceDesignators);
                        var internalMpns = new HashSet<string>(internalGroup.AlternateMpns, StringComparer.OrdinalIgnoreCase);
                        var customerMpns = new HashSet<string>(customerGroup.AlternateMpns, StringComparer.OrdinalIgnoreCase);
                        result.CommonMpns = internalMpns.Intersect(customerMpns).ToList();
                        result.MissingFromCustomer = internalMpns.Except(customerMpns).ToList();
                        result.MissingFromInternal = customerMpns.Except(internalMpns).ToList();
                        bool allMpnsMatch = !result.MissingFromCustomer.Any() && !result.MissingFromInternal.Any();

                        if (qtyMatch && refDesMatch && allMpnsMatch)
                        {
                            result.Status = pnVariantsDiffer ? ComparisonStatuses.MatchWithPnVariant : ComparisonStatuses.MatchOk;
                        }
                        else if (!refDesMatch)
                        {
                            result.Status = ComparisonStatuses.LocationMismatch;
                        }
                        else if (!qtyMatch)
                        {
                            result.Status = ComparisonStatuses.QtyMismatch;
                        }
                        else
                        {
                            result.Status = ComparisonStatuses.PnMismatch;
                        }
                    }
                    else if (internalGroup != null)
                    {
                        result.Status = ComparisonStatuses.OnlyInInternal;
                    }
                    else
                    {
                        result.Status = ComparisonStatuses.OnlyInCustomer;
                    }

                    PopulateResultData(result, internalGroup, customerGroup);
                    finalResults.Add(result);
                }

                var summary = finalResults.GroupBy(r => r.Status).ToDictionary(g => g.Key, g => g.Count());
                _logger.LogInformation("Perbandingan BOM selesai.");

                return new ComparisonResponse { Summary = summary, Details = finalResults.OrderBy(r => r.Status).ThenBy(r => r.PartNumber).ToList() };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Terjadi error tak terduga selama proses perbandingan BOM.");
                throw;
            }
        }

        private void PopulateResultData(ComparisonResult result, BomGroup internalGroup, BomGroup customerGroup)
        {
            string internalPns = "N/A";
            string customerPns = "N/A";

            if (internalGroup != null)
            {
                result.InternalQty = internalGroup.TotalQuantity;
                result.InternalRefDes = internalGroup.ReferenceDesignators.OrderBy(r => r).ToList();
                result.InternalMpns = internalGroup.AlternateMpns;
                internalPns = string.Join(", ", internalGroup.OriginalPartNumbers.OrderBy(p => p));
            }
            if (customerGroup != null)
            {
                result.CustomerQty = customerGroup.TotalQuantity;
                result.CustomerRefDes = customerGroup.ReferenceDesignators.OrderBy(r => r).ToList();
                result.CustomerMpns = customerGroup.AlternateMpns;
                customerPns = string.Join(", ", customerGroup.OriginalPartNumbers.OrderBy(p => p));
            }

            if (internalGroup != null && customerGroup != null)
            {
                if (internalPns.Equals(customerPns, StringComparison.OrdinalIgnoreCase))
                {
                    result.DisplayPartNumber = internalPns;
                }
                else
                {
                    result.DisplayPartNumber = $"Internal: [{internalPns}] | Customer: [{customerPns}]";
                }
            }
            else
            {
                result.DisplayPartNumber = internalGroup != null ? internalPns : customerPns;
            }
        }
    }
}
