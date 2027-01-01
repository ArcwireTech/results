using Arcwire.Results.AspNetCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Arcwire.Results.Tests;

[ApiController]
[Route("conflict")]
public sealed class ConflictController : ControllerBase
{
    [HttpGet]
    public IResult Get()
    {
        Result<int> result = new Conflict("We can't place this order.")
            .WithDetail("quantity", "Only 3 left.", new ErrorCode<Conflict>("stock", "Out of stock"));
        return result.ToHttp();
    }
}
