using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LockPig.Controls;

internal static class PixelArtwork
{
    // Some original PNGs use an opaque cream matte. Clear only the pixels
    // connected to the outside edge, keeping white areas inside the artwork.
    internal static BitmapSource WithoutMatte(BitmapSource source)
    {
        var image = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        int width = image.PixelWidth;
        int height = image.PixelHeight;
        byte[] pixels = new byte[width * height * 4];
        image.CopyPixels(pixels, width * 4, 0);
        Queue<int> queue = new();
        void Visit(int x, int y)
        {
            if (x < 0 || x >= width || y < 0 || y >= height) return;
            int n = y * width + x;
            int i = n * 4;
            if (pixels[i + 3] == 0 || pixels[i] < 220 || pixels[i+1] < 236 || pixels[i+2] < 239) return;
            pixels[i + 3] = 0;
            queue.Enqueue(n);
        }

        for (int x = 0; x < width; x++) { Visit(x, 0); Visit(x, height - 1); }
        for (int y = 0; y < height; y++) { Visit(0, y); Visit(width - 1, y); }
        while (queue.TryDequeue(out int p))
        {
            int x = p % width, y = p / width;
            Visit(x-1, y);
            Visit(x+1, y);
            Visit(x, y-1);
            Visit(x, y+1);
        }
        var result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        result.Freeze();
        return result;
    }

    internal static BitmapSource ApplyCoat(BitmapSource image, string skin)
    {
        if (skin == "orange")
        {
            return image;
        }

        // Tint the warm fur, preserving the outline, eyes and pink details.
        var source = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        int stride = source.PixelWidth * 4;
        byte[] pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        for (int i = 0; i < pixels.Length; i += 4)
        {
            int blue = pixels[i], green = pixels[i + 1], red = pixels[i + 2];
            if (skin == "black" && red > 225 && green > 222 && blue > 205)
            {
                pixels[i] = 79;
                pixels[i + 1] = 67;
                pixels[i + 2] = 64;
                continue;
            }
            if (pixels[i + 3] == 0 || red < 100 || green < blue || red - blue < 10)
            {
                continue;
            }
            int tone = skin == "tuxedo" && blue > 178 ? 236 : 18 + green / 5;
            pixels[i] = (byte)(tone + 12);
            pixels[i + 1] = (byte)(tone + 3);
            pixels[i + 2] = (byte)tone;
        }
        var result = BitmapSource.Create(source.PixelWidth, source.PixelHeight, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        result.Freeze();
        return result;
    }
}
