using System.ComponentModel.DataAnnotations;
using HelpDesk.Models;

namespace HelpDesk.ViewModels;

public class TicketDetailsViewModel
{
    public Ticket Ticket { get; set; } = null!;

    [Required(ErrorMessage = "Write something before posting.")]
    [StringLength(1000)]
    [Display(Name = "Add a comment")]
    public string? NewCommentBody { get; set; }

    [StringLength(1000)]
    [Display(Name = "Resolution notes")]
    public string? ResolutionNotes { get; set; }

    public TicketStatus NewStatus { get; set; }
}
