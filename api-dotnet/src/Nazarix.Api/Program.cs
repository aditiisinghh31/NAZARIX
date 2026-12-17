using Nazarix.Api;
using Nazarix.Infrastructure.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.AddNazarixApi();

var app = builder.Build();
app.UseNazarixApi();
await app.Services.ApplyStartupDatabaseTasksAsync(app.Configuration);

try
{
    app.Run();
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;
