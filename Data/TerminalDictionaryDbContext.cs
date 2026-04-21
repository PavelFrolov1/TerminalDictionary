using System.Reflection;
using Microsoft.EntityFrameworkCore;
using TerminalDictionary.Entities;

namespace TerminalDictionary.Data;

public class TerminalDictionaryDbContext : DbContext
{
    public DbSet<Office> Offices { get; set; } = null!;
    public DbSet<Phone> Phones { get; set; } = null!;

    public TerminalDictionaryDbContext(DbContextOptions<TerminalDictionaryDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}
