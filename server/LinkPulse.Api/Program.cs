using LinkPulse.Api;
using LinkPulse.Api.Data;
using LinkPulse.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

const string CorsPolicyName = "BlazorClient";

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "https://localhost:7028", "http://localhost:5261" };

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo
    {
        Title = "LinkPulse API",
        Version = "v1",
        Description = "Encurtador de URLs com analytics de cliques.",
    });
});

var connectionString = builder.Configuration.GetConnectionString("LinkPulseDb") ?? "Data Source=linkpulse.db";
builder.Services.AddDbContext<LinkPulseDbContext>(options => options.UseSqlite(connectionString));

builder.Services.AddScoped<LinkService>();
builder.Services.AddSingleton<IClickEventQueue, ClickEventQueue>();
builder.Services.AddHostedService<ClickEventBackgroundService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
    db.Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "LinkPulse API v1");
});

app.UseCors(CorsPolicyName);

app.MapGet("/", () => Results.Ok(new { service = "LinkPulse API", status = "ok" }));

var api = app.MapGroup("/api/links");

// POST /api/links - cria um link curto a partir de uma URL longa
api.MapPost("/", async (CreateShortLinkRequest request, LinkService linkService, HttpRequest httpRequest, CancellationToken ct) =>
{
    if (!UrlValidator.IsValidHttpUrl(request.Url))
    {
        return Results.BadRequest(new { error = "A URL informada é inválida. Utilize uma URL http:// ou https:// absoluta." });
    }

    var link = await linkService.CreateShortLinkAsync(request.Url, ct);
    var shortUrl = BuildShortUrl(httpRequest, link.Code);

    return Results.Created($"/api/links/{link.Code}", new ShortLinkResponse(link.Code, link.OriginalUrl, shortUrl, link.CreatedAtUtc));
})
.WithName("CreateShortLink");

// GET /api/links - lista os links criados com contagem de cliques
api.MapGet("/", async (LinkPulseDbContext db, HttpRequest httpRequest, CancellationToken ct) =>
{
    var links = await db.ShortLinks
        .OrderByDescending(l => l.CreatedAtUtc)
        .Select(l => new ShortLinkSummaryResponse(
            l.Code,
            l.OriginalUrl,
            "",
            l.CreatedAtUtc,
            l.Clicks.Count))
        .ToListAsync(ct);

    var result = links.Select(l => l with { ShortUrl = BuildShortUrl(httpRequest, l.Code) });

    return Results.Ok(result);
})
.WithName("ListShortLinks");

// GET /api/links/{code}/stats - série temporal de cliques (últimos 30 dias) e total
api.MapGet("/{code}/stats", async (string code, LinkPulseDbContext db, CancellationToken ct) =>
{
    var link = await db.ShortLinks.AsNoTracking().FirstOrDefaultAsync(l => l.Code == code, ct);
    if (link is null)
    {
        return Results.NotFound(new { error = $"Nenhum link encontrado com o código '{code}'." });
    }

    var timestamps = await db.ClickEvents
        .Where(c => c.ShortLinkId == link.Id)
        .Select(c => c.TimestampUtc)
        .ToListAsync(ct);

    var stats = LinkStatsCalculator.BuildDailySeries(timestamps, DateOnly.FromDateTime(DateTime.UtcNow));

    var response = new LinkStatsResponse(
        link.Code,
        stats.TotalClicks,
        stats.DailySeries.Select(d => new DailyClickCountResponse(d.Date.ToString("yyyy-MM-dd"), d.Count)).ToList());

    return Results.Ok(response);
})
.WithName("GetShortLinkStats");

// GET /{code} - redireciona para a URL original e registra o clique de forma assíncrona/não-bloqueante
app.MapGet("/{code}", async (string code, LinkService linkService, IClickEventQueue clickQueue, HttpRequest httpRequest, CancellationToken ct) =>
{
    if (!ShortCodeGenerator.IsValidCode(code))
    {
        return Results.NotFound();
    }

    var targetUrl = await linkService.GetTargetUrlAsync(code, ct);
    if (targetUrl is null)
    {
        return Results.NotFound();
    }

    // Enqueue the click for background persistence instead of awaiting a DB write here,
    // so the redirect is returned to the user immediately.
    var referrer = httpRequest.Headers.Referer.FirstOrDefault();
    clickQueue.Enqueue(new PendingClick(code, DateTime.UtcNow, referrer));

    return Results.Redirect(targetUrl, permanent: false);
})
.WithName("RedirectShortLink");

app.Run();

static string BuildShortUrl(HttpRequest request, string code)
{
    var scheme = request.Scheme;
    var host = request.Host;
    return $"{scheme}://{host}/{code}";
}

// Exposes Program for WebApplicationFactory-based integration tests.
public partial class Program { }
