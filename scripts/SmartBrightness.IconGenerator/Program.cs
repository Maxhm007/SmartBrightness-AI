using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

if (args.Length is < 1 or > 2)
{
    Console.Error.WriteLine("Usage: SmartBrightness.IconGenerator <icon-path> [preview-png-path]");
    return 2;
}

var iconPath = Path.GetFullPath(args[0]);
Directory.CreateDirectory(Path.GetDirectoryName(iconPath)!);
var sizes = new[] { 16, 24, 32, 48, 64, 128, 256 };
var frames = sizes.Select(RenderPng).ToArray();
WriteIcon(iconPath, sizes, frames);

if (args.Length == 2)
{
    var previewPath = Path.GetFullPath(args[1]);
    Directory.CreateDirectory(Path.GetDirectoryName(previewPath)!);
    File.WriteAllBytes(previewPath, RenderPng(256));
}

Console.WriteLine($"Created {iconPath} ({new FileInfo(iconPath).Length:N0} bytes)");
return 0;

static GraphicsPath RoundedRectangle(float x, float y, float width, float height, float radius)
{
    var path = new GraphicsPath();
    var diameter = radius * 2;
    path.AddArc(x, y, diameter, diameter, 180, 90);
    path.AddArc(x + width - diameter, y, diameter, diameter, 270, 90);
    path.AddArc(x + width - diameter, y + height - diameter, diameter, diameter, 0, 90);
    path.AddArc(x, y + height - diameter, diameter, diameter, 90, 90);
    path.CloseFigure();
    return path;
}

static byte[] RenderPng(int size)
{
    using var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
    using var graphics = Graphics.FromImage(bitmap);
    graphics.SmoothingMode = SmoothingMode.AntiAlias;
    graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
    graphics.CompositingQuality = CompositingQuality.HighQuality;
    graphics.Clear(Color.Transparent);
    graphics.ScaleTransform(size / 256f, size / 256f);

    using (var background = RoundedRectangle(8, 8, 240, 240, 54))
    using (var fill = new LinearGradientBrush(new RectangleF(8, 8, 240, 240),
        Color.FromArgb(255, 13, 22, 38), Color.FromArgb(255, 36, 66, 91), 45f))
    using (var border = new Pen(Color.FromArgb(235, 117, 214, 194), 7f))
    {
        graphics.FillPath(fill, background);
        graphics.DrawPath(border, background);
    }

    using (var screen = RoundedRectangle(45, 48, 166, 128, 16))
    using (var screenFill = new SolidBrush(Color.FromArgb(255, 19, 37, 57)))
    using (var screenEdge = new Pen(Color.FromArgb(245, 229, 240, 248), 11f))
    {
        graphics.FillPath(screenFill, screen);
        graphics.DrawPath(screenEdge, screen);
    }

    using (var rays = new Pen(Color.FromArgb(255, 255, 211, 110), 8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
    using (var sun = new SolidBrush(Color.FromArgb(255, 255, 211, 110)))
    {
        const float centerX = 128, centerY = 101;
        for (var i = 0; i < 8; i++)
        {
            var angle = i * Math.PI / 4;
            graphics.DrawLine(rays,
                centerX + (float)Math.Cos(angle) * 39f, centerY + (float)Math.Sin(angle) * 39f,
                centerX + (float)Math.Cos(angle) * 50f, centerY + (float)Math.Sin(angle) * 50f);
        }
        graphics.FillEllipse(sun, centerX - 29, centerY - 29, 58, 58);
    }

    using (var track = new Pen(Color.FromArgb(145, 203, 223, 237), 6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
    using (var indicator = new SolidBrush(Color.FromArgb(255, 117, 214, 194)))
    using (var stand = new SolidBrush(Color.FromArgb(245, 229, 240, 248)))
    {
        graphics.DrawLine(track, 77, 151, 179, 151);
        graphics.FillEllipse(indicator, 142, 143, 16, 16);
        graphics.FillRectangle(stand, 119, 180, 18, 23);
        using var basePath = RoundedRectangle(91, 198, 74, 11, 5);
        graphics.FillPath(stand, basePath);
    }

    using var png = new MemoryStream();
    bitmap.Save(png, ImageFormat.Png);
    return png.ToArray();
}

static void WriteIcon(string path, int[] sizes, byte[][] frames)
{
    using var stream = File.Create(path);
    using var writer = new BinaryWriter(stream);
    writer.Write((ushort)0);
    writer.Write((ushort)1);
    writer.Write((ushort)sizes.Length);

    var offset = 6 + 16 * sizes.Length;
    for (var i = 0; i < sizes.Length; i++)
    {
        var dimension = sizes[i] == 256 ? (byte)0 : (byte)sizes[i];
        writer.Write(dimension);
        writer.Write(dimension);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(frames[i].Length);
        writer.Write(offset);
        offset += frames[i].Length;
    }

    foreach (var frame in frames) writer.Write(frame);
}
