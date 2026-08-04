using GuruAI.API.Data;
using GuruAI.API.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<ISeedImporter, SeedImporter>();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.MapPost("/import/seed", async (ISeedImporter seedImporter) =>
{
    var seedFilePath = Path.Combine(Directory.GetCurrentDirectory(), "Seed", "bab1.json");
    var result = await seedImporter.ImportFromJsonAsync(seedFilePath);
    return Results.Ok(result);
})
.WithName("ImportSeed");

// Read endpoints for chapters/sections/contents
app.MapGet("/chapters", async (AppDbContext db) =>
{
    var chapters = await db.Chapters
        .Include(c => c.Sections!)
            .ThenInclude(s => s.Contents!)
        .OrderBy(c => c.OrderNumber)
        .Select(c => new {
            c.Id,
            c.Title,
            c.Description,
            c.OrderNumber,
            c.EstimatedHours,
            c.CoverImage,
            Sections = c.Sections.OrderBy(s => s.OrderNumber).Select(s => new {
                s.Id,
                s.Title,
                Type = s.Type.ToString(),
                s.OrderNumber,
                Contents = s.Contents.OrderBy(ct => ct.OrderNumber).Select(ct => new {
                    ct.Id,
                    ct.Title,
                    ContentType = ct.ContentType.ToString(),
                    ct.Body,
                    ct.OrderNumber,
                    ct.StartPage,
                    ct.EndPage
                })
            })
        })
        .ToListAsync();

    return Results.Ok(chapters);
}).WithName("GetChapters");

app.MapGet("/chapters/{id}", async (int id, AppDbContext db) =>
{
    var chapter = await db.Chapters
        .Where(c => c.Id == id)
        .Include(c => c.Sections!)
            .ThenInclude(s => s.Contents!)
        .Select(c => new {
            c.Id,
            c.Title,
            c.Description,
            c.OrderNumber,
            c.EstimatedHours,
            c.CoverImage,
            Sections = c.Sections.OrderBy(s => s.OrderNumber).Select(s => new {
                s.Id,
                s.Title,
                Type = s.Type.ToString(),
                s.OrderNumber,
                Contents = s.Contents.OrderBy(ct => ct.OrderNumber).Select(ct => new {
                    ct.Id,
                    ct.Title,
                    ContentType = ct.ContentType.ToString(),
                    ct.Body,
                    ct.OrderNumber,
                    ct.StartPage,
                    ct.EndPage
                })
            })
        })
        .SingleOrDefaultAsync();

    return chapter is null ? Results.NotFound() : Results.Ok(chapter);
}).WithName("GetChapterById");

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
