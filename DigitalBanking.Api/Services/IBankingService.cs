using DigitalBanking.Api.DTOs;

namespace DigitalBanking.Api.Services;

// OOP: Abstraction
// This interface is like a menu of everything my bank can do.
// The controller just orders from this menu and doesn't have to worry about SQLite details!
public interface IBankingService
{
    Task<AccountResponse> CreateAccountAsync(string accountType, CreateAccountRequest request);
    Task<List<AccountResponse>> GetAllAccountsAsync();
    Task<AccountResponse?> GetAccountByIdAsync(int id);
    Task<AccountResponse> DepositAsync(int accountId, MoneyRequest request);
    Task<AccountResponse> WithdrawAsync(int accountId, MoneyRequest request);
    Task<string> TransferAsync(TransferRequest request);
    Task<List<TransactionResponse>?> GetTransactionsAsync(int accountId);
    Task<bool> DeleteAccountAsync(int id);
}
