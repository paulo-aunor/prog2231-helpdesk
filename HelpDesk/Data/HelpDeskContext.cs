using HelpDesk.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Data;

/// <summary>
/// The application's EF Core context. It also carries the ASP.NET Core Identity
/// tables, so users, roles and tickets all live in one SQLite file.
/// </summary>
public class HelpDeskContext : IdentityDbContext<IdentityUser>
{
    public HelpDeskContext(DbContextOptions<HelpDeskContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<TicketResolution> TicketResolutions => Set<TicketResolution>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<TicketTag> TicketTags => Set<TicketTag>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identity's own mappings.
        base.OnModelCreating(modelBuilder);

        // ---------- Relationships ----------

        // One-to-many: Category -> Tickets. Restrict, so deleting a category that
        // still holds tickets fails instead of silently taking the tickets with it.
        modelBuilder.Entity<Ticket>()
            .HasOne(t => t.Category)
            .WithMany(c => c.Tickets)
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // One-to-many: Ticket -> Comments. Deleting a ticket takes its comments.
        modelBuilder.Entity<Comment>()
            .HasOne(c => c.Ticket)
            .WithMany(t => t.Comments)
            .HasForeignKey(c => c.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        // One-to-one: Ticket -> TicketResolution. TicketId is the dependent's FK,
        // which EF makes unique, so a ticket can have at most one resolution.
        modelBuilder.Entity<TicketResolution>()
            .HasOne(r => r.Ticket)
            .WithOne(t => t.Resolution)
            .HasForeignKey<TicketResolution>(r => r.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        // Many-to-many: Ticket <-> Tag through TicketTag, composite key of the two FKs.
        modelBuilder.Entity<TicketTag>()
            .HasKey(tt => new { tt.TicketId, tt.TagId });

        modelBuilder.Entity<TicketTag>()
            .HasOne(tt => tt.Ticket)
            .WithMany(t => t.TicketTags)
            .HasForeignKey(tt => tt.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TicketTag>()
            .HasOne(tt => tt.Tag)
            .WithMany(t => t.TicketTags)
            .HasForeignKey(tt => tt.TagId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Tag>()
            .HasIndex(t => t.Name)
            .IsUnique();

        // ---------- Soft deletion ----------

        // Global query filter: archived tickets are invisible to every query in the
        // app. The archived-tickets page is the one place that calls
        // IgnoreQueryFilters() to see past this.
        modelBuilder.Entity<Ticket>()
            .HasQueryFilter(t => !t.IsArchived);

        // ---------- Seeding ----------
        SeedData(modelBuilder);
    }

    /// <summary>HasData seeding for every table, including the join table and one archived ticket.</summary>
    private static void SeedData(ModelBuilder modelBuilder)
    {
        // Fixed dates: HasData must be deterministic, so no DateTime.Now here.
        var jan = new DateTime(2026, 1, 12, 9, 30, 0, DateTimeKind.Utc);
        var feb = new DateTime(2026, 2, 3, 14, 5, 0, DateTimeKind.Utc);
        var mar = new DateTime(2026, 3, 18, 11, 45, 0, DateTimeKind.Utc);

        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Hardware", Description = "Laptops, monitors, docks and printers." },
            new Category { Id = 2, Name = "Software", Description = "Desktop applications, licences and updates." },
            new Category { Id = 3, Name = "Network & Accounts", Description = "VPN, Wi-Fi, logins and permissions." }
        );

        modelBuilder.Entity<Tag>().HasData(
            new Tag { Id = 1, Name = "hardware-failure" },
            new Tag { Id = 2, Name = "email" },
            new Tag { Id = 3, Name = "vpn" },
            new Tag { Id = 4, Name = "needs-attention" },
            new Tag { Id = 5, Name = "licensing" }
        );

        modelBuilder.Entity<Ticket>().HasData(
            new Ticket
            {
                Id = 1,
                Title = "Laptop will not power on",
                Description = "Dell Latitude in room 214 shows no lights at all, even on a known-good charger.",
                Priority = Priority.High,
                Status = TicketStatus.Open,
                CreatedDate = jan,
                IsArchived = false,
                CategoryId = 1
            },
            new Ticket
            {
                Id = 2,
                Title = "Second monitor flickers every few minutes",
                Description = "The right-hand monitor at the front desk blanks for about a second, then comes back.",
                Priority = Priority.Low,
                Status = TicketStatus.Resolved,
                CreatedDate = jan.AddDays(2),
                IsArchived = false,
                CategoryId = 1
            },
            new Ticket
            {
                Id = 3,
                Title = "Outlook crashes when sending attachments",
                Description = "Outlook closes with no error as soon as a file over roughly 5 MB is attached.",
                Priority = Priority.Medium,
                Status = TicketStatus.InProgress,
                CreatedDate = feb,
                IsArchived = false,
                CategoryId = 2
            },
            new Ticket
            {
                Id = 4,
                Title = "Design team licence renewal",
                Description = "Four design seats expire at the end of the month and need renewing or reassigning.",
                Priority = Priority.Low,
                Status = TicketStatus.Open,
                CreatedDate = feb.AddDays(6),
                IsArchived = false,
                CategoryId = 2
            },
            new Ticket
            {
                Id = 5,
                Title = "VPN drops every ten minutes",
                Description = "Remote staff are disconnected from the VPN roughly every ten minutes and must sign in again.",
                Priority = Priority.Urgent,
                Status = TicketStatus.Open,
                CreatedDate = mar,
                IsArchived = false,
                CategoryId = 3
            },
            new Ticket
            {
                // Archived on purpose, so the soft-delete filter is visible in the app.
                Id = 6,
                Title = "Request a replacement for the old lobby printer",
                Description = "Duplicate of an earlier request; archived rather than deleted so the history survives.",
                Priority = Priority.Low,
                Status = TicketStatus.Closed,
                CreatedDate = jan.AddDays(-20),
                IsArchived = true,
                CategoryId = 1
            }
        );

        modelBuilder.Entity<Comment>().HasData(
            new Comment { Id = 1, TicketId = 1, Author = "agent@helpdesk.local", Body = "Swapped the charger and tried a different outlet, still nothing. Booking a bench check.", PostedDate = jan.AddHours(3) },
            new Comment { Id = 2, TicketId = 1, Author = "customer@helpdesk.local", Body = "Thanks, I have moved to the spare laptop in the meantime.", PostedDate = jan.AddHours(5) },
            new Comment { Id = 3, TicketId = 2, Author = "agent@helpdesk.local", Body = "Replaced the HDMI cable, no flicker over a two-hour soak test.", PostedDate = jan.AddDays(3) },
            new Comment { Id = 4, TicketId = 3, Author = "agent@helpdesk.local", Body = "Reproduced it with a 7 MB PDF. Looks like the add-in, not Outlook itself.", PostedDate = feb.AddHours(4) },
            new Comment { Id = 5, TicketId = 5, Author = "customer@helpdesk.local", Body = "Happening on both the office Wi-Fi and home broadband, so probably not the local network.", PostedDate = mar.AddHours(2) }
        );

        modelBuilder.Entity<TicketResolution>().HasData(
            new TicketResolution
            {
                Id = 1,
                TicketId = 2,
                ResolvedBy = "agent@helpdesk.local",
                ResolutionNotes = "Faulty HDMI cable. Replaced from stock and confirmed stable for two hours.",
                ResolvedDate = jan.AddDays(3).AddHours(2)
            }
        );

        modelBuilder.Entity<TicketTag>().HasData(
            new TicketTag { TicketId = 1, TagId = 1 },
            new TicketTag { TicketId = 1, TagId = 4 },
            new TicketTag { TicketId = 2, TagId = 1 },
            new TicketTag { TicketId = 3, TagId = 2 },
            new TicketTag { TicketId = 4, TagId = 5 },
            new TicketTag { TicketId = 5, TagId = 3 },
            new TicketTag { TicketId = 5, TagId = 4 },
            new TicketTag { TicketId = 6, TagId = 1 }
        );
    }
}
