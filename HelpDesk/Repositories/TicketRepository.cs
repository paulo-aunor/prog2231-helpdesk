using HelpDesk.Data;
using HelpDesk.Models;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Repositories;

public class TicketRepository : ITicketRepository
{
    private readonly HelpDeskContext _context;

    public TicketRepository(HelpDeskContext context)
    {
        _context = context;
    }

    public async Task<List<Ticket>> GetAllActiveAsync()
    {
        // No IsArchived test needed: the global query filter on Ticket already
        // removes archived rows from every query.
        return await _context.Tickets
            .Include(t => t.Category)
            .Include(t => t.TicketTags)
                .ThenInclude(tt => tt.Tag)
            .OrderByDescending(t => t.CreatedDate)
            .ToListAsync();
    }

    public async Task<Ticket?> GetByIdAsync(int id)
    {
        return await _context.Tickets
            .Include(t => t.Category)
            .Include(t => t.Comments)
            .Include(t => t.Resolution)
            .Include(t => t.TicketTags)
                .ThenInclude(tt => tt.Tag)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<List<Ticket>> GetArchivedAsync()
    {
        return await _context.Tickets
            .IgnoreQueryFilters()
            .Where(t => t.IsArchived)
            .Include(t => t.Category)
            .Include(t => t.TicketTags)
                .ThenInclude(tt => tt.Tag)
            .OrderByDescending(t => t.CreatedDate)
            .ToListAsync();
    }

    public async Task<Ticket> AddAsync(Ticket ticket, IEnumerable<int>? tagIds = null)
    {
        ticket.CreatedDate = DateTime.UtcNow;
        ticket.IsArchived = false;

        if (tagIds is not null)
        {
            foreach (var tagId in tagIds.Distinct())
            {
                ticket.TicketTags.Add(new TicketTag { TagId = tagId });
            }
        }

        _context.Tickets.Add(ticket);
        await _context.SaveChangesAsync();
        return ticket;
    }

    public async Task<Comment?> AddCommentAsync(int ticketId, string body, string author)
    {
        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId);
        if (ticket is null)
        {
            return null;
        }

        var comment = new Comment
        {
            TicketId = ticketId,
            Body = body,
            Author = author,
            PostedDate = DateTime.UtcNow
        };

        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();
        return comment;
    }

    public async Task<bool> ArchiveAsync(int id)
    {
        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null)
        {
            return false;
        }

        // Soft delete: flip the flag and save. The row stays in the table.
        ticket.IsArchived = true;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateStatusAsync(int id, TicketStatus status)
    {
        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null)
        {
            return false;
        }

        ticket.Status = status;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ResolveAsync(int id, string resolvedBy, string notes)
    {
        var ticket = await _context.Tickets
            .Include(t => t.Resolution)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (ticket is null)
        {
            return false;
        }

        if (ticket.Resolution is null)
        {
            // One-to-one, so a ticket gets at most one resolution row.
            ticket.Resolution = new TicketResolution
            {
                TicketId = ticket.Id,
                ResolvedBy = resolvedBy,
                ResolutionNotes = notes,
                ResolvedDate = DateTime.UtcNow
            };
        }
        else
        {
            ticket.Resolution.ResolvedBy = resolvedBy;
            ticket.Resolution.ResolutionNotes = notes;
            ticket.Resolution.ResolvedDate = DateTime.UtcNow;
        }

        ticket.Status = TicketStatus.Resolved;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<Category>> GetCategoriesAsync()
    {
        return await _context.Categories.OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<List<Tag>> GetTagsAsync()
    {
        return await _context.Tags.OrderBy(t => t.Name).ToListAsync();
    }
}
