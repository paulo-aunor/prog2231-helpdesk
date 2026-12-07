# HelpDesk

An ASP.NET Core **MVC + Web API** help-desk ticketing app on **EF Core / SQLite**, targeting **.NET 10**.
Pages and JSON API run in the same host: MVC controllers return views, the attribute-routed API
controller returns JSON.

---

## Run it

```bash
cd HelpDesk
dotnet run
```

Then open the URL the console prints (`https://localhost:7243` or `http://localhost:5174`).

The database is created and seeded **on first run** — `Program.cs` calls
`context.Database.MigrateAsync()` at startup, then an idempotent identity seeder. There is nothing
to do by hand.

### Migration commands (for reference / re-creating from scratch)

The migration is already committed in `HelpDesk/Migrations/`. To apply it manually, or to rebuild it:

```bash
# apply the existing migration
dotnet ef database update --project HelpDesk

# (only if you need to recreate it)
dotnet ef migrations add InitialCreate --project HelpDesk
```

`dotnet ef` comes from `dotnet tool install --global dotnet-ef`.
The SQLite file (`HelpDesk/helpdesk.db`) is git-ignored — delete it and restart to get a clean seed.

---

## Seeded logins

| Role | Email | Password |
|---|---|---|
| **Agent** | `agent@helpdesk.local` | `Agent#12345` |
| Customer | `customer@helpdesk.local` | `Customer#12345` |

Both roles (`Agent`, `Customer`) and these accounts are created by `Data/IdentitySeeder.cs`, which
checks before it creates, so restarting the app changes nothing.
Anyone who registers through `/Account/Register` is put in the **Customer** role automatically.

---

## What is where

| Area | Files |
|---|---|
| Entities | `HelpDesk/Models/` — `Category`, `Ticket`, `Comment`, `TicketResolution`, `Tag`, `TicketTag`, plus the `Priority` and `TicketStatus` enums |
| Context, relationships, filter, seed | `HelpDesk/Data/HelpDeskContext.cs` |
| Role / user seeder | `HelpDesk/Data/IdentitySeeder.cs` |
| Repository behind an interface | `HelpDesk/Repositories/ITicketRepository.cs`, `TicketRepository.cs` |
| JSON API | `HelpDesk/Controllers/Api/TicketsController.cs` |
| Input + output DTOs | `HelpDesk/Dtos/` |
| Pages | `HelpDesk/Controllers/TicketsController.cs`, `AccountController.cs`, `HelpDesk/Views/` |
| Migration | `HelpDesk/Migrations/` |
| Tests | `HelpDesk.Tests/TicketRepositoryTests.cs` |

### Relationships

- **One-to-one** — `Ticket` ↔ `TicketResolution`, with `TicketId` as the dependent's FK (EF makes it unique, so a ticket has at most one resolution).
- **One-to-many** — `Category` → `Tickets` with `DeleteBehavior.Restrict` (a category holding tickets cannot be deleted), and `Ticket` → `Comments` with cascade.
- **Many-to-many** — `Ticket` ↔ `Tag` through `TicketTag`, composite key `(TicketId, TagId)`.

### Soft deletion

`Ticket` carries a global query filter: `HasQueryFilter(t => !t.IsArchived)`. Archiving sets
`IsArchived = true` and saves; nothing is deleted. Every list in the app therefore skips archived
tickets, and `/Tickets/Archived` is the single place that calls `IgnoreQueryFilters()` to show them.

### Seed data

Three categories, six tickets across them (one of which, #6, is **archived** so the filter is
visible), five comments, one resolution, five tags, and eight rows in the `TicketTags` join table —
all via `HasData`, so it ships inside the migration.

---

## The API

Swagger UI is at **`/swagger`** (Swashbuckle; the template's `Microsoft.AspNetCore.OpenApi`
package was removed so the two do not conflict).

| Verb | Route | Returns |
|---|---|---|
| GET | `/api/tickets` | `200` — all active tickets as JSON |
| GET | `/api/tickets/{id}` | `200` with comments, tags and resolution, or `404` |
| POST | `/api/tickets` | `201 Created` + `Location` header; `400` if the DTO fails validation |
| PUT | `/api/tickets/{id}/status` | `200` with the updated ticket, or `404` |

