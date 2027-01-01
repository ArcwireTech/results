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
        Result<int> result = new Conflict(new ErrorDetail("quantity", "Only 3 left."))
            .WithErrorCode(new ErrorCode<Conflict>("stock", "Out of stock"));
        return result.ToHttpResult();
    }
}
