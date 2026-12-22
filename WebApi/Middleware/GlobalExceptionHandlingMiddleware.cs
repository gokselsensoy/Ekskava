using Application.Exceptions;
using Domain.Exceptions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.Json;

namespace WebApi.Middleware
{
    public class GlobalExceptionHandlingMiddleware : IMiddleware
    {
        private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;
        private readonly IHostEnvironment _environment;

        public GlobalExceptionHandlingMiddleware(ILogger<GlobalExceptionHandlingMiddleware> logger, IHostEnvironment environment)
        {
            _logger = logger;
            _environment = environment;
        }

        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            try
            {
                await next(context);
            }
            catch (Exception ex)
            {
                if (ex is ValidationException or NotFoundException or DomainException or UnauthorizedException or ForbiddenAccessException)
                    _logger.LogInformation("İş kuralı / doğrulama hatası: {Message}", ex.Message);
                else
                    _logger.LogError(ex, "An unhandled exception occurred.");
                await HandleExceptionAsync(context, ex);
            }
        }

        private Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            HttpStatusCode statusCode;
            object response;

            switch (exception)
            {
                case ValidationException validationException:
                    statusCode = HttpStatusCode.BadRequest;
                    response = new
                    {
                        title = "Validation Error",
                        status = (int)statusCode,
                        detail = validationException.Errors.FirstOrDefault()?.ErrorMessage,
                        errors = validationException.Errors
                                    .GroupBy(e => e.PropertyName)
                                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())
                    };
                    break;

                case NotFoundException notFoundException:
                    statusCode = HttpStatusCode.NotFound; // 404
                    response = new { title = "Resource Not Found", status = (int)statusCode, detail = "Kayıt bulunamadı." , debug = _environment.IsDevelopment() ? notFoundException.Message : null };
                    break;

                case UnauthorizedException:
                    statusCode = HttpStatusCode.Unauthorized; // 401
                    response = new { title = "Unauthorized", status = (int)statusCode, detail = exception.Message };
                    break;

                case ForbiddenAccessException:
                case ForbiddenDomainException:
                    statusCode = HttpStatusCode.Forbidden; // 403
                    response = new { title = "Forbidden", status = (int)statusCode, detail = exception.Message };
                    break;

                case DomainException domainException:
                    statusCode = HttpStatusCode.BadRequest; // 400
                    response = new { title = "Domain Rule Violation", status = (int)statusCode, detail = domainException.Message };
                    break;

                case DbUpdateConcurrencyException:
                    statusCode = HttpStatusCode.Conflict; // 409
                    response = new { title = "Conflict", status = (int)statusCode, detail = "Kayıt siz işlem yaparken değişti. Sayfayı yenileyip tekrar deneyin." };
                    break;

                // Aynı anda iki kişi aynı e-posta / kullanıcı adını almaya çalışırsa benzersizlik kuralı burada yakalanır.
                case DbUpdateException { InnerException: System.Data.Common.DbException { SqlState: "23505" } }:
                    statusCode = HttpStatusCode.Conflict; // 409
                    response = new { title = "Conflict", status = (int)statusCode, detail = "Bu bilgi az önce başka bir kayıtta kullanıldı. Kontrol edip tekrar deneyin." };
                    break;

                default:
                    statusCode = HttpStatusCode.InternalServerError; // 500
                    response = new
                    {
                        title = "An unexpected error occurred.",
                        status = (int)statusCode,
                        detail = _environment.IsDevelopment() ? exception.Message : "Beklenmeyen bir hata oluştu."
                    };
                    break;
            }

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)statusCode;
            return context.Response.WriteAsync(JsonSerializer.Serialize(response, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        }
    }
}
