using DocumentDetectionService.Configuration;
using OpenCvSharp;

namespace DocumentDetectionService.Processing;

internal sealed class EdgeDetector(DetectionOptions options)
{
    public Mat DetectCanny(Mat gray, bool secondPass)
    {
        var edges = new Mat();
        Cv2.Canny(gray, edges,
            secondPass ? options.SecondPassCannyLowThreshold : options.CannyLowThreshold,
            secondPass ? options.SecondPassCannyHighThreshold : options.CannyHighThreshold);
        CloseGaps(edges);
        return edges;
    }

    public Mat DetectAdaptive(Mat gray)
    {
        var binary = new Mat();
        Cv2.AdaptiveThreshold(gray, binary, 255,
            AdaptiveThresholdTypes.GaussianC, ThresholdTypes.BinaryInv,
            options.AdaptiveThresholdBlockSize, options.AdaptiveThresholdConstant);
        CloseGaps(binary);
        return binary;
    }

    private void CloseGaps(Mat image)
    {
        using var kernel = Cv2.GetStructuringElement(MorphShapes.Rect,
            new Size(options.MorphologyKernelSize, options.MorphologyKernelSize));
        Cv2.MorphologyEx(image, image, MorphTypes.Close, kernel,
            iterations: options.MorphologyIterations);
    }
}
