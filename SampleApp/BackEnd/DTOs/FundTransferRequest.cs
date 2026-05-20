namespace BackEnd.DTOs;

/// <summary>
/// Request to initiate a fund transfer
/// </summary>
public class FundTransferRequest
{
    /// <summary>
    /// Unique request ID for idempotency (required)
    /// </summary>
    public string RequestId { get; set; } = string.Empty;

    /// <summary>
    /// Source account ID
    /// </summary>
    public string SourceAccountId { get; set; } = string.Empty;

    /// <summary>
    /// Beneficiary account ID (must be validated)
    /// </summary>
    public string BeneficiaryAccountId { get; set; } = string.Empty;

    /// <summary>
    /// Transfer amount in EUR
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Beneficiary name (for validation)
    /// </summary>
    public string BeneficiaryName { get; set; } = string.Empty;

    /// <summary>
    /// Optional transfer description
    /// </summary>
    public string? Description { get; set; }
}
