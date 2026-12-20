using Microsoft.EntityFrameworkCore;
using ScrubLine.Data;
using ScrubLine.Domain;
using ScrubLine.Web.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddDbContextFactory<ScrubLineDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("ScrubLine")));

var app = builder.Build();

// Slice-level schema creation so the app runs standalone. Production uses
// EF Core migrations (stack audit 4.21); nothing here replaces them.
using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<ScrubLineDbContext>>();
    await using var db = await factory.CreateDbContextAsync();
    await db.Database.EnsureCreatedAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Small REST surface for imports/exports and integrations (audit 4.21).
// Errors are RFC 9457 problem+json with a stable code.
app.MapGet("/api/claims", async (IDbContextFactory<ScrubLineDbContext> factory) =>
{
    await using var db = await factory.CreateDbContextAsync();
    var claims = await db.Claims.AsNoTracking().OrderBy(c => c.ServiceDate).ToListAsync();
    return Results.Ok(claims.Select(ClaimView.Of));
});

app.MapPost("/api/claims/{id:guid}/transitions", async (
    Guid id, TransitionRequest request, IDbContextFactory<ScrubLineDbContext> factory) =>
{
    if (!Enum.TryParse<ClaimStatus>(request.To, ignoreCase: true, out var to))
    {
        return Results.Problem(detail: $"Unknown claim status: {request.To}",
            statusCode: StatusCodes.Status400BadRequest, extensions: ProblemCode("bad_request"));
    }
    await using var db = await factory.CreateDbContextAsync();
    var claim = await db.Claims.Include(c => c.Audit).FirstOrDefaultAsync(c => c.Id == id);
    if (claim is null)
    {
        return Results.Problem(detail: $"No claim with id {id}",
            statusCode: StatusCodes.Status404NotFound, extensions: ProblemCode("claim_not_found"));
    }
    try
    {
        claim.TransitionTo(to, string.IsNullOrWhiteSpace(request.Actor) ? "api" : request.Actor);
    }
    catch (InvalidTransitionException ex)
    {
        return Results.Problem(detail: ex.Message,
            statusCode: StatusCodes.Status422UnprocessableEntity, extensions: ProblemCode("invalid_transition"));
    }
    await db.SaveChangesAsync();
    return Results.Ok(ClaimView.Of(claim));
});

app.Run();

static Dictionary<string, object?> ProblemCode(string code) => new() { ["code"] = code };

internal sealed record TransitionRequest(string To, string? Actor);

internal sealed record ClaimView(
    Guid Id, string PatientRef, string PayerName, DateOnly ServiceDate, decimal ChargeAmount,
    string DiagnosisCode, string ProcedureCode, string Status)
{
    public static ClaimView Of(Claim c) => new(
        c.Id, c.PatientRef, c.PayerName, c.ServiceDate, c.ChargeAmount,
        c.DiagnosisCode, c.ProcedureCode, c.Status.ToString());
}
