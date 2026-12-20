using System.Security.Cryptography;
using DigitalBanking.Api.Data;
using DigitalBanking.Api.DTOs;
using DigitalBanking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DigitalBanking.Api.Services;

// This is the kitchen where all the real banking work happens!
public class BankingService : IBankingService
{
    private readonly BankingDbContext _db;

    public BankingService(BankingDbContext db)
    {
        _db = db;
    }

    public async Task<AccountResponse> CreateAccountAsync(string accountType, CreateAccountRequest request)
    {
        // Trim extra spaces so "   " doesn't sneak through as a valid name.
        var ownerName = request.OwnerName.Trim();
        if (ownerName.Length < 2)
            throw new ArgumentException("Owner name must be at least 2 characters.");

        if (request.InitialDeposit < 0)
            throw new ArgumentException("Initial deposit cannot be negative.");

        if (request.InitialDeposit != decimal.Round(request.InitialDeposit, 2))
            throw new ArgumentException("Initial deposit can have at most 2 decimal places.");

        // Pick the right child class based on what the user asked for (Inheritance!).
        BankAccount account = accountType.Equals("Current", StringComparison.OrdinalIgnoreCase)
            ? new CurrentAccount()
            : new SavingsAccount();

        // Savings accounts need at least 500 to start, matching their minimum balance rule.
        if (account is SavingsAccount && request.InitialDeposit < SavingsAccount.MinimumBalance)
            throw new InvalidOperationException($"Savings account requires an initial deposit of at least {SavingsAccount.MinimumBalance}.");

        account.OwnerName = ownerName;
        account.AccountNumber = await GenerateUniqueAccountNumberAsync();

        if (request.InitialDeposit > 0)
        {
            account.Deposit(request.InitialDeposit);
            account.Transactions.Add(new Transaction
            {
                Type = "Deposit",
                Amount = request.InitialDeposit,
                BalanceAfter = account.Balance,
                Description = "Initial deposit"
            });
        }

        _db.Accounts.Add(account);
        await _db.SaveChangesAsync();

        return ToAccountResponse(account);
    }

    public async Task<List<AccountResponse>> GetAllAccountsAsync()
    {
        var accounts = await _db.Accounts.OrderBy(a => a.Id).ToListAsync();
        return accounts.Select(ToAccountResponse).ToList();
    }

    public async Task<AccountResponse?> GetAccountByIdAsync(int id)
    {
        var account = await _db.Accounts.FindAsync(id);
        return account == null ? null : ToAccountResponse(account);
    }

    public async Task<AccountResponse> DepositAsync(int accountId, MoneyRequest request)
    {
        var account = await _db.Accounts.FindAsync(accountId)
            ?? throw new KeyNotFoundException("Account not found.");

        // Always update money through Deposit() — never touch Balance directly!
        account.Deposit(request.Amount);

        var description = string.IsNullOrWhiteSpace(request.Description)
            ? "Cash deposit"
            : request.Description.Trim();

        // Save a little receipt so it shows up in transaction history.
        _db.Transactions.Add(new Transaction
        {
            BankAccountId = account.Id,
            Type = "Deposit",
            Amount = request.Amount,
            BalanceAfter = account.Balance,
            Description = description
        });

        await _db.SaveChangesAsync();
        return ToAccountResponse(account);
    }

    public async Task<AccountResponse> WithdrawAsync(int accountId, MoneyRequest request)
    {
        var account = await _db.Accounts.FindAsync(accountId)
            ?? throw new KeyNotFoundException("Account not found.");

        // My favorite line in the project — Polymorphism!
        // I just call Withdraw(), and C# picks the Savings rule (keep 500)
        // or the Current rule (overdraft down to -1000) all by itself!
        account.Withdraw(request.Amount);

        var description = string.IsNullOrWhiteSpace(request.Description)
            ? "Cash withdrawal"
            : request.Description.Trim();

        _db.Transactions.Add(new Transaction
        {
            BankAccountId = account.Id,
            Type = "Withdraw",
            Amount = request.Amount,
            BalanceAfter = account.Balance,
            Description = description
        });

        await _db.SaveChangesAsync();
        return ToAccountResponse(account);
    }

