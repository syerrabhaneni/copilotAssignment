namespace BackEnd.Models;

/// <summary>
/// Audit log entry for all financial transactions
/// </summary>
public class Transaction
{
    public string TransactionId { get; set; } = Guid.NewGuid().ToString();
    public string RequestId { get; set; } = string.Empty;
    public string SourceAccountId { get; set; } = string.Empty;
    public string BeneficiaryAccountId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public TransactionStatus Status { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}

public enum TransactionStatus
{
    Pending,
    Completed,
    Failed,
    Rejected
}
