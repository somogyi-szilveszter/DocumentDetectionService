using DocumentDetectionService.Models;

namespace DocumentDetectionService.Services;

/// <summary>Renders PDF pages and detects documents on each page.</summary>
public interface IPdfDocumentDetectionService
{
    /// <summary>
    /// Detects documents on every page of a PDF. OCR text is matched by zero-based page index.
    /// </summary>
    PdfDetectionResult Detect(
        ReadOnlyMemory<byte> pdfBytes,
        IReadOnlyList<string?>? recognizedTextByPage = null,
        string? password = null);
}