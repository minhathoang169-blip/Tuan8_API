using BookApi.DTOs;
using BookApi.Models;
using BookApi.Repositories;
using BookApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookApi.Controllers;

[ApiController]
[Route("api/books")]
public sealed class BooksController : ControllerBase
{
    private readonly BookRepository _bookRepository;
    private readonly CategoryRepository _categoryRepository;
    private readonly IImageStorageService _imageStorageService;

    public BooksController(
        BookRepository bookRepository,
        CategoryRepository categoryRepository,
        IImageStorageService imageStorageService)
    {
        _bookRepository = bookRepository;
        _categoryRepository = categoryRepository;
        _imageStorageService = imageStorageService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BookResponse>>> SearchAsync([FromQuery] BookSearchRequest request)
    {
        var books = await _bookRepository.SearchAsync(request.Keyword, request.CategoryId);
        return Ok(books.Select(book => ToResponse(book, Request)).ToList());
    }

    [HttpGet("search")]
    public async Task<ActionResult<IReadOnlyList<BookResponse>>> SearchByKeywordAsync([FromQuery] BookSearchRequest request)
    {
        var books = await _bookRepository.SearchAsync(request.Keyword, request.CategoryId);
        return Ok(books.Select(book => ToResponse(book, Request)).ToList());
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<BookResponse>> GetByIdAsync(long id)
    {
        var book = await _bookRepository.GetByIdAsync(id);
        if (book is null)
        {
            return NotFound(new { message = $"Khong tim thay sach co id = {id}." });
        }

        return Ok(ToResponse(book, Request));
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<BookResponse>> CreateAsync([FromForm] BookUpsertRequest request, CancellationToken cancellationToken)
    {
        if (!await _categoryRepository.ExistsAsync(request.CategoryId!.Value))
        {
            return BadRequest(new { message = "CategoryId khong ton tai." });
        }

        string? uploadedImagePath = null;

        try
        {
            uploadedImagePath = await _imageStorageService.SaveImageAsync(request.ImageFile, cancellationToken);

            var newBook = new Book
            {
                Title = request.Title.Trim(),
                Author = request.Author.Trim(),
                Price = request.Price,
                Quantity = request.Quantity,
                PublishedYear = request.PublishedYear,
                Description = NormalizeText(request.Description),
                ImagePath = uploadedImagePath,
                CategoryId = request.CategoryId.Value
            };

            var createdId = await _bookRepository.CreateAsync(newBook);
            var createdBook = await _bookRepository.GetByIdAsync(createdId);

            return Created($"/api/books/{createdId}", ToResponse(createdBook!, Request));
        }
        catch
        {
            _imageStorageService.DeleteImage(uploadedImagePath);
            throw;
        }
    }

    [HttpPut("{id:long}")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<BookResponse>> UpdateAsync(long id, [FromForm] BookUpsertRequest request, CancellationToken cancellationToken)
    {
        var existingBook = await _bookRepository.GetByIdAsync(id);
        if (existingBook is null)
        {
            return NotFound(new { message = $"Khong tim thay sach co id = {id}." });
        }

        if (!await _categoryRepository.ExistsAsync(request.CategoryId!.Value))
        {
            return BadRequest(new { message = "CategoryId khong ton tai." });
        }

        var imagePathToSave = existingBook.ImagePath;
        string? newUploadedImagePath = null;

        if (request.ImageFile is not null && request.ImageFile.Length > 0)
        {
            newUploadedImagePath = await _imageStorageService.SaveImageAsync(request.ImageFile, cancellationToken);
            imagePathToSave = newUploadedImagePath;
        }
        else if (request.RemoveCurrentImage)
        {
            imagePathToSave = null;
        }

        var updatedBook = new Book
        {
            Id = id,
            Title = request.Title.Trim(),
            Author = request.Author.Trim(),
            Price = request.Price,
            Quantity = request.Quantity,
            PublishedYear = request.PublishedYear,
            Description = NormalizeText(request.Description),
            ImagePath = imagePathToSave,
            CategoryId = request.CategoryId.Value
        };

        try
        {
            await _bookRepository.UpdateAsync(updatedBook);
        }
        catch
        {
            _imageStorageService.DeleteImage(newUploadedImagePath);
            throw;
        }

        if (newUploadedImagePath is not null && !string.IsNullOrWhiteSpace(existingBook.ImagePath))
        {
            _imageStorageService.DeleteImage(existingBook.ImagePath);
        }
        else if (request.RemoveCurrentImage && !string.IsNullOrWhiteSpace(existingBook.ImagePath))
        {
            _imageStorageService.DeleteImage(existingBook.ImagePath);
        }

        var savedBook = await _bookRepository.GetByIdAsync(id);
        return Ok(ToResponse(savedBook!, Request));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteAsync(long id)
    {
        var existingBook = await _bookRepository.GetByIdAsync(id);
        if (existingBook is null)
        {
            return NotFound(new { message = $"Khong tim thay sach co id = {id}." });
        }

        await _bookRepository.DeleteAsync(id);
        _imageStorageService.DeleteImage(existingBook.ImagePath);

        return NoContent();
    }

    private BookResponse ToResponse(Book book, HttpRequest request)
    {
        return new BookResponse
        {
            Id = book.Id,
            Title = book.Title,
            Author = book.Author,
            Price = book.Price,
            Quantity = book.Quantity,
            PublishedYear = book.PublishedYear,
            Description = book.Description,
            CategoryId = book.CategoryId,
            CategoryName = book.CategoryName,
            ImagePath = book.ImagePath,
            ImageUrl = _imageStorageService.BuildImageUrl(request, book.ImagePath),
            CreatedAt = book.CreatedAt
        };
    }

    private static string? NormalizeText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
