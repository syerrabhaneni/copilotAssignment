using BackEnd.Models;

namespace BackEnd.Services;

/// <summary>
/// Service for OTP generation and validation
/// </summary>
public interface IOtpService
{
    Task<(string code, DateTime expiresAt)> GenerateOtpAsync(string accountId);
    Task<bool> ValidateOtpAsync(string accountId, string code);
    Task<OtpRecord?> GetActiveOtpAsync(string accountId);
}

public class OtpService : IOtpService
{
    private readonly ILogger<OtpService> _logger;
    private readonly Dictionary<string, OtpRecord> _otpStore = new();
    private const int OTP_LENGTH = 6;
    private const int OTP_VALIDITY_MINUTES = 5;
    private const int MAX_ATTEMPTS = 3;

    public OtpService(ILogger<OtpService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Generate a new OTP for the account
    /// </summary>
    public async Task<(string code, DateTime expiresAt)> GenerateOtpAsync(string accountId)
    {
        // Invalidate previous OTPs
        var existingOtps = _otpStore.Values.Where(o => o.AccountId == accountId && !o.IsValidated);
        foreach (var otp in existingOtps)
        {
            _otpStore.Remove(otp.OtpId);
        }

        var code = GenerateRandomOtp();
        var expiresAt = DateTime.UtcNow.AddMinutes(OTP_VALIDITY_MINUTES);

        var otpRecord = new OtpRecord
        {
            AccountId = accountId,
            Code = code,
            ExpiresAt = expiresAt,
            AttemptCount = 0,
            IsValidated = false
        };

        _otpStore[otpRecord.OtpId] = otpRecord;

        _logger.LogInformation("OTP generated for account {AccountId}", accountId);
        await Task.CompletedTask;

        return (code, expiresAt);
    }

    /// <summary>
    /// Validate OTP code for the account
    /// </summary>
    public async Task<bool> ValidateOtpAsync(string accountId, string code)
    {
        var otpRecord = await GetActiveOtpAsync(accountId);

        if (otpRecord == null)
        {
            _logger.LogWarning("No active OTP found for account {AccountId}", accountId);
            return false;
        }

        // Check if OTP has expired
        if (DateTime.UtcNow > otpRecord.ExpiresAt)
        {
            _otpStore.Remove(otpRecord.OtpId);
            _logger.LogWarning("OTP expired for account {AccountId}", accountId);
            return false;
        }

        // Check attempt limit
        if (otpRecord.AttemptCount >= MAX_ATTEMPTS)
        {
            _otpStore.Remove(otpRecord.OtpId);
            _logger.LogWarning("Max OTP validation attempts exceeded for account {AccountId}", accountId);
            return false;
        }

        otpRecord.AttemptCount++;

        // Validate OTP code
        if (otpRecord.Code != code)
        {
            _logger.LogWarning("Invalid OTP provided for account {AccountId}. Attempt {Attempt} of {MaxAttempts}",
                accountId, otpRecord.AttemptCount, MAX_ATTEMPTS);
            return false;
        }

        // Mark as validated
        otpRecord.IsValidated = true;
        _logger.LogInformation("OTP validated successfully for account {AccountId}", accountId);

        return true;
    }

    /// <summary>
    /// Get the active (non-expired, non-validated) OTP for an account
    /// </summary>
    public async Task<OtpRecord?> GetActiveOtpAsync(string accountId)
    {
        var otp = _otpStore.Values
            .Where(o => o.AccountId == accountId && !o.IsValidated && DateTime.UtcNow <= o.ExpiresAt)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefault();

        return await Task.FromResult(otp);
    }

    private static string GenerateRandomOtp()
    {
        var random = new Random();
        return string.Concat(Enumerable.Range(0, OTP_LENGTH).Select(_ => random.Next(0, 10)));
    }
}
