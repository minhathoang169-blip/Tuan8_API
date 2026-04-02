using System.ComponentModel.DataAnnotations;

namespace BookApi.DTOs;

public sealed class BookSearchRequest
{
    public string? Keyword { get; set; }

    public long? CategoryId { get; set; }
}

public sealed class BookUpsertRequest
{
    [Required(ErrorMessage = "Ten sach khong duoc de trong.")]
    [StringLength(200, ErrorMessage = "Ten sach toi da 200 ky tu.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tac gia khong duoc de trong.")]
    [StringLength(150, ErrorMessage = "Ten tac gia toi da 150 ky tu.")]
    public string Author { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "Gia sach phai lon hon hoac bang 0.")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "So luong phai lon hon hoac bang 0.")]
    public int Quantity { get; set; }

    [Required(ErrorMessage = "CategoryId khong duoc de trong.")]
    public long? CategoryId { get; set; }

    [Range(1000, 9999, ErrorMessage = "Nam xuat ban khong hop le.")]
    public int? PublishedYear { get; set; }

    [StringLength(2000, ErrorMessage = "Mo ta toi da 2000 ky tu.")]
    public string? Description { get; set; }

    public bool RemoveCurrentImage { get; set; }

    public IFormFile? ImageFile { get; set; }
}

public sealed class BookResponse
{
    public long Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int Quantity { get; set; }

    public int? PublishedYear { get; set; }

    public string? Description { get; set; }

    public long CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public string? ImagePath { get; set; }

    public string? ImageUrl { get; set; }

    public DateTime CreatedAt { get; set; }
}

