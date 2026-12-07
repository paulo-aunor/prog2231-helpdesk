using System.ComponentModel.DataAnnotations;

namespace HelpDesk.Models;

public class Ticket
{
    public int Id { get; set; }

    [Required]
    [StringLength(140)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    public Priority Priority { get; set; } = Priority.Medium;

    public TicketStatus Status { get; set; } = TicketStatus.Open;

    [Display(Name = "Created")]
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    /// <summary>Soft-delete flag. Archived tickets are hidden by a global query filter.</summary>
    public bool IsArchived { get; set; }

    // Foreign key + navigation for the one-to-many with Category.
    [Display(Name = "Category")]
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    // One-to-many: a ticket has many comments.
    public List<Comment> Comments { get; set; } = new();

    // One-to-one: a ticket has at most one resolution.
    public TicketResolution? Resolution { get; set; }

    // Many-to-many to Tag, through the TicketTag join entity.
    public List<TicketTag> TicketTags { get; set; } = new();
}
