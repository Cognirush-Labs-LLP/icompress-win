using ImageMagick;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;

namespace miCompressor.core;

/// <summary>
/// Decodes animated PNG (APNG) into full-canvas frames. Magick.NET's own PNG reader returns the first image only,
/// and its APNG support runs ffmpeg, which the app doesn't ship.
/// </summary>
internal static class ApngDecoder
{
    private const byte DisposeBackground = 1;
    private const byte DisposePrevious = 2;
    private const byte BlendSource = 0;

    private sealed class Frame
    {
        public uint Width, Height, X, Y;
        public ushort DelayNum, DelayDen;
        public byte Dispose, Blend;
        public readonly MemoryStream Data = new();
    }

    /// <summary>
    /// Reads every frame of the animation, each one the whole canvas as it looks when shown.
    /// A PNG without animation chunks gives its single image.
    /// </summary>
    /// <exception cref="InvalidDataException">The animation chunks break the APNG rules. Viewers then show the default image only.</exception>
    public static MagickImageCollection Read(string path)
    {
        byte[] png = File.ReadAllBytes(path);
        var (width, height, plays, frames, decodeChunks, ihdr) = Parse(png);
        if (frames == null)
            return new MagickImageCollection(path, MagickFormat.Png);

        var collection = new MagickImageCollection();
        var canvas = new MagickImage(MagickColors.Transparent, width, height);
        try
        {
            for (int i = 0; i < frames.Count; i++)
            {
                Frame frame = frames[i];
                using MagickImage image = DecodeFrame(ihdr, decodeChunks, frame);
                // A frame's own colour type (palette, grey) would otherwise be blended in that colour space.
                image.ColorType = ColorType.TrueColorAlpha;

                byte dispose = i == 0 && frame.Dispose == DisposePrevious ? DisposeBackground : frame.Dispose;
                MagickImage? previous = dispose == DisposePrevious ? (MagickImage)canvas.Clone() : null;

                canvas.Composite(image, (int)frame.X, (int)frame.Y, frame.Blend == BlendSource ? CompositeOperator.Copy : CompositeOperator.Over);

                var shown = (MagickImage)canvas.Clone();
                shown.Page = new MagickGeometry(0, 0, width, height);
                // Milliseconds for every frame: some writers (JPEG XL) use one tick rate for the whole animation.
                shown.AnimationTicksPerSecond = 1000;
                shown.AnimationDelay = (uint)Math.Round(frame.DelayNum * 1000.0 / (frame.DelayDen == 0 ? 100 : frame.DelayDen)); // the spec reads 0 as 100
                shown.AnimationIterations = plays;
                shown.GifDisposeMethod = GifDisposeMethod.Background; // each frame is the whole picture, nothing shows through
                collection.Add(shown);

                if (dispose == DisposeBackground)
                {
                    using var clear = new MagickImage(MagickColors.Transparent, frame.Width, frame.Height);
                    canvas.Composite(clear, (int)frame.X, (int)frame.Y, CompositeOperator.Copy);
                }
                else if (previous != null)
                {
                    canvas.Dispose();
                    canvas = previous;
                }
            }
            return collection;
        }
        catch
        {
            collection.Dispose();
            throw;
        }
        finally
        {
            canvas.Dispose();
        }
    }

