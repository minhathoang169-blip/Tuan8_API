using BookApi.Services;
using Microsoft.Data.SqlClient;

namespace BookApi.Database;

public static class DatabaseInitializer
{
    private static readonly CategorySeed[] SeedCategories =
    [
        new("Tien hiep", "Tieu thuyet tien hiep, huyen huyen va tu tien."),
        new("Kiem hiep", "Tieu thuyet giang ho, vo hiep va kiem hiep."),
        new("Truyen tranh", "Truyen tranh thieu nhi va truyen tranh giai tri."),
        new("Manga", "Manga Nhat Ban noi tieng.")
    ];

    private static readonly BookSeed[] SeedBooks =
    [
        new("\u004b\u0069\u1ebf\u006d \u004c\u0061\u0069", "Phong Hoa Hi Chu Hau", 220000m, 15, 2017, "Tieu thuyet tien hiep noi tieng, boi canh rong lon va nhieu tuyen nhan vat.", "ImageBooks/kiem-lai.png", "Tien hiep"),
        new("\u0110\u1ea1o \u0051\u0075\u1ef7 \u0044\u1ecb \u0054\u0069\u00ea\u006e", "Ho Vi", 210000m, 11, 2021, "Tieu thuyet huyen di, khong khi quy di va nhieu tinh tiet bat ngo.", "ImageBooks/dao-quy-di-tien.png", "Tien hiep"),
        new("\u0054\u0075\u0079\u1ebf\u0074 \u0054\u0072\u0075\u006e\u0067 \u0048\u00e3\u006e \u0110\u0061\u006f \u0048\u00e0\u006e\u0068", "Phong Hoa Hi Chu Hau", 235000m, 9, 2012, "Tac pham kiem hiep noi bat voi hanh trinh giang ho va chinh tri trieu dinh.", "ImageBooks/tuyet-trung-han-dao-hanh.png", "Kiem hiep"),
        new("Doraemon", "Fujiko F. Fujio", 89000m, 25, 1969, "Bo truyen tranh kinh dien gan lien voi tuoi tho cua nhieu the he.", "ImageBooks/doraemon.png", "Truyen tranh"),
        new("Naruto", "Masashi Kishimoto", 125000m, 18, 1999, "Manga noi tieng ve hanh trinh cua ninja Naruto Uzumaki.", "ImageBooks/naruto.png", "Manga")
    ];

    public static async Task InitializeAsync(IServiceProvider services, ILogger logger)
    {
        using var scope = services.CreateScope();
        var connectionFactory = scope.ServiceProvider.GetRequiredService<SqlServerConnectionFactory>();
        var imageStorageService = scope.ServiceProvider.GetRequiredService<IImageStorageService>();

        imageStorageService.EnsureFolders();

        await EnsureDatabaseExistsAsync(connectionFactory);

        await using var connection = await connectionFactory.OpenConnectionAsync();
        await EnsureSchemaAsync(connection);
        await RemoveLegacySeedDataAsync(connection);
        await EnsureSeedDataAsync(connection);

        logger.LogInformation("SQL Server database for BookApi has been initialized.");
    }

