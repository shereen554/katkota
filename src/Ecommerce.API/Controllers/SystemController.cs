using Ecommerce.API.Contracts;
using Ecommerce.Application.System;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/system")]
public class SystemController : ControllerBase
{
    [EndpointSummary("Check API availability")]
    [EndpointDescription("Confirm that the API responds and return the current UTC time. This does not test the database.")]
    [ProducesResponseType(typeof(PingResponse), 200)]
    [HttpGet("ping")]
    public IActionResult Ping()
    {
        return Ok(new
        {
            message = "Ecommerce API is running.",
            utc = DateTime.UtcNow
        });
    }

    [EndpointSummary("Check database connectivity")]
    [EndpointDescription("Check whether SQL Server is reachable. Returns 200 with connected=true and provider, or 503 with connected=false and a message. This is not a full application health check.")]
    [ProducesResponseType(typeof(DatabaseResponse), 200)]
    [ProducesResponseType(typeof(DatabaseUnavailableResponse), 503)]
    [HttpGet("database")]
    public async Task<IActionResult> Database(
        [FromServices] IDatabaseHealth database,
        CancellationToken cancellationToken)
    {
        var canConnect = await database.CanConnectAsync(cancellationToken);

        if (!canConnect)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                connected = false,
                message = "API is running, but SQL Server connection/database is not ready."
            });
        }

        return Ok(new
        {
            connected = true,
            provider = database.ProviderName
        });
    }
}
