using API.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ServiceFilter(typeof(LogUserActivity))]
[ApiController]
[Route("api/[controller]")]
public class BaseApiController : ControllerBase
{
    protected const string NoCompetition = "This competition doesn't exist...";
    protected const string NoTask = "This task doesn't exist...";
}
