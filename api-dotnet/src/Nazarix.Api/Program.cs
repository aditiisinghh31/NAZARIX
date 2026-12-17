using Nazarix.Api;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.AddNazarixApi();

var app = builder.Build();
app.UseNazarixApi();

try
{
    app.Run();
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;
