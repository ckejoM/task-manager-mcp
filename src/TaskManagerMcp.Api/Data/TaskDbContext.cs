using Microsoft.EntityFrameworkCore;
using TaskManagerMcp.Contracts;

namespace TaskManagerMcp.Api.Data;

public class TaskDbContext(DbContextOptions<TaskDbContext> options) : DbContext(options)
{
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.Property(p => p.Title)
            .HasMaxLength(TaskConstants.MaxTitleLength);

            entity.Property(p => p.Priority)
            .HasConversion<string>();
        });
    }
}