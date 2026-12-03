using DocumentDetectionService.Configuration;
using DocumentDetectionService.Models;
using DocumentDetectionService.Services;
using DocumentDetectionServiceImpl = DocumentDetectionService.Services.DocumentDetectionService;
using OpenCvSharp;
using Xunit;

namespace DocumentDetectionService.Tests;

public sealed class DocumentDetectionServiceTests
{
    private readonly IDocumentDetectionService _sut =
        new DocumentDetectionServiceImpl(new DetectionOptions
        {
            DetectedThreshold = 0.55,
            UncertainThreshold = 0.35
        });

    [Fact]
    public void Detect_WhenImageContainsPaper_ReturnsCandidate()
    {
        using var image = CreateDocumentImage();
        Cv2.ImEncode(".jpg", image, out var bytes);

        var result = _sut.Detect(bytes);

        Assert.NotNull(result.BestCandidate);
        Assert.NotEmpty(result.BestCandidate.Corners);
        Assert.InRange(result.Confidence, 0, 1);
        Assert.NotEqual(DetectionStatus.NotDetected, result.Status);
    }

    [Fact]
    public void Detect_WhenImageIsBlank_DoesNotReportDocument()
    {
        using var image = new Mat(new Size(640, 480), MatType.CV_8UC3,
            new Scalar(120, 120, 120));
        Cv2.ImEncode(".jpg", image, out var bytes);

        var result = _sut.Detect(bytes);

        Assert.Equal(DetectionStatus.NotDetected, result.Status);
    }

    [Fact]
    public void Detect_WhenInputIsEmpty_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _sut.Detect(ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public void Detect_WhenInputIsNotAnImage_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _sut.Detect(new byte[] { 1, 2, 3, 4 }));
    }

    [Fact]
    public void Detect_ReturnsCornersInOriginalImageCoordinates()
    {
        using var image = new Mat(new Size(1600, 1200), MatType.CV_8UC3,
            new Scalar(75, 75, 75));
        Cv2.Rectangle(image, new Point(200, 100), new Point(1400, 1100),
            new Scalar(245, 245, 245), -1);
        Cv2.Rectangle(image, new Point(200, 100), new Point(1400, 1100),
            new Scalar(235, 235, 235), 4);
        Cv2.ImEncode(".jpg", image, out var bytes);

        var result = _sut.Detect(bytes);

        Assert.NotNull(result.BestCandidate);
        Assert.Contains(result.BestCandidate.Corners, p => p.X > 1200);
        Assert.Contains(result.BestCandidate.Corners, p => p.Y > 900);
    }

    [Fact]
    public void Detect_WhenStrictModeIsDisabled_DoesNotRequireOcrText()
    {
        using var image = CreateDocumentImage();
        Cv2.ImEncode(".jpg", image, out var bytes);
        var detector = new DocumentDetectionServiceImpl(new DetectionOptions
        {
            RequireVehicleRegistration = false,
            DetectedThreshold = 0.55,
            UncertainThreshold = 0.35
        });

        var result = detector.Detect(bytes);

        Assert.Equal(DetectionStatus.Detected, result.Status);
        Assert.Equal("DocumentDetected", result.Reason);
    }

    [Fact]
    public void Detect_WhenStrictModeIsEnabledWithoutOcrText_ReturnsUncertain()
    {
        using var image = CreateDocumentImage();
        Cv2.ImEncode(".jpg", image, out var bytes);
        var detector = CreateStrictDetector();

        var result = detector.Detect(bytes);

        Assert.Equal(DetectionStatus.Uncertain, result.Status);
        Assert.Equal("VehicleRegistrationTextRequired", result.Reason);
    }

    [Theory]
    [InlineData("FORGALMI ENGEDÉLY")]
    [InlineData("OSVEDCENIE O EVIDENCII")]
    [InlineData("PROMETNO DOVOLJENJE")]
    [InlineData("PROMETNA DOZVOLA")]
    [InlineData("SAOBRAĆAJNA DOZVOLA")]
    [InlineData("CERTIFICAT DE ÎNMATRICULARE")]
    [InlineData("OSVĚDČENÍ O REGISTRACI")]
    public void Detect_WhenStrictModeAndSupportedRegistrationHeadingIsPresent_ReturnsDetected(string heading)
    {
        using var image = CreateDocumentImage();
        Cv2.ImEncode(".jpg", image, out var bytes);

        var result = CreateStrictDetector().Detect(bytes, heading);

        Assert.Equal(DetectionStatus.Detected, result.Status);
        Assert.Equal("VehicleRegistrationDetected", result.Reason);
    }

    [Fact]
    public void Detect_WhenStrictModeAndOtherDocumentTextIsPresent_ReturnsNotDetected()
    {
        using var image = CreateDocumentImage();
        Cv2.ImEncode(".jpg", image, out var bytes);

        var result = CreateStrictDetector().Detect(bytes, "INVOICE\nTOTAL AMOUNT\nPAYMENT DUE");

        Assert.Equal(DetectionStatus.NotDetected, result.Status);
        Assert.Equal("NotVehicleRegistration", result.Reason);
    }

    private static IDocumentDetectionService CreateStrictDetector() =>
        new DocumentDetectionServiceImpl(new DetectionOptions
        {
            RequireVehicleRegistration = true,
            DetectedThreshold = 0.55,
            UncertainThreshold = 0.35
        });

    private static Mat CreateDocumentImage()
    {
        var image = new Mat(new Size(640, 480), MatType.CV_8UC3,
            new Scalar(75, 75, 75));

        Cv2.Rectangle(image, new Point(90, 35), new Point(550, 445),
            new Scalar(245, 245, 245), -1);
        Cv2.Rectangle(image, new Point(90, 35), new Point(550, 445),
            new Scalar(235, 235, 235), 3);

        for (var y = 90; y < 380; y += 35)
            Cv2.Line(image, new Point(135, y), new Point(500, y),
                new Scalar(80, 80, 80), 2);

        return image;
    }
}
