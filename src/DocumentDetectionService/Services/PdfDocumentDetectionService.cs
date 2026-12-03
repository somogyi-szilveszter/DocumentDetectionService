using DocumentDetectionService.Configuration;
using DocumentDetectionService.Models;
using PDFtoImage;
using System.Runtime.Versioning;

namespace DocumentDetectionService.Services;

/// <summary>PDFium-backed PDF renderer that streams rendered pages into the image detector.</summary>
[SupportedOSPlatform("Windows")]
[SupportedOSPlatform("Linux")]
[SupportedOSPlatform("macOS")]
public sealed class PdfDocumentDetectionService : IPdfDocumentDetectionService
{
    private readonly IDocumentDetectionService _imageDetector;
    private readonly PdfDetectionOptions _options;

    public PdfDocumentDetectionService(
        IDocumentDetectionService imageDetector,
        PdfDetectionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(imageDetector);
        _imageDetector = imageDetector;
        _options = (options ?? new PdfDetectionOptions()).Validate();
    }

    public PdfDetectionResult Detect(
        ReadOnlyMemory<byte> pdfBytes,
        IReadOnlyList<string?>? recognizedTextByPage = null,
        string? password = null)
    {
        if (pdfBytes.IsEmpty)
            throw new ArgumentException("PDF data cannot be empty.", nameof(pdfBytes));

        using var pdfStream = new MemoryStream(pdfBytes.ToArray(), writable: false);
        var pageCount = Conversion.GetPageCount(pdfStream, leaveOpen: true, password: password);

        if (pageCount > _options.MaxPages)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pdfBytes),
                $"The PDF contains {pageCount} pages; the configured limit is {_options.MaxPages}.");
        }

        if (recognizedTextByPage is not null && recognizedTextByPage.Count > pageCount)
        {
            throw new ArgumentException(
                "OCR text cannot contain more entries than the PDF has pages.",
                nameof(recognizedTextByPage));
        }

        pdfStream.Position = 0;
        var pages = new List<PdfPageDetectionResult>(pageCount);
        var renderOptions = new RenderOptions(Dpi: _options.RenderDpi);
        var pageNumber = 0;

        foreach (var bitmap in Conversion.ToImages(
                     pdfStream,
                     leaveOpen: false,
                     password: password,
                     options: renderOptions))
        {
            using (bitmap)
            using (var png = bitmap.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100))
            {
                if (png is null)
                    throw new InvalidOperationException($"Could not encode PDF page {pageNumber + 1} as PNG.");

                var recognizedText = recognizedTextByPage is not null &&
                                     pageNumber < recognizedTextByPage.Count
                    ? recognizedTextByPage[pageNumber]
                    : null;

                var detection = _imageDetector.Detect(png.ToArray(), recognizedText);
                pages.Add(new PdfPageDetectionResult
                {
                    PageNumber = pageNumber + 1,
                    Detection = detection
                });
            }

            pageNumber++;
        }

        return new PdfDetectionResult
        {
            PageCount = pageCount,
            Pages = pages
        };
    }
}