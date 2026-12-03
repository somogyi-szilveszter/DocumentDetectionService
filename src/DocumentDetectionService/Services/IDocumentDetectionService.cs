using DocumentDetectionService.Models;

namespace DocumentDetectionService.Services;

/// <summary>Detects document presence and optionally validates vehicle-registration wording.</summary>
public interface IDocumentDetectionService
{
    /// <param name="imageBytes">Encoded image bytes.</param>
    /// <param name="recognizedText">
    /// Optional OCR text extracted from the same image. Required when
    /// <see cref="Configuration.DetectionOptions.RequireVehicleRegistration"/> is enabled.
    /// </param>
    DetectionResult Detect(ReadOnlyMemory<byte> imageBytes, string? recognizedText = null);
}
