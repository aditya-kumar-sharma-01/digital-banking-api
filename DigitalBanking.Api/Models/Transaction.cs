namespace DigitalBanking.Api.Models;

// Like a tiny receipt saved every time money moves in or out of an account.
public class Transaction : BaseEntity
{
    // Connects this receipt back to the BankAccount it belongs to (Foreign Key).
    public int BankAccountId { get; set; }
    public BankAccount BankAccount { get; set; } = null!;

    // Can be: "Deposit", "Withdraw", "TransferIn", or "TransferOut".
    public string Type { get; set; } = string.Empty;

    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; } // Handy snapshot of the balance right after!
    public string Description { get; set; } = string.Empty;
}
