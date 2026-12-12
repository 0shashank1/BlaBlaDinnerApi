using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlaBlaDinner.Api.Controllers;

[Route("[controller]")]
public class UrlsController : ApiController
{
    [HttpGet]
    public IActionResult ListUrls()
    {
        return Ok(Array.Empty<string>());
    }

}
