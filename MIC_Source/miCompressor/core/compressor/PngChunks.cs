using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace miCompressor.core;

/// <summary>
/// Reads and writes the chunks of a PNG file: 4-byte length, 4-byte type, data, CRC-32 of type and data.
/// </summary>
internal static class PngChunks
{
    public static ReadOnlySpan<byte> Signature => [137, 80, 78, 71, 13, 10, 26, 10];
    private const int Overhead = 12; // length + type + CRC

    /// <param name="Type">Four-letter chunk type, such as IHDR.</param>
    /// <param name="Offset">Where the chunk starts (its length field).</param>
    /// <param name="DataLength">Length of the data field.</param>
    public readonly record struct Chunk(string Type, int Offset, int DataLength)
    {
        public int DataOffset => Offset + 8;
        /// <summary>Whole chunk, from its length field to its CRC.</summary>
        public int Length => DataLength + Overhead;
    }

    /// <summary>
    /// The chunks in file order, up to IEND or the first chunk that runs past the end of the data. CRCs are not checked.
    /// </summary>
    public static IEnumerable<Chunk> Read(byte[] png)
    {
        int offset = Signature.Length;
        while (offset + Overhead <= png.Length)
        {
            int dataLength = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset));
            if (dataLength < 0 || offset + Overhead + dataLength > png.Length)
                yield break;
            string type = Encoding.ASCII.GetString(png, offset + 4, 4);
            yield return new Chunk(type, offset, dataLength);
            if (type == "IEND")
                yield break;
            offset += Overhead + dataLength;
        }
    }

    public static void Write(Stream output, string type, ReadOnlySpan<byte> data)
    {
        Span<byte> header = stackalloc byte[8];
        BinaryPrimitives.WriteInt32BigEndian(header, data.Length);
        Encoding.ASCII.GetBytes(type, header[4..]);
        output.Write(header);
        output.Write(data);

        Span<byte> crc = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crc, ~Crc(Crc(0xFFFFFFFF, header[4..]), data));
        output.Write(crc);
    }

    private static readonly uint[] CrcTable = CreateCrcTable();

    private static uint[] CreateCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }

    private static uint Crc(uint crc, ReadOnlySpan<byte> data)
    {
        foreach (byte b in data)
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc;
    }
}
