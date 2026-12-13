// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (C) 2024 Jonathan Gobbo (Gadgetbridge)
// Copyright (C) 2026 iefedev
// Frame layout and opcodes ported from Gadgetbridge (RedmiBuds5ProProtocol, AGPL-3.0).

namespace RedmiBudsSettings.Protocol;

public static class Op
{
    public const byte DeviceInfo = 0x02, Report = 0x0E;
    public const byte Auth = 0x50, AuthConfirm = 0x51;
    public const byte SetConfig = 0xF2, GetConfig = 0xF3, NotifyConfig = 0xF4;
}

public static class MsgType
{
    public const byte PhoneRequest = 0xC4, Response = 0x04;
}

public sealed record Frame(byte Type, byte Op, byte Seq, byte? Status, byte[] Payload)
{
    public bool IsRequest => (Type & 0x40) != 0;
}

/// <summary>FE DC BA | type | op | len(2, BE) | [status, responses only] | seq | payload | EF</summary>
public static class Frames
{
    public static byte[] Encode(byte type, byte op, byte seq, ReadOnlySpan<byte> payload)
    {
        bool isReq = (type & 0x40) != 0;
        int len = payload.Length + (isReq ? 1 : 2);
        var buf = new List<byte>(payload.Length + 10) { 0xFE, 0xDC, 0xBA, type, op, (byte)(len >> 8), (byte)len };
        if (!isReq) buf.Add(0x00);
        buf.Add(seq);
        buf.AddRange(payload.ToArray());
        buf.Add(0xEF);
        return buf.ToArray();
    }

    /// <summary>Pulls complete frames off the front of <paramref name="buffer"/>.</summary>
    public static List<Frame> Split(List<byte> buffer)
    {
        var frames = new List<Frame>();
        while (true)
        {
            int s = IndexOfHeader(buffer);
            if (s < 0) { int keep = buffer.Count > 1 && buffer[^2] == 0xFE && buffer[^1] == 0xDC ? 2 :
                    buffer.Count > 0 && buffer[^1] == 0xFE ? 1 : 0;
                buffer.RemoveRange(0, buffer.Count - keep);
                return frames; }
            if (s > 0) buffer.RemoveRange(0, s);
            if (buffer.Count < 7) return frames;
            int len = (buffer[5] << 8) | buffer[6];
            int end = 7 + len + 1;
            if (buffer.Count < end) return frames;
            if (buffer[end - 1] != 0xEF)
            {
                buffer.RemoveAt(0);
                continue;
            }
            var m = buffer.GetRange(0, end).ToArray();
            buffer.RemoveRange(0, end);
            byte type = m[3], op = m[4];
            bool isReq = (type & 0x40) != 0;
            int off = 3 + (isReq ? 5 : 6);
            if (m.Length < off + 1) continue; // length field too short to hold seq/status: malformed, drop it
            frames.Add(new Frame(type, op, m[off - 1], isReq ? null : m[7], m[off..^1]));
        }
    }

    static int IndexOfHeader(List<byte> b)
    {
        for (int i = 0; i + 2 < b.Count; i++)
            if (b[i] == 0xFE && b[i + 1] == 0xDC && b[i + 2] == 0xBA) return i;
        return -1;
    }

    /// <summary>[len, id, data...] records → id → data.</summary>
    public static Dictionary<byte, byte[]> ParseTlv(byte[] payload)
    {
        var d = new Dictionary<byte, byte[]>();
        int i = 0;
        while (i < payload.Length)
        {
            int len = payload[i];
            if (len == 0 || i + 1 + len > payload.Length) break;
            d[payload[i + 1]] = payload[(i + 2)..(i + 1 + len)];
            i += len + 1;
        }
        return d;
    }
}

