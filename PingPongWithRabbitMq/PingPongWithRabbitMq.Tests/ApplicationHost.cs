using System.Diagnostics;
using System.Reflection;
using Microsoft.Extensions.Hosting;

namespace PingPongWithRabbitMq.Tests;

/// <summary>
/// Starts a worker application's own Program in the test process, the way WebApplicationFactory
/// (and Alba) does it for a web application. Program runs until it builds its IHost; the host is
/// taken from there and started by the test, so the test runs exactly the configuration that
/// `dotnet run` does, ports and all.
/// </summary>
public static class ApplicationHost
{
    public static async Task<IHost> StartAsync(Assembly application)
    {
        // What launchSettings.json does for `dotnet run`
        Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", "Development");

        var built = new TaskCompletionSource<IHost>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entryPoint = application.EntryPoint
                         ?? throw new ArgumentException($"{application.GetName().Name} has no entry point");

        var main = new Thread(() =>
        {
            try
            {
                entryPoint.Invoke(null, [Array.Empty<string>()]);
            }
            catch (Exception e)
            {
                built.TrySetException(e);
            }
        })
        {
            IsBackground = true,
            Name = application.GetName().Name
        };

        // Microsoft.Extensions.Hosting announces every host it builds through a DiagnosticListener
        using var subscription = DiagnosticListener.AllListeners.Subscribe(new HostingListener(main, built));

        main.Start();
        var host = await built.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await host.StartAsync();

        return host;
    }

    private class HostingListener(Thread main, TaskCompletionSource<IHost> built)
        : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>
    {
        public void OnNext(DiagnosticListener listener)
        {
            if (listener.Name == "Microsoft.Extensions.Hosting") listener.Subscribe(this);
        }

        public void OnNext(KeyValuePair<string, object?> e)
        {
            // Only the host this application's Program builds, on its own thread
            if (e.Key != "HostBuilt" || Thread.CurrentThread != main || e.Value is not IHost host) return;

            built.TrySetResult(host);

            // Park Program right here: the test owns the host from now on, so Program
            // must not go on to run (and later dispose) it
            Thread.Sleep(Timeout.Infinite);
        }

        public void OnCompleted() { }
        public void OnError(Exception error) { }
    }
}
