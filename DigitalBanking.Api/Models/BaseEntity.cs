namespace DigitalBanking.Api.Models;

// OOP: Abstraction
// Every table in my database needs an Id and CreatedAt date.
// Making this class 'abstract' means it's just a blueprint — other classes inherit from it
// so I don't have to copy-paste the same two lines everywhere.
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
