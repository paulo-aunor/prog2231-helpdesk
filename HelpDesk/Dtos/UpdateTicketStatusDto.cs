using System.ComponentModel.DataAnnotations;
using HelpDesk.Models;

namespace HelpDesk.Dtos;

/// <summary>Input shape for PUT api/tickets/{id}/status.</summary>
public class UpdateTicketStatusDto
{
    [Required(ErrorMessage = "Status is required.")]
    [EnumDataType(typeof(TicketStatus), ErrorMessage = "Status must be Open, InProgress, Resolved or Closed.")]
    public TicketStatus Status { get; set; }
}
