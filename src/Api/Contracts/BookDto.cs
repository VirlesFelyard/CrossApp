using Core.Abstractions;
using global::Contracts;

namespace Api.Contracts;

internal static class BookDtoMapper
{
    public static BookDto ToDto(this BookCatalogEntry entry) =>
        new(entry.Book.Id, entry.Book.Isbn, entry.Book.Title,
            entry.Book.Author ?? string.Empty, entry.Book.Year, entry.Copies);
}

public sealed record PagedBooksResponse(BookDto[] Items, int Total);
