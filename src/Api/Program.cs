using System.Text.Json;
using Api.Endpoints;
using Api.Errors;
using Api.Validation;
using Core.Abstractions;
using FluentValidation;
using global::Contracts;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var webOrigin = builder.Configuration["Cors:WebOrigin"]
    ?? throw new InvalidOperationException("Не задано Cors:WebOrigin.");
builder.Services.AddCors(options => options.AddPolicy("web", policy =>
    policy.WithOrigins(webOrigin).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Instance ??= context.HttpContext.Request.Path.Value);
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddScoped<IValidator<SaveBookRequest>, SaveBookRequestValidator>();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
var rawConnection = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var connectionBuilder = new SqliteConnectionStringBuilder(rawConnection);
var databasePath = Path.IsPathRooted(connectionBuilder.DataSource)
    ? connectionBuilder.DataSource
    : Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, connectionBuilder.DataSource));
var databaseDirectory = Path.GetDirectoryName(databasePath)
    ?? throw new InvalidOperationException("Не вдалося визначити каталог бази даних.");
Directory.CreateDirectory(databaseDirectory);
connectionBuilder.DataSource = databasePath;
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionBuilder.ConnectionString));
builder.Services.AddScoped<IAsyncBookCatalogStore, EfBookCatalogStore>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.UseExceptionHandler();
app.UseStatusCodePages(async context =>
    await Results.Problem(statusCode: context.HttpContext.Response.StatusCode)
        .ExecuteAsync(context.HttpContext));
app.UseRouting();
app.UseCors("web");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapBooks();
app.Run();

public partial class Program
{
}
