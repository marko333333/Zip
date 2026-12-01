using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Zip.Interfaces;

namespace Zip.Common;

public static class HashExtensions
{
    public static byte[] ComputeHashing(this IHash hash, ReadOnlySpan<byte> data)
    {
        hash.Reset();
        hash.Update(data);
        return hash.Finish();
    }

    public static byte[] ComputeHash(this IHash hash, Stream stream)
    {
        hash.Reset();
        byte[] buffer = new byte[81920];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            hash.Update(buffer.AsSpan(0, read));
        return hash.Finish();
    }

    public static string ToHex(this byte[] bytes)
    {
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}

