using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.Repositories;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDesk.Controllers;

/// <summary>The pages. Conventionally routed, so /Tickets, /Tickets/Details/3 and so on.</summary>
public class TicketsController : Controller
{
    private readonly ITicketRepository _repository;

    public TicketsController(ITicketRepository repository)
    {
        _repository = repository;
    }

    // GET /Tickets
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var tickets = await _repository.GetAllActiveAsync();
        return View(tickets);
    }

    // GET /Tickets/Details/3
    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var ticket = await _repository.GetByIdAsync(id);
        if (ticket is null)
        {
            return NotFound();
        }

        return View(new TicketDetailsViewModel { Ticket = ticket, NewStatus = ticket.Status });
    }

    // GET /Tickets/Create — any signed-in user, Customer included.
    [Authorize]
    public async Task<IActionResult> Create()
    {
        return View(await BuildCreateViewModel(new TicketCreateViewModel()));
    }

    // POST /Tickets/Create
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TicketCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            // Falls back to the form, where the validation messages are shown.
            return View(await BuildCreateViewModel(model));
        }

        var ticket = new Ticket
        {
            Title = model.Title,
            Description = model.Description,
            Priority = model.Priority,
            Status = TicketStatus.Open,
            CategoryId = model.CategoryId
        };

        await _repository.AddAsync(ticket, model.SelectedTagIds);

        TempData["Flash"] = $"Ticket #{ticket.Id} created.";
        return RedirectToAction(nameof(Details), new { id = ticket.Id });
    }

    // POST /Tickets/AddComment — Customers and Agents both comment.
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(int id, string? newCommentBody)
    {
        if (string.IsNullOrWhiteSpace(newCommentBody))
        {
            TempData["Error"] = "A comment cannot be empty.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var author = User.Identity?.Name ?? "unknown";
        var comment = await _repository.AddCommentAsync(id, newCommentBody.Trim(), author);
        if (comment is null)
        {
            return NotFound();
        }

        TempData["Flash"] = "Comment posted.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /Tickets/ChangeStatus — Agents only.
    [Authorize(Roles = IdentitySeeder.AgentRole)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, TicketStatus newStatus)
    {
        if (!await _repository.UpdateStatusAsync(id, newStatus))
        {
            return NotFound();
        }

        TempData["Flash"] = $"Status set to {newStatus}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /Tickets/Resolve — Agents only.
    [Authorize(Roles = IdentitySeeder.AgentRole)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(int id, string? resolutionNotes)
    {
        if (string.IsNullOrWhiteSpace(resolutionNotes))
        {
            TempData["Error"] = "Say how the ticket was resolved.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var resolvedBy = User.Identity?.Name ?? "unknown";
        if (!await _repository.ResolveAsync(id, resolvedBy, resolutionNotes.Trim()))
        {
            return NotFound();
        }

        TempData["Flash"] = "Ticket resolved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /Tickets/Archive — Agents only. Soft delete.
    [Authorize(Roles = IdentitySeeder.AgentRole)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id)
    {
        if (!await _repository.ArchiveAsync(id))
        {
            return NotFound();
        }

        TempData["Flash"] = $"Ticket #{id} archived. It is hidden from the ticket list, not deleted.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Tickets/Archived — the one page that looks past the global query filter.
    [Authorize]
    public async Task<IActionResult> Archived()
    {
        var tickets = await _repository.GetArchivedAsync();
        return View(tickets);
    }

    private async Task<TicketCreateViewModel> BuildCreateViewModel(TicketCreateViewModel model)
    {
        var categories = await _repository.GetCategoriesAsync();
        model.Categories = categories
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToList();
        model.AvailableTags = await _repository.GetTagsAsync();
        return model;
    }
}
