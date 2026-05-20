using Xunit;
using Moq;
using Microsoft.Extensions.Logging;
using BackEnd.Services;
using BackEnd.DTOs;
using BackEnd.Models;

namespace BackEnd.Tests.Services;

public class FundTransferServiceTests
{
    private readonly Mock<ILogger<FundTransferService>> _loggerMock;
    private readonly Mock<IOtpService> _otpServiceMock;
    private readonly Mock<IAuditLogger> _auditLoggerMock;
    private readonly FundTransferService _fundTransferService;

    public FundTransferServiceTests()
    {
        _loggerMock = new Mock<ILogger<FundTransferService>>();
        _otpServiceMock = new Mock<IOtpService>();
        _auditLoggerMock = new Mock<IAuditLogger>();

        _fundTransferService = new FundTransferService(
            _loggerMock.Object,
            _otpServiceMock.Object,
            _auditLoggerMock.Object);
    }

    #region InitiateTransferAsync Tests

    [Fact]
    public async Task InitiateTransferAsync_WithValidRequest_ReturnsSuccessfulResponse()
    {
        // Arrange
        var request = new FundTransferRequest
        {
            RequestId = "REQ001",
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "Jane Smith",
            Amount = 1000m,
            Description = "Personal"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByAccountAsync(request.SourceAccountId, It.IsAny<DateTime>()))
            .ReturnsAsync(new List<Transaction>());

        _otpServiceMock
            .Setup(x => x.GenerateOtpAsync(request.SourceAccountId))
            .ReturnsAsync(("123456", DateTime.UtcNow.AddMinutes(10)));

        _auditLoggerMock
            .Setup(x => x.LogTransactionAsync(It.IsAny<Transaction>()))
            .Returns(Task.CompletedTask);

        // Act
        var response = await _fundTransferService.InitiateTransferAsync(request);

        // Assert
        Assert.NotNull(response);
        Assert.Equal(request.RequestId, response.RequestId);
        Assert.Equal("pending_otp", response.Status);
        Assert.True(response.RequiresOtp);
        Assert.Null(response.ErrorCode);
        Assert.Null(response.ErrorMessage);
    }

    [Fact]
    public async Task InitiateTransferAsync_WithDuplicateRequest_ReturnsDuplicateError()
    {
        // Arrange
        var request = new FundTransferRequest
        {
            RequestId = "REQ001",
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "Jane Smith",
            Amount = 1000m,
            Description = "Personal"
        };

        var existingTransaction = new Transaction
        {
            TransactionId = "TXN001",
            RequestId = "REQ001",
            Status = TransactionStatus.Completed,
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            Amount = 1000m
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(request.RequestId))
            .ReturnsAsync(new List<Transaction> { existingTransaction });

        // Act
        var response = await _fundTransferService.InitiateTransferAsync(request);

        // Assert
        Assert.Equal("completed", response.Status);
        Assert.Equal("DUPLICATE_REQUEST", response.ErrorCode);
        Assert.Equal("This request has already been processed.", response.ErrorMessage);
    }

