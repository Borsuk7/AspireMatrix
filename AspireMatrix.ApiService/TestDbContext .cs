using Microsoft.EntityFrameworkCore;

namespace AspireMatrix.ApiService;

public class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options)
{
    public required DbSet<Test> Tests { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Test>()
            .Property(t => t.Name)
            .HasMaxLength(10);
    }
}

public class Test
{
    public Guid Id { get; init; }

    public required string Name { get; init; }
}
