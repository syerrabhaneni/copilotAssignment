using BackEnd.DTOs;
using BackEnd.Models;

namespace BackEnd.Services;

/// <summary>
/// Service for processing fund transfers with validation and limits
/// </summary>
public interface IFundTransferService
{
    Task<FundTransferResponse> InitiateTransferAsync(FundTransferRequest request);
    Task<FundTransferResponse> ConfirmTransferAsync(string requestId, string otpCode);
    Task<FundTransferResponse> GetTransferStatusAsync(string requestId);
}

public class FundTransferService : IFundTransferService
{
    private readonly ILogger<FundTransferService> _logger;
    private readonly IOtpService _otpService;
    private readonly IAuditLogger _auditLogger;
    private readonly Dictionary<string, Account> _accountStore;
    private readonly Dictionary<string, PendingTransfer> _pendingTransfers;

    private const decimal DAILY_TRANSFER_LIMIT = 10000m;
    private const decimal MAX_SINGLE_TRANSFER = 5000m;
    private const decimal MIN_TRANSFER_AMOUNT = 0.01m;

    public FundTransferService(
        ILogger<FundTransferService> logger,
        IOtpService otpService,
        IAuditLogger auditLogger)
    {
        _logger = logger;
        _otpService = otpService;
        _auditLogger = auditLogger;

        // Initialize sample accounts for demo
        _accountStore = new Dictionary<string, Account>
        {
            { "ACC001", new Account { AccountId = "ACC001", AccountHolder = "John Doe", Balance = 50000m } },
            { "ACC002", new Account { AccountId = "ACC002", AccountHolder = "Jane Smith", Balance = 30000m } },
            { "ACC003", new Account { AccountId = "ACC003", AccountHolder = "Bob Johnson", Balance = 15000m } }
        };

        _pendingTransfers = new Dictionary<string, PendingTransfer>();
    }

