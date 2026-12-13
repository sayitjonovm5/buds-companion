using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using RedmiBudsSettings.Protocol;

namespace BudsCompanion;

internal sealed class BluetoothConnections(DispatcherQueue dispatcher, Action<PairedDevice> onConnected) : IDisposable
{
    private readonly CancellationTokenSource stop = new();
    private bool disposed;

    internal void Start()
    {
        var token = stop.Token;
        _ = Task.Run(() => WatchAsync(token));
    }

    private async Task WatchAsync(CancellationToken cancellationToken)
    {
        // The classic Bluetooth cache is local. It can report a connection before RFCOMM
        // is ready, without any new inquiry, authentication or battery reads.
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(300));
        var connected = new HashSet<ulong>();
        try
        {
            do
            {
                if (Bluetooth.ConnectedPairedDevices() is not { } devices) continue;
                var current = devices.Where(device => EarbudProfiles.IsCandidate(device.Name)).ToArray();
                connected.IntersectWith(current.Select(device => device.Raw));
                foreach (var device in current)
                {
                    if (!connected.Add(device.Raw)) continue;
                    dispatcher.TryEnqueue(() =>
                    {
                        if (!disposed) onConnected(device);
                    });
                }
            }
            while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
    }

    public void Dispose()
    {
        disposed = true;
        stop.Cancel();
        stop.Dispose();
    }
}
