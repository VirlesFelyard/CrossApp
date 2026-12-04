using System.Net;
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
        var url = QueryHelpers.AddQueryString("api/v1/books", new Dictionary<string, string?>
        {
            ["author"] = string.IsNullOrWhiteSpace(author) ? null : author.Trim(),
            ["sort"] = string.IsNullOrWhiteSpace(sort) ? null : sort
        });
        using var response = await http.GetAsync(url, ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<List<BookDto>>(ct)
            ?? throw new JsonException(InvalidResponseMessage);
    }

    public async Task<BookDto> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/v1/books/{Uri.EscapeDataString(id)}", ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<BookDto>(ct)
            ?? throw new JsonException(InvalidResponseMessage);
    }

    public Task<ApiResult> CreateAsync(SaveBookRequest model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/v1/books", model, ct);

    public Task<ApiResult> UpdateAsync(string id, SaveBookRequest model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/v1/books/{Uri.EscapeDataString(id)}", model, ct);

    public Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Delete, $"api/v1/books/{Uri.EscapeDataString(id)}", null, ct);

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

            var problem = await ReadProblemAsync(response, ct);
            var message = GetProblemMessage(problem, response.StatusCode);
            if (response.StatusCode == HttpStatusCode.BadRequest && problem?.Errors is { Count: > 0 })
                return new ApiResult(false, "Дані не пройшли серверну перевірку. Виправте поля форми.", problem.Errors);

            return new ApiResult(false, message);
        }
        catch (HttpRequestException exception)
        {
            return new ApiResult(false, exception.StatusCode is not null
                ? exception.Message
                : UnavailableMessage);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new ApiResult(false, TimeoutMessage);
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        var problem = await ReadProblemAsync(response, ct);
        throw new HttpRequestException(GetProblemMessage(problem, response.StatusCode), null, response.StatusCode);
    }

    private static string GetProblemMessage(ProblemResponse? problem, HttpStatusCode status)
    {
        if (!string.IsNullOrWhiteSpace(problem?.Detail))
            return problem.Detail;

        if (!string.IsNullOrWhiteSpace(problem?.Title))
            return problem.Title;

        return $"Api повернув помилку HTTP {(int)status}.";
    }

    private static async Task<ProblemResponse?> ReadProblemAsync(
        HttpResponseMessage response, CancellationToken ct)
    {
        if (response.Content.Headers.ContentLength == 0)
            return null;

        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemResponse>(ct);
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
