using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Models;

namespace InventoryManagementSystem.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Inventory> Inventories => Set<Inventory>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<CustomField> CustomFields => Set<CustomField>();
    public DbSet<CustomIdElement> CustomIdElements => Set<CustomIdElement>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<InventoryTag> InventoryTags => Set<InventoryTag>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Like> Likes => Set<Like>();
    public DbSet<InventoryAccess> InventoryAccesses => Set<InventoryAccess>();
    public DbSet<ItemFieldValue> ItemFieldValues => Set<ItemFieldValue>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // InventoryTag composite key
        builder.Entity<InventoryTag>()
            .HasKey(it => new { it.InventoryId, it.TagId });

        builder.Entity<InventoryTag>()
            .HasOne(it => it.Inventory)
            .WithMany(i => i.InventoryTags)
            .HasForeignKey(it => it.InventoryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<InventoryTag>()
            .HasOne(it => it.Tag)
            .WithMany(t => t.InventoryTags)
            .HasForeignKey(it => it.TagId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique tag name
        builder.Entity<Tag>()
            .HasIndex(t => t.Name)
            .IsUnique();

        // Inventory -> Creator
        builder.Entity<Inventory>()
            .HasOne(i => i.Creator)
            .WithMany(u => u.OwnedInventories)
            .HasForeignKey(i => i.CreatorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Composite unique index for custom ID within inventory
        builder.Entity<InventoryItem>()
            .HasIndex(ii => new { ii.InventoryId, ii.CustomId })
            .IsUnique();

        builder.Entity<InventoryItem>()
            .HasOne(ii => ii.Inventory)
            .WithMany(i => i.Items)
            .HasForeignKey(ii => ii.InventoryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<InventoryItem>()
            .HasOne(ii => ii.CreatedBy)
            .WithMany()
            .HasForeignKey(ii => ii.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        // Like - unique constraint (one like per user per item)
        builder.Entity<Like>()
            .HasIndex(l => new { l.ItemId, l.UserId })
            .IsUnique();

        builder.Entity<Like>()
            .HasOne(l => l.Item)
            .WithMany(i => i.Likes)
            .HasForeignKey(l => l.ItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Like>()
            .HasOne(l => l.User)
            .WithMany(u => u.Likes)
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Comment
        builder.Entity<Comment>()
            .HasOne(c => c.Inventory)
            .WithMany(i => i.Comments)
            .HasForeignKey(c => c.InventoryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Comment>()
            .HasOne(c => c.Author)
            .WithMany(u => u.Comments)
            .HasForeignKey(c => c.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        // InventoryAccess
        builder.Entity<InventoryAccess>()
            .HasIndex(ia => new { ia.InventoryId, ia.UserId })
            .IsUnique();

        builder.Entity<InventoryAccess>()
            .HasOne(ia => ia.Inventory)
            .WithMany(i => i.AccessEntries)
            .HasForeignKey(ia => ia.InventoryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<InventoryAccess>()
            .HasOne(ia => ia.User)
            .WithMany(u => u.AccessEntries)
            .HasForeignKey(ia => ia.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // CustomField
        builder.Entity<CustomField>()
            .HasOne(cf => cf.Inventory)
            .WithMany(i => i.CustomFields)
            .HasForeignKey(cf => cf.InventoryId)
            .OnDelete(DeleteBehavior.Cascade);

        // CustomIdElement
        builder.Entity<CustomIdElement>()
            .HasOne(cie => cie.Inventory)
            .WithMany(i => i.CustomIdElements)
            .HasForeignKey(cie => cie.InventoryId)
            .OnDelete(DeleteBehavior.Cascade);

        // ItemFieldValue
        builder.Entity<ItemFieldValue>()
            .HasOne(ifv => ifv.Item)
            .WithMany(i => i.FieldValues)
            .HasForeignKey(ifv => ifv.ItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ItemFieldValue>()
            .HasOne(ifv => ifv.CustomField)
            .WithMany(cf => cf.FieldValues)
            .HasForeignKey(ifv => ifv.CustomFieldId)
            .OnDelete(DeleteBehavior.Restrict);

        // Concurrency tokens
        builder.Entity<Inventory>()
            .Property(i => i.Version)
            .IsConcurrencyToken();

        builder.Entity<InventoryItem>()
            .Property(i => i.Version)
            .IsConcurrencyToken();
    }
}
