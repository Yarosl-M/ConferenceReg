using System.Text.Json.Serialization;
using ConferenceReg.Api;
using ConferenceReg.Api.Security;
using ConferenceReg.Infrastructure;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    var keyDirectory = new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "obj", "DataProtectionKeys"));
    var protection = builder.Services.AddDataProtection().PersistKeysToFileSystem(keyDirectory);
    if (OperatingSystem.IsWindows())
        protection.ProtectKeysWithDpapi();
}

if (builder.Environment.IsDevelopment() && builder.Configuration["ModeratorSetupKey"] is null)
{
    // В локальном профиле Visual Studio ключ берётся из файла окружения HTTP-клиента.
    builder.Configuration.AddJsonFile("http-client.env.json", optional: true);
    builder.Configuration["ModeratorSetupKey"] = builder.Configuration["dev:moderatorKey"];
}

var connectionString = builder.Configuration.GetConnectionString("ConferenceReg")
    ?? throw new InvalidOperationException("Не задана строка подключения ConferenceReg.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddAuthentication(BearerTokenDefaults.AuthenticationScheme).AddBearerToken();
builder.Services.AddAuthorization();
builder.Services.AddScoped<IPasswordHasher<string>, PasswordHasher<string>>();
builder.Services.AddScoped<CurrentAccount>();
builder.Services.AddControllers(options =>
{
    options.Filters.AddService<CurrentAccount>();
    options.Filters.Add<ApiExceptionFilter>();
}).AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
});
builder.Services.AddOpenApi();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync();

if (app.Environment.IsDevelopment())
{
    await DevelopmentDataSeeder.SeedAsync(app.Services);
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

var openApiLink = app.Environment.IsDevelopment()
    ? """<p><a href="openapi/v1.json">Описание API (OpenAPI, JSON)</a></p>"""
    : string.Empty;

app.MapGet("/", () => Results.Content($$"""
    <!doctype html>
    <html lang="ru">
    <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <title>ConferenceReg API</title>
        <style>
            body { max-width: 40rem; margin: 10vh auto; padding: 0 1rem; font: 1.1rem/1.5 system-ui; color: #172b43; }
            a { color: #0958ac; }
        </style>
    </head>
    <body>
        <main>
            <h1>ConferenceReg API</h1>
            <p>API регистрации на конференцию работает.</p>
            <p><a href="api/sections">Секции конференции (JSON)</a></p>
            {{openApiLink}}
        </main>
    </body>
    </html>
    """, "text/html")).AllowAnonymous().ExcludeFromDescription();

app.MapControllers();
app.Run();
