using Core.Domain;

namespace Core.Abstractions;

public interface ICatalogImporter
{
    IAsyncEnumerable<Book> LoadAsync(
        string path,
        IProgress<int>? progress = null,
        CancellationToken ct = default);
}
