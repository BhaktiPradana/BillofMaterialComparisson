using BOMComparisson.Models;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BOMComparisson.Services
{
    public class ExcelProcessorService
    {
        public async Task<ExcelPreview> GetExcelPreviewAsync(IFormFile file)
        {
            var preview = new ExcelPreview();
            const int MaxPreviewRows = 10;

            using (var stream = file.OpenReadStream())
            using (var workbook = new XLWorkbook(stream))
            {
                var worksheet = workbook.Worksheets.FirstOrDefault();
                if (worksheet == null) return preview;

                int lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;
                preview.TotalRows = lastRow;
                int numRowsToRead = Math.Min(lastRow, MaxPreviewRows);
                if (lastRow == 0) return preview;

                int maxColNum = worksheet.Rows(1, numRowsToRead).CellsUsed().Max(c => c.Address.ColumnNumber);

                var headerRow = worksheet.Row(1);
                for (int colNum = 1; colNum <= maxColNum; colNum++)
                {
                    string headerText = headerRow.Cell(colNum).GetString().Trim();
                    preview.Headers.Add(string.IsNullOrWhiteSpace(headerText) ? $"Kolom {XLHelper.GetColumnLetterFromNumber(colNum)}" : headerText);
                }

                for (int rowNum = 1; rowNum <= numRowsToRead; rowNum++)
                {
                    var rowData = new List<string>();
                    var currentRow = worksheet.Row(rowNum);
                    for (int colNum = 1; colNum <= maxColNum; colNum++)
                    {
                        rowData.Add(currentRow.Cell(colNum).GetString());
                    }
                    preview.SampleData.Add(rowData);
                }
            }
            await Task.CompletedTask;
            return preview;
        }

        public async Task<BomExtractionResult> ExtractInternalBOMAsync(IFormFile file, int startRow, string? pnHeader, string refDesHeader, string qtyHeader, string mpnHeader, string? refDesFallbackHeader)
        {
            var result = new BomExtractionResult();
            var bomGroupsDict = new Dictionary<string, BomGroup>(StringComparer.OrdinalIgnoreCase);

            using (var stream = file.OpenReadStream())
            using (var workbook = new XLWorkbook(stream))
            {
                var worksheet = workbook.Worksheets.FirstOrDefault();
                if (worksheet == null || worksheet.LastRowUsed() == null) return result;

                var headers = GetColumnMapping(worksheet, startRow);
                bool usePn = !string.IsNullOrWhiteSpace(pnHeader);
                int keyColumn = GetColumnIndex(headers, usePn ? pnHeader : mpnHeader);
                int refDesCol = GetColumnIndex(headers, refDesHeader);
                int qtyCol = GetColumnIndex(headers, qtyHeader);
                int mpnCol = GetColumnIndex(headers, mpnHeader);
                headers.TryGetValue(refDesFallbackHeader ?? "", out int refDesFallbackCol);

                for (int rowNum = startRow; rowNum <= worksheet.LastRowUsed().RowNumber(); rowNum++)
                {
                    var parentRow = worksheet.Row(rowNum);
                    string originalPartNumber = parentRow.Cell(keyColumn).GetString().Trim();
                    if (string.IsNullOrWhiteSpace(originalPartNumber)) continue;
                    string normalizedPartNumber = NormalizePartNumber(originalPartNumber);
                    decimal.TryParse(parentRow.Cell(qtyCol).GetString(), out decimal totalQty);

                    string refDesString = parentRow.Cell(refDesCol).GetString().Trim();
                    if (string.IsNullOrWhiteSpace(refDesString) && refDesFallbackCol > 0)
                    {
                        refDesString = parentRow.Cell(refDesFallbackCol).GetString().Trim();
                    }

                    var designatorsArray = SplitRefDes(refDesString);
                    var uniqueDesignators = new HashSet<string>(designatorsArray, StringComparer.OrdinalIgnoreCase);
                    if (designatorsArray.Length != uniqueDesignators.Count)
                    {
                        var duplicates = designatorsArray.GroupBy(x => x).Where(g => g.Count() > 1).Select(y => y.Key);
                        result.ValidationErrors.Add(new BomValidationError { SourceBOM = "Internal", RowNumber = rowNum, PartNumber = originalPartNumber, ErrorMessage = $"Duplicate RefDes found for this Part Number: {string.Join(", ", duplicates)}." });
                    }
                    if (!bomGroupsDict.TryGetValue(normalizedPartNumber, out var group))
                    {
                        group = new BomGroup { PartNumber = normalizedPartNumber };
                        bomGroupsDict[normalizedPartNumber] = group;
                    }
                    group.OriginalPartNumbers.Add(originalPartNumber);
                    group.TotalQuantity += totalQty;
                    foreach (var des in uniqueDesignators) { group.ReferenceDesignators.Add(des); }

                    string parentMpn = parentRow.Cell(mpnCol).GetString().Trim();
                    if (!string.IsNullOrWhiteSpace(parentMpn)) group.AlternateMpns.Add(parentMpn);
                    int nextRowNum = rowNum + 1;
                    while (nextRowNum <= worksheet.LastRowUsed().RowNumber())
                    {
                        var childRow = worksheet.Row(nextRowNum);
                        if (!string.IsNullOrWhiteSpace(childRow.Cell(keyColumn).GetString())) break;
                        string childMpn = childRow.Cell(mpnCol).GetString().Trim();
                        if (!string.IsNullOrWhiteSpace(childMpn)) group.AlternateMpns.Add(childMpn);
                        nextRowNum++;
                    }

                    rowNum = nextRowNum - 1;
                }
            }

            result.BomGroups = bomGroupsDict.Values.ToList();
            foreach (var group in result.BomGroups)
            {
                group.AlternateMpns = group.AlternateMpns.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                group.OriginalPartNumbers = group.OriginalPartNumbers.Distinct(StringComparer.OrdinalIgnoreCase).ToHashSet();
            }
            result.ValidationErrors.AddRange(PerformGlobalValidation(result.BomGroups, "Internal"));

            await Task.CompletedTask;
            return result;
        }

        public async Task<BomExtractionResult> ExtractCustomerBOMAsync(IFormFile file, int startRow, string? pnHeader, string refDesHeader, string qtyHeader, List<string> mpnHeaders)
        {
            var result = new BomExtractionResult();
            var bomGroupsDict = new Dictionary<string, BomGroup>(StringComparer.OrdinalIgnoreCase);

            using (var stream = file.OpenReadStream())
            using (var workbook = new XLWorkbook(stream))
            {
                var worksheet = workbook.Worksheets.FirstOrDefault();
                if (worksheet == null || worksheet.LastRowUsed() == null) return result;

                var headers = GetColumnMapping(worksheet, startRow);
                bool usePn = !string.IsNullOrWhiteSpace(pnHeader);
                int keyColumn = GetColumnIndex(headers, usePn ? pnHeader : mpnHeaders.First());
                int refDesCol = GetColumnIndex(headers, refDesHeader);
                int qtyCol = GetColumnIndex(headers, qtyHeader);
                var mpnCols = mpnHeaders.Select(h => GetColumnIndex(headers, h)).ToList();

                for (int rowNum = startRow; rowNum <= worksheet.LastRowUsed().RowNumber(); rowNum++)
                {
                    var parentRow = worksheet.Row(rowNum);
                    string originalPartNumber = parentRow.Cell(keyColumn).GetString().Trim();
                    if (string.IsNullOrWhiteSpace(originalPartNumber)) continue;
                    string normalizedPartNumber = NormalizePartNumber(originalPartNumber);
                    decimal.TryParse(parentRow.Cell(qtyCol).GetString(), out decimal totalQty);
                    string refDesString = parentRow.Cell(refDesCol).GetString().Trim();
                    var designatorsArray = SplitRefDes(refDesString);
                    var uniqueDesignators = new HashSet<string>(designatorsArray, StringComparer.OrdinalIgnoreCase);
                    if (designatorsArray.Length != uniqueDesignators.Count)
                    {
                        var duplicates = designatorsArray.GroupBy(x => x).Where(g => g.Count() > 1).Select(y => y.Key);
                        result.ValidationErrors.Add(new BomValidationError { SourceBOM = "Customer", RowNumber = rowNum, PartNumber = originalPartNumber, ErrorMessage = $"Duplicate RefDes found for this Part Number: {string.Join(", ", duplicates)}." });
                    }

                    if (!bomGroupsDict.TryGetValue(normalizedPartNumber, out var group))
                    {
                        group = new BomGroup { PartNumber = normalizedPartNumber };
                        bomGroupsDict[normalizedPartNumber] = group;
                    }

                    group.OriginalPartNumbers.Add(originalPartNumber);
                    group.TotalQuantity += totalQty;
                    foreach (var des in uniqueDesignators) { group.ReferenceDesignators.Add(des); }

                    foreach (var colIndex in mpnCols)
                    {
                        string mpn = parentRow.Cell(colIndex).GetString().Trim();
                        if (!string.IsNullOrWhiteSpace(mpn)) group.AlternateMpns.Add(mpn);
                    }
                    int nextRowNum = rowNum + 1;
                    while (nextRowNum <= worksheet.LastRowUsed().RowNumber())
                    {
                        var childRow = worksheet.Row(nextRowNum);
                        if (!string.IsNullOrWhiteSpace(childRow.Cell(keyColumn).GetString())) break;
                        foreach (var colIndex in mpnCols)
                        {
                            string childMpn = childRow.Cell(colIndex).GetString().Trim();
                            if (!string.IsNullOrWhiteSpace(childMpn)) group.AlternateMpns.Add(childMpn);
                        }
                        nextRowNum++;
                    }

                    rowNum = nextRowNum - 1;
                }
            }

            result.BomGroups = bomGroupsDict.Values.ToList();
            foreach (var group in result.BomGroups)
            {
                group.AlternateMpns = group.AlternateMpns.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                group.OriginalPartNumbers = group.OriginalPartNumbers.Distinct(StringComparer.OrdinalIgnoreCase).ToHashSet();
            }
            result.ValidationErrors.AddRange(PerformGlobalValidation(result.BomGroups, "Customer"));

            await Task.CompletedTask;
            return result;
        }

        private List<BomValidationError> PerformGlobalValidation(List<BomGroup> bomGroups, string sourceBOM)
        {
            var errors = new List<BomValidationError>();
            var refDesToPartNumberMap = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var group in bomGroups)
            {
                foreach (var refDes in group.ReferenceDesignators)
                {
                    if (!refDesToPartNumberMap.ContainsKey(refDes))
                    {
                        refDesToPartNumberMap[refDes] = new List<string>();
                    }
                    refDesToPartNumberMap[refDes].Add(group.PartNumber);
                }
            }
            foreach (var kvp in refDesToPartNumberMap)
            {
                var uniquePartNumbers = kvp.Value.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                if (uniquePartNumbers.Count > 1)
                {
                    errors.Add(new BomValidationError
                    {
                        SourceBOM = sourceBOM,
                        ReferenceDesignator = kvp.Key,
                        ErrorMessage = $"RefDes '{kvp.Key}' digunakan oleh beberapa Part Number berbeda: {string.Join(", ", uniquePartNumbers)}."
                    });
                }
            }

            return errors;
        }

        private string[] SplitRefDes(string refDesString)
        {
            if (string.IsNullOrWhiteSpace(refDesString))
            {
                return Array.Empty<string>();
            }
            return refDesString
                 .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                 .Select(rd => rd.Trim().TrimStart('.').Trim())
                 .Where(rd => !string.IsNullOrEmpty(rd))
                 .ToArray();
        }
        private string NormalizePartNumber(string partNumber)
        {
            if (string.IsNullOrWhiteSpace(partNumber))
            {
                return string.Empty;
            }
            return partNumber.Split('-')[0].Trim();
        }

        private Dictionary<string, int> GetColumnMapping(IXLWorksheet worksheet, int startRow)
        {
            var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int headerRowIndex = startRow - 1;
            if (headerRowIndex < 1) throw new Exception("Start Row tidak valid. Baris awal data harus lebih besar dari 1.");

            var headerRow = worksheet.Row(headerRowIndex);
            foreach (var cell in headerRow.CellsUsed())
            {
                var headerText = cell.GetString().Trim();
                if (!string.IsNullOrEmpty(headerText) && !headers.ContainsKey(headerText))
                {
                    headers[headerText] = cell.Address.ColumnNumber;
                }
            }
            return headers;
        }

        private int GetColumnIndex(Dictionary<string, int> headers, string headerName)
        {
            if (!headers.TryGetValue(headerName, out int index))
            {
                throw new KeyNotFoundException($"Header kolom '{headerName}' tidak ditemukan.");
            }
            return index;
        }
    }
}
