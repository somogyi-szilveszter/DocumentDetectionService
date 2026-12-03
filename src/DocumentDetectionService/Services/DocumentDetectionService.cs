using DocumentDetectionService.Configuration;
using DocumentDetectionService.Models;
using DocumentDetectionService.Processing;

namespace DocumentDetectionService.Services;

/// <summary>CPU-based, two-pass document detector with optional registration-certificate validation.</summary>
public sealed class DocumentDetectionService : IDocumentDetectionService
{
    private readonly DetectionOptions _options;
    private readonly ImagePreprocessor _preprocessor;
    private readonly EdgeDetector _edgeDetector;
    private readonly ContourDetector _contourDetector;
    private readonly GeometryAnalyzer _geometryAnalyzer = new();
    private readonly CandidateScorer _scorer;

    public DocumentDetectionService(DetectionOptions? options = null)
    {
        _options = (options ?? new DetectionOptions()).Validate();
        _preprocessor = new ImagePreprocessor(_options);
        _edgeDetector = new EdgeDetector(_options);
        _contourDetector = new ContourDetector(_options);
        _scorer = new CandidateScorer(_options);
    }

    public DetectionResult Detect(ReadOnlyMemory<byte> imageBytes, string? recognizedText = null)
    {
        using var prepared = _preprocessor.Prepare(imageBytes);
        using var primaryEdges = _edgeDetector.DetectCanny(prepared.Gray, secondPass: false);
        var candidates = Evaluate(prepared.Gray, primaryEdges, prepared.OriginalScale);

        var best = candidates.OrderByDescending(c => c.Confidence).FirstOrDefault();
        if (best is null || best.Confidence < _options.DetectedThreshold)
        {
            using var secondaryCanny = _edgeDetector.DetectCanny(prepared.Gray, secondPass: true);
            using var adaptive = _edgeDetector.DetectAdaptive(prepared.Gray);
            var secondary = Evaluate(prepared.Gray, secondaryCanny, prepared.OriginalScale)
                .Concat(Evaluate(prepared.Gray, adaptive, prepared.OriginalScale));
            candidates = Merge(candidates.Concat(secondary));
            best = candidates.OrderByDescending(c => c.Confidence).FirstOrDefault();
        }

        if (best is null)
        {
            return new DetectionResult
            {
                Status = DetectionStatus.NotDetected,
                Confidence = 0,
                Reason = "NoDocumentCandidate"
            };
        }

        var documentStatus = best.Confidence >= _options.DetectedThreshold
            ? DetectionStatus.Detected
            : best.Confidence >= _options.UncertainThreshold
                ? DetectionStatus.Uncertain
                : DetectionStatus.NotDetected;

        if (documentStatus != DetectionStatus.Detected)
        {
            return CreateResult(documentStatus, best, candidates,
                documentStatus == DetectionStatus.Uncertain
                    ? "InsufficientConfidence"
                    : "InsufficientDocumentEvidence");
        }

        if (!_options.RequireVehicleRegistration)
            return CreateResult(DetectionStatus.Detected, best, candidates, "DocumentDetected");

        if (string.IsNullOrWhiteSpace(recognizedText))
            return CreateResult(DetectionStatus.Uncertain, best, candidates,
                "VehicleRegistrationTextRequired");

        return VehicleRegistrationTextMatcher.IsMatch(recognizedText)
            ? CreateResult(DetectionStatus.Detected, best, candidates, "VehicleRegistrationDetected")
            : CreateResult(DetectionStatus.NotDetected, best, candidates, "NotVehicleRegistration");
    }

    private DetectionResult CreateResult(
        DetectionStatus status,
        DetectionCandidate best,
        IEnumerable<DetectionCandidate> candidates,
        string reason) =>
        new()
        {
            Status = status,
            Confidence = best.Confidence,
            BestCandidate = best,
            Candidates = candidates.OrderByDescending(c => c.Confidence)
                .Take(_options.MaxCandidates).ToArray(),
            Reason = reason
        };

    private List<DetectionCandidate> Evaluate(
        OpenCvSharp.Mat gray, OpenCvSharp.Mat edges, double coordinateScale)
    {
        var result = new List<DetectionCandidate>();
        foreach (var contour in _contourDetector.Find(edges))
        {
            var metrics = _geometryAnalyzer.Analyze(gray, edges, contour);
            result.Add(_scorer.Score(metrics, coordinateScale));
        }
        return result;
    }

    private static List<DetectionCandidate> Merge(IEnumerable<DetectionCandidate> candidates)
    {
        var merged = new List<DetectionCandidate>();
        foreach (var candidate in candidates.OrderByDescending(c => c.Confidence))
        {
            var center = Center(candidate);
            var duplicate = merged.Any(existing =>
            {
                var other = Center(existing);
                var distance = Math.Sqrt(Math.Pow(center.X - other.X, 2) +
                                         Math.Pow(center.Y - other.Y, 2));
                return distance < 20;
            });
            if (!duplicate) merged.Add(candidate);
        }
        return merged;
    }

    private static (double X, double Y) Center(DetectionCandidate candidate) =>
        (candidate.Corners.Average(p => p.X), candidate.Corners.Average(p => p.Y));
}
