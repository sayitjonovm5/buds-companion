using System.Security.Cryptography;

namespace RedmiBudsSettings.Protocol;

/// <summary>Mutual XiaoAI and generic SPP authentication before framed RCSP starts.</summary>
public static class RawAuthentication
{
    private static ReadOnlyMemory<byte> Accepted => new byte[] { 2, (byte)'p', (byte)'a', (byte)'s', (byte)'s' };

    public static async Task RunAsync(Stream transport, byte[] nonce, CancellationToken cancellationToken)
    {
        if (nonce.Length != 16) throw new ArgumentException("A 16-byte nonce is required.", nameof(nonce));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(10));
        var token = deadline.Token;
        byte[] challenge = [0, .. nonce];
        try
        {
            await transport.WriteAsync(challenge, token).ConfigureAwait(false);
            var first = ReadMessageAsync(transport, token);
            for (int attempt = 1; attempt < 3; attempt++)
            {
                if (await Task.WhenAny(first, Task.Delay(TimeSpan.FromSeconds(3), token)).ConfigureAwait(false) == first)
                    break;
                token.ThrowIfCancellationRequested();
                await transport.WriteAsync(challenge, token).ConfigureAwait(false);
            }

            var answer = await first.ConfigureAwait(false);
            if (answer[0] != 1 || !CryptographicOperations.FixedTimeEquals(answer.AsSpan(1), Auth.ChallengeResponse(nonce)))
                throw new BudsException("The earbuds returned an invalid SPP authentication answer.");

            await transport.WriteAsync(Accepted, token).ConfigureAwait(false);
            byte[]? peerChallenge = null;
            byte[]? peerResponse = null;
            for (int message = 0; message < 8; message++)
            {
                var next = await ReadMessageAsync(transport, token).ConfigureAwait(false);
                if (next[0] == 2 && peerResponse is not null)
                {
                    if (next.AsSpan().SequenceEqual(Accepted.Span)) return;
                    throw new BudsException("The earbuds rejected SPP authentication.");
                }
                if (next[0] == 1 && next.AsSpan().SequenceEqual(answer))
                {
                    await transport.WriteAsync(Accepted, token).ConfigureAwait(false);
                    continue;
                }
                if (next[0] != 0 || (peerChallenge is not null && !next.AsSpan().SequenceEqual(peerChallenge)))
                    throw new BudsException("Unexpected message during SPP authentication.");

                peerChallenge = next;
                peerResponse ??= [1, .. Auth.ChallengeResponse(peerChallenge.AsSpan(1))];
                await transport.WriteAsync(peerResponse, token).ConfigureAwait(false);
            }
            throw new BudsException("The SPP authentication exchange did not finish.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BudsException("The earbuds did not complete SPP authentication.");
        }
    }

    private static async Task<byte[]> ReadMessageAsync(Stream transport, CancellationToken cancellationToken)
    {
        byte[] type = new byte[1];
        await transport.ReadExactlyAsync(type, cancellationToken).ConfigureAwait(false);
        byte[] message = type[0] switch
        {
            0 or 1 => new byte[17],
            2 => new byte[5],
            _ => throw new BudsException("Unknown SPP authentication message.")
        };
        message[0] = type[0];
        await transport.ReadExactlyAsync(message.AsMemory(1), cancellationToken).ConfigureAwait(false);
        return message;
    }
}
