using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SkillSwap.Web.Controllers
{
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class ErrorController : Controller
    {
        [Route("Error/{statusCode:int}")]
        public IActionResult Index(int statusCode)
        {
            if (statusCode < 400 || statusCode > 599)
            {
                statusCode = 500;
            }

            Response.StatusCode = statusCode;

            return statusCode switch
            {
                400 => View("BadRequest"),
                404 => View("NotFound"),
                500 => View("InternalServerError"),
                _ => View("GeneralError", statusCode)
            };
        }
    }
}