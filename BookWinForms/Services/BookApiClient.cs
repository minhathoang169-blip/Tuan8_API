using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BookWinForms.Models;

namespace BookWinForms.Services;

internal sealed class BookApiClient : IDisposable
{
    private readonly HttpClient _httpClient;

    public BookApiClient()
    {
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:9999/"),
            Timeout = TimeSpan.FromSeconds(20)
        };
    }

    public async Task<List<CategoryItem>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync("api/categories", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var categories = await response.Content.ReadFromJsonAsync<List<CategoryItem>>(cancellationToken: cancellationToken);
        return categories ?? new List<CategoryItem>();
    }

    public async Task<List<BookItem>> SearchBooksAsync(string? keyword, long? categoryId, CancellationToken cancellationToken = default)
    {
        var queryParts = new List<string>();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            queryParts.Add($"keyword={Uri.EscapeDataString(keyword.Trim())}");
        }

        if (categoryId.HasValue)
        {
            queryParts.Add($"categoryId={categoryId.Value}");
        }

        var url = "api/books/search";
        if (queryParts.Count > 0)
        {
            url += "?" + string.Join("&", queryParts);
        }

        using var response = await _httpClient.GetAsync(url, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var books = await response.Content.ReadFromJsonAsync<List<BookItem>>(cancellationToken: cancellationToken);
        return books ?? new List<BookItem>();
    }

    public async Task CreateBookAsync(CreateBookRequest request, CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        AddStringContent(content, "title", request.Title);
        AddStringContent(content, "author", request.Author);
        AddStringContent(content, "price", request.Price.ToString(CultureInfo.InvariantCulture));
        AddStringContent(content, "quantity", request.Quantity.ToString(CultureInfo.InvariantCulture));
        AddStringContent(content, "categoryId", request.CategoryId.ToString(CultureInfo.InvariantCulture));

        if (request.PublishedYear.HasValue)
        {
            AddStringContent(content, "publishedYear", request.PublishedYear.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (!string.IsNullOrWhiteSpace(request.Description))
        {
            AddStringContent(content, "description", request.Description);
        }

        FileStream? fileStream = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(request.ImageFilePath))
            {
                fileStream = File.OpenRead(request.ImageFilePath);
                var streamContent = new StreamContent(fileStream);
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(GetMimeType(request.ImageFilePath));
                content.Add(streamContent, "imageFile", Path.GetFileName(request.ImageFilePath));
            }

            using var response = await _httpClient.PostAsync("api/books", content, cancellationToken);
            await EnsureSuccessAsync(response, cancellationToken);
        }
        finally
        {
            fileStream?.Dispose();
        }
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }

    private static void AddStringContent(MultipartFormDataContent content, string name, string value)
    {
        content.Add(new StringContent(value), name);
    }

    private static string GetMimeType(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var details = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(details))
        {
            details = response.ReasonPhrase ?? "Khong co noi dung loi tu API.";
        }

        throw new InvalidOperationException($"BookAPI tra ve loi {(int)response.StatusCode}: {details}");
    }
}
