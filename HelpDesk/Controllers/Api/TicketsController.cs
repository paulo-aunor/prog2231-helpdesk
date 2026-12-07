using HelpDesk.Dtos;
using HelpDesk.Models;
using HelpDesk.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers.Api;

/// <summary>
/// The JSON API. It is attribute-routed, which keeps it clear of the conventional
/// route that serves the pages, so /Tickets is the page and /api/tickets is the API.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class TicketsController : ControllerBase
{
    private readonly ITicketRepository _repository;

    public TicketsController(ITicketRepository repository)
    {
        _repository = repository;
    }

    /// <summary>All active tickets. Archived ones are excluded by the global query filter.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<TicketSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TicketSummaryDto>>> GetAll()
    {
        var tickets = await _repository.GetAllActiveAsync();
        return Ok(tickets.Select(TicketSummaryDto.FromEntity));
    }

    /// <summary>One ticket with its comments, tags and resolution, or 404.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetailDto>> GetById(int id)
    {
        var ticket = await _repository.GetByIdAsync(id);
        if (ticket is null)
        {
            return NotFound(new { message = $"No ticket with id {id}." });
        }

        return Ok(TicketDetailDto.FromDetailEntity(ticket));
    }

    /// <summary>
    /// Creates a ticket from a DTO. [ApiController] turns a DTO that fails its data
    /// annotations into a 400 before this method ever runs.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TicketDetailDto>> Create(CreateTicketDto dto)
    {
        var categories = await _repository.GetCategoriesAsync();
        if (categories.All(c => c.Id != dto.CategoryId))
        {
            ModelState.AddModelError(nameof(dto.CategoryId), $"No category with id {dto.CategoryId}.");
            return ValidationProblem(ModelState);
        }

        var ticket = new Ticket
        {
            Title = dto.Title,
            Description = dto.Description,
            Priority = dto.Priority,
            Status = TicketStatus.Open,
            CategoryId = dto.CategoryId
        };

        await _repository.AddAsync(ticket);

        var created = await _repository.GetByIdAsync(ticket.Id);
        return CreatedAtAction(
            nameof(GetById),
            new { id = ticket.Id },
            TicketDetailDto.FromDetailEntity(created!));
    }

    /// <summary>Moves a ticket to a new status, or 404 if there is no such ticket.</summary>
    [HttpPut("{id:int}/status")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetailDto>> UpdateStatus(int id, UpdateTicketStatusDto dto)
    {
        var updated = await _repository.UpdateStatusAsync(id, dto.Status);
        if (!updated)
        {
            return NotFound(new { message = $"No ticket with id {id}." });
        }

        var ticket = await _repository.GetByIdAsync(id);
        return Ok(TicketDetailDto.FromDetailEntity(ticket!));
    }
}
