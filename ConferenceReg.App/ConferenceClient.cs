using System.Net.Http.Headers;
using ConferenceReg.Contracts;

namespace ConferenceReg.App;

public sealed class ConferenceClient(HttpClient http)
{
    public void SetToken(string? token) => http.DefaultRequestHeaders.Authorization =
        token == null ? null : new AuthenticationHeaderValue("Bearer", token);

    public async Task<T> Get<T>(string path)
    {
        using var response = await http.GetAsync(path);
        await Check(response);
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public async Task<string> Login(Credentials credentials)
    {
        using var response = await http.PostAsJsonAsync("accounts/login", credentials);
        await Check(response);
        return (await response.Content.ReadFromJsonAsync<Token>())!.AccessToken;
    }

    public async Task Send(string path, object? data = null, HttpMethod? method = null)
    {
        using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path);
        if (data != null) request.Content = JsonContent.Create(data);
        using var response = await http.SendAsync(request);
        await Check(response);
    }

    private static async Task Check(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;
        var message = response.Content.Headers.ContentType?.MediaType == "text/plain"
            ? await response.Content.ReadAsStringAsync() : null;
        throw new HttpRequestException(message ?? (response.StatusCode switch
        {
            System.Net.HttpStatusCode.Unauthorized => "Войдите в систему ещё раз.",
            System.Net.HttpStatusCode.Forbidden => "Недостаточно прав для этого действия.",
            System.Net.HttpStatusCode.BadRequest => "Проверьте заполнение полей.",
            _ => "Не удалось выполнить запрос. Обновите страницу и повторите попытку."
        }), null, response.StatusCode);
    }
}
