using System.ComponentModel.DataAnnotations;

namespace HelpDesk.Models;

public class TicketResolution
{
    public int Id { get; set; }

    /// <summary>Also the unique side of the one-to-one with Ticket.</summary>
    public int TicketId { get; set; }

    [StringLength(120)]
    public string ResolvedBy { get; set; } = string.Empty;

    [Required(ErrorMessage = "Say how the ticket was resolved.")]
    [StringLength(1000)]
    public string ResolutionNotes { get; set; } = string.Empty;

    public DateTime ResolvedDate { get; set; } = DateTime.UtcNow;

    public Ticket? Ticket { get; set; }
}
