namespace DocumentDetectionService.Models;

/// <summary>Result of a document presence check.</summary>
public sealed record DetectionResult
{
    public required DetectionStatus Status { get; init; }
    /// <summary>Heuristic score in the range [0, 1]; not a calibrated probability.</summary>
    public required double Confidence { get; init; }
    public DetectionCandidate? BestCandidate { get; init; }
    public IReadOnlyList<DetectionCandidate> Candidates { get; init; } = [];
    public required string Reason { get; init; }
    public bool IsDetected => Status == DetectionStatus.Detected;
}
