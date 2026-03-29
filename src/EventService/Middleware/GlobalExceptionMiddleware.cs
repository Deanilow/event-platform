using EventService.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using System.Net;

namespace EventService.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;

    public GlobalExceptionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException ex)
        {
            Log.Warning("Validacion fallida: {Errors}", string.Join(", ", ex.Errors.Select(e => e.ErrorMessage)));
            await WriteProblemDetailsAsync(context, StatusCodes.Status400BadRequest,
                "Error de validacion", "Se detectaron uno o mas errores de validacion.",
                ex.Errors.GroupBy(e => e.PropertyName)
                  .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));
        }
        catch (DomainException ex)
        {
            Log.Warning("Regla de dominio incumplida: {Message}", ex.Message);
            await WriteProblemDetailsAsync(context, StatusCodes.Status422UnprocessableEntity,
                "Violacion de regla de negocio", ex.Message);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Excepcion no controlada");
            await WriteProblemDetailsAsync(context, StatusCodes.Status500InternalServerError,
                "Error interno del servidor", "Ocurrio un error inesperado. Intenta nuevamente mas tarde.");
        }
    }

    private static async Task WriteProblemDetailsAsync(
        HttpContext context,
        int statusCode,
        string title,
        string detail,
        Dictionary<string, string[]>? errors = null)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var problem = new ValidationProblemDetails(errors ?? new Dictionary<string, string[]>())
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };

        await context.Response.WriteAsJsonAsync(problem);
    }
}
