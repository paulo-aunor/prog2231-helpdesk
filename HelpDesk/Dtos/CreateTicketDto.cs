using System.ComponentModel.DataAnnotations;
using HelpDesk.Models;

namespace HelpDesk.Dtos;

/// <summary>
/// Input shape for POST api/tickets. Deliberately narrower than the Ticket entity:
/// a caller cannot set Id, Status, CreatedDate or IsArchived.
/// </summary>
public class CreateTicketDto
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(140, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(2000, MinimumLength = 3)]
    public string Description { get; set; } = string.Empty;

    [EnumDataType(typeof(Priority), ErrorMessage = "Priority must be Low, Medium, High or Urgent.")]
    public Priority Priority { get; set; } = Priority.Medium;

    [Range(1, int.MaxValue, ErrorMessage = "CategoryId must be a positive number.")]
    public int CategoryId { get; set; }
}
