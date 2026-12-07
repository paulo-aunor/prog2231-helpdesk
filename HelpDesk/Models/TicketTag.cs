namespace HelpDesk.Models;

/// <summary>Join entity for the many-to-many between Ticket and Tag. Composite key (TicketId, TagId).</summary>
public class TicketTag
{
    public int TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    public int TagId { get; set; }
    public Tag? Tag { get; set; }
}
