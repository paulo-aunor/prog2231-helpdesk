using HelpDesk.Data;
using HelpDesk.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// ---------- Services ----------

// EF Core on SQLite. The file sits next to the project and is rebuilt from the
// migration, so it is not checked into git.
builder.Services.AddDbContext<HelpDeskContext>(options =>
    options
        .UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
                   ?? "Data Source=helpdesk.db")
        // Ticket carries a global query filter while Comment, TicketResolution and
        // TicketTag do not. That is deliberate here, so silence the advisory.
        .ConfigureWarnings(w =>
            w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning)));

// ASP.NET Core Identity with EF stores, roles enabled.
builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 6;
        options.Password.RequireNonAlphanumeric = false;
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<HelpDeskContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// The repository behind its interface, resolved by DI wherever ITicketRepository is asked for.
builder.Services.AddScoped<ITicketRepository, TicketRepository>();

// MVC views and the attribute-routed API controllers live in the same app.
builder.Services
    .AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        // So the API reads and writes "High" / "InProgress" instead of 2 / 1.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Swagger, so the API can be exercised without a client.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo
    {
        Title = "HelpDesk API",
        Version = "v1",
        Description = "Ticket endpoints for the HelpDesk app."
    });
});

var app = builder.Build();

// ---------- Database and identity data ----------

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<HelpDeskContext>();

    // Applies the migration (and the HasData seed with it) on first run, so a
    // fresh clone comes up with a populated database.
    await context.Database.MigrateAsync();

    await IdentitySeeder.SeedAsync(scope.ServiceProvider);
}

// ---------- Pipeline ----------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// Authentication must run before authorization.
app.UseAuthentication();
app.UseAuthorization();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "HelpDesk API v1");
});

app.MapStaticAssets();

// Conventional routing for the pages...
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// ...and attribute routing, which is what makes api/tickets reachable.
app.MapControllers();

app.Run();
