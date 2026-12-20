using DigitalBanking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DigitalBanking.Api.Data;

// This is my bridge to the SQLite database file (banking.db).
// Each DbSet below becomes a table automatically!
public class BankingDbContext : DbContext
{
    public BankingDbContext(DbContextOptions<BankingDbContext> options) : base(options)
    {
    }

    public DbSet<BankAccount> Accounts => Set<BankAccount>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Cool EF Core trick (Table-Per-Hierarchy):
        // Both SavingsAccount and CurrentAccount live together in one "Accounts" table,
        // and the AccountType column remembers which class each row actually is!
        modelBuilder.Entity<BankAccount>()
            .HasDiscriminator(a => a.AccountType)
            .HasValue<SavingsAccount>("Savings")
            .HasValue<CurrentAccount>("Current");

        // No two accounts should ever share the same AccountNumber.
        modelBuilder.Entity<BankAccount>()
            .HasIndex(a => a.AccountNumber)
            .IsUnique();

        // One account owns many transactions. If an account is deleted, its receipts go with it.
        modelBuilder.Entity<Transaction>()
            .HasOne(t => t.BankAccount)
            .WithMany(a => a.Transactions)
            .HasForeignKey(t => t.BankAccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
