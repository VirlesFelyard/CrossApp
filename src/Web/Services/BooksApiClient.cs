using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using global::Contracts;
using Microsoft.AspNetCore.WebUtilities;
using Web.Contracts;

namespace Web.Services;

public sealed class BooksApiClient(HttpClient http)
{
    public const string UnavailableMessage = "Api недоступний. Перевірте, чи запущено src/Api.";
    public const string TimeoutMessage = "Api не відповів вчасно. Спробуйте ще раз.";
    public const string InvalidResponseMessage = "Api повернув некоректну відповідь.";

    public async Task<List<BookDto>> ListAsync(string? author, string? sort, CancellationToken ct = default)
    {
        var url = QueryHelpers.AddQueryString("api/books", new Dictionary<string, string?>
        {
            ["author"] = string.IsNullOrWhiteSpace(author) ? null : author.Trim(),
            ["sort"] = string.IsNullOrWhiteSpace(sort) ? null : sort
        });
        return await http.GetFromJsonAsync<List<BookDto>>(url, ct)
            ?? throw new JsonException(InvalidResponseMessage);
    }

    public async Task<BookDto?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/books/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BookDto>(ct)
            ?? throw new JsonException(InvalidResponseMessage);
    }

    public Task<ApiResult> CreateAsync(SaveBookRequest model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/books", model, ct);

    public Task<ApiResult> UpdateAsync(string id, SaveBookRequest model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/books/{Uri.EscapeDataString(id)}", model, ct);

    public Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Delete, $"api/books/{Uri.EscapeDataString(id)}", null, ct);

    private async Task<ApiResult> SendAsync(
        HttpMethod method, string url, SaveBookRequest? model, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (model is not null)
                request.Content = JsonContent.Create(model);
            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Книгу не знайдено. Можливо, її вже видалили.");

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var problem = await ReadProblemAsync(response, ct);
                return new ApiResult(false, method == HttpMethod.Delete
                    ? "Не вдалося видалити книгу: Api відхилив запит."
                    : "Дані не пройшли серверну перевірку. Виправте поля форми.", problem?.Errors);
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var problem = await ReadProblemAsync(response, ct);
                var message = string.IsNullOrWhiteSpace(problem?.Detail)
                    ? (method == HttpMethod.Delete
                        ? "Не вдалося видалити книгу: конфлікт даних."
                        : "Не вдалося зберегти книгу: конфлікт даних. Перевірте, чи не зайнятий ISBN.")
                    : problem.Detail;
                return new ApiResult(false, message);
            }

            return new ApiResult(false, $"Api повернув помилку HTTP {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, UnavailableMessage);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new ApiResult(false, TimeoutMessage);
        }
    }

    private static async Task<ValidationProblemResponse?> ReadProblemAsync(
        HttpResponseMessage response, CancellationToken ct)
    {
        if (response.Content.Headers.ContentLength == 0)
            return null;

        try
        {
            return await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(ct);
        }
        catch (JsonException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }
}
