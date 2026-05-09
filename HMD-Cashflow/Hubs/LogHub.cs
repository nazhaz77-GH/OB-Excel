using Microsoft.AspNetCore.SignalR;

namespace HMD_Cashflow.Hubs;

public class LogHub : Hub
{
    // Server pushes via IHubContext<LogHub>; no client-to-server methods needed.
}
