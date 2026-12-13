// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (C) 2024 Jonathan Gobbo (Gadgetbridge)
// Copyright (C) 2026 iefedev
// Ported from Gadgetbridge (Authentication, AGPL-3.0): https://codeberg.org/Freeyourgadget/Gadgetbridge

namespace RedmiBudsSettings.Protocol;

/// <summary>
/// Challenge-response used by the earbuds' control channel: a Bluetooth-style
/// SAFER+ variant (128-bit key, 8 rounds).
/// </summary>
public static class Auth
{
    const int Pattern = 0x9999;

    static readonly byte[] Seq = [0x11, 0x22, 0x33, 0x33, 0x22, 0x11, 0x11, 0x22, 0x33, 0x33, 0x22, 0x11, 0x11, 0x22, 0x33, 0x33];

    static readonly int[,] Coef =
    {
        {2,1,1,1,4,2,1,1,2,2,4,2,4,4,16,8}, {2,1,1,1,4,2,1,1,1,1,2,1,2,2,8,4},
        {1,1,4,2,2,2,4,2,16,8,4,4,2,1,1,1}, {1,1,4,2,1,1,2,1,8,4,2,2,2,1,1,1},
        {16,8,2,2,4,2,4,4,1,1,4,2,1,1,2,1}, {8,4,1,1,2,1,2,2,1,1,4,2,1,1,2,1},
        {2,2,4,2,4,4,16,8,2,1,1,1,4,2,1,1}, {1,1,2,1,2,2,8,4,2,1,1,1,4,2,1,1},
        {4,2,4,4,16,8,2,2,1,1,2,1,1,1,4,2}, {2,1,2,2,8,4,1,1,1,1,2,1,1,1,4,2},
        {4,4,16,8,1,1,2,1,4,2,1,1,4,2,2,2}, {2,2,8,4,1,1,2,1,4,2,1,1,2,1,1,1},
        {1,1,2,1,1,1,4,2,4,4,16,8,2,2,4,2}, {1,1,2,1,1,1,4,2,2,2,8,4,1,1,2,1},
        {4,2,1,1,2,1,1,1,4,2,2,2,16,8,4,4}, {4,2,1,1,2,1,1,1,2,1,1,1,8,4,2,2},
    };

    static readonly byte[,] Bias = new byte[16, 16];
    static readonly byte[] Exp = new byte[256];
    static readonly byte[] Log = new byte[256];

    static Auth()
    {
        for (int i = 0; i < 16; i++)
            for (int j = 0; j < 16; j++)
            {
                int v = ModPow(45, ModPow(45, 17 * (i + 2) + (j + 1), 257), 257);
                Bias[i, j] = (byte)(v == 256 ? 0 : v);
            }
        for (int i = 0; i < 256; i++)
            Exp[i] = (byte)(i == 128 ? 0 : ModPow(45, i, 257));
        Log[0] = 128;
        for (int i = 1; i < 256; i++)
        {
            int v = ModPow(45, i, 257);
            if (v != 256) Log[v] = (byte)i;
        }
    }

    static int ModPow(int b, int e, int m)
    {
        long r = 1, x = b % m;
        while (e > 0)
        {
            if ((e & 1) != 0) r = r * x % m;
            x = x * x % m;
            e >>= 1;
        }
        return (int)r;
    }

    static bool XorLane(int i) => ((1 << i) & Pattern) != 0;

    static byte[][] KeySchedule(byte[] challenge)
    {
        var k = (byte[])challenge.Clone();
        k[15] ^= 6;
        var keys = new byte[17][];
        keys[0] = (byte[])k.Clone();
        var reg = new byte[17];
        Array.Copy(k, reg, 16);
        foreach (var b in k) reg[16] ^= b;
        for (int idx = 1; idx < 17; idx++)
        {
            for (int i = 0; i < 17; i++) reg[i] = (byte)((reg[i] >> 5) | (reg[i] << 3));
            var key = new byte[16];
            for (int i = 0; i < 16; i++) key[i] = (byte)(reg[(idx + i) % 17] + Bias[idx - 1, i]);
            keys[idx] = key;
        }
        return keys;
    }

    public static byte[] ChallengeResponse(ReadOnlySpan<byte> challenge)
    {
        var keys = KeySchedule(challenge[..16].ToArray());
        var c = (byte[])Seq.Clone();
        for (int round = 0; round < 8; round++)
        {
            if (round == 2)
                for (int i = 0; i < 16; i++) c[i] = XorLane(i) ? (byte)(c[i] ^ Seq[i]) : (byte)(c[i] + Seq[i]);
            var k = keys[round * 2];
            for (int i = 0; i < 16; i++) c[i] = XorLane(i) ? (byte)(c[i] ^ k[i]) : (byte)(c[i] + k[i]);
            for (int i = 0; i < 16; i++) c[i] = XorLane(i) ? Exp[c[i]] : Log[c[i]];
            k = keys[round * 2 + 1];
            for (int i = 0; i < 16; i++) c[i] = XorLane(i) ? (byte)(k[i] + c[i]) : (byte)(k[i] ^ c[i]);
            var copy = (byte[])c.Clone();
            for (int i = 0; i < 16; i++)
            {
                int sum = 0;
                for (int j = 0; j < 16; j++) sum += Coef[i, j] * copy[j];
                c[i] = (byte)sum;
            }
        }
        var last = keys[16];
        for (int i = 0; i < 16; i++) c[i] = XorLane(i) ? (byte)(last[i] ^ c[i]) : (byte)(last[i] + c[i]);
        return c;
    }
}