    private static async Task EnsureDatabaseExistsAsync(SqlServerConnectionFactory connectionFactory)
    {
        await using var connection = await connectionFactory.OpenMasterConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            IF DB_ID(N'BookStoreDb') IS NULL
            BEGIN
                CREATE DATABASE [BookStoreDb];
            END;
            """;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task EnsureSchemaAsync(SqlConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            IF OBJECT_ID(N'dbo.category', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.category (
                    id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    name NVARCHAR(100) NOT NULL,
                    description NVARCHAR(500) NULL,
                    CONSTRAINT UQ_category_name UNIQUE (name)
                );
            END;

            IF OBJECT_ID(N'dbo.book', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.book (
                    id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    title NVARCHAR(200) NOT NULL,
                    author NVARCHAR(150) NOT NULL,
                    price DECIMAL(18,2) NOT NULL,
                    quantity INT NOT NULL,
                    published_year INT NULL,
                    description NVARCHAR(2000) NULL,
                    image_path NVARCHAR(260) NULL,
                    category_id BIGINT NOT NULL,
                    created_at DATETIME2 NOT NULL CONSTRAINT DF_book_created_at DEFAULT SYSUTCDATETIME(),
                    CONSTRAINT FK_book_category FOREIGN KEY (category_id) REFERENCES dbo.category(id)
                );
            END;

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_book_category_id' AND object_id = OBJECT_ID(N'dbo.book'))
                CREATE INDEX IX_book_category_id ON dbo.book(category_id);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_book_title' AND object_id = OBJECT_ID(N'dbo.book'))
                CREATE INDEX IX_book_title ON dbo.book(title);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_book_author' AND object_id = OBJECT_ID(N'dbo.book'))
                CREATE INDEX IX_book_author ON dbo.book(author);
            """;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task RemoveLegacySeedDataAsync(SqlConnection connection)
    {
        await using var deleteBooksCommand = connection.CreateCommand();
        deleteBooksCommand.CommandText =
            """
            DELETE FROM dbo.book
            WHERE title IN (N'De Men Phieu Luu Ky', N'Clean Code', N'7 Thoi Quen Hieu Qua');
            """;
        await deleteBooksCommand.ExecuteNonQueryAsync();

        await using var deleteCategoriesCommand = connection.CreateCommand();
        deleteCategoriesCommand.CommandText =
            """
            DELETE c
            FROM dbo.category AS c
            WHERE c.name IN (N'Van hoc', N'Cong nghe', N'Ky nang')
              AND NOT EXISTS (SELECT 1 FROM dbo.book AS b WHERE b.category_id = c.id);
            """;
        await deleteCategoriesCommand.ExecuteNonQueryAsync();
    }

    private static async Task EnsureSeedDataAsync(SqlConnection connection)
    {
        foreach (var category in SeedCategories)
        {
            await EnsureCategoryAsync(connection, category);
        }

        foreach (var book in SeedBooks)
        {
            var categoryId = await GetCategoryIdAsync(connection, book.CategoryName);
            await EnsureBookAsync(connection, book, categoryId);
        }
    }

    private static async Task EnsureCategoryAsync(SqlConnection connection, CategorySeed category)
    {
        await using var getCommand = connection.CreateCommand();
        getCommand.CommandText = "SELECT id FROM dbo.category WHERE name = @name;";
        getCommand.Parameters.AddWithValue("@name", category.Name);

        var existingId = await getCommand.ExecuteScalarAsync();
        if (existingId is null)
        {
            await using var insertCommand = connection.CreateCommand();
            insertCommand.CommandText =
                """
                INSERT INTO dbo.category (name, description)
                VALUES (@name, @description);
                """;
            insertCommand.Parameters.AddWithValue("@name", category.Name);
            insertCommand.Parameters.AddWithValue("@description", category.Description);
            await insertCommand.ExecuteNonQueryAsync();
            return;
        }

        await using var updateCommand = connection.CreateCommand();
        updateCommand.CommandText =
            """
            UPDATE dbo.category
            SET description = @description
            WHERE id = @id;
            """;
        updateCommand.Parameters.AddWithValue("@id", Convert.ToInt64(existingId));
        updateCommand.Parameters.AddWithValue("@description", category.Description);
        await updateCommand.ExecuteNonQueryAsync();
    }

    private static async Task<long> GetCategoryIdAsync(SqlConnection connection, string categoryName)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT id FROM dbo.category WHERE name = @name;";
        command.Parameters.AddWithValue("@name", categoryName);

        var result = await command.ExecuteScalarAsync();
        if (result is null)
        {
            throw new InvalidOperationException($"Khong tim thay category seed: {categoryName}");
        }

        return Convert.ToInt64(result);
    }

    private static async Task EnsureBookAsync(SqlConnection connection, BookSeed book, long categoryId)
    {
        await using var getCommand = connection.CreateCommand();
        getCommand.CommandText = "SELECT id FROM dbo.book WHERE title = @title;";
        getCommand.Parameters.AddWithValue("@title", book.Title);

        var existingId = await getCommand.ExecuteScalarAsync();
        if (existingId is null)
        {
            await using var insertCommand = connection.CreateCommand();
            insertCommand.CommandText =
                """
                INSERT INTO dbo.book (title, author, price, quantity, published_year, description, image_path, category_id)
                VALUES (@title, @author, @price, @quantity, @publishedYear, @description, @imagePath, @categoryId);
                """;
            FillBookParameters(insertCommand, book, categoryId);
            await insertCommand.ExecuteNonQueryAsync();
            return;
        }

        await using var updateCommand = connection.CreateCommand();
        updateCommand.CommandText =
            """
            UPDATE dbo.book
            SET author = @author,
                price = @price,
                quantity = @quantity,
                published_year = @publishedYear,
                description = @description,
                image_path = @imagePath,
                category_id = @categoryId
            WHERE id = @id;
            """;
        updateCommand.Parameters.AddWithValue("@id", Convert.ToInt64(existingId));
        FillBookParameters(updateCommand, book, categoryId);
        await updateCommand.ExecuteNonQueryAsync();
    }

    private static void FillBookParameters(SqlCommand command, BookSeed book, long categoryId)
    {
        command.Parameters.AddWithValue("@title", book.Title);
        command.Parameters.AddWithValue("@author", book.Author);
        command.Parameters.AddWithValue("@price", book.Price);
        command.Parameters.AddWithValue("@quantity", book.Quantity);
        command.Parameters.AddWithValue("@publishedYear", book.PublishedYear);
        command.Parameters.AddWithValue("@description", book.Description);
        command.Parameters.AddWithValue("@imagePath", book.ImagePath);
        command.Parameters.AddWithValue("@categoryId", categoryId);
    }

    private sealed record CategorySeed(string Name, string Description);

    private sealed record BookSeed(
        string Title,
        string Author,
        decimal Price,
        int Quantity,
        int PublishedYear,
        string Description,
        string ImagePath,
        string CategoryName);
}
