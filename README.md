# DocumentDetectionService

A reusable .NET 10 class library that detects document presence using classical OpenCV image processing. No AI model, GPU, external API or network connection is required at runtime.

## Scope

The default mode answers **whether a document is likely present**. An optional strict mode checks whether OCR text contains a distinctive vehicle-registration-certificate heading used in one of the supported countries: HU, SK, SI, HR, RS, RO or CZ. The service does not identify or return the country.

The library does not include an OCR engine. In strict mode, the consuming application must pass OCR text from the same image to `Detect(imageBytes, recognizedText)`. If strict mode is enabled but OCR text is missing, the result is `Uncertain`, never a false positive. This keeps OCR engine choice and language-pack deployment outside the core library.

Supported target: `net10.0`.

## Algorithm

1. Decode and downscale the image (longest side defaults to 1000 px).
2. Convert to grayscale and apply Gaussian blur.
3. Run Canny edge detection and morphological closing.
4. If the first pass does not reach the detection threshold, run a second Canny pass and adaptive thresholding.
5. Extract external contours, filter by area and shape, and estimate a rotated rectangle.
6. Score each candidate using area, geometry, edge coverage, inside/outside contrast, texture and aspect ratio.
7. Return the best candidate as Detected, Uncertain or NotDetected.
8. When strict mode is enabled, validate supplied OCR text against distinctive registration-certificate headings.

The confidence is a configurable heuristic score, **not a calibrated probability**. Defaults are starting values and must be tuned against representative positive and negative images.

## Install

### Project reference

Until the library is published as a NuGet package, add a project reference to `src/DocumentDetectionService/DocumentDetectionService.csproj`. The OpenCvSharp native runtime dependencies flow transitively from that reference; do not add a separate OpenCvSharp runtime package.

### NuGet package

Once published to a feed available to your application, install only:

```bash
dotnet add package DocumentDetectionService
```

The package brings the managed OpenCvSharp wrapper and native runtime dependencies transitively. Consumers do not need to install platform-specific OpenCvSharp packages themselves. If the library is distributed through a private feed such as GitHub Packages, that feed still needs to be configured and authenticated to download the library package; the native runtime packages themselves are public NuGet dependencies.

Supported native runtimes are Windows x64, Linux x64 and macOS x64/ARM64. Windows and Linux x64 use OpenCvSharp's slim builds; macOS uses the platform-specific runtime packages. NuGet selects the native assets matching the consuming application's runtime identifier (RID).

## Usage

### General document check (default)

```csharp
using DocumentDetectionService.Configuration;
using DocumentDetectionService.Models;
using DocumentDetectionService.Services;

IDocumentDetectionService detector = new DocumentDetectionService(
    new DetectionOptions
    {
        RequireVehicleRegistration = false
    });

var result = detector.Detect(await File.ReadAllBytesAsync("photo.jpg"));
if (result.Status == DetectionStatus.Detected)
{
    // A document-like object is present.
}
```

### Strict vehicle-registration check

```csharp
IDocumentDetectionService detector = new DocumentDetectionService(
    new DetectionOptions
    {
        RequireVehicleRegistration = true
    });

// recognizedText must be OCR output extracted from this same image.
var image = await File.ReadAllBytesAsync("registration.jpg");
var recognizedText = await ocrEngine.RecognizeAsync(image);
var result = detector.Detect(image, recognizedText);
```

The strict mode recognizes headings for HU, SK, SI, HR, RS, RO and CZ documents. It performs no country classification. If OCR text is unavailable, the result is `Uncertain` with reason `VehicleRegistrationTextRequired`.

For ASP.NET Core, register one instance in dependency injection:
```csharp
builder.Services.AddSingleton<IDocumentDetectionService>(
    _ => new DocumentDetectionService(new DetectionOptions()));
```

The service is safe to reuse concurrently: each call owns and disposes its own OpenCV matrices. Do not mutate an options instance after passing it to the service.

## Result semantics

- `Detected`: a document was detected; in strict mode, registration wording was also matched.
- `Uncertain`: the image evidence is inconclusive, or strict mode was enabled without OCR text.
- `NotDetected`: no document candidate was found, or supplied OCR text did not match a supported registration-certificate heading.

The `Confidence` value describes the visual document-candidate score only. It is not an OCR or document-type confidence, and is not a calibrated probability.

## Build and test

Requires the .NET 10 SDK.
```bash
dotnet restore DocumentDetectionService.sln
dotnet build DocumentDetectionService.sln -c Release
dotnet test DocumentDetectionService.sln -c Release
```

The CI runs the native image-detection tests on Windows and Linux. This also verifies that the OpenCV native runtime is resolved transitively through the library reference.

## Configuration

All image thresholds and score weights are exposed through `DetectionOptions`. Score weights must be non-negative and sum to 1. The default score weights are:

| Signal | Weight |
|---|---:|
| Area | 0.20 |
| Geometry | 0.20 |
| Edge continuity | 0.20 |
| Contrast | 0.15 |
| Texture | 0.15 |
| Aspect ratio | 0.10 |

| Option | Default | Description |
|---|---:|---|
| `RequireVehicleRegistration` | `false` | Enables the strict OCR-text check. |

## Limitations

- Strict mode depends on the quality and language coverage of the OCR engine supplied by the consuming application.
- Heading matching is an initial deterministic filter, not a trained document classifier; representative scans and OCR outputs from all seven countries are needed to measure false positives and false negatives.
- Very low contrast, heavily occluded, folded or background-coloured documents may be missed.
- Books, screens, packaging and other rectangular objects may be false positives in general-document mode.
- EXIF orientation normalization is not yet implemented.
- Corner coordinates currently describe the minimum-area rotated rectangle, not a perspective-corrected four-corner document outline.
- Performance and thresholds need validation against a representative dataset.

## PDF input

PDF files can be passed directly to `IPdfDocumentDetectionService`. The service uses [PDFtoImage](https://www.nuget.org/packages/PDFtoImage), backed by PDFium and SkiaSharp, to render each page to an in-memory PNG and pass it to the existing image detector. No temporary image files or external command-line tools are required.

```csharp
using DocumentDetectionService.Configuration;
using DocumentDetectionService.Services;

IDocumentDetectionService imageDetector =
    new DocumentDetectionService(new DetectionOptions());

IPdfDocumentDetectionService pdfDetector =
    new PdfDocumentDetectionService(
        imageDetector,
        new PdfDetectionOptions
        {
            RenderDpi = 150,
            MaxPages = 100
        });

var pdfBytes = await File.ReadAllBytesAsync("registration.pdf");
var result = pdfDetector.Detect(pdfBytes);

if (result.IsDetected)
{
    // At least one PDF page contains a detected document.
}

foreach (var page in result.Pages)
{
    Console.WriteLine($"Page {page.PageNumber}: {page.Detection.Status}");
}
```

PDF pages are rendered and detected sequentially to keep memory usage bounded. PDFium rendering is internally serialized because the native renderer is not thread-safe. The default resolution is 150 DPI and the default maximum is 100 pages per PDF; both can be configured. Password-protected PDFs can be opened by passing the password to `Detect`.

For strict vehicle-registration mode, pass OCR output in a list aligned to the PDF pages (zero-based list indexes). Missing OCR entries are treated as unavailable, following the same `Uncertain` behavior as image detection.

The PDF renderer brings its own PDFium and SkiaSharp native dependencies. The consuming application does not need to install additional OpenCV runtime packages; those are included transitively by `DocumentDetectionService`.

## License

MIT. See [LICENSE](LICENSE).
