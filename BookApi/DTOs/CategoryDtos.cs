using System.ComponentModel.DataAnnotations;

namespace BookApi.DTOs;

public sealed class CategoryUpsertRequest
{
    [Required(ErrorMessage = "Ten the loai khong duoc de trong.")]
    [StringLength(100, ErrorMessage = "Ten the loai toi da 100 ky tu.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Mo ta toi da 500 ky tu.")]
    public string? Description { get; set; }
}

public sealed class CategoryResponse
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}
