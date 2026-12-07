using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace HelpDesk.Tests;

/// <summary>
/// Repository tests against a real SQLite database held in memory, so the
/// relational mapping, the HasData seed and the global query filter all behave the
/// way they do at runtime. xUnit builds a new instance of this class per test, so
/// every test gets its own database.
/// </summary>
public class TicketRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly HelpDeskContext _context;
    private readonly TicketRepository _repository;

    public TicketRepositoryTests()
    {
        // The in-memory database lives as long as the connection stays open.
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<HelpDeskContext>()
            .UseSqlite(_connection)
            .ConfigureWarnings(w =>
                w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning))
            .Options;

        _context = new HelpDeskContext(options);
        _context.Database.EnsureCreated(); // Creates the schema and applies the HasData seed.

        _repository = new TicketRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task ArchiveAsync_ExistingTicket_SetsIsArchivedTrue()
    {
        // Arrange: ticket 1 is seeded active.
        var before = await _context.Tickets.IgnoreQueryFilters().SingleAsync(t => t.Id == 1);
        Assert.False(before.IsArchived);

        // Act
        var result = await _repository.ArchiveAsync(1);

        // Assert: the flag flipped and the row is still there, so this is a soft delete.
        Assert.True(result);
        var after = await _context.Tickets.IgnoreQueryFilters().SingleAsync(t => t.Id == 1);
        Assert.True(after.IsArchived);
    }

    [Fact]
    public async Task ArchiveAsync_UnknownId_ReturnsFalse()
    {
        // Arrange: nothing to do, id 9999 is not seeded.

        // Act
        var result = await _repository.ArchiveAsync(9999);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task GetAllActiveAsync_WithSeededArchivedTicket_DoesNotReturnArchivedTickets()
    {
        // Arrange: the seed leaves ticket 6 archived.
        var archivedExists = await _context.Tickets
            .IgnoreQueryFilters()
            .AnyAsync(t => t.Id == 6 && t.IsArchived);
        Assert.True(archivedExists);

        // Act
        var active = await _repository.GetAllActiveAsync();

        // Assert
        Assert.DoesNotContain(active, t => t.Id == 6);
        Assert.All(active, t => Assert.False(t.IsArchived));
    }

    [Fact]
    public async Task GetAllActiveAsync_AfterArchivingATicket_DropsItFromTheList()
    {
        // Arrange
        var countBefore = (await _repository.GetAllActiveAsync()).Count;

        // Act
        await _repository.ArchiveAsync(3);
        var after = await _repository.GetAllActiveAsync();

        // Assert
        Assert.Equal(countBefore - 1, after.Count);
        Assert.DoesNotContain(after, t => t.Id == 3);
    }

    [Fact]
    public async Task GetArchivedAsync_WithSeededData_ReturnsOnlyArchivedTickets()
    {
        // Arrange: handled by the seed.

        // Act
        var archived = await _repository.GetArchivedAsync();

        // Assert
        Assert.NotEmpty(archived);
        Assert.All(archived, t => Assert.True(t.IsArchived));
        Assert.Contains(archived, t => t.Id == 6);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        // Arrange: id 4242 is not in the database.

        // Act
        var ticket = await _repository.GetByIdAsync(4242);

        // Assert
        Assert.Null(ticket);
    }

    [Fact]
    public async Task GetByIdAsync_SeededTicket_LoadsCommentsResolutionAndTags()
    {
        // Arrange: ticket 2 is seeded with a comment, a resolution and a tag.

        // Act
        var ticket = await _repository.GetByIdAsync(2);

        // Assert
        Assert.NotNull(ticket);
        Assert.NotNull(ticket!.Category);
        Assert.NotEmpty(ticket.Comments);
        Assert.NotNull(ticket.Resolution);
        Assert.NotEmpty(ticket.TicketTags);
        Assert.All(ticket.TicketTags, link => Assert.NotNull(link.Tag));
    }

    [Fact]
    public async Task GetByIdAsync_ArchivedTicket_ReturnsNullBecauseOfTheQueryFilter()
    {
        // Arrange: ticket 6 is archived in the seed.

        // Act
        var ticket = await _repository.GetByIdAsync(6);

        // Assert
        Assert.Null(ticket);
    }

    [Fact]
    public async Task AddAsync_WithTagIds_CreatesTicketAndItsTagLinks()
    {
        // Arrange
        var ticket = new Ticket
        {
            Title = "Docking station does not charge",
            Description = "The dock passes video but no power.",
            Priority = Priority.High,
            CategoryId = 1
        };

        // Act
        var created = await _repository.AddAsync(ticket, new[] { 1, 4 });
        var reloaded = await _repository.GetByIdAsync(created.Id);

        // Assert
        Assert.True(created.Id > 0);
        Assert.NotNull(reloaded);
        Assert.False(reloaded!.IsArchived);
        Assert.Equal(TicketStatus.Open, reloaded.Status);
        Assert.Equal(2, reloaded.TicketTags.Count);
    }

    [Fact]
    public async Task AddCommentAsync_ExistingTicket_AddsTheCommentToThatTicket()
    {
        // Arrange
        var before = (await _repository.GetByIdAsync(1))!.Comments.Count;

        // Act
        var comment = await _repository.AddCommentAsync(1, "Bench check booked for Friday.", "agent@helpdesk.local");
        var after = await _repository.GetByIdAsync(1);

        // Assert
        Assert.NotNull(comment);
        Assert.Equal(before + 1, after!.Comments.Count);
        Assert.Contains(after.Comments, c => c.Body == "Bench check booked for Friday.");
    }

    [Fact]
    public async Task AddCommentAsync_UnknownTicket_ReturnsNull()
    {
        // Arrange: id 777 does not exist.

        // Act
        var comment = await _repository.AddCommentAsync(777, "Orphan comment.", "nobody");

        // Assert
        Assert.Null(comment);
    }

    [Theory]
    [InlineData(TicketStatus.Open)]
    [InlineData(TicketStatus.InProgress)]
    [InlineData(TicketStatus.Resolved)]
    [InlineData(TicketStatus.Closed)]
    public async Task UpdateStatusAsync_WithEachStatus_StoresThatStatus(TicketStatus status)
    {
        // Arrange
        const int ticketId = 1;

        // Act
        var updated = await _repository.UpdateStatusAsync(ticketId, status);
        var ticket = await _repository.GetByIdAsync(ticketId);

        // Assert
        Assert.True(updated);
        Assert.Equal(status, ticket!.Status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(10_000)]
    public async Task UpdateStatusAsync_UnknownId_ReturnsFalse(int ticketId)
    {
        // Arrange: none of these ids are in the database.

        // Act
        var updated = await _repository.UpdateStatusAsync(ticketId, TicketStatus.Closed);

        // Assert
        Assert.False(updated);
    }

    [Fact]
    public async Task ResolveAsync_ExistingTicket_AttachesResolutionAndMarksResolved()
    {
        // Arrange: ticket 1 has no resolution in the seed.
        Assert.Null((await _repository.GetByIdAsync(1))!.Resolution);

        // Act
        var result = await _repository.ResolveAsync(1, "agent@helpdesk.local", "Replaced the mainboard.");
        var ticket = await _repository.GetByIdAsync(1);

        // Assert
        Assert.True(result);
        Assert.NotNull(ticket!.Resolution);
        Assert.Equal("Replaced the mainboard.", ticket.Resolution!.ResolutionNotes);
        Assert.Equal(TicketStatus.Resolved, ticket.Status);
    }

    [Fact]
    public async Task ResolveAsync_TicketResolvedTwice_KeepsOneResolutionRow()
    {
        // Arrange: the Ticket-to-TicketResolution relationship is one-to-one.

        // Act
        await _repository.ResolveAsync(1, "agent@helpdesk.local", "First attempt.");
        await _repository.ResolveAsync(1, "agent@helpdesk.local", "Actual fix.");

        // Assert
        var rows = await _context.TicketResolutions.CountAsync(r => r.TicketId == 1);
        Assert.Equal(1, rows);
        var ticket = await _repository.GetByIdAsync(1);
        Assert.Equal("Actual fix.", ticket!.Resolution!.ResolutionNotes);
    }

    [Fact]
    public async Task GetCategoriesAsync_WithSeededData_ReturnsAtLeastThreeCategories()
    {
        // Arrange: three categories are seeded.

        // Act
        var categories = await _repository.GetCategoriesAsync();

        // Assert
        Assert.True(categories.Count >= 3);
    }
}
