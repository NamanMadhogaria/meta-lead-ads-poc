using System.Text.Json;
using MetaLeadAdsPoc.Services;
using Microsoft.AspNetCore.Mvc;

namespace MetaLeadAdsPoc.Controllers;

[ApiController]
[Route("webhooks/meta")]
public sealed class MetaWebhookController : ControllerBase
{
    private readonly IConfiguration configuration;
    private readonly IHttpClientFactory httpClientFactory;
    private readonly LeadStore leadStore;

    public MetaWebhookController(
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        LeadStore leadStore)
    {
        this.configuration = configuration;
        this.httpClientFactory = httpClientFactory;
        this.leadStore = leadStore;
    }

    [HttpGet]
    public IActionResult Verify()
    {
        var mode = Request.Query["hub.mode"].ToString();
        var token = Request.Query["hub.verify_token"].ToString();
        var challenge = Request.Query["hub.challenge"].ToString();
        var expectedToken = configuration["Meta:VerifyToken"] ?? "local-meta-test-token";

        if (mode == "subscribe" && token == expectedToken)
        {
            return Content(challenge);
        }

        return Forbid();
    }

    [HttpPost]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        using var document = await JsonDocument.ParseAsync(
            Request.Body,
            cancellationToken: cancellationToken);

        var imported = await leadStore.ImportMetaPayloadAsync(
            document.RootElement,
            httpClientFactory,
            configuration["Meta:PageAccessToken"],
            cancellationToken);

        return Ok(new { received = true, imported });
    }
}
