using Chatapplication.CustomExceptions;
using Chatapplication.Models;
using System.Text.Json;

namespace Chatapplication.Middleware
{
    public class ErrorHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ErrorHandlingMiddleware> _logger;
        private readonly IWebHostEnvironment _environment;

        public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger, IWebHostEnvironment environment)
        {
            _next = next;
            _logger = logger;
            _environment = environment;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unhandled exception occurred. TraceId: {TraceId}", context.TraceIdentifier);
                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";

            var response = new ErrorResponse
            {
                TraceId = context.TraceIdentifier
            };

            switch (exception)
            {
                case ChatServiceException chatEx:
                    response.StatusCode = chatEx.StatusCode;
                    response.Message = chatEx.Message;
                    context.Response.StatusCode = chatEx.StatusCode;

                    if (chatEx.StatusCode >= 500)
                    {
                        _logger.LogError(chatEx, "Chat service error: {Message}", chatEx.Message);
                    }
                    else if (chatEx.StatusCode >= 400)
                    {
                        _logger.LogWarning("Client error: {Message}", chatEx.Message);
                    }
                    break;

                case ArgumentNullException argEx:
                    response.StatusCode = 400;
                    response.Message = "Invalid request: Required parameter is missing";
                    response.Details = _environment.IsDevelopment() ? argEx.Message : null;
                    context.Response.StatusCode = 400;
                    _logger.LogWarning("ArgumentNullException: {Message}", argEx.Message);
                    break;

                case ArgumentException argEx:
                    response.StatusCode = 400;
                    response.Message = "Invalid request: Invalid parameter value";
                    response.Details = _environment.IsDevelopment() ? argEx.Message : null;
                    context.Response.StatusCode = 400;
                    _logger.LogWarning("ArgumentException: {Message}", argEx.Message);
                    break;

                case TimeoutException timeoutEx:
                    response.StatusCode = 408;
                    response.Message = "Request timeout occurred";
                    response.Details = _environment.IsDevelopment() ? timeoutEx.Message : null;
                    context.Response.StatusCode = 408;
                    _logger.LogWarning("TimeoutException: {Message}", timeoutEx.Message);
                    break;

                case TaskCanceledException cancelEx when cancelEx.InnerException is TimeoutException:
                    response.StatusCode = 408;
                    response.Message = "Request timeout occurred";
                    response.Details = _environment.IsDevelopment() ? cancelEx.Message : null;
                    context.Response.StatusCode = 408;
                    _logger.LogWarning("Request cancelled due to timeout: {Message}", cancelEx.Message);
                    break;

                case OperationCanceledException cancelEx:
                    response.StatusCode = 499;
                    response.Message = "Request was cancelled";
                    response.Details = _environment.IsDevelopment() ? cancelEx.Message : null;
                    context.Response.StatusCode = 499;
                    _logger.LogInformation("Request cancelled: {Message}", cancelEx.Message);
                    break;

                case UnauthorizedAccessException unauthorizedEx:
                    response.StatusCode = 401;
                    response.Message = "Unauthorized access";
                    response.Details = _environment.IsDevelopment() ? unauthorizedEx.Message : null;
                    context.Response.StatusCode = 401;
                    _logger.LogWarning("UnauthorizedAccessException: {Message}", unauthorizedEx.Message);
                    break;

                case NotImplementedException notImplEx:
                    response.StatusCode = 501;
                    response.Message = "Feature not implemented";
                    response.Details = _environment.IsDevelopment() ? notImplEx.Message : null;
                    context.Response.StatusCode = 501;
                    _logger.LogWarning("NotImplementedException: {Message}", notImplEx.Message);
                    break;

                case JsonException jsonEx:
                    response.StatusCode = 400;
                    response.Message = "Invalid JSON format in request";
                    response.Details = _environment.IsDevelopment() ? jsonEx.Message : null;
                    context.Response.StatusCode = 400;
                    _logger.LogWarning("JsonException: {Message}", jsonEx.Message);
                    break;

                default:
                    response.StatusCode = 500;
                    response.Message = "An internal server error occurred";
                    response.Details = _environment.IsDevelopment() ? exception.Message : null;
                    context.Response.StatusCode = 500;
                    _logger.LogError(exception, "Unhandled exception occurred");
                    break;
            }

            var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = _environment.IsDevelopment()
            });

            await context.Response.WriteAsync(jsonResponse);
        }
    }
}
