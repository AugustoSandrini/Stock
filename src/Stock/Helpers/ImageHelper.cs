using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Stock.Helpers;

public static class ImageHelper
{
    /// <summary>Lê uma imagem do disco, reduz para no máximo maxSize px e devolve os bytes em PNG.</summary>
    public static byte[] LoadThumbnail(string path, int maxSize)
    {
        var source = new BitmapImage();
        source.BeginInit();
        source.CacheOption = BitmapCacheOption.OnLoad;
        source.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        source.UriSource = new Uri(path);
        source.EndInit();
        source.Freeze();

        BitmapSource result = source;
        double scale = Math.Min(1.0, maxSize / (double)Math.Max(source.PixelWidth, source.PixelHeight));
        if (scale < 1.0)
            result = new TransformedBitmap(source, new ScaleTransform(scale, scale));

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(result));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    public static ImageSource? FromBytes(byte[]? bytes)
    {
        if (bytes is null || bytes.Length == 0) return null;
        try
        {
            var img = new BitmapImage();
            using var ms = new MemoryStream(bytes);
            img.BeginInit();
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.StreamSource = ms;
            img.EndInit();
            img.Freeze();
            return img;
        }
        catch
        {
            return null;
        }
    }
}
