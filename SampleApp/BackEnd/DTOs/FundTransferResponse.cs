namespace BackEnd.DTOs;

/// <summary>
/// Response for fund transfer operations
/// </summary>
public class FundTransferResponse
{
    /// <summary>
    /// Request ID for tracking
    /// </summary>
    public string RequestId { get; set; } = string.Empty;

    /// <summary>
    /// Transaction ID (if created)
    /// </summary>
    public string? TransactionId { get; set; }

    /// <summary>
    /// Status: pending_otp, completed, failed
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Indicates if OTP validation is required
    /// </summary>
    public bool RequiresOtp { get; set; } = false;

    /// <summary>
    /// Error code (if applicable)
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    /// Detailed error message
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Remaining daily transfer limit in EUR
    /// </summary>
    public decimal? RemainingDailyLimit { get; set; }

    /// <summary>
    /// Timestamp of response
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
