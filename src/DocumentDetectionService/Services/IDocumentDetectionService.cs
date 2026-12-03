using DocumentDetectionService.Models;

namespace DocumentDetectionService.Services;

/// <summary>Detects document presence and optionally validates vehicle-registration wording.</summary>
public interface IDocumentDetectionService
{
    /// <summary>
    /// Detects a document in the image. When strict registration checking is enabled,
    /// recognizedText must contain OCR output extracted from the same image.
    /// </summary>
    DetectionResult Detect(ReadOnlyMemory<byte> imageBytes, string? recognizedText = null);
}
