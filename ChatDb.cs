using Microsoft.EntityFrameworkCore;

// One row in the database: a question, its answer, and when it was asked.
public class SavedQuestion
{
    public int Id { get; set; } // The database fills this in: 1, 2, 3...
    public Guid ConversationId { get; set; }
    public required string Question { get; set; }
    public required string Answer { get; set; }
    public DateTime AskedAtUtc { get; set; }
}

// Our link to the database. Each DbSet is one table.
public class ChatDb(DbContextOptions<ChatDb> options) : DbContext(options)
{
    public DbSet<SavedQuestion> SavedQuestions => Set<SavedQuestion>();
}