    /// <summary>
    /// Initiate a fund transfer (validates and sends OTP)
    /// </summary>
    public async Task<FundTransferResponse> InitiateTransferAsync(FundTransferRequest request)
    {
        var response = new FundTransferResponse { RequestId = request.RequestId };

        // Validation: Check for duplicate/existing request
        var existingTransactions = await _auditLogger.GetTransactionsByRequestIdAsync(request.RequestId);
        if (existingTransactions.Any())
        {
            _logger.LogWarning("Duplicate request detected: {RequestId}", request.RequestId);
            var existing = existingTransactions.First();
            response.Status = existing.Status.ToString().ToLowerInvariant();
            response.TransactionId = existing.TransactionId;
            response.ErrorCode = "DUPLICATE_REQUEST";
            response.ErrorMessage = "This request has already been processed.";
            return response;
        }

        // Validation: Check source account exists and is active
        if (!_accountStore.TryGetValue(request.SourceAccountId, out var sourceAccount))
        {
            _logger.LogWarning("Source account not found: {AccountId}", request.SourceAccountId);
            response.Status = "failed";
            response.ErrorCode = "INVALID_SOURCE_ACCOUNT";
            response.ErrorMessage = "Source account does not exist.";
            return response;
        }

        if (!sourceAccount.IsActive)
        {
            _logger.LogWarning("Source account is inactive: {AccountId}", request.SourceAccountId);
            response.Status = "failed";
            response.ErrorCode = "ACCOUNT_INACTIVE";
            response.ErrorMessage = "Source account is not active.";
            return response;
        }

        // Validation: Check beneficiary account exists
        if (!_accountStore.TryGetValue(request.BeneficiaryAccountId, out var beneficiaryAccount))
        {
            _logger.LogWarning("Beneficiary account not found: {AccountId}", request.BeneficiaryAccountId);
            response.Status = "failed";
            response.ErrorCode = "INVALID_BENEFICIARY";
            response.ErrorMessage = "Beneficiary account does not exist.";
            return response;
        }

        // Validation: Beneficiary name match
        if (!string.Equals(beneficiaryAccount.AccountHolder, request.BeneficiaryName, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Beneficiary name mismatch for account: {AccountId}", request.BeneficiaryAccountId);
            response.Status = "failed";
            response.ErrorCode = "BENEFICIARY_MISMATCH";
            response.ErrorMessage = "Beneficiary name does not match the account.";
            return response;
        }

        // Validation: Amount validation
        if (request.Amount < MIN_TRANSFER_AMOUNT)
        {
            _logger.LogWarning("Transfer amount below minimum: {Amount}", request.Amount);
            response.Status = "failed";
            response.ErrorCode = "INVALID_AMOUNT";
            response.ErrorMessage = $"Transfer amount must be at least {MIN_TRANSFER_AMOUNT}.";
            return response;
        }

        if (request.Amount > MAX_SINGLE_TRANSFER)
        {
            _logger.LogWarning("Transfer amount exceeds single transaction limit: {Amount}", request.Amount);
            response.Status = "failed";
            response.ErrorCode = "AMOUNT_EXCEEDS_LIMIT";
            response.ErrorMessage = $"Single transfer limit is {MAX_SINGLE_TRANSFER}.";
            return response;
        }

        // Validation: Insufficient balance
        if (sourceAccount.Balance < request.Amount)
        {
            _logger.LogWarning(
                "Insufficient balance for account {AccountId}. Balance: {Balance}, Required: {Amount}",
                request.SourceAccountId, sourceAccount.Balance, request.Amount);
            response.Status = "failed";
            response.ErrorCode = "INSUFFICIENT_BALANCE";
            response.ErrorMessage = $"Insufficient balance. Available: {sourceAccount.Balance:C}";
            return response;
        }

        // Validation: Daily transfer limit
        var today = DateTime.UtcNow.Date;
        var todayTransactions = await _auditLogger.GetTransactionsByAccountAsync(request.SourceAccountId, today);
        var dailyTotal = todayTransactions
            .Where(t => t.Status == TransactionStatus.Completed)
            .Sum(t => t.Amount);

        var remainingLimit = DAILY_TRANSFER_LIMIT - dailyTotal;
        if (request.Amount > remainingLimit)
        {
            _logger.LogWarning(
                "Daily transfer limit exceeded for account {AccountId}. Remaining: {Remaining}, Requested: {Amount}",
                request.SourceAccountId, remainingLimit, request.Amount);
            response.Status = "failed";
            response.ErrorCode = "DAILY_LIMIT_EXCEEDED";
            response.ErrorMessage = $"Daily limit exceeded. Remaining today: {remainingLimit:C}";
            response.RemainingDailyLimit = remainingLimit;
            return response;
        }

        // Generate OTP
        var (otpCode, expiresAt) = await _otpService.GenerateOtpAsync(request.SourceAccountId);

        // Store pending transfer
        var pendingTransfer = new PendingTransfer
        {
            RequestId = request.RequestId,
            Request = request,
            OtpCode = otpCode,
            OtpExpiresAt = expiresAt,
            CreatedAt = DateTime.UtcNow
        };
        _pendingTransfers[request.RequestId] = pendingTransfer;

        // Create initial transaction record
        var transaction = new Transaction
        {
            RequestId = request.RequestId,
            SourceAccountId = request.SourceAccountId,
            BeneficiaryAccountId = request.BeneficiaryAccountId,
            Amount = request.Amount,
            Status = TransactionStatus.Pending
        };
        await _auditLogger.LogTransactionAsync(transaction);

        response.Status = "pending_otp";
        response.TransactionId = transaction.TransactionId;
        response.RequiresOtp = true;
        response.RemainingDailyLimit = remainingLimit;

        _logger.LogInformation(
            "Transfer initiated - RequestId: {RequestId}, Amount: {Amount}, " +
            "Source: {SourceAccountId}, Beneficiary: {BeneficiaryAccountId}",
            request.RequestId, request.Amount, request.SourceAccountId, request.BeneficiaryAccountId);

        return response;
    }

    /// <summary>
    /// Confirm transfer with OTP validation
    /// </summary>
    public async Task<FundTransferResponse> ConfirmTransferAsync(string requestId, string otpCode)
    {
        var response = new FundTransferResponse { RequestId = requestId };

        // Find pending transfer
        if (!_pendingTransfers.TryGetValue(requestId, out var pending))
        {
            _logger.LogWarning("Pending transfer not found: {RequestId}", requestId);
            response.Status = "failed";
            response.ErrorCode = "TRANSFER_NOT_FOUND";
            response.ErrorMessage = "Transfer request not found or already processed.";
            return response;
        }

        // Validate OTP
        var otpValid = await _otpService.ValidateOtpAsync(pending.Request.SourceAccountId, otpCode);
        if (!otpValid)
        {
            _logger.LogWarning("OTP validation failed for request: {RequestId}", requestId);
            response.Status = "failed";
            response.ErrorCode = "INVALID_OTP";
            response.ErrorMessage = "Invalid or expired OTP code.";
            return response;
        }

        // Execute transfer
        var sourceAccount = _accountStore[pending.Request.SourceAccountId];
        var beneficiaryAccount = _accountStore[pending.Request.BeneficiaryAccountId];

        sourceAccount.Balance -= pending.Request.Amount;
        beneficiaryAccount.Balance += pending.Request.Amount;

        // Update transaction
        var transactions = await _auditLogger.GetTransactionsByRequestIdAsync(requestId);
        var transaction = transactions.First();
        transaction.Status = TransactionStatus.Completed;
        transaction.CompletedAt = DateTime.UtcNow;

        await _auditLogger.LogTransactionAsync(transaction);

        _pendingTransfers.Remove(requestId);

        response.Status = "completed";
        response.TransactionId = transaction.TransactionId;

        _logger.LogInformation(
            "Transfer completed successfully - RequestId: {RequestId}, Amount: {Amount}, " +
            "Source: {SourceAccountId}, Beneficiary: {BeneficiaryAccountId}",
            requestId, pending.Request.Amount, pending.Request.SourceAccountId, pending.Request.BeneficiaryAccountId);

        return response;
    }

    /// <summary>
    /// Get the status of a transfer
    /// </summary>
    public async Task<FundTransferResponse> GetTransferStatusAsync(string requestId)
    {
        var response = new FundTransferResponse { RequestId = requestId };

        var transactions = await _auditLogger.GetTransactionsByRequestIdAsync(requestId);
        if (!transactions.Any())
        {
            response.Status = "not_found";
            response.ErrorCode = "REQUEST_NOT_FOUND";
            response.ErrorMessage = "No transaction found for this request.";
            return response;
        }

        var transaction = transactions.First();
        response.Status = transaction.Status.ToString().ToLowerInvariant();
        response.TransactionId = transaction.TransactionId;

        if (transaction.Status == TransactionStatus.Failed || transaction.Status == TransactionStatus.Rejected)
        {
            response.ErrorCode = "TRANSFER_FAILED";
            response.ErrorMessage = transaction.FailureReason;
        }

        return response;
    }

    private class PendingTransfer
    {
        public string RequestId { get; set; } = string.Empty;
        public FundTransferRequest Request { get; set; } = new();
        public string OtpCode { get; set; } = string.Empty;
        public DateTime OtpExpiresAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
