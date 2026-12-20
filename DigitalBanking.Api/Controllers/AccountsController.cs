using DigitalBanking.Api.DTOs;
using DigitalBanking.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DigitalBanking.Api.Controllers;

// Think of the controller as the friendly front desk of my bank.
// It receives HTTP requests (GET, POST, DELETE), calls BankingService, and sends back status codes.
[ApiController]
[Route("api/accounts")]
public class AccountsController : ControllerBase
{
    private readonly IBankingService _service;

    // Dependency Injection: ASP.NET Core hands me the BankingService automatically.
    public AccountsController(IBankingService service)
    {
        _service = service;
    }

    // POST /api/accounts/savings — open a new Savings account
    [HttpPost("savings")]
    public async Task<IActionResult> CreateSavingsAccount(CreateAccountRequest request)
    {
        try
        {
            var account = await _service.CreateAccountAsync("Savings", request);
            return CreatedAtAction(nameof(GetById), new { id = account.Id }, account); // 201 Created
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return BadRequest(new { message = ex.Message }); // 400 Bad Request
        }
    }

    // POST /api/accounts/current — open a new Current account
    [HttpPost("current")]
    public async Task<IActionResult> CreateCurrentAccount(CreateAccountRequest request)
    {
        try
        {
            var account = await _service.CreateAccountAsync("Current", request);
            return CreatedAtAction(nameof(GetById), new { id = account.Id }, account); // 201 Created
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return BadRequest(new { message = ex.Message }); // 400 Bad Request
        }
    }

    // GET /api/accounts — list every bank account
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _service.GetAllAccountsAsync()); // 200 OK
    }

    // GET /api/accounts/1 — look up one account by its ID
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var account = await _service.GetAccountByIdAsync(id);
        return account == null ? NotFound(new { message = "Account not found." }) : Ok(account);
    }

    // POST /api/accounts/1/deposit — add money
    [HttpPost("{id:int}/deposit")]
    public async Task<IActionResult> Deposit(int id, MoneyRequest request)
    {
        return await RunSafe(() => _service.DepositAsync(id, request));
    }

    // POST /api/accounts/1/withdraw — take money out (Savings/Current rules apply!)
    [HttpPost("{id:int}/withdraw")]
    public async Task<IActionResult> Withdraw(int id, MoneyRequest request)
    {
        return await RunSafe(() => _service.WithdrawAsync(id, request));
    }

    // POST /api/accounts/transfer — move money safely between two accounts
    [HttpPost("transfer")]
    public async Task<IActionResult> Transfer(TransferRequest request)
    {
        try
        {
            var message = await _service.TransferAsync(request);
            return Ok(new { message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message }); // 404 Not Found
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return BadRequest(new { message = ex.Message }); // 400 Bad Request
        }
    }

    // GET /api/accounts/1/transactions — see the account's history
    [HttpGet("{id:int}/transactions")]
    public async Task<IActionResult> GetTransactions(int id)
    {
        var history = await _service.GetTransactionsAsync(id);
        return history == null ? NotFound(new { message = "Account not found." }) : Ok(history);
    }

    // DELETE /api/accounts/2 — close an empty account (balance must be 0.00)
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var deleted = await _service.DeleteAccountAsync(id);
            return deleted ? NoContent() : NotFound(new { message = "Account not found." }); // 204 No Content
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // Little helper so I don't have to copy-paste the same try/catch twice.
    private async Task<IActionResult> RunSafe<T>(Func<Task<T>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
