using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using TaskManagerMcp.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter())); ;
builder.Services.AddOpenApi();

var dataDir = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "TaskManagerMcp");
Directory.CreateDirectory(dataDir);
var dbPath = Path.Combine(dataDir, "tasks.db");
builder.Services.AddDbContext<TaskDbContext>(opt =>
{
    opt.UseSqlite($"Data Source ={dbPath}");
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
    await db.Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

await app.RunAsync();
