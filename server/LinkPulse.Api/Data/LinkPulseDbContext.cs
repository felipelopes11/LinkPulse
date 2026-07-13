using LinkPulse.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LinkPulse.Api.Data;

public class LinkPulseDbContext : DbContext
{
    public LinkPulseDbContext(DbContextOptions<LinkPulseDbContext> options) : base(options)
    {
    }

    public DbSet<ShortLink> ShortLinks => Set<ShortLink>();

    public DbSet<ClickEvent> ClickEvents => Set<ClickEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ShortLink>(entity =>
        {
            entity.HasIndex(l => l.Code).IsUnique();
            entity.Property(l => l.Code).HasMaxLength(16).IsRequired();
            entity.Property(l => l.OriginalUrl).IsRequired();
        });

        modelBuilder.Entity<ClickEvent>(entity =>
        {
            entity.HasOne(c => c.ShortLink)
                  .WithMany(l => l.Clicks)
                  .HasForeignKey(c => c.ShortLinkId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        base.OnModelCreating(modelBuilder);
    }
}
