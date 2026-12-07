using HelpDesk.Models;

namespace HelpDesk.Dtos;

/// <summary>
/// Output shapes. Entities are not serialised directly: Ticket -> Comment -> Ticket
/// is a cycle, and the API should not leak every column either.
/// </summary>
public class TicketSummaryDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public string Category { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public List<string> Tags { get; set; } = new();

    public static TicketSummaryDto FromEntity(Ticket ticket) => new()
    {
        Id = ticket.Id,
        Title = ticket.Title,
        Priority = ticket.Priority.ToString(),
        Status = ticket.Status.ToString(),
        CreatedDate = ticket.CreatedDate,
        Category = ticket.Category?.Name ?? string.Empty,
        CategoryId = ticket.CategoryId,
        Tags = ticket.TicketTags
            .Where(tt => tt.Tag is not null)
            .Select(tt => tt.Tag!.Name)
            .ToList()
    };
}

public class TicketDetailDto : TicketSummaryDto
{
    public string Description { get; set; } = string.Empty;
    public List<CommentDto> Comments { get; set; } = new();
    public ResolutionDto? Resolution { get; set; }

    public static TicketDetailDto FromDetailEntity(Ticket ticket) => new()
    {
        Id = ticket.Id,
        Title = ticket.Title,
        Description = ticket.Description,
        Priority = ticket.Priority.ToString(),
        Status = ticket.Status.ToString(),
        CreatedDate = ticket.CreatedDate,
        Category = ticket.Category?.Name ?? string.Empty,
        CategoryId = ticket.CategoryId,
        Tags = ticket.TicketTags
            .Where(tt => tt.Tag is not null)
            .Select(tt => tt.Tag!.Name)
            .ToList(),
        Comments = ticket.Comments
            .OrderBy(c => c.PostedDate)
            .Select(c => new CommentDto
            {
                Id = c.Id,
                Body = c.Body,
                Author = c.Author,
                PostedDate = c.PostedDate
            })
            .ToList(),
        Resolution = ticket.Resolution is null
            ? null
            : new ResolutionDto
            {
                ResolvedBy = ticket.Resolution.ResolvedBy,
                ResolutionNotes = ticket.Resolution.ResolutionNotes,
                ResolvedDate = ticket.Resolution.ResolvedDate
            }
    };
}

public class CommentDto
{
    public int Id { get; set; }
    public string Body { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public DateTime PostedDate { get; set; }
}

public class ResolutionDto
{
    public string ResolvedBy { get; set; } = string.Empty;
    public string ResolutionNotes { get; set; } = string.Empty;
    public DateTime ResolvedDate { get; set; }
}
