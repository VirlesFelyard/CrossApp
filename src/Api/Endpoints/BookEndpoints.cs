using Api.Contracts;
using Api.Validation;
using Core.Abstractions;
using global::Contracts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class BookEndpoints
{
    public static void MapBooks(this WebApplication app)
    {
        var group = app.MapGroup("/api/v1/books").WithTags("Books");

        group.MapGet("", async Task<Results<Ok<BookDto[]>, Ok<PagedBooksResponse>, ValidationProblem>> (
            string? author, int? page, int? pageSize, string? search, string? sort,
            IAsyncBookCatalogStore store, CancellationToken cancellationToken) =>
        {
            if (page is <= 0)
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["page"] = ["Номер сторінки повинен бути додатним."]
                });

            if (pageSize is <= 0)
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["pageSize"] = ["Розмір сторінки повинен бути додатним."]
                });

            var books = await store.ListAsync(cancellationToken);
            var filtered = books
                .Where(entry => string.IsNullOrWhiteSpace(author) ||
                    (entry.Book.Author?.Contains(author, StringComparison.OrdinalIgnoreCase) ?? false))
                .Where(entry => string.IsNullOrWhiteSpace(search) ||
                    entry.Book.Isbn.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    entry.Book.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    (entry.Book.Author?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));

            bool paged = page is not null || pageSize is not null || search is not null;
            IEnumerable<BookCatalogEntry> ordered = sort switch
            {
                "title" => filtered.OrderBy(entry => entry.Book.Title, StringComparer.OrdinalIgnoreCase),
                "-title" => filtered.OrderByDescending(entry => entry.Book.Title, StringComparer.OrdinalIgnoreCase),
                "author" => filtered.OrderBy(entry => entry.Book.Author, StringComparer.OrdinalIgnoreCase),
                "-author" => filtered.OrderByDescending(entry => entry.Book.Author, StringComparer.OrdinalIgnoreCase),
                "year" => filtered.OrderBy(entry => entry.Book.Year),
                "-year" => filtered.OrderByDescending(entry => entry.Book.Year),
                _ => paged ? filtered.OrderBy(entry => entry.Book.Id, StringComparer.OrdinalIgnoreCase) : filtered
            };

            cancellationToken.ThrowIfCancellationRequested();
            if (!paged)
                return TypedResults.Ok(ordered.Select(entry => entry.ToDto()).ToArray());

            int currentPage = page ?? 1;
            int currentPageSize = pageSize ?? 20;
            var sorted = ordered.ToArray();
            long offset = ((long)currentPage - 1) * currentPageSize;
            var items = sorted
                .Skip((int)Math.Min(offset, int.MaxValue))
                .Take(currentPageSize)
                .Select(entry => entry.ToDto())
                .ToArray();

            return TypedResults.Ok(new PagedBooksResponse(items, sorted.Length));
        });

        group.MapGet("/{id}", async Task<Results<Ok<BookDto>, ProblemHttpResult>> (
            string id, IAsyncBookCatalogStore store, CancellationToken cancellationToken) =>
        {
            var entry = await store.GetByIdAsync(id, cancellationToken);
            if (entry is null)
                return TypedResults.Problem(statusCode: StatusCodes.Status404NotFound,
                    title: "Книгу не знайдено.", detail: $"Книгу з ID {id} не знайдено.");

            return TypedResults.Ok(entry.ToDto());
        }).ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", async Task<Results<Created<BookDto>, ValidationProblem, ProblemHttpResult>> (
            SaveBookRequest request, IAsyncBookCatalogStore store, CancellationToken cancellationToken) =>
        {
            var book = request.ToBook(Guid.NewGuid().ToString("N"));

            if (!await store.AddAsync(book, request.Copies, cancellationToken))
                return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict,
                    title: "Конфлікт даних.", detail: "Книга з таким ISBN вже існує.");

            return TypedResults.Created($"/api/v1/books/{book.Id}",
                new BookCatalogEntry(book, request.Copies).ToDto());
        }).AddEndpointFilter<SaveBookValidationFilter>()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", async Task<Results<Ok<BookDto>, ProblemHttpResult, ValidationProblem>> (
            string id, SaveBookRequest request, IAsyncBookCatalogStore store,
            CancellationToken cancellationToken) =>
        {
            var replacement = request.ToBook(id);

            if (!await store.UpdateAsync(replacement, request.Copies, cancellationToken))
                return TypedResults.Problem(statusCode: StatusCodes.Status404NotFound,
                    title: "Книгу не знайдено.", detail: $"Книгу з ID {id} не знайдено.");

            return TypedResults.Ok(
                new BookCatalogEntry(replacement, request.Copies).ToDto());
        }).AddEndpointFilter<SaveBookValidationFilter>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id}", async Task<Results<NoContent, ProblemHttpResult>> (
            string id, IAsyncBookCatalogStore store, CancellationToken cancellationToken) =>
        {
            if (!await store.DeleteAsync(id, cancellationToken))
                return TypedResults.Problem(statusCode: StatusCodes.Status404NotFound,
                    title: "Книгу не знайдено.", detail: $"Книгу з ID {id} не знайдено.");

            return TypedResults.NoContent();
        }).ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
