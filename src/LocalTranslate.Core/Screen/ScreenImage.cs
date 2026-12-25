using System.Numerics;
using LocalTranslate.Core.Selection;

namespace LocalTranslate.Core.Screen;

public sealed class ScreenImage
{
    private const int BytesPerPixel = 4;

    public ScreenImage(ScreenRect area, byte[] pixels) : this(area, area.Width, area.Height, pixels)
    {
    }

    private ScreenImage(ScreenRect area, int width, int height, byte[] pixels)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(pixels.Length, width * height * BytesPerPixel);
        (Area, Width, Height, Pixels) = (area, width, height, pixels);
    }

    public ScreenRect Area { get; }
    public int Width { get; }
    public int Height { get; }
    public byte[] Pixels { get; }

    public ScreenImage Crop(ScreenRect area)
    {
        var left = Math.Clamp(area.X, Area.X, Area.X + Area.Width);
        var top = Math.Clamp(area.Y, Area.Y, Area.Y + Area.Height);
        var width = Math.Clamp(area.X + area.Width, left, Area.X + Area.Width) - left;
        var height = Math.Clamp(area.Y + area.Height, top, Area.Y + Area.Height) - top;
        var result = new byte[width * height * BytesPerPixel];
        var row = width * BytesPerPixel;
        for (var y = 0; y < height; y++)
        {
            var start = (((top - Area.Y + y) * Width) + left - Area.X) * BytesPerPixel;
            Pixels.AsSpan(start, row).CopyTo(result.AsSpan(y * row));
        }

        return new ScreenImage(new ScreenRect(left, top, width, height), result);
    }

    public ScreenImage Resize(double scale)
    {
        var width = Math.Max(1, (int)Math.Round(Width * scale));
        var height = Math.Max(1, (int)Math.Round(Height * scale));
        var result = new byte[width * height * BytesPerPixel];
        var columns = Enumerable.Range(0, width).Select(x => CubicSample.At(x, scale, Width)).ToArray();
        Parallel.For(0, height, () => new Vector4[Width], (y, _, line) =>
        {
            var row = CubicSample.At(y, scale, Height);
            for (var x = 0; x < Width; x++)
            {
                line[x] = row.Mix(At(x, row.First), At(x, row.Second), At(x, row.Third), At(x, row.Fourth));
            }

            var target = result.AsSpan(y * width * BytesPerPixel, width * BytesPerPixel);
            for (var x = 0; x < width; x++)
            {
                var column = columns[x];
                var color = column.Mix(line[column.First], line[column.Second], line[column.Third], line[column.Fourth]);
                color = Vector4.Clamp(color + new Vector4(0.5f), Vector4.Zero, new Vector4(byte.MaxValue));
                for (var channel = 0; channel < BytesPerPixel; channel++)
                {
                    target[(x * BytesPerPixel) + channel] = (byte)color[channel];
                }
            }

            return line;
        }, _ => { });
        return new ScreenImage(Area, width, height, result);
    }

    private Vector4 At(int x, int y)
    {
        var pixel = Pixels.AsSpan(((y * Width) + x) * BytesPerPixel, BytesPerPixel);
        return new Vector4(pixel[0], pixel[1], pixel[2], pixel[3]);
    }
}
