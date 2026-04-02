using BookApi.Database;
using BookApi.Models;
using Microsoft.Data.SqlClient;

namespace BookApi.Repositories;

public sealed class BookRepository
{
    private readonly SqlServerConnectionFactory _connectionFactory;

    public BookRepository(SqlServerConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<Book>> SearchAsync(string? keyword, long? categoryId)
    {
        var books = new List<Book>();

        await using var connection = await _connectionFactory.OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT b.id,
                   b.title,
                   b.author,
                   b.price,
                   b.quantity,
                   b.published_year,
                   b.description,
                   b.image_path,
                   b.category_id,
                   b.created_at,
                   c.name AS category_name
            FROM dbo.book AS b
            INNER JOIN dbo.category AS c ON c.id = b.category_id
            WHERE (@keyword = N'' OR b.title LIKE N'%' + @keyword + N'%' OR b.author LIKE N'%' + @keyword + N'%' OR c.name LIKE N'%' + @keyword + N'%')
              AND (@categoryId IS NULL OR b.category_id = @categoryId)
            ORDER BY b.id DESC;
            """;
        command.Parameters.AddWithValue("@keyword", keyword?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("@categoryId", categoryId.HasValue ? categoryId.Value : DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            books.Add(MapBook(reader));
        }

        return books;
    }

    public async Task<Book?> GetByIdAsync(long id)
    {
        await using var connection = await _connectionFactory.OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT b.id,
                   b.title,
                   b.author,
                   b.price,
                   b.quantity,
                   b.published_year,
                   b.description,
                   b.image_path,
                   b.category_id,
                   b.created_at,
                   c.name AS category_name
            FROM dbo.book AS b
            INNER JOIN dbo.category AS c ON c.id = b.category_id
            WHERE b.id = @id;
            """;
        command.Parameters.AddWithValue("@id", id);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapBook(reader) : null;
    }

    public async Task<long> CreateAsync(Book book)
    {
        await using var connection = await _connectionFactory.OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO dbo.book (title, author, price, quantity, published_year, description, image_path, category_id)
            VALUES (@title, @author, @price, @quantity, @publishedYear, @description, @imagePath, @categoryId);
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);
            """;

        FillBookParameters(command, book);

        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt64(result);
    }

    public async Task<bool> UpdateAsync(Book book)
    {
        await using var connection = await _connectionFactory.OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE dbo.book
            SET title = @title,
                author = @author,
                price = @price,
                quantity = @quantity,
                published_year = @publishedYear,
                description = @description,
                image_path = @imagePath,
                category_id = @categoryId
            WHERE id = @id;
            """;

        command.Parameters.AddWithValue("@id", book.Id);
        FillBookParameters(command, book);

        return await command.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteAsync(long id)
    {
        await using var connection = await _connectionFactory.OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.book WHERE id = @id;";
        command.Parameters.AddWithValue("@id", id);

        return await command.ExecuteNonQueryAsync() > 0;
    }

    private static void FillBookParameters(SqlCommand command, Book book)
    {
        command.Parameters.AddWithValue("@title", book.Title);
        command.Parameters.AddWithValue("@author", book.Author);
        command.Parameters.AddWithValue("@price", book.Price);
        command.Parameters.AddWithValue("@quantity", book.Quantity);
        command.Parameters.AddWithValue("@publishedYear", (object?)book.PublishedYear ?? DBNull.Value);
        command.Parameters.AddWithValue("@description", (object?)book.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("@imagePath", (object?)book.ImagePath ?? DBNull.Value);
        command.Parameters.AddWithValue("@categoryId", book.CategoryId);
    }

    private static Book MapBook(SqlDataReader reader)
    {
        return new Book
        {
            Id = reader.GetInt64(reader.GetOrdinal("id")),
            Title = reader.GetString(reader.GetOrdinal("title")),
            Author = reader.GetString(reader.GetOrdinal("author")),
            Price = reader.GetDecimal(reader.GetOrdinal("price")),
            Quantity = reader.GetInt32(reader.GetOrdinal("quantity")),
            PublishedYear = reader.IsDBNull(reader.GetOrdinal("published_year"))
                ? null
                : reader.GetInt32(reader.GetOrdinal("published_year")),
            Description = reader.IsDBNull(reader.GetOrdinal("description"))
                ? null
                : reader.GetString(reader.GetOrdinal("description")),
            ImagePath = reader.IsDBNull(reader.GetOrdinal("image_path"))
                ? null
                : reader.GetString(reader.GetOrdinal("image_path")),
            CategoryId = reader.GetInt64(reader.GetOrdinal("category_id")),
            CategoryName = reader.GetString(reader.GetOrdinal("category_name")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"))
        };
    }
}
