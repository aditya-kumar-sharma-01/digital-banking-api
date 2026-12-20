using DigitalBanking.Api.Data;
using DigitalBanking.Api.DTOs;
using DigitalBanking.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DigitalBanking.Tests;

// My mini safety net! Each test follows the easy AAA pattern:
//   Arrange -> set up fake data
//   Act     -> run the method I want to check
//   Assert  -> check that the answer is what I expected
public class BankingTests
{
    // Gives every test its own fresh SQLite database in RAM (super fast and leaves no files behind!).
    private static (SqliteConnection Connection, BankingDbContext Db, BankingService Service) CreateSetup()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new BankingDbContext(options);
        db.Database.EnsureCreated();

        return (connection, db, new BankingService(db));
    }

    [Fact]
    public async Task CreateSavingsAccount_BelowMinimumDeposit_ThrowsError()
    {
        // Arrange
        var (conn, db, service) = CreateSetup();
        using var _ = conn;
        using var __ = db;

        // Act & Assert — 100 is too low; Savings needs at least 500 to open.
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAccountAsync("Savings", new CreateAccountRequest { OwnerName = "Aarav", InitialDeposit = 100 }));
    }

    [Fact]
    public async Task Deposit_ValidAmount_IncreasesBalance()
    {
        // Arrange
        var (conn, db, service) = CreateSetup();
        using var _ = conn;
        using var __ = db;
        var acc = await service.CreateAccountAsync("Savings", new CreateAccountRequest { OwnerName = "Aarav", InitialDeposit = 1000 });

        // Act
        var updated = await service.DepositAsync(acc.Id, new MoneyRequest { Amount = 500.25m });

        // Assert
        Assert.Equal(1500.25m, updated.Balance);
    }

    [Fact]
    public async Task Deposit_MoreThanTwoDecimals_ThrowsError()
    {
        // Arrange
        var (conn, db, service) = CreateSetup();
        using var _ = conn;
        using var __ = db;
        var acc = await service.CreateAccountAsync("Savings", new CreateAccountRequest { OwnerName = "Aarav", InitialDeposit = 1000 });

        // Act & Assert — real money shouldn't have 3 decimal places like 10.123!
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.DepositAsync(acc.Id, new MoneyRequest { Amount = 10.123m }));
    }

    [Fact]
    public async Task SavingsAccount_WithdrawBelowMinimumBalance_ThrowsError()
    {
        // Arrange (Savings rule: keep at least 500)
        var (conn, db, service) = CreateSetup();
        using var _ = conn;
        using var __ = db;
        var acc = await service.CreateAccountAsync("Savings", new CreateAccountRequest { OwnerName = "Priya", InitialDeposit = 1000 });

        // Act & Assert — taking out 600 leaves 400, which breaks the minimum balance rule!
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.WithdrawAsync(acc.Id, new MoneyRequest { Amount = 600 }));
    }

    [Fact]
    public async Task CurrentAccount_WithdrawWithOverdraft_Succeeds()
    {
        // Arrange (Current rule: overdraft allowed down to -1000)
        var (conn, db, service) = CreateSetup();
        using var _ = conn;
        using var __ = db;
        var acc = await service.CreateAccountAsync("Current", new CreateAccountRequest { OwnerName = "Rohan", InitialDeposit = 500 });

        // Act — balance goes to -700, which is totally fine for a Current account!
        var updated = await service.WithdrawAsync(acc.Id, new MoneyRequest { Amount = 1200 });

        // Assert
        Assert.Equal(-700m, updated.Balance);
    }

    [Fact]
    public async Task Transfer_ValidAccounts_MovesMoneyAndLogsBothTransactions()
    {
        // Arrange
        var (conn, db, service) = CreateSetup();
        using var _ = conn;
        using var __ = db;
        var from = await service.CreateAccountAsync("Savings", new CreateAccountRequest { OwnerName = "Aarav", InitialDeposit = 2000 });
        var to = await service.CreateAccountAsync("Current", new CreateAccountRequest { OwnerName = "Neha", InitialDeposit = 100 });

        // Act
        await service.TransferAsync(new TransferRequest
        {
            FromAccountId = from.Id,
            ToAccountId = to.Id,
            Amount = 500
        });

        // Assert — both balances updated and both sides got a receipt!
        Assert.Equal(1500m, (await service.GetAccountByIdAsync(from.Id))!.Balance);
        Assert.Equal(600m, (await service.GetAccountByIdAsync(to.Id))!.Balance);

        var fromHistory = await service.GetTransactionsAsync(from.Id);
        var toHistory = await service.GetTransactionsAsync(to.Id);
        Assert.Contains(fromHistory!, t => t.Type == "TransferOut");
        Assert.Contains(toHistory!, t => t.Type == "TransferIn");
    }

    [Fact]
    public async Task Transfer_SameAccount_ThrowsError()
    {
        // Arrange
        var (conn, db, service) = CreateSetup();
        using var _ = conn;
        using var __ = db;
        var acc = await service.CreateAccountAsync("Savings", new CreateAccountRequest { OwnerName = "Karan", InitialDeposit = 1000 });

        // Act & Assert — sending money to yourself makes no sense!
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.TransferAsync(new TransferRequest
            {
                FromAccountId = acc.Id,
                ToAccountId = acc.Id,
                Amount = 100
            }));
    }

    [Fact]
    public async Task DeleteAccount_NonZeroBalance_ThrowsError()
    {
        // Arrange
        var (conn, db, service) = CreateSetup();
        using var _ = conn;
        using var __ = db;
        var acc = await service.CreateAccountAsync("Current", new CreateAccountRequest { OwnerName = "Test", InitialDeposit = 250 });

        // Act & Assert — don't delete an account that still has money in it!
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.DeleteAccountAsync(acc.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public async Task Deposit_ZeroOrNegativeAmount_ThrowsError(decimal invalidAmount)
    {
        // Arrange
        var (conn, db, service) = CreateSetup();
        using var _ = conn;
        using var __ = db;
        var acc = await service.CreateAccountAsync("Savings", new CreateAccountRequest { OwnerName = "Test", InitialDeposit = 1000 });

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.DepositAsync(acc.Id, new MoneyRequest { Amount = invalidAmount }));
    }
}
