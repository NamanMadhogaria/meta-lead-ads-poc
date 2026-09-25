using MetaLeadAdsPoc.Models;
using MetaLeadAdsPoc.Services;
using Microsoft.AspNetCore.Mvc;

namespace MetaLeadAdsPoc.Controllers;

[ApiController]
[Route("api/leads")]
public sealed class LeadsController : ControllerBase
{
    private readonly LeadStore leadStore;

    public LeadsController(LeadStore leadStore)
    {
        this.leadStore = leadStore;
    }

    [HttpGet]
    public ActionResult<IReadOnlyCollection<Lead>> GetAll()
    {
        return Ok(leadStore.GetAll());
    }

    [HttpGet("stream")]
    public async Task Stream(CancellationToken cancellationToken)
    {
        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";

        var client = leadStore.Subscribe();

        try
        {
            await Response.WriteAsync(": connected\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);

            await foreach (var message in client.Reader.ReadAllAsync(cancellationToken))
            {
                await Response.WriteAsync($"event: lead\ndata: {message}\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // The mobile client closed the connection.
        }
        finally
        {
            leadStore.Unsubscribe(client.Id);
        }
    }

    [HttpPost("test")]
    public ActionResult<Lead> CreateTestLead(TestLeadRequest request)
    {
        var lead = leadStore.Add(new Lead(
            request.Id ?? Guid.NewGuid().ToString("N"),
            request.Name,
            request.Email,
            request.Phone,
            DateTimeOffset.UtcNow,
            "local-test"));

        return Created($"/api/leads/{lead.Id}", lead);
    }
}
