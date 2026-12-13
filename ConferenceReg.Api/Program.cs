using ConferenceReg.Domain;
using ConferenceReg.Infrastructure.Data;
using ConferenceReg.Infrastructure.Repository;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<ConferenceDb>(options => options.UseSqlite(
    builder.Configuration.GetConnectionString("Database") ?? "Data Source=conference.db"));
builder.Services.AddScoped<ApplicationRepository>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddAuthentication(BearerTokenDefaults.AuthenticationScheme).AddBearerToken();
builder.Services.AddAuthorization();

var app = builder.Build();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
else app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.Use(async (http, next) =>
{
    try { await next(); }
    catch (DbUpdateConcurrencyException)
    {
        http.Response.StatusCode = StatusCodes.Status409Conflict;
        await http.Response.WriteAsync("Данные уже изменились. Обновите список.");
    }
});
app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ConferenceDb>();
    await db.Database.MigrateAsync();
    var password = app.Configuration["Moderator:Password"];
    if (!string.IsNullOrEmpty(password) && !await db.Users.OfType<Moderator>().AnyAsync())
    {
        if (password.Length is < 8 or > 128)
            throw new InvalidOperationException("Moderator password must contain 8–128 characters.");
        var moderator = new Moderator { Name = "Модератор", Email = "moderator@conference.local", CreatedAt = DateTime.UtcNow };
        moderator.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>()
            .HashPassword(moderator, password);
        db.Users.Add(moderator);
        await db.SaveChangesAsync();
    }
}
await app.RunAsync();
