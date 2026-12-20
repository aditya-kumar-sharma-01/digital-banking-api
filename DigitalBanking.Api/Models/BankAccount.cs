namespace DigitalBanking.Api.Models;

// This is the parent class for all bank accounts.
// Three OOP ideas live right here:
//   - Inheritance:   Reuses Id and CreatedAt from BaseEntity.
//   - Encapsulation: 'protected set' locks Balance so nobody can cheat with account.Balance = 999999.
//   - Polymorphism:  'virtual' lets SavingsAccount and CurrentAccount write their own Withdraw rule.
public class BankAccount : BaseEntity
{
    public string OwnerName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountType { get; protected set; } = "Bank";

    // Money can only change through Deposit() or Withdraw() — keeps my math safe!
    public decimal Balance { get; protected set; }

    // One bank account can have lots of transactions (1-to-many).
    public List<Transaction> Transactions { get; set; } = new();

    // Putting money in works the same way for every account type.
    public void Deposit(decimal amount)
    {
        ValidateAmount(amount, "Deposit");
        Balance += amount;
    }

    // Default rule for taking money out (child classes override this with their own rules).
    public virtual void Withdraw(decimal amount)
    {
        ValidateAmount(amount, "Withdraw");

        if (amount > Balance)
            throw new InvalidOperationException("Insufficient balance.");

        Balance -= amount;
    }

    // Quick helper so I don't repeat the same "no zero, no weird decimals" check everywhere.
    protected static void ValidateAmount(decimal amount, string action)
    {
        if (amount <= 0)
            throw new ArgumentException($"{action} amount must be greater than 0.");

        if (amount != decimal.Round(amount, 2))
            throw new ArgumentException($"{action} amount can have at most 2 decimal places.");
    }
}
