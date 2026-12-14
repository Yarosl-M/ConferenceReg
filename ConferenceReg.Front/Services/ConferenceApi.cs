using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace ConferenceReg.Front.Services;

public sealed class ApiError(string message) : Exception(message);

// Экземпляр принадлежит одному подключению Blazor. У общего HTTP-обработчика нет данных учётной записи.
public sealed class ConferenceApi(IHttpClientFactory factory, ProtectedSessionStorage storage)
{
    private const string SessionKey = "ConferenceReg.session";
    private string? token;
    public Profile? User { get; private set; }
    public event Action? Changed;
    private record LoginResult(string AccessToken);

    public async Task Restore()
    {
        try
        {
            token = (await storage.GetAsync<string>(SessionKey)).Value;
        }
        catch (Exception e) when (e is CryptographicException or JSException or JsonException)
        {
            token = null;
        }
        if (token is not null) await RefreshProfile();
    }

    public async Task Login(string login, string password)
    {
        object credentials = Guid.TryParse(login, out var accountId)
            ? new { accountId, password }
            : new { login = login.Trim(), password };
        var result = await Post<LoginResult>("session", credentials);
        token = result.AccessToken;
        try
        {
            await RefreshProfile();
            await storage.SetAsync(SessionKey, token);
        }
        catch
        {
            await Logout();
            throw;
        }
    }

    public async Task RefreshProfile()
    {
        User = await Get<Profile>("session");
        Changed?.Invoke();
    }

    public async Task Logout()
    {
        token = null;
        User = null;
        Changed?.Invoke();
        try { await storage.DeleteAsync(SessionKey); }
        catch (JSException) { }
    }

    public Task<T> Get<T>(string path) => Read<T>(HttpMethod.Get, path);
    public Task<T> Post<T>(string path, object data, string? key = null) => Read<T>(HttpMethod.Post, path, data, key);

    public async Task Save(string path, object? body = null, HttpMethod? method = null)
    {
        using var response = await Send(method ?? HttpMethod.Post, path, body);
    }

    public const long MaxFileSize = 20 * 1024 * 1024;

    public async Task Upload(string path, IBrowserFile file, string? number = null, bool replace = false)
    {
        if (file.Size is <= 0 or > MaxFileSize) throw new ApiError("Выберите непустой файл до 20 МБ.");
        using var form = new MultipartFormDataContent();
        if (number != null) form.Add(new StringContent(number), "number");
        form.Add(new StreamContent(file.OpenReadStream(MaxFileSize)), "file", file.Name);
        using var response = await Send(replace ? HttpMethod.Put : HttpMethod.Post, path, form);
    }

    public async Task Download(string path, IJSRuntime js)
    {
        using var response = await Send(HttpMethod.Get, path, null);
        var disposition = response.Content.Headers.ContentDisposition;
        var name = disposition?.FileNameStar ?? disposition?.FileName?.Trim('"') ?? "document";
        using var stream = new DotNetStreamReference(await response.Content.ReadAsStreamAsync());
        await js.InvokeVoidAsync("downloadAttachment", name, stream);
    }

    private async Task<T> Read<T>(HttpMethod method, string path, object? body = null, string? key = null)
    {
        using var response = await Send(method, path, body, key);
        return await response.Content.ReadFromJsonAsync<T>() ?? throw new ApiError("Сервер вернул пустой ответ.");
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, object? body, string? key = null)
    {
        using var client = factory.CreateClient("ConferenceReg");
        using var request = new HttpRequestMessage(method, path);
        if (body is HttpContent content)
        {
            client.Timeout = TimeSpan.FromMinutes(3);
            request.Content = content;
        }
        else if (body != null) request.Content = JsonContent.Create(body);
        if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (!string.IsNullOrEmpty(key))
        {
            if (key.Contains('\r') || key.Contains('\n')) throw new ApiError("Проверьте ключ организатора.");
            request.Headers.Add("X-Moderator-Key", key);
        }

        HttpResponseMessage response;
        try { response = await client.SendAsync(request); }
        catch (IOException) { throw new ApiError("Не удалось прочитать файл. Выберите его заново."); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            throw new ApiError("Нет связи с API. Проверьте запуск ConferenceReg.Api и повторите запрос.");
        }
        if (response.IsSuccessStatusCode) return response;
        using (response)
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized && token != null) await Logout();
            var message = response.StatusCode switch
            {
                HttpStatusCode.Unauthorized when path == "session" && method == HttpMethod.Post => "Неверный логин, ID или пароль.",
                HttpStatusCode.Unauthorized => "Время сеанса истекло. Войдите снова.",
                HttpStatusCode.Forbidden when key != null => "Проверьте ключ организатора.",
                HttpStatusCode.Forbidden => "Недостаточно прав для этого действия.",
                HttpStatusCode.NotFound => "Запись не найдена. Проверьте идентификатор или обновите список.",
                HttpStatusCode.BadRequest => "Проверьте заполнение полей.",
                HttpStatusCode.RequestEntityTooLarge => "Размер файла превышает 20 МБ.",
                HttpStatusCode.Conflict => "Данные изменились. Обновите список.",
                _ => "Не удалось выполнить запрос. Повторите попытку."
            };
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
            {
                try
                {
                    var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                    if (json.ValueKind == JsonValueKind.Object && json.TryGetProperty("detail", out var detail))
                        message = detail.GetString()?.Split(" (Parameter")[0] ?? message;
                }
                catch (JsonException) { }
            }
            throw new ApiError(message);
        }
    }
}
