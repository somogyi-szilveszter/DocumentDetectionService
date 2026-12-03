using DocumentDetectionService.Configuration;
using DocumentDetectionService.Models;
using DocumentDetectionService.Services;
using Xunit;

namespace DocumentDetectionService.Tests;

public sealed class PdfDocumentDetectionServiceTests
{
    [Fact]
    public void Detect_EmptyPdf_ThrowsArgumentException()
    {
        var service = new PdfDocumentDetectionService(new StubImageDetector());

        Assert.Throws<ArgumentException>(() => service.Detect(ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public void Constructor_InvalidRenderDpi_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PdfDocumentDetectionService(
                new StubImageDetector(),
                new PdfDetectionOptions { RenderDpi = 600 }));
    }

    [Fact]
    public void Constructor_InvalidMaxPages_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PdfDocumentDetectionService(
                new StubImageDetector(),
                new PdfDetectionOptions { MaxPages = 0 }));
    }

    private sealed class StubImageDetector : IDocumentDetectionService
    {
        public DetectionResult Detect(ReadOnlyMemory<byte> imageBytes, string? recognizedText = null) =>
            new()
            {
                Status = DetectionStatus.NotDetected,
                Confidence = 0,
                Reason = "Test"
            };
    }
}