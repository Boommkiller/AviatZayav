namespace AviatZayav.Api.Services;

/// <summary>Проверка сигнатуры PNG/JPG по содержимому, а не только по расширению.</summary>
public static class ImageCheck
{
    public static string Validate(string name, byte[] data)
    {
        var ext = Path.GetExtension(name).ToLowerInvariant();

        if (ext == ".png" && data.Length > 32 &&
            data.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) &&
            data.AsSpan(12, 4).SequenceEqual("IHDR"u8) &&
            data.AsSpan(data.Length - 8, 4).SequenceEqual("IEND"u8))
            return "image/png";

        if (ext is ".jpg" or ".jpeg" && data.Length > 16 &&
            data[0] == 255 && data[1] == 216 && data[2] == 255 && data[^2] == 255 && data[^1] == 217)
            return "image/jpeg";

        throw new Fault(400, "Приложите изображение JPG или PNG без изменения расширения.");
    }
}
