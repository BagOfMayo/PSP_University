using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Pricing.Application.Errors;
using Pricing.Domain.Errors;

namespace Pricing.Api.Errors;

public class ApiExceptionFilterAttribute : ExceptionFilterAttribute
{
    public override void OnException(ExceptionContext context)
    {
        if (context.Exception is MissingTenantException missingTenant)
        {
            context.Result = CreateResult(400, MissingTenantException.ErrorCode, missingTenant.Message);
            context.ExceptionHandled = true;
            return;
        }

        if (context.Exception is AuthenticationFailedException authFailed)
        {
            context.Result = CreateResult(401, authFailed.ErrorCode, authFailed.Message);
            context.ExceptionHandled = true;
            return;
        }

        if (context.Exception is InvalidRequestException invalid)
        {
            context.Result = CreateResult(400, invalid.ErrorCode, invalid.Message);
            context.ExceptionHandled = true;
            return;
        }

        if (context.Exception is NotFoundException notFound)
        {
            context.Result = CreateResult(404, notFound.ErrorCode, notFound.Message);
            context.ExceptionHandled = true;
            return;
        }

        if (context.Exception is PricingException pricing)
        {
            context.Result = CreateResult(422, pricing.ErrorCode, pricing.Message);
            context.ExceptionHandled = true;
        }
    }

    private static ObjectResult CreateResult(int statusCode, string errorCode, string message)
    {
        ErrorResponse body = new ErrorResponse();
        body.Error = errorCode;
        body.Message = message;

        ObjectResult result = new ObjectResult(body);
        result.StatusCode = statusCode;
        return result;
    }
}
