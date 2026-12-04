using Core.Domain;
using global::Contracts;

namespace Api.Contracts;

internal static class SaveBookRequestMapper
{
    public static Book ToBook(this SaveBookRequest request, string id) =>
        Book.Create(id,
            request.Isbn ?? throw new ArgumentException("ISBN обов'язковий.", nameof(request)),
            request.Title ?? throw new ArgumentException("Назва обов'язкова.", nameof(request)),
            request.Year, request.Author);
}
