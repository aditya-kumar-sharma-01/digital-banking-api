# Simple Digital Banking API

Hi! I built this Digital Banking REST API to explore **backend development**, **API fundamentals** (RESTful APIs), **backend architecture**, and **how an application communicates with a database** — while applying core **OOP principles** to a real-world scenario.  
I kept the codebase simple, readable, and well-commented, with proper validation rules and safe transaction handling so every part of the flow is easy to follow and maintain.

## What It Can Do
- Create **Savings** accounts (minimum deposit & balance: `500`)
- Create **Current** accounts (overdraft limit up to `-1000`)
- **Deposit** and **Withdraw** money (checks for positive amounts and max 2 decimal places)
- **Transfer** money safely between two accounts using an atomic database transaction
- View **transaction history** (newest first)
- **Delete** an account (only when balance is `0.00`)

## OOP Concepts I Practiced
- **Encapsulation:** `Balance` uses `protected set`, so money only changes via `Deposit()` and `Withdraw()`.
- **Inheritance:** `SavingsAccount` and `CurrentAccount` extend `BankAccount` (which extends `BaseEntity`).
- **Polymorphism:** `virtual Withdraw()` behaves differently for Savings (min balance `500`) and Current (overdraft `1000`).
- **Abstraction:** `BaseEntity` abstract class and `IBankingService` interface hide repeated code and database details.

## Tech Stack
- C# & ASP.NET Core Web API
- Entity Framework Core + SQLite (`banking.db` is created automatically!)
- Scalar UI for testing endpoints
- xUnit for unit tests

## How to Run Locally
1. Clone the repo and start the API:
   ```bash
   dotnet run --project DigitalBanking.Api
   ```
2. Open Scalar in your browser:
   `http://localhost:5000/scalar/v1`
3. Run unit tests:
   ```bash
   dotnet test
   ```

## Main Endpoints
| Method | Endpoint | What It Does |
| --- | --- | --- |
| `POST` | `/api/accounts/savings` | Create a Savings account |
| `POST` | `/api/accounts/current` | Create a Current account |
| `GET` | `/api/accounts` | List all accounts |
| `GET` | `/api/accounts/{id}` | Get one account by ID |
| `POST` | `/api/accounts/{id}/deposit` | Deposit money |
| `POST` | `/api/accounts/{id}/withdraw` | Withdraw money |
| `POST` | `/api/accounts/transfer` | Transfer money between two accounts |
| `GET` | `/api/accounts/{id}/transactions` | View transaction history |
| `DELETE` | `/api/accounts/{id}` | Delete an empty account (`0.00` balance) |

## Screenshots
<!-- Press Ctrl + V here on GitHub to paste your screenshots! -->
1. DigitalBanking.Api Overview (Scalar UI)
<img width="1918" height="1016" alt="image" src="https://github.com/user-attachments/assets/5ef49153-17b2-4898-a05b-2ce475736cb0" />
