using Microsoft.AspNetCore.Mvc;
using BackEnd.DTOs;
using BackEnd.Services;

namespace BackEnd.Controllers;

/// <summary>
/// Controller for managing fund transfer operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class FundTransferController : ControllerBase
{
    private readonly IFundTransferService _fundTransferService;
    private readonly IOtpService _otpService;
    private readonly ILogger<FundTransferController> _logger;

    /// <summary>
    /// Initializes a new instance of the FundTransferController
    /// </summary>
    public FundTransferController(
        IFundTransferService fundTransferService,
        IOtpService otpService,
        ILogger<FundTransferController> logger)
    {
        _fundTransferService = fundTransferService;
        _otpService = otpService;
        _logger = logger;
    }

    /// <summary>
    /// Initiates a new fund transfer request
    /// </summary>
    /// <param name="request">The fund transfer request details</param>
    /// <returns>The transfer response with request ID</returns>
    [HttpPost("initiate")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(FundTransferResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<FundTransferResponse>> InitiateTransfer([FromBody] FundTransferRequest request)
    {
        _logger.LogInformation("Initiating fund transfer for request ID: {RequestId}", request.RequestId);

        try
        {
            var response = await _fundTransferService.InitiateTransferAsync(request);
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid fund transfer request");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error initiating fund transfer");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Confirms a fund transfer with OTP validation
    /// </summary>
    /// <param name="requestId">The transfer request ID</param>
    /// <param name="request">The OTP validation request</param>
    /// <returns>The transfer response with final status</returns>
    [HttpPost("confirm")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(FundTransferResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<FundTransferResponse>> ConfirmTransfer(
        [FromQuery] string requestId,
        [FromBody] OtpValidationRequest request)
    {
        _logger.LogInformation("Confirming fund transfer for request ID: {RequestId}", requestId);

        try
        {
            var response = await _fundTransferService.ConfirmTransferAsync(requestId, request.OtpCode);
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid OTP or transfer confirmation");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error confirming fund transfer");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Gets the status of a fund transfer
    /// </summary>
    /// <param name="requestId">The transfer request ID</param>
    /// <returns>The transfer response with current status</returns>
    [HttpGet("status/{requestId}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(FundTransferResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<FundTransferResponse>> GetTransferStatus(string requestId)
    {
        _logger.LogInformation("Getting transfer status for request ID: {RequestId}", requestId);

        try
        {
            var response = await _fundTransferService.GetTransferStatusAsync(requestId);
            return Ok(response);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Transfer request not found");
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving transfer status");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Requests an OTP for fund transfer
    /// </summary>
    /// <param name="requestId">The transfer request ID</param>
    /// <returns>The OTP response</returns>
    [HttpPost("request-otp")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(OtpResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<OtpResponse>> RequestOtp([FromQuery] string requestId)
    {
        _logger.LogInformation("Requesting OTP for transfer request ID: {RequestId}", requestId);

        try
        {
            var response = await _otpService.GenerateOtpAsync(requestId);
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid OTP request");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error requesting OTP");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }
}