    public async Task<string> TransferAsync(TransferRequest request)
    {
        // Catch simple mistakes before even starting a database transaction.
        if (request.FromAccountId == request.ToAccountId)
            throw new ArgumentException("Cannot transfer to the same account.");

        if (request.Amount <= 0)
            throw new ArgumentException("Transfer amount must be greater than 0.");

        if (request.Amount != decimal.Round(request.Amount, 2))
            throw new ArgumentException("Transfer amount can have at most 2 decimal places.");

        // Start a database transaction so moving money is "all or nothing".
        await using var dbTransaction = await _db.Database.BeginTransactionAsync();

        try
        {
            var from = await _db.Accounts.FindAsync(request.FromAccountId)
                ?? throw new KeyNotFoundException("Source account not found.");

            var to = await _db.Accounts.FindAsync(request.ToAccountId)
                ?? throw new KeyNotFoundException("Destination account not found.");

            from.Withdraw(request.Amount); // Polymorphism checks the right rule!
            to.Deposit(request.Amount);

            var desc = string.IsNullOrWhiteSpace(request.Description)
                ? "Account transfer"
                : request.Description.Trim();

            // Write two receipts: one for the sender, one for the receiver.
            _db.Transactions.Add(new Transaction
            {
                BankAccountId = from.Id,
                Type = "TransferOut",
                Amount = request.Amount,
                BalanceAfter = from.Balance,
                Description = $"{desc} (to {to.AccountNumber})"
            });

            _db.Transactions.Add(new Transaction
            {
                BankAccountId = to.Id,
                Type = "TransferIn",
                Amount = request.Amount,
                BalanceAfter = to.Balance,
                Description = $"{desc} (from {from.AccountNumber})"
            });

            await _db.SaveChangesAsync();
            await dbTransaction.CommitAsync(); // Everything worked — make it permanent!

            return $"Transferred {request.Amount:0.00} from {from.AccountNumber} to {to.AccountNumber}.";
        }
        catch
        {
            // Something broke halfway — undo everything so money never vanishes into thin air!
            await dbTransaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<TransactionResponse>?> GetTransactionsAsync(int accountId)
    {
        var exists = await _db.Accounts.AnyAsync(a => a.Id == accountId);
        if (!exists) return null;

        // Newest transactions first so it reads like a real bank statement.
        return await _db.Transactions
            .Where(t => t.BankAccountId == accountId)
            .OrderByDescending(t => t.Id)
            .Select(t => new TransactionResponse
            {
                Id = t.Id,
                Type = t.Type,
                Amount = t.Amount,
                BalanceAfter = t.BalanceAfter,
                Description = t.Description,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<bool> DeleteAccountAsync(int id)
    {
        var account = await _db.Accounts.FindAsync(id);
        if (account == null) return false;

        // Safety first: don't accidentally erase an account that still has money (or debt)!
        if (account.Balance != 0)
            throw new InvalidOperationException("Only accounts with 0.00 balance can be deleted.");

        _db.Accounts.Remove(account);
        await _db.SaveChangesAsync();
        return true;
    }

    // Rolls a random 8-digit account number until it finds one nobody else has.
    private async Task<string> GenerateUniqueAccountNumberAsync()
    {
        string accountNumber;
        do
        {
            accountNumber = $"ACC{RandomNumberGenerator.GetInt32(10000000, 99999999)}";
        }
        while (await _db.Accounts.AnyAsync(a => a.AccountNumber == accountNumber));

        return accountNumber;
    }

    // Converts the database entity into a clean JSON response DTO.
    private static AccountResponse ToAccountResponse(BankAccount account) => new()
    {
        Id = account.Id,
        OwnerName = account.OwnerName,
        AccountNumber = account.AccountNumber,
        AccountType = account.AccountType,
        Balance = account.Balance,
        CreatedAt = account.CreatedAt
    };
}
