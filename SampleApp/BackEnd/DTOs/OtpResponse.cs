namespace BackEnd.DTOs;

/// <summary>
/// Response for OTP operations
/// </summary>
public class OtpResponse
{
    /// <summary>
    /// Account ID
    /// </summary>
    public string AccountId { get; set; } = string.Empty;

    /// <summary>
    /// Status: sent, validated, invalid, expired
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// OTP expiry time (minutes)
    /// </summary>
    public int ExpiryMinutes { get; set; } = 5;

    /// <summary>
    /// Error code (if applicable)
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    /// Detailed error message
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Timestamp of response
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
