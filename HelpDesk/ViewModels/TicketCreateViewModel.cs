using System.ComponentModel.DataAnnotations;
using HelpDesk.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDesk.ViewModels;

public class TicketCreateViewModel
{
    [Required(ErrorMessage = "Give the ticket a title.")]
    [StringLength(140, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Describe the problem.")]
    [StringLength(2000, MinimumLength = 3)]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    public Priority Priority { get; set; } = Priority.Medium;

    [Range(1, int.MaxValue, ErrorMessage = "Pick a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Display(Name = "Tags")]
    public List<int> SelectedTagIds { get; set; } = new();

    public List<SelectListItem> Categories { get; set; } = new();
    public List<Tag> AvailableTags { get; set; } = new();
}
