using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace BudsCompanion;

internal sealed record RememberedEarbuds(string Key, string[] Devices);

internal sealed class ReconnectHistory
{
    private readonly byte[] key;
    private readonly HashSet<string> devices;

    public ReconnectHistory(RememberedEarbuds? saved)
    {
        var storedKey = new byte[32];
        if (saved?.Key is { Length: 64 } hex &&
            Convert.FromHexString(hex, storedKey, out _, out _) == System.Buffers.OperationStatus.Done)
        {
            key = storedKey;
            devices = new HashSet<string>(saved.Devices ?? [], StringComparer.Ordinal);
        }
        else
        {
            key = RandomNumberGenerator.GetBytes(32);
            devices = new HashSet<string>(StringComparer.Ordinal);
        }
    }

    public bool IsReturning(ulong address)
    {
        Span<byte> input = stackalloc byte[sizeof(ulong)];
        BinaryPrimitives.WriteUInt64LittleEndian(input, address);
        return !devices.Add(Convert.ToHexString(HMACSHA256.HashData(key, input)));
    }

    public RememberedEarbuds Snapshot() => new(Convert.ToHexString(key), [.. devices]);
}
