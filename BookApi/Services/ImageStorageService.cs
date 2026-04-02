namespace BookApi.Services;

public interface IImageStorageService
{
    void EnsureFolders();

    Task<string?> SaveImageAsync(IFormFile? file, CancellationToken cancellationToken = default);

    void DeleteImage(string? relativePath);

    string? BuildImageUrl(HttpRequest request, string? relativePath);
}

public sealed class ImageStorageService : IImageStorageService
{
    private readonly string _contentFolder;
    private readonly string _imageFolder;

    public ImageStorageService(IWebHostEnvironment environment)
    {
        _contentFolder = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "Content"));
        _imageFolder = Path.Combine(_contentFolder, "ImageBooks");
    }

    public void EnsureFolders()
    {
        Directory.CreateDirectory(_contentFolder);
        Directory.CreateDirectory(_imageFolder);
    }

    public async Task<string?> SaveImageAsync(IFormFile? file, CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            return null;
        }

        EnsureFolders();

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension))
        {
            extension = ".bin";
        }

        var token = Guid.NewGuid().ToString("N")[..8];
        var fileName = $"{DateTime.UtcNow:yyyyMMddHHmmss}_{token}{extension}";
        var fullPath = Path.Combine(_imageFolder, fileName);

        await using var fileStream = File.Create(fullPath);
        await file.CopyToAsync(fileStream, cancellationToken);

        return Path.Combine("ImageBooks", fileName).Replace("\\", "/");
    }

    public void DeleteImage(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        var normalizedRelativePath = relativePath.Replace("/", Path.DirectorySeparatorChar.ToString());
        var fullPath = Path.GetFullPath(Path.Combine(_contentFolder, normalizedRelativePath));

        if (!fullPath.StartsWith(_contentFolder, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    public string? BuildImageUrl(HttpRequest request, string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return null;
        }

        var normalizedRelativePath = relativePath.Replace("\\", "/");
        return $"{request.Scheme}://{request.Host}/Content/{normalizedRelativePath}";
    }
}
