using TerminalDictionary;
using TerminalDictionary.Data;
using TerminalDictionary.Logging;
using TerminalDictionary.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Console;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole(options =>
{
    options.FormatterName = StructuredConsoleFormatter.FormatterName;
});
builder.Logging.AddConsoleFormatter<StructuredConsoleFormatter, ConsoleFormatterOptions>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found in configuration.");

builder.Services.AddDbContextFactory<TerminalDictionaryDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<ITerminalImportService, TerminalImportService>();
builder.Services.AddScoped<IOfficeRepository, OfficeRepository>();

builder.Services.AddHostedService<TerminalImportWorker>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title       = "Terminal Dictionary API",
        Version     = "v1",
        Description = "Справочник терминалов"
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Terminal Dictionary API v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseRouting();
app.MapControllers();

await app.RunAsync();
