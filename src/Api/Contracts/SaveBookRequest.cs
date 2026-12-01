using global::Contracts;
using Core.Domain;

namespace Api.Contracts;

internal static class SaveBookRequestMapper
{
    public static Book ToBook(this SaveBookRequest request, string id) =>
        Book.Create(id, request.Isbn!, request.Title!, request.Year, request.Author);
}
