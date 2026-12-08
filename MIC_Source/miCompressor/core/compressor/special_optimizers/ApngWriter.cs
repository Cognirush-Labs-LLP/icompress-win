using ImageMagick;
using ImageMagick.Formats;
using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;

namespace miCompressor.core;

/// <summary>
/// Writes frames as an animated PNG (APNG). Magick.NET's own APNG writer runs ffmpeg, which the app doesn't ship.
/// Every frame is stored whole; <see cref="APNGOptimizer"/> then shrinks it to the changed areas.
/// </summary>
internal static class ApngWriter
{
    public static void Write(MagickImageCollection frames, string path)
    {
        // Partial frames (such as an animated WebP's) are drawn into whole pictures, so each one can replace the previous.
        // Frames that already cover the canvas are the pictures: coalescing them again would blend semi-transparent
        // pixels twice, as Coalesce leaves the first frame drawn under the next.
        uint width = frames[0].Page.Width > 0 ? frames[0].Page.Width : frames[0].Width;
        uint height = frames[0].Page.Height > 0 ? frames[0].Page.Height : frames[0].Height;
        if (frames.Any(f => f.Width != width || f.Height != height || f.Page.X != 0 || f.Page.Y != 0))
        {
            // Coalescing draws on a canvas copied from the first frame. Without an alpha channel there,
            // transparent areas of later frames turn black.
            if (!frames[0].HasAlpha && frames.Any(f => f.HasAlpha))
                frames[0].Alpha(AlphaAction.Set);
            frames.Coalesce();
        }

        using var output = new MemoryStream();
        output.Write(PngChunks.Signature);
        uint sequence = 0;
        for (int i = 0; i < frames.Count; i++)
        {
            var frame = frames[i];
            byte[] png = EncodeFrame(frame);
            var chunks = PngChunks.Read(png).ToList();
            if (i == 0)
            {
                // IHDR and the colour chunks of the first frame describe the whole animation.
                foreach (var chunk in chunks.Where(c => c.Type == "IHDR" || PngColorChunks.ColorChunkTypes.Contains(c.Type)))
                {
                    output.Write(png, chunk.Offset, chunk.Length);
                    if (chunk.Type == "IHDR")
                        WriteAnimationControl(output, frames.Count, frames[0].AnimationIterations);
                }
            }

            WriteFrameControl(output, ref sequence, frame);
            foreach (var chunk in chunks.Where(c => c.Type == "IDAT"))
            {
                var data = png.AsSpan(chunk.DataOffset, chunk.DataLength);
                if (i == 0)
                {
                    PngChunks.Write(output, "IDAT", data);
                    continue;
                }
                byte[] fdat = new byte[data.Length + 4];
                BinaryPrimitives.WriteUInt32BigEndian(fdat, sequence++);
                data.CopyTo(fdat.AsSpan(4));
                PngChunks.Write(output, "fdAT", fdat);
            }
        }
        PngChunks.Write(output, "IEND", []);
        File.WriteAllBytes(path, output.ToArray());
    }

    // 8-bit RGBA for every frame, as all frames share the first frame's IHDR. Low zlib effort: APNGOptimizer recompresses.
    private static byte[] EncodeFrame(IMagickImage<byte> frame)
    {
        using var copy = frame.Clone();
        copy.Page = new MagickGeometry(0, 0, copy.Width, copy.Height);
        copy.Settings.SetDefines(new PngWriteDefines { CompressionLevel = 1 });
        return copy.ToByteArray(MagickFormat.Png32);
    }

    private static void WriteAnimationControl(Stream output, int frameCount, uint plays)
    {
        Span<byte> actl = stackalloc byte[8];
        BinaryPrimitives.WriteUInt32BigEndian(actl, (uint)frameCount);
        BinaryPrimitives.WriteUInt32BigEndian(actl[4..], plays);
        PngChunks.Write(output, "acTL", actl);
    }

    private static void WriteFrameControl(Stream output, ref uint sequence, IMagickImage<byte> frame)
    {
        var (delayNum, delayDen) = Delay(frame.AnimationDelay, frame.AnimationTicksPerSecond);
        Span<byte> fctl = stackalloc byte[26];
        BinaryPrimitives.WriteUInt32BigEndian(fctl, sequence++);
        BinaryPrimitives.WriteUInt32BigEndian(fctl[4..], frame.Width);
        BinaryPrimitives.WriteUInt32BigEndian(fctl[8..], frame.Height);
        // x and y offsets stay 0
        BinaryPrimitives.WriteUInt16BigEndian(fctl[20..], delayNum);
        BinaryPrimitives.WriteUInt16BigEndian(fctl[22..], delayDen);
        fctl[24] = 0; // dispose: none
        fctl[25] = 0; // blend: source, the frame replaces the canvas
        PngChunks.Write(output, "fcTL", fctl);
    }

    /// <summary>
    /// The frame delay as a 16-bit fraction of a second; delays that don't fit are scaled down.
    /// </summary>
    internal static (ushort Num, ushort Den) Delay(uint delay, int ticksPerSecond)
    {
        ulong num = delay, den = ticksPerSecond > 0 ? (ulong)ticksPerSecond : 100;
        while (num > ushort.MaxValue || den > ushort.MaxValue)
        {
            num = (num + 1) / 2;
            den = Math.Max(1, (den + 1) / 2);
        }
        return ((ushort)num, (ushort)den);
    }
}
