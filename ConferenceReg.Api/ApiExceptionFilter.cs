using ConferenceReg.Domain;
using ConferenceReg.Infrastructure.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ConferenceReg.Api;

public sealed class ApiExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var status = context.Exception switch
        {
            ArgumentException => StatusCodes.Status400BadRequest,
            DomainConflictException or DataConflictException => StatusCodes.Status409Conflict,
            _ => 0
        };
        if (status == 0) return;

        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = status,
            Title = status == 400 ? "Некорректные данные" : "Конфликт данных",
            Detail = context.Exception.Message
        }) { StatusCode = status };
    }
}
