using ConferenceReg.Front.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ConferenceReg.Front.Components;

public abstract class PortalPage : ComponentBase
{
    [Inject] protected ConferenceApi Api { get; set; } = null!;
    [Inject] protected NavigationManager Nav { get; set; } = null!;
    [Inject] protected IJSRuntime Js { get; set; } = null!;
    protected bool Busy { get; private set; }
    protected string? Error { get; private set; }
    protected string? Success { get; set; }

    protected async Task Run(Func<Task> action, string? success = null)
    {
        if (Busy) return;
        Busy = true;
        Error = Success = null;
        try
        {
            await action();
            if (success != null) Success = success;
        }
        catch (ApiError e) { Error = e.Message; }
        catch (System.Text.Json.JsonException) { Error = "Не удалось прочитать данные API."; }
        catch (JSException) { Error = "Проверьте доступ к хранилищу браузера."; }
        finally { Busy = false; }
    }

    protected async Task Remove(string path, string question, Func<Task> after)
    {
        if (!Busy && await Js.InvokeAsync<bool>("confirm", question))
            await Run(async () => { await Api.Save(path, method: HttpMethod.Delete); await after(); }, "Запись удалена.");
    }
}
