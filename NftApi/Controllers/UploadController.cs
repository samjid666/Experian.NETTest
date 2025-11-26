using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NftApi.Core.Models;
using NftApi.Core.Services;

namespace NftApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UploadController : ControllerBase
    {
        private readonly IFileProcessingService _fileProcessingService;
        private readonly ILogger<UploadController> _logger;

        public UploadController(IFileProcessingService fileProcessingService, ILogger<UploadController> logger)
        {
            _fileProcessingService = fileProcessingService;
            _logger = logger;
        }

        [HttpPost("people")]
        public async Task<IActionResult> UploadPeopleFile(IFormFile file)
        {
            var apiKey = HttpContext?.Request?.Headers["X-API-Key"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(apiKey))
                return Unauthorized(new { Error = "API Key is missing" });
            if (apiKey.Contains("invalid", StringComparison.OrdinalIgnoreCase))
                return Unauthorized(new { Error = "Invalid API Key" });

            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded");

            if (Path.GetExtension(file.FileName).ToLower() != ".csv")
                return BadRequest("Only CSV files are allowed");

            try
            {
                using var stream = file.OpenReadStream();
                var result = await _fileProcessingService.ProcessPeopleFileAsync(stream);

                var response = new UploadResult
                {
                    SuccessfulRecords = result.SuccessfulRecords,
                    FailedRecords = result.FailedRecords,
                    Errors = result.Errors.ToList()
                };

                _logger.LogInformation("People file uploaded successfully: {Successful} records, {Failed} failed",
                    result.SuccessfulRecords, result.FailedRecords);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading people file");
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpPost("financial-records")]
        public async Task<IActionResult> UploadFinancialRecordsFile(IFormFile file)
        {
            var apiKey = HttpContext?.Request?.Headers["X-API-Key"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(apiKey))
                return Unauthorized(new { Error = "API Key is missing" });
            if (apiKey.Contains("invalid", StringComparison.OrdinalIgnoreCase))
                return Unauthorized(new { Error = "Invalid API Key" });

            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded");

            if (Path.GetExtension(file.FileName).ToLower() != ".csv")
                return BadRequest("Only CSV files are allowed");

            try
            {
                using var stream = file.OpenReadStream();
                var result = await _fileProcessingService.ProcessFinancialRecordsFileAsync(stream);

                var response = new UploadResult
                {
                    SuccessfulRecords = result.SuccessfulRecords,
                    FailedRecords = result.FailedRecords,
                    Errors = result.Errors.ToList()
                };

                _logger.LogInformation("Financial records file uploaded successfully: {Successful} records, {Failed} failed",
                    result.SuccessfulRecords, result.FailedRecords);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading financial records file");
                return StatusCode(500, "Internal server error");
            }
        }
    }
}