Input uses DTOs, never the entities: `CreateTicketDto` carries only `Title`, `Description`,
`Priority` and `CategoryId`, with `[Required]` on the two strings. `[ApiController]` turns a failing
DTO into a `400` with a problem-details body before the action runs.

Enums are read and written as names, so `"priority": "High"` and `"status": "InProgress"` work.

Example:

```bash
curl -X POST http://localhost:5174/api/tickets \
  -H "Content-Type: application/json" \
  -d '{"title":"Wi-Fi drops in the lab","description":"Room 118 loses the SSID every few minutes.","priority":"High","categoryId":3}'
```

---

## Pages and who can do what

| Page | Route | Access |
|---|---|---|
| Ticket list (title, category, priority, status, tag count) | `/Tickets` | anyone |
| Ticket details (comments, tags, resolution; `NotFound()` for a bad id) | `/Tickets/Details/{id}` | anyone |
| Create ticket (validation messages on missing fields) | `/Tickets/Create` | any signed-in user |
| Add comment | `POST /Tickets/AddComment` | any signed-in user |
| Change status / Resolve / Archive | `POST /Tickets/ChangeStatus`, `/Resolve`, `/Archive` | **`[Authorize(Roles = "Agent")]`** |
| Archived tickets | `/Tickets/Archived` | any signed-in user |

The agent-action panel on the details page is rendered only when `User.IsInRole("Agent")`, and the
actions themselves are protected server-side as well — a Customer who posts to them is sent to
`/Account/AccessDenied`.

`UseAuthentication()` runs before `UseAuthorization()` in `Program.cs`, and `MapControllers()` sits
alongside `MapControllerRoute()` so the API routes resolve.

`Views/Shared/_Layout.cshtml` gives every page the same title bar and footer, and shows the signed-in
user's name, their role badge, and a log-out button.

---

## Tests

```bash
dotnet test
```

**21 tests, all passing.** They run against a real SQLite database held in memory, so the relational
mapping, the `HasData` seed and the global query filter behave exactly as they do at runtime. Every
test follows Arrange / Act / Assert and is named `Method_Scenario_ExpectedResult`, for example:

- `ArchiveAsync_ExistingTicket_SetsIsArchivedTrue`
- `GetAllActiveAsync_WithSeededArchivedTicket_DoesNotReturnArchivedTickets`
- `GetByIdAsync_UnknownId_ReturnsNull`
- `ResolveAsync_TicketResolvedTwice_KeepsOneResolutionRow`
- `UpdateStatusAsync_WithEachStatus_StoresThatStatus` — a `[Theory]` with `[InlineData]` over all four `TicketStatus` values
- `UpdateStatusAsync_UnknownId_ReturnsFalse` — a second `[Theory]` over three bad ids

---

## Demo checklist (3–5 minutes)

1. Register a new account at `/Account/Register` — the badge in the title bar reads **Customer**.
2. As that Customer, create a ticket at `/Tickets/Create` (submit it empty first to show the validation messages).
3. Still as the Customer, open the ticket and post a comment.
4. Click **Resolve** or **Archive** — there is no panel; then show the block server-side (a Customer posting to an Agent action lands on **Access denied**).
5. Log out, log in as `agent@helpdesk.local`, open the same ticket: the **Agent actions** panel appears. Change the status, resolve it, then archive it.
6. Show `/Tickets` no longer lists it, and `/Tickets/Archived` does — soft deletion through the global query filter.
7. Open `/swagger`: `GET /api/tickets`, `GET /api/tickets/{id}` for a real id (200) and a made-up one (404), `POST /api/tickets` with a good body (201) and with an empty title (400), `PUT /api/tickets/{id}/status`.
8. Run `dotnet test` and show 21 passing.

---

## Who did what

> **Fill this in before submitting.**

| Person | Parts |
|---|---|
| Ramon Paulo Aunor | *(e.g. models and DbContext, relationships and seeding, repository, Web API and DTOs)* |
| *(partner)* | *(e.g. Identity, roles and the role seeder, MVC pages and views, layout, unit tests, demo recording)* |

---

## Notes

- Images are optional for this project. `HelpDesk/wwwroot/images/` is there if you add category icons or avatars — credit the source if its licence asks for it.
- `Program.cs` suppresses one EF advisory (`PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning`): `Ticket` has a query filter while its children do not, which is intentional here.
