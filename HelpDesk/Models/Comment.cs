using System.ComponentModel.DataAnnotations;

namespace HelpDesk.Models;

public class Comment
{
    public int Id { get; set; }

    [Required(ErrorMessage = "A comment needs a body.")]
    [StringLength(1000)]
    public string Body { get; set; } = string.Empty;

    [StringLength(120)]
    public string Author { get; set; } = string.Empty;

    public DateTime PostedDate { get; set; } = DateTime.UtcNow;

    public int TicketId { get; set; }
    public Ticket? Ticket { get; set; }
}
