namespace BackEnd.Models;

/// <summary>
/// Tracks OTP generation and validation attempts
/// </summary>
public class OtpRecord
{
    public string OtpId { get; set; } = Guid.NewGuid().ToString();
    public string AccountId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int AttemptCount { get; set; } = 0;
    public bool IsValidated { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
}