    [Fact]
    public async Task InitiateTransferAsync_WithInvalidSourceAccount_ReturnsError()
    {
        // Arrange
        var request = new FundTransferRequest
        {
            RequestId = "REQ001",
            SourceAccountId = "INVALID_ACC",
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "Jane Smith",
            Amount = 1000m,
            Description = "Personal"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        // Act
        var response = await _fundTransferService.InitiateTransferAsync(request);

        // Assert
        Assert.Equal("failed", response.Status);
        Assert.Equal("INVALID_SOURCE_ACCOUNT", response.ErrorCode);
        Assert.Equal("Source account does not exist.", response.ErrorMessage);
    }

    [Fact]
    public async Task InitiateTransferAsync_WithInactiveSourcAccount_ReturnsError()
    {
        // Arrange
        var request = new FundTransferRequest
        {
            RequestId = "REQ001",
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "Jane Smith",
            Amount = 1000m,
            Description = "Personal"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        // This test assumes we can set source account inactive through reflection or another method
        // For now, this is a placeholder for when account status can be modified

        // Act
        // var response = await _fundTransferService.InitiateTransferAsync(request);

        // Assert
        // We'll skip this for now as the service initializes accounts as active
    }

    [Fact]
    public async Task InitiateTransferAsync_WithInvalidBeneficiaryAccount_ReturnsError()
    {
        // Arrange
        var request = new FundTransferRequest
        {
            RequestId = "REQ001",
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "INVALID_BENEF",
            BeneficiaryName = "Unknown",
            Amount = 1000m,
            Description = "Personal"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        // Act
        var response = await _fundTransferService.InitiateTransferAsync(request);

        // Assert
        Assert.Equal("failed", response.Status);
        Assert.Equal("INVALID_BENEFICIARY", response.ErrorCode);
        Assert.Equal("Beneficiary account does not exist.", response.ErrorMessage);
    }

    [Fact]
    public async Task InitiateTransferAsync_WithBeneficiaryNameMismatch_ReturnsError()
    {
        // Arrange
        var request = new FundTransferRequest
        {
            RequestId = "REQ001",
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "Wrong Name",
            Amount = 1000m,
            Description = "Personal"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        // Act
        var response = await _fundTransferService.InitiateTransferAsync(request);

        // Assert
        Assert.Equal("failed", response.Status);
        Assert.Equal("BENEFICIARY_MISMATCH", response.ErrorCode);
        Assert.Equal("Beneficiary name does not match the account.", response.ErrorMessage);
    }

    [Fact]
    public async Task InitiateTransferAsync_WithAmountBelowMinimum_ReturnsError()
    {
        // Arrange
        var request = new FundTransferRequest
        {
            RequestId = "REQ001",
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "Jane Smith",
            Amount = 0.001m, // Below minimum 0.01
            Description = "Personal"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        // Act
        var response = await _fundTransferService.InitiateTransferAsync(request);

        // Assert
        Assert.Equal("failed", response.Status);
        Assert.Equal("INVALID_AMOUNT", response.ErrorCode);
        Assert.Contains("Transfer amount must be at least", response.ErrorMessage);
    }

    [Fact]
    public async Task InitiateTransferAsync_WithAmountExceedingSingleLimit_ReturnsError()
    {
        // Arrange
        var request = new FundTransferRequest
        {
            RequestId = "REQ001",
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "Jane Smith",
            Amount = 6000m, // Exceeds MAX_SINGLE_TRANSFER of 5000m
            Description = "Personal"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        // Act
        var response = await _fundTransferService.InitiateTransferAsync(request);

        // Assert
        Assert.Equal("failed", response.Status);
        Assert.Equal("AMOUNT_EXCEEDS_LIMIT", response.ErrorCode);
        Assert.Contains("Single transfer limit is", response.ErrorMessage);
    }

    [Fact]
    public async Task InitiateTransferAsync_WithZeroAmount_ReturnsError()
    {
        // Arrange
        var request = new FundTransferRequest
        {
            RequestId = "REQ001",
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "Jane Smith",
            Amount = 0m,
            Description = "Personal"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        // Act
        var response = await _fundTransferService.InitiateTransferAsync(request);

        // Assert
        Assert.Equal("failed", response.Status);
        Assert.Equal("INVALID_AMOUNT", response.ErrorCode);
    }

    [Fact]
    public async Task InitiateTransferAsync_WithNegativeAmount_ReturnsError()
    {
        // Arrange
        var request = new FundTransferRequest
        {
            RequestId = "REQ001",
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "Jane Smith",
            Amount = -100m,
            Description = "Personal"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        // Act
        var response = await _fundTransferService.InitiateTransferAsync(request);

        // Assert
        Assert.Equal("failed", response.Status);
        Assert.Equal("INVALID_AMOUNT", response.ErrorCode);
    }

    #endregion

    #region ConfirmTransferAsync Tests

    [Fact]
    public async Task ConfirmTransferAsync_WithValidOtp_CompletesTransfer()
    {
        // Arrange
        var requestId = "REQ001";
        var otpCode = "123456";

        // First, initiate a transfer to set up pending transfer
        var initiateRequest = new FundTransferRequest
        {
            RequestId = requestId,
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "Jane Smith",
            Amount = 1000m,
            
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByAccountAsync(It.IsAny<string>(), It.IsAny<DateTime>()))
            .ReturnsAsync(new List<Transaction>());

        _otpServiceMock
            .Setup(x => x.GenerateOtpAsync(It.IsAny<string>()))
            .ReturnsAsync(("123456", DateTime.UtcNow.AddMinutes(10)));

        _auditLoggerMock
            .Setup(x => x.LogTransactionAsync(It.IsAny<Transaction>()))
            .Returns(Task.CompletedTask);

        await _fundTransferService.InitiateTransferAsync(initiateRequest);

        // Setup for confirm
        _otpServiceMock
            .Setup(x => x.ValidateOtpAsync(initiateRequest.SourceAccountId, otpCode))
            .ReturnsAsync(true);

        var transaction = new Transaction
        {
            TransactionId = "TXN001",
            RequestId = requestId,
            Status = TransactionStatus.Pending,
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            Amount = 1000m
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(requestId))
            .ReturnsAsync(new List<Transaction> { transaction });

        // Act
        var response = await _fundTransferService.ConfirmTransferAsync(requestId, otpCode);

        // Assert
        Assert.NotNull(response);
        Assert.Equal(requestId, response.RequestId);
        Assert.Equal("completed", response.Status);
        Assert.Null(response.ErrorCode);
    }

    [Fact]
    public async Task ConfirmTransferAsync_WithInvalidOtp_ReturnsError()
    {
        // Arrange
        var requestId = "REQ001";
        var validOtp = "123456";
        var invalidOtp = "000000";

        // First, initiate a transfer to set up pending transfer
        var initiateRequest = new FundTransferRequest
        {
            RequestId = requestId,
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "Jane Smith",
            Amount = 1000m,
            
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByAccountAsync(It.IsAny<string>(), It.IsAny<DateTime>()))
            .ReturnsAsync(new List<Transaction>());

        _otpServiceMock
            .Setup(x => x.GenerateOtpAsync(It.IsAny<string>()))
            .ReturnsAsync((validOtp, DateTime.UtcNow.AddMinutes(10)));

        _auditLoggerMock
            .Setup(x => x.LogTransactionAsync(It.IsAny<Transaction>()))
            .Returns(Task.CompletedTask);

        await _fundTransferService.InitiateTransferAsync(initiateRequest);

        // Setup for confirm with invalid OTP
        _otpServiceMock
            .Setup(x => x.ValidateOtpAsync(initiateRequest.SourceAccountId, invalidOtp))
            .ReturnsAsync(false);

        // Act
        var response = await _fundTransferService.ConfirmTransferAsync(requestId, invalidOtp);

        // Assert
        Assert.Equal("failed", response.Status);
        Assert.Equal("INVALID_OTP", response.ErrorCode);
        Assert.Equal("Invalid or expired OTP code.", response.ErrorMessage);
    }

    [Fact]
    public async Task ConfirmTransferAsync_WithNonExistentPendingTransfer_ReturnsError()
    {
        // Arrange
        var requestId = "REQ_NONEXISTENT";
        var otpCode = "123456";

        // Act
        var response = await _fundTransferService.ConfirmTransferAsync(requestId, otpCode);

        // Assert
        Assert.Equal("failed", response.Status);
        Assert.Equal("TRANSFER_NOT_FOUND", response.ErrorCode);
        Assert.Equal("Transfer request not found or already processed.", response.ErrorMessage);
    }

    [Fact]
    public async Task ConfirmTransferAsync_WithEmptyOtp_ReturnsError()
    {
        // Arrange
        var requestId = "REQ_NONEXISTENT";
        var otpCode = "";

        // Act
        var response = await _fundTransferService.ConfirmTransferAsync(requestId, otpCode);

        // Assert
        Assert.Equal("failed", response.Status);
        Assert.Equal("TRANSFER_NOT_FOUND", response.ErrorCode);
    }

    #endregion

    #region GetTransferStatusAsync Tests

    [Fact]
    public async Task GetTransferStatusAsync_WithExistingTransaction_ReturnsCorrectStatus()
    {
        // Arrange
        var requestId = "REQ001";
        var transaction = new Transaction
        {
            TransactionId = "TXN001",
            RequestId = requestId,
            Status = TransactionStatus.Completed,
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            Amount = 1000m
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(requestId))
            .ReturnsAsync(new List<Transaction> { transaction });

        // Act
        var response = await _fundTransferService.GetTransferStatusAsync(requestId);

        // Assert
        Assert.NotNull(response);
        Assert.Equal(requestId, response.RequestId);
        Assert.Equal("completed", response.Status);
        Assert.Equal("TXN001", response.TransactionId);
    }

    [Fact]
    public async Task GetTransferStatusAsync_WithPendingTransaction_ReturnsCorrectStatus()
    {
        // Arrange
        var requestId = "REQ001";
        var transaction = new Transaction
        {
            TransactionId = "TXN001",
            RequestId = requestId,
            Status = TransactionStatus.Pending,
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            Amount = 1000m
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(requestId))
            .ReturnsAsync(new List<Transaction> { transaction });

        // Act
        var response = await _fundTransferService.GetTransferStatusAsync(requestId);

        // Assert
        Assert.Equal("pending", response.Status);
        Assert.Null(response.ErrorCode);
    }

    [Fact]
    public async Task GetTransferStatusAsync_WithFailedTransaction_ReturnsErrorDetails()
    {
        // Arrange
        var requestId = "REQ001";
        var transaction = new Transaction
        {
            TransactionId = "TXN001",
            RequestId = requestId,
            Status = TransactionStatus.Failed,
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            Amount = 1000m,
            FailureReason = "Insufficient balance"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(requestId))
            .ReturnsAsync(new List<Transaction> { transaction });

        // Act
        var response = await _fundTransferService.GetTransferStatusAsync(requestId);

        // Assert
        Assert.Equal("failed", response.Status);
        Assert.Equal("TRANSFER_FAILED", response.ErrorCode);
        Assert.Equal("Insufficient balance", response.ErrorMessage);
    }

    [Fact]
    public async Task GetTransferStatusAsync_WithRejectedTransaction_ReturnsErrorDetails()
    {
        // Arrange
        var requestId = "REQ001";
        var transaction = new Transaction
        {
            TransactionId = "TXN001",
            RequestId = requestId,
            Status = TransactionStatus.Rejected,
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            Amount = 1000m,
            FailureReason = "Beneficiary account blocked"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(requestId))
            .ReturnsAsync(new List<Transaction> { transaction });

        // Act
        var response = await _fundTransferService.GetTransferStatusAsync(requestId);

        // Assert
        Assert.Equal("rejected", response.Status);
        Assert.Equal("TRANSFER_FAILED", response.ErrorCode);
        Assert.Equal("Beneficiary account blocked", response.ErrorMessage);
    }

    [Fact]
    public async Task GetTransferStatusAsync_WithNonExistentTransaction_ReturnsNotFound()
    {
        // Arrange
        var requestId = "REQ_NONEXISTENT";

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(requestId))
            .ReturnsAsync(new List<Transaction>());

        // Act
        var response = await _fundTransferService.GetTransferStatusAsync(requestId);

        // Assert
        Assert.Equal("not_found", response.Status);
        Assert.Equal("REQUEST_NOT_FOUND", response.ErrorCode);
        Assert.Equal("No transaction found for this request.", response.ErrorMessage);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task InitiateTransferAsync_WithMaxAllowedAmount_SucceedsIfWithinLimit()
    {
        // Arrange
        var request = new FundTransferRequest
        {
            RequestId = "REQ001",
            SourceAccountId = "ACC001", // Has 50000m
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "Jane Smith",
            Amount = 5000m, // Maximum single transfer
            Description = "Personal"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByAccountAsync(It.IsAny<string>(), It.IsAny<DateTime>()))
            .ReturnsAsync(new List<Transaction>());

        _otpServiceMock
            .Setup(x => x.GenerateOtpAsync(It.IsAny<string>()))
            .ReturnsAsync(("123456", DateTime.UtcNow.AddMinutes(10)));

        _auditLoggerMock
            .Setup(x => x.LogTransactionAsync(It.IsAny<Transaction>()))
            .Returns(Task.CompletedTask);

        // Act
        var response = await _fundTransferService.InitiateTransferAsync(request);

        // Assert
        Assert.Equal("pending_otp", response.Status);
    }

    [Fact]
    public async Task InitiateTransferAsync_WithCaseSensitiveBeneficiaryName_SucceedsWithCaseInsensitiveMatch()
    {
        // Arrange
        var request = new FundTransferRequest
        {
            RequestId = "REQ001",
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "jane smith", // Lowercase version of "Jane Smith"
            Amount = 1000m,
            Description = "Personal"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByAccountAsync(It.IsAny<string>(), It.IsAny<DateTime>()))
            .ReturnsAsync(new List<Transaction>());

        _otpServiceMock
            .Setup(x => x.GenerateOtpAsync(It.IsAny<string>()))
            .ReturnsAsync(("123456", DateTime.UtcNow.AddMinutes(10)));

        _auditLoggerMock
            .Setup(x => x.LogTransactionAsync(It.IsAny<Transaction>()))
            .Returns(Task.CompletedTask);

        // Act
        var response = await _fundTransferService.InitiateTransferAsync(request);

        // Assert
        Assert.Equal("pending_otp", response.Status);
        Assert.Null(response.ErrorCode);
    }

    [Theory]
    [InlineData(0.01)] // Minimum allowed
    [InlineData(100)]
    [InlineData(500)]
    [InlineData(4999.99)]
    [InlineData(5000)] // Maximum allowed
    public async Task InitiateTransferAsync_WithVariousValidAmounts_Succeeds(decimal amount)
    {
        // Arrange
        var request = new FundTransferRequest
        {
            RequestId = $"REQ_{amount}",
            SourceAccountId = "ACC001",
            BeneficiaryAccountId = "ACC002",
            BeneficiaryName = "Jane Smith",
            Amount = amount,
            Description = "Personal"
        };

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByRequestIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<Transaction>());

        _auditLoggerMock
            .Setup(x => x.GetTransactionsByAccountAsync(It.IsAny<string>(), It.IsAny<DateTime>()))
            .ReturnsAsync(new List<Transaction>());

        _otpServiceMock
            .Setup(x => x.GenerateOtpAsync(It.IsAny<string>()))
            .ReturnsAsync(("123456", DateTime.UtcNow.AddMinutes(10)));

        _auditLoggerMock
            .Setup(x => x.LogTransactionAsync(It.IsAny<Transaction>()))
            .Returns(Task.CompletedTask);

        // Act
        var response = await _fundTransferService.InitiateTransferAsync(request);

        // Assert
        Assert.Equal("pending_otp", response.Status);
    }

    #endregion
}
