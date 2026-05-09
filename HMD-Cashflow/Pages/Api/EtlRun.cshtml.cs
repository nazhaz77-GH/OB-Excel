using HMD_Cashflow.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HMD_Cashflow.Pages.Api;

[IgnoreAntiforgeryToken]
public class EtlRunModel(EtlPipelineService etl) : PageModel
{
    public void OnGet() { }

    public IActionResult OnPost([FromBody] EtlRunRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ConnectionId))
            return BadRequest("connectionId is required.");

        // Fire and forget — progress streamed via SignalR
        _ = Task.Run(() => etl.RunAsync(request.ConnectionId));

        return new OkResult();
    }
}

public record EtlRunRequest(string ConnectionId);
