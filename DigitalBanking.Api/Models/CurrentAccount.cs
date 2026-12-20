namespace DigitalBanking.Api.Models;

// OOP: Inheritance + Polymorphism
// A CurrentAccount is also a BankAccount, built for flexibility.
// Rule: You can borrow a little extra (overdraft) down to -1000.
public class CurrentAccount : BankAccount
{
    public const decimal OverdraftLimit = 1000m;

    public CurrentAccount()
    {
        AccountType = "Current";
    }

    // Same Withdraw() name, totally different rule from SavingsAccount!
    public override void Withdraw(decimal amount)
    {
        ValidateAmount(amount, "Withdraw");

        if (Balance - amount < -OverdraftLimit)
            throw new InvalidOperationException($"Overdraft limit of {OverdraftLimit} exceeded.");

        Balance -= amount;
    }
}
