namespace DocumentDetectionService.Models;

/// <summary>Document detection result for one PDF page. Page numbers are one-based.</summary>
public sealed record PdfPageDetectionResult
{
    public required int PageNumber { get; init; }
    public required DetectionResult Detection { get; init; }
}