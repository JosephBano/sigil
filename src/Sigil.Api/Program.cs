// Sigil.Api — composition root.
// Phase 0 skeleton: only the pieces needed for the pipeline to be demonstrable.
// Endpoints arrive in Phase 2 (templates) and Phase 3 (issue / verify).

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Liveness probe. Kept trivial on purpose: it must not touch the database,
// so it stays useful as a "is the process up" signal.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
   .WithName("GetHealth")
   .WithOpenApi();

app.Run();

/// <summary>
/// Top-level statements compile to an internal <c>Program</c>; this makes it visible to
/// <c>WebApplicationFactory&lt;Program&gt;</c> in Sigil.Api.IntegrationTests.
/// </summary>
public partial class Program;
