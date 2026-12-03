namespace DocumentDetectionService.Models;

/// <summary>Aggregated document detection result for a PDF.</summary>
public sealed record PdfDetectionResult
{
    public required int PageCount { get; init; }
    public required IReadOnlyList<PdfPageDetectionResult> Pages { get; init; }
    public int DetectedPageCount => Pages.Count(page => page.Detection.IsDetected);
    public bool IsDetected => DetectedPageCount > 0;
}