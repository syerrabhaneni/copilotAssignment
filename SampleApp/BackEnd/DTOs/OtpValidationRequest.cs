namespace BackEnd.DTOs;

/// <summary>
/// Request to validate OTP for a fund transfer
/// </summary>
public class OtpValidationRequest
{
    /// <summary>
    /// Request ID from the fund transfer request
    /// </summary>
    public string RequestId { get; set; } = string.Empty;

    /// <summary>
    /// Account ID
    /// </summary>
    public string AccountId { get; set; } = string.Empty;

    /// <summary>
    /// 6-digit OTP code
    /// </summary>
    public string OtpCode { get; set; } = string.Empty;
}
