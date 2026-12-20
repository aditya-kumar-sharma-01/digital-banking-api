namespace DigitalBanking.Api.Models;

// OOP: Inheritance + Polymorphism
// A SavingsAccount is a BankAccount, just a bit more strict about saving!
// Rule: Always keep at least 500 inside the account.
public class SavingsAccount : BankAccount
{
    public const decimal MinimumBalance = 500m;

    public SavingsAccount()
    {
        AccountType = "Savings";
    }

    // Same method name as BankAccount, different behavior! (Polymorphism)
    public override void Withdraw(decimal amount)
    {
        ValidateAmount(amount, "Withdraw");

        if (Balance - amount < MinimumBalance)
            throw new InvalidOperationException($"Savings account must keep a minimum balance of {MinimumBalance}.");

        Balance -= amount;
    }
}
