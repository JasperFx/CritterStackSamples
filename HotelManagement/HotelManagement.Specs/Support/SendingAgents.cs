using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine.Runtime;
using Wolverine.Transports.Sending;

namespace HotelManagement.Specs.Support;

public static class SendingAgents
{
    // Unlatch a sender that a sending failure rule paused (PauseSending), instead of waiting out the pause. The
    // public way in is MarkSuccessAsync: ISenderCircuit.ResumeAsync is internal
    public static async Task ResumeSendingTo(this IHost host, Uri destination)
    {
        var runtime = host.Services.GetRequiredService<IWolverineRuntime>();
        if (runtime.Endpoints.GetOrBuildSendingAgent(destination) is SendingAgent agent) await agent.MarkSuccessAsync();
    }
}
