using System.ComponentModel.DataAnnotations;

namespace DigitalBanking.Api.DTOs;

// DTOs = Data Transfer Objects.
// Think of them like neat order slips for what the user sends IN (Request)
// and what my API sends BACK as JSON (Response).

// --- Requests (data coming IN) ---

public class CreateAccountRequest
{
    [Required(ErrorMessage = "Owner name is required.")]
    [StringLength(100, MinimumLength = 2)]
    public string OwnerName { get; set; } = string.Empty;

    [Range(0, 100000000, ErrorMessage = "Initial deposit cannot be negative.")]
    public decimal InitialDeposit { get; set; }
}

public class MoneyRequest
{
    [Range(0.01, 100000000, ErrorMessage = "Amount must be greater than 0.")]
    public decimal Amount { get; set; }

    [StringLength(200)]
    public string? Description { get; set; }
}

public class TransferRequest
{
    [Required]
    public int FromAccountId { get; set; }

    [Required]
    public int ToAccountId { get; set; }

    [Range(0.01, 100000000, ErrorMessage = "Amount must be greater than 0.")]
    public decimal Amount { get; set; }

    [StringLength(200)]
    public string? Description { get; set; }
}

// --- Responses (clean JSON going OUT) ---

public class AccountResponse
{
    public int Id { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountType { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class TransactionResponse
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
