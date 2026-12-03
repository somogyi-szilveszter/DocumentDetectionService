using DocumentDetectionService.Configuration;
using OpenCvSharp;

namespace DocumentDetectionService.Processing;

internal sealed class ImagePreprocessor(DetectionOptions options)
{
    public PreparedImage Prepare(ReadOnlyMemory<byte> imageBytes)
    {
        if (imageBytes.IsEmpty)
            throw new ArgumentException("Image data cannot be empty.", nameof(imageBytes));

        using var encoded = Mat.FromImageData(imageBytes.ToArray(), ImreadModes.Color);
        if (encoded.Empty())
            throw new ArgumentException("Image data is not a supported or valid image.", nameof(imageBytes));

        var scale = Math.Min(1d, options.MaxImageDimension / (double)Math.Max(encoded.Width, encoded.Height));
        var resized = new Mat();

        if (scale < 1d)
        {
            Cv2.Resize(encoded, resized,
                new Size(Math.Max(1, (int)Math.Round(encoded.Width * scale)),
                         Math.Max(1, (int)Math.Round(encoded.Height * scale))),
                interpolation: InterpolationFlags.Area);
        }
        else
        {
            encoded.CopyTo(resized);
        }

        var gray = new Mat();
        Cv2.CvtColor(resized, gray, ColorConversionCodes.BGR2GRAY);
        Cv2.GaussianBlur(gray, gray,
            new Size(options.GaussianBlurKernelSize, options.GaussianBlurKernelSize), 0);

        return new PreparedImage(resized, gray, 1d / scale);
    }
}

internal sealed class PreparedImage(Mat color, Mat gray, double originalScale) : IDisposable
{
    public Mat Color { get; } = color;
    public Mat Gray { get; } = gray;
    public double OriginalScale { get; } = originalScale;

    public void Dispose()
    {
        Gray.Dispose();
        Color.Dispose();
    }
}
