using System.ComponentModel.DataAnnotations;

namespace HelpDesk.Models;

public class Tag
{
    public int Id { get; set; }

    [Required]
    [StringLength(40)]
    public string Name { get; set; } = string.Empty;

    public List<TicketTag> TicketTags { get; set; } = new();
}
