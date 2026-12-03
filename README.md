# DocumentDetectionService

A reusable .NET 10 class library that detects whether a photo contains a paper document or receipt. It uses classical OpenCV image processing only: no AI model, GPU, external API or network connection is required at runtime.

## Scope

The first version answers **whether a document is likely present**. It does not crop, deskew, OCR or classify document contents. Candidate corner coordinates are returned in the original input image coordinate system for future reuse.

Supported target: `net10.0`.

## Algorithm

1. Decode and downscale the image (longest side defaults to 1000 px).
2. Convert to grayscale and apply Gaussian blur.
3. Run Canny edge detection and morphological closing.
4. If the first pass does not reach the detection threshold, run a second Canny pass and adaptive thresholding.
5. Extract external contours, filter by area and shape, and estimate a rotated rectangle.
6. Score each candidate using area, geometry, edge coverage, inside/outside contrast, texture and aspect ratio.
7. Return the best candidate as Detected, Uncertain or NotDetected.

The confidence is a configurable heuristic score, **not a calibrated probability**. Defaults are starting values and must be tuned against representative positive and negative images.

## Install

The library references the managed OpenCvSharp package. Native OpenCV runtime packages are platform-specific and should be selected by the consuming application.

Linux x64 (headless service):
```bash
dotnet add package DocumentDetectionService
dotnet add package OpenCvSharp4.official.runtime.linux-x64
```

Windows x64:
```bash
dotnet add package DocumentDetectionService
dotnet add package OpenCvSharp4.runtime.win
```

macOS:
```bash
dotnet add package DocumentDetectionService
dotnet add package OpenCvSharp4.runtime.osx.x64
# Apple Silicon: OpenCvSharp4.runtime.osx.arm64
```

Until the library is published to NuGet, add a project reference to `src/DocumentDetectionService/DocumentDetectionService.csproj`.

## Usage

```csharp
using DocumentDetectionService.Configuration;
using DocumentDetectionService.Services;

IDocumentDetectionService detector = new DocumentDetectionService(
    new DetectionOptions
    {
        MaxImageDimension = 1000,
        DetectedThreshold = 0.65,
        UncertainThreshold = 0.40
    });

var result = detector.Detect(await File.ReadAllBytesAsync("photo.jpg"));

if (result.Status == DetectionStatus.Detected)
{
    // Continue with the next processing step.
}
else
{
    // Reject or route uncertain images for another check.
}
```

For ASP.NET Core, register one instance in dependency injection:

```csharp
builder.Services.AddSingleton<IDocumentDetectionService>(
    _ => new DocumentDetectionService(new DetectionOptions()));
```

The service is safe to reuse concurrently: each call owns and disposes its own OpenCV matrices. Do not mutate an options instance after passing it to the service.

## Result semantics

- `Detected`: score is at or above `DetectedThreshold`.
- `Uncertain`: score is between the uncertain and detected thresholds.
- `NotDetected`: no candidate or score below the uncertain threshold.

A rectangle-like object can resemble a document. Tune the thresholds using real target images and include negative examples such as tables, screens, books and packaging.

## Build and test

Requires the .NET 10 SDK.

```bash
dotnet restore DocumentDetectionService.sln
dotnet build DocumentDetectionService.sln -c Release
dotnet test DocumentDetectionService.sln -c Release
```

The test project uses the Linux x64 headless OpenCvSharp native runtime.

## Configuration

All thresholds and score weights are exposed through `DetectionOptions`. Score weights must be non-negative and sum to 1. The default score weights are:

| Signal | Weight |
|---|---:|
| Area | 0.20 |
| Geometry | 0.20 |
| Edge continuity | 0.20 |
| Contrast | 0.15 |
| Texture | 0.15 |
| Aspect ratio | 0.10 |

## Limitations

- Very low contrast, heavily occluded, folded or background-coloured documents may be missed.
- Books, screens, packaging and other rectangular objects may be false positives.
- EXIF orientation normalization is not yet implemented.
- Corner coordinates currently describe the minimum-area rotated rectangle, not a perspective-corrected four-corner document outline.
- Performance and thresholds need validation against a representative dataset.

## License

MIT. See [LICENSE](LICENSE).
