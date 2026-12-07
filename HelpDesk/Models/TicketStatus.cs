namespace HelpDesk.Models;

/// <summary>Where a ticket sits in its lifecycle.</summary>
public enum TicketStatus
{
    Open,
    InProgress,
    Resolved,
    Closed
}
