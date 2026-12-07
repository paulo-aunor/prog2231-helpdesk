using HelpDesk.Models;

namespace HelpDesk.Repositories;

/// <summary>
/// Everything the controllers need to do with tickets. The controllers depend on
/// this interface, not on the DbContext, and DI supplies the implementation.
/// </summary>
public interface ITicketRepository
{
    /// <summary>Active (non-archived) tickets with their category and tags loaded.</summary>
    Task<List<Ticket>> GetAllActiveAsync();

    /// <summary>One ticket with its category, comments, resolution and tags, or null if the id matches nothing.</summary>
    Task<Ticket?> GetByIdAsync(int id);

    /// <summary>Archived tickets only, read with IgnoreQueryFilters() so the global filter does not hide them.</summary>
    Task<List<Ticket>> GetArchivedAsync();

    Task<Ticket> AddAsync(Ticket ticket, IEnumerable<int>? tagIds = null);

    Task<Comment?> AddCommentAsync(int ticketId, string body, string author);

    /// <summary>Sets IsArchived = true and saves. This is a soft delete, not a real one.</summary>
    Task<bool> ArchiveAsync(int id);

    Task<bool> UpdateStatusAsync(int id, TicketStatus status);

    /// <summary>Attaches a resolution and moves the ticket to Resolved.</summary>
    Task<bool> ResolveAsync(int id, string resolvedBy, string notes);

    Task<List<Category>> GetCategoriesAsync();

    Task<List<Tag>> GetTagsAsync();
}
