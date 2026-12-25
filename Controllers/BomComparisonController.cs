using BOMComparisson.Models;
using BOMComparisson.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace BOMComparisson.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class BomComparisonController : ControllerBase
    {
        private readonly ExcelProcessorService _excelService;
        private readonly BomComparisonService _comparisonService;
        public BomComparisonController(ExcelProcessorService excelService, BomComparisonService comparisonService)
        {
            _excelService = excelService;
            _comparisonService = comparisonService;
        }
        [HttpPost("preview")]
        public async Task<IActionResult> GetPreview([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("File tidak boleh kosong.");
            var preview = await _excelService.GetExcelPreviewAsync(file);
            return Ok(preview);
        }
        [HttpPost("compare")]
        public async Task<IActionResult> CompareBOM([FromForm] ComparisonRequest request)
        {
            try
            {
                var internalExtractionResult = await _excelService.ExtractInternalBOMAsync(
                    request.InternalFile, request.InternalStartRow, request.InternalPNHeader,
                    request.InternalRefDesHeader, request.InternalQtyHeader,
                    request.InternalMPNHeader, request.InternalRefDesFallbackHeader);
                var customerExtractionResult = await _excelService.ExtractCustomerBOMAsync(
                    request.CustomerFile, request.CustomerStartRow, request.CustomerPNHeader,
                    request.CustomerRefDesHeader, request.CustomerQtyHeader,
                    request.CustomerMpnHeaders);
                var allErrors = internalExtractionResult.ValidationErrors
                                    .Concat(customerExtractionResult.ValidationErrors).ToList();
                if (allErrors.Any())
                {
                    return BadRequest(new { ValidationErrors = allErrors });
                }
                var result = _comparisonService.Compare(internalExtractionResult.BomGroups, customerExtractionResult.BomGroups);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error processing BOM: {ex.Message} \n {ex.StackTrace}");
            }
        }
    }
}