    /// <summary>
    /// Checks the animation chunks and collects each frame's compressed data. Frames are null when the PNG has no acTL.
    /// </summary>
    private static (uint Width, uint Height, uint Plays, List<Frame>? Frames, List<byte[]> DecodeChunks, byte[] Ihdr) Parse(byte[] png)
    {
        if (png.Length < PngChunks.Signature.Length || !png.AsSpan(0, PngChunks.Signature.Length).SequenceEqual(PngChunks.Signature))
            throw new InvalidDataException("Not a PNG file.");

        byte[]? ihdr = null;
        var decodeChunks = new List<byte[]>(); // PLTE and tRNS, which every frame needs to decode
        uint? frameCount = null, plays = null;
        var frames = new List<Frame>();
        Frame? current = null;
        uint nextSequence = 0;
        bool seenIdat = false, defaultImageIsFrame = false;

        foreach (var chunk in PngChunks.Read(png))
        {
            var data = png.AsSpan(chunk.DataOffset, chunk.DataLength);
            switch (chunk.Type)
            {
                case "IHDR":
                    ihdr = data.ToArray();
                    break;
                case "PLTE":
                case "tRNS":
                    decodeChunks.Add(png.AsSpan(chunk.Offset, chunk.Length).ToArray());
                    break;
                case "acTL":
                    if (frameCount != null || seenIdat || data.Length != 8)
                        throw new InvalidDataException("acTL is repeated, after IDAT, or the wrong size.");
                    frameCount = BinaryPrimitives.ReadUInt32BigEndian(data);
                    plays = BinaryPrimitives.ReadUInt32BigEndian(data[4..]);
                    if (frameCount == 0 || frameCount > int.MaxValue || plays > int.MaxValue)
                        throw new InvalidDataException("acTL frame count or play count is out of range.");
                    break;
                case "fcTL":
                    if (data.Length != 26)
                        throw new InvalidDataException("fcTL is the wrong size.");
                    if (current != null && current.Data.Length == 0)
                        throw new InvalidDataException("A frame has no image data.");
                    ReadSequence(data, ref nextSequence);
                    current = new Frame
                    {
                        Width = BinaryPrimitives.ReadUInt32BigEndian(data[4..]),
                        Height = BinaryPrimitives.ReadUInt32BigEndian(data[8..]),
                        X = BinaryPrimitives.ReadUInt32BigEndian(data[12..]),
                        Y = BinaryPrimitives.ReadUInt32BigEndian(data[16..]),
                        DelayNum = BinaryPrimitives.ReadUInt16BigEndian(data[20..]),
                        DelayDen = BinaryPrimitives.ReadUInt16BigEndian(data[22..]),
                        Dispose = data[24],
                        Blend = data[25],
                    };
                    if (!seenIdat)
                        defaultImageIsFrame = true;
                    frames.Add(current);
                    break;
                case "IDAT":
                    seenIdat = true;
                    if (defaultImageIsFrame)
                        current!.Data.Write(data);
                    break;
                case "fdAT":
                    if (current == null || current == frames[0] && defaultImageIsFrame || data.Length < 4)
                        throw new InvalidDataException("fdAT without its own fcTL.");
                    ReadSequence(data, ref nextSequence);
                    current.Data.Write(data[4..]);
                    break;
            }
        }

        if (ihdr == null || ihdr.Length != 13)
            throw new InvalidDataException("Missing IHDR.");
        uint width = BinaryPrimitives.ReadUInt32BigEndian(ihdr);
        uint height = BinaryPrimitives.ReadUInt32BigEndian(ihdr.AsSpan(4));
        if (frameCount == null)
            return (width, height, 0, null, decodeChunks, ihdr); // a still PNG

        if (frames.Count != frameCount)
            throw new InvalidDataException($"acTL says {frameCount} frames, the file has {frames.Count}.");
        foreach (Frame frame in frames)
        {
            if (frame.Data.Length == 0)
                throw new InvalidDataException("A frame has no image data.");
            if (frame.Width == 0 || frame.Height == 0 || (ulong)frame.X + frame.Width > width || (ulong)frame.Y + frame.Height > height
                || frame.Dispose > DisposePrevious || frame.Blend > 1)
                throw new InvalidDataException("A frame's fcTL is invalid or outside the canvas.");
        }
        if (defaultImageIsFrame && (frames[0].Width != width || frames[0].Height != height || frames[0].X != 0 || frames[0].Y != 0))
            throw new InvalidDataException("The default image's fcTL doesn't cover the canvas.");

        return (width, height, plays!.Value, frames, decodeChunks, ihdr);
    }

    // fcTL and fdAT chunks share one sequence, which starts at 0 and has no gaps.
    private static void ReadSequence(ReadOnlySpan<byte> data, ref uint next)
    {
        if (BinaryPrimitives.ReadUInt32BigEndian(data) != next)
            throw new InvalidDataException("Sequence numbers are out of order.");
        next++;
    }

    /// <summary>
    /// Wraps one frame's data in a PNG of its own size and decodes it with Magick's PNG reader.
    /// </summary>
    private static MagickImage DecodeFrame(byte[] ihdr, List<byte[]> decodeChunks, Frame frame)
    {
        using var single = new MemoryStream();
        single.Write(PngChunks.Signature);
        byte[] header = (byte[])ihdr.Clone();
        BinaryPrimitives.WriteUInt32BigEndian(header, frame.Width);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4), frame.Height);
        PngChunks.Write(single, "IHDR", header);
        foreach (byte[] chunk in decodeChunks)
            single.Write(chunk);
        PngChunks.Write(single, "IDAT", frame.Data.GetBuffer().AsSpan(0, (int)frame.Data.Length));
        PngChunks.Write(single, "IEND", []);

        var image = new MagickImage();
        string? warning = null; // such as too much image data, which libpng only warns about
        image.Warning += (_, e) => warning ??= e.Message;
        try
        {
            image.Read(single.ToArray(), new MagickReadSettings { Format = MagickFormat.Png });
        }
        catch (MagickException ex)
        {
            warning ??= ex.Message;
        }
        if (warning != null)
        {
            image.Dispose();
            throw new InvalidDataException("A frame's image data is damaged: " + warning);
        }
        if (image.Width != frame.Width || image.Height != frame.Height)
        {
            image.Dispose();
            throw new InvalidDataException("A frame decoded to the wrong size.");
        }
        return image;
    }
}
