using BackEnd.Models;

namespace BackEnd.Services;

/// <summary>
/// Service for logging transactions for audit trail
/// </summary>
public interface IAuditLogger
{
    Task LogTransactionAsync(Transaction transaction);
    Task<Transaction?> GetTransactionAsync(string transactionId);
    Task<List<Transaction>> GetTransactionsByRequestIdAsync(string requestId);
    Task<List<Transaction>> GetTransactionsByAccountAsync(string accountId, DateTime? fromDate = null);
}

public class AuditLogger : IAuditLogger
{
    private readonly ILogger<AuditLogger> _logger;
    private readonly List<Transaction> _transactionLog = new();

    public AuditLogger(ILogger<AuditLogger> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Log a transaction to the audit trail
    /// </summary>
    public async Task LogTransactionAsync(Transaction transaction)
    {
        _transactionLog.Add(transaction);

        _logger.LogInformation(
            "Transaction logged - ID: {TransactionId}, RequestId: {RequestId}, " +
            "Source: {SourceAccountId}, Beneficiary: {BeneficiaryAccountId}, " +
            "Amount: {Amount}, Status: {Status}",
            transaction.TransactionId,
            transaction.RequestId,
            transaction.SourceAccountId,
            transaction.BeneficiaryAccountId,
            transaction.Amount,
            transaction.Status);

        await Task.CompletedTask;
    }

    /// <summary>
    /// Retrieve a transaction by ID
    /// </summary>
    public async Task<Transaction?> GetTransactionAsync(string transactionId)
    {
        return await Task.FromResult(
            _transactionLog.FirstOrDefault(t => t.TransactionId == transactionId)
        );
    }

    /// <summary>
    /// Retrieve all transactions for a request ID (idempotency)
    /// </summary>
    public async Task<List<Transaction>> GetTransactionsByRequestIdAsync(string requestId)
    {
        return await Task.FromResult(
            _transactionLog.Where(t => t.RequestId == requestId).ToList()
        );
    }

    /// <summary>
    /// Retrieve transactions by account
    /// </summary>
    public async Task<List<Transaction>> GetTransactionsByAccountAsync(string accountId, DateTime? fromDate = null)
    {
        var query = _transactionLog.Where(t =>
            t.SourceAccountId == accountId || t.BeneficiaryAccountId == accountId);

        if (fromDate.HasValue)
        {
            query = query.Where(t => t.CreatedAt >= fromDate.Value);
        }

        return await Task.FromResult(query.OrderByDescending(t => t.CreatedAt).ToList());
    }
}
