namespace BookWinForms.Models;

internal sealed class CategoryItem
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}

internal sealed class BookItem
{
    public long Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int Quantity { get; set; }

    public int? PublishedYear { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }
}

internal sealed class CreateBookRequest
{
    public string Title { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int Quantity { get; set; }

    public int? PublishedYear { get; set; }

    public long CategoryId { get; set; }

    public string? Description { get; set; }

    public string? ImageFilePath { get; set; }
}
