using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CustomerOrderApi.Filters
{
    /// <summary>
    /// Глобальный фильтр проверки моделей (Лабораторная работа № 9).
    /// Предотвращает дублирование проверки ModelState.IsValid в каждом контроллере и возвращает ProblemDetails (400 Bad Request).
    /// </summary>
    public class ValidateModelAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!context.ModelState.IsValid)
            {
                var problemDetails = new ValidationProblemDetails(context.ModelState)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "One or more validation errors occurred.",
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1"
                };
                context.Result = new BadRequestObjectResult(problemDetails);
            }
        }
    }
}
