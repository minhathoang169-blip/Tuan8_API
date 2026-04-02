using BookApi.DTOs;
using BookApi.Models;
using BookApi.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace BookApi.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController : ControllerBase
{
    private readonly CategoryRepository _categoryRepository;

    public CategoriesController(CategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> GetAllAsync()
    {
        var categories = await _categoryRepository.GetAllAsync();
        return Ok(categories.Select(ToResponse).ToList());
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<CategoryResponse>> GetByIdAsync(long id)
    {
        var category = await _categoryRepository.GetByIdAsync(id);
        if (category is null)
        {
            return NotFound(new { message = $"Khong tim thay the loai co id = {id}." });
        }

        return Ok(ToResponse(category));
    }

    [HttpPost]
    public async Task<ActionResult<CategoryResponse>> CreateAsync([FromBody] CategoryUpsertRequest request)
    {
        try
        {
            var createdId = await _categoryRepository.CreateAsync(
                request.Name.Trim(),
                NormalizeText(request.Description));

            var category = await _categoryRepository.GetByIdAsync(createdId);
            return Created($"/api/categories/{createdId}", ToResponse(category!));
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            return Conflict(new { message = "Ten the loai da ton tai." });
        }
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<CategoryResponse>> UpdateAsync(long id, [FromBody] CategoryUpsertRequest request)
    {
        var category = await _categoryRepository.GetByIdAsync(id);
        if (category is null)
        {
            return NotFound(new { message = $"Khong tim thay the loai co id = {id}." });
        }

        try
        {
            await _categoryRepository.UpdateAsync(id, request.Name.Trim(), NormalizeText(request.Description));
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            return Conflict(new { message = "Ten the loai da ton tai." });
        }

        var updated = await _categoryRepository.GetByIdAsync(id);
        return Ok(ToResponse(updated!));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteAsync(long id)
    {
        var category = await _categoryRepository.GetByIdAsync(id);
        if (category is null)
        {
            return NotFound(new { message = $"Khong tim thay the loai co id = {id}." });
        }

        if (await _categoryRepository.HasAnyBooksAsync(id))
        {
            return Conflict(new { message = "Khong the xoa the loai vi van con sach thuoc the loai nay." });
        }

        await _categoryRepository.DeleteAsync(id);
        return NoContent();
    }

    private static CategoryResponse ToResponse(Category category)
    {
        return new CategoryResponse
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description
        };
    }

    private static string? NormalizeText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
