using BookApi.Database;
using BookApi.Repositories;
using BookApi.Services;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://localhost:9999");
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddControllers();
builder.Services.AddSingleton<SqlServerConnectionFactory>();
builder.Services.AddSingleton<IImageStorageService, ImageStorageService>();
builder.Services.AddScoped<BookRepository>();
builder.Services.AddScoped<CategoryRepository>();

var app = builder.Build();

await DatabaseInitializer.InitializeAsync(app.Services, app.Logger);

var contentFolder = Path.Combine(app.Environment.ContentRootPath, "Content");
var imageFolder = Path.Combine(contentFolder, "ImageBooks");
Directory.CreateDirectory(imageFolder);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(contentFolder),
    RequestPath = "/Content"
});

app.MapGet("/", () => Results.Ok(new
{
    message = "BookAPI is running on http://localhost:9999",
    database = "SQL Server",
    endpoints = new[]
    {
        "/api/books",
        "/api/books/search",
        "/api/categories"
    }
}));

app.MapControllers();

app.Run();
