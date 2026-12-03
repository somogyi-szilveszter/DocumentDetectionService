using DocumentDetectionService.Models;

namespace DocumentDetectionService.Services;

/// <summary>Detects whether an image contains a paper document or receipt.</summary>
public interface IDocumentDetectionService
{
    DetectionResult Detect(ReadOnlyMemory<byte> imageBytes);
}
