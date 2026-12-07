using System.ComponentModel.DataAnnotations;

namespace HelpDesk.Models;

public class Category
{
    public int Id { get; set; }

    [Required]
    [StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string Description { get; set; } = string.Empty;

    // One-to-many: a category holds many tickets.
    public List<Ticket> Tickets { get; set; } = new();
}
