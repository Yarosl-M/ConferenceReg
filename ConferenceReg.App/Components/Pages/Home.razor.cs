using ConferenceReg.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace ConferenceReg.App.Components.Pages;

public partial class Home
{
    [Inject] private ConferenceClient Api { get; set; } = null!;
    [Inject] private ProtectedSessionStorage Storage { get; set; } = null!;

    private Profile? user;
    private SectionInfo[] sections = [];
    private ApplicationInfo[] applications = [];
    private bool register = true, busy, editing;
    private string email = "", password = "", name = "", phone = "", workplace = "", degree = "", title = "";
    private string role = "Speaker", paperTitle = "", annotation = "", code = "";
    private string? error, notice;
    private Guid section;
    private Guid? editId, deleteId;
    private readonly Dictionary<Guid, string> reasons = new();
    private readonly List<InviteInput> guests = [];
    private sealed class InviteInput { public string Name = ""; public string Email = ""; }

    private static string Label(string key) => key switch
    {
        "Speaker" => "Докладчик", "CoSpeaker" => "Содокладчик", "Listener" => "Слушатель",
        "Moderator" => "Модератор", "Draft" => "Черновик", "Submitted" => "Отправлена",
        "UnderReview" => "На проверке", "Accepted" => "Одобрена", "Rejected" => "На доработке",
        _ => key
    };

    protected override async Task OnInitializedAsync() =>
        await Run(async () => sections = await Api.Get<SectionInfo[]>("sections"));

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        await Run(async () =>
        {
            try
            {
                var saved = await Storage.GetAsync<string>("session");
                if (saved.Success && saved.Value != null) await OpenSession(saved.Value);
            }
            catch (System.Security.Cryptography.CryptographicException) { await Storage.DeleteAsync("session"); }
        }, false);
        StateHasChanged();
    }

    private async Task Run(Func<Task> action, bool clear = true)
    {
        if (busy) return;
        busy = true;
        if (clear) error = notice = null;
        try { await action(); }
        catch (HttpRequestException e)
        {
            if (e.StatusCode == System.Net.HttpStatusCode.Unauthorized && !register) await Logout();
            error = e.StatusCode == null ? "Нет связи с API. Проверьте запуск сервера." : e.Message;
        }
        catch (TaskCanceledException) { error = "Сервер не ответил вовремя. Повторите попытку."; }
        finally { busy = false; }
    }

    private async Task OpenSession(string token)
    {
        register = false;
        Api.SetToken(token);
        user = await Api.Get<Profile>("accounts/me");
        await Refresh();
    }

    private Task Enter() => Run(async () =>
    {
        var credentials = new Credentials(email.Trim(), password);
        if (register)
        {
            await Api.Send("accounts/register", new Registration(credentials, Role: role,
                Name: name, Workplace: workplace, Phone: phone, Degree: degree, Title: title));
            register = false;
        }
        var token = await Api.Login(credentials);
        password = "";
        await Storage.SetAsync("session", token);
        await OpenSession(token);
    });

    private async Task Logout()
    {
        await Storage.DeleteAsync("session");
        Api.SetToken(null);
        user = null;
        applications = [];
        register = editing = false;
        email = password = name = phone = workplace = degree = title = code = "";
        error = notice = null;
        reasons.Clear();
        guests.Clear();
        deleteId = null;
    }

    private async Task Refresh()
    {
        applications = await Api.Get<ApplicationInfo[]>("applications");
        foreach (var a in applications) reasons.TryAdd(a.Id, "");
        deleteId = null;
    }

    private void Edit(ApplicationInfo? item = null)
    {
        editId = item?.Id;
        section = item?.SectionId ?? sections.FirstOrDefault()?.Id ?? Guid.Empty;
        paperTitle = item?.Title ?? "";
        annotation = item?.Annotation ?? "";
        guests.Clear();
        if (item != null)
            foreach (var i in item.Invitations) guests.Add(new() { Name = i.Name, Email = i.Email });
        error = notice = null;
        editing = true;
    }

    private Task Save() => Run(async () =>
    {
        var draft = new Draft(section, paperTitle, annotation, guests.Select(g => new Guest(g.Name, g.Email)).ToArray());
        if (editId == null) await Api.Send("applications", draft);
        else await Api.Send($"applications/{editId}", draft, HttpMethod.Put);
        editing = false;
        await Refresh();
        notice = "Изменения сохранены. Чтобы передать заявку модератору, нажмите «Отправить».";
    });

    private Task Change(string path, object? data = null, HttpMethod? method = null) => Run(async () =>
    {
        await Api.Send("applications/" + path, data, method);
        await Refresh();
    });

    private Task Join() => Run(async () =>
    {
        if (!Guid.TryParse(code, out var id)) { error = "Проверьте код приглашения."; return; }
        await Api.Send($"applications/invitations/{id}/confirm");
        code = "";
        await Refresh();
        notice = "Приглашение принято. Доклад появится после одобрения модератором.";
    });
}
