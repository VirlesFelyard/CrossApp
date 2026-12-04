using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Api.Tests;

public sealed class BookApiTests
{
    [Fact]
    public async Task PostBookThenGetLocationReturns201And200()
    {
        var directory = Directory.CreateTempSubdirectory("crossapp-tests-");

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(directory.FullName, "app.db"),
            Pooling = false
        }.ToString();

        try
        {
            using var factory = new TestApiFactory(connectionString);
            using var client = factory.CreateClient();

            using var created = await client.PostAsJsonAsync("/api/v1/books", new
            {
                isbn = "9786171234567",
                title = "Тестова книга",
                author = "Тестовий автор",
                year = 2024,
                copies = 2
            });

            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var location = Assert.IsType<Uri>(created.Headers.Location);

            using var found = await client.GetAsync(location);
            Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class TestApiFactory(string connectionString)
        : WebApplicationFactory<Program>
    {
        protected override IHost CreateHost(IHostBuilder builder)
        {
            builder.ConfigureHostConfiguration(config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:AppDb"] = connectionString
                    }));

            return base.CreateHost(builder);
        }
    }
}
