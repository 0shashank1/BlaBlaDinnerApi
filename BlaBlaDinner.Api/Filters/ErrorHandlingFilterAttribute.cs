using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BlaBlaDinner.Api.Filters;

public class ErrorHandlingFilterAttrbute : ExceptionFilterAttribute
{
    public override void OnException(ExceptionContext context)
    {
        var exception = context.Exception;

        var problemDetails = new ProblemDetails
        {
            Instance = context.HttpContext.Request.Path,
            Title = "An error occured while processing your request",
            Status = (int)HttpStatusCode.InternalServerError,
            Detail = exception.Message
        };


        context.Result = new ObjectResult(problemDetails);


        context.ExceptionHandled = true;


    }
}
