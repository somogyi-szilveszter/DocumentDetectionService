namespace DocumentDetectionService.Models;

/// <summary>Scored document candidate. Corners are ordered clockwise.</summary>
public sealed record DetectionCandidate
{
    public required IReadOnlyList<DocumentPoint> Corners { get; init; }
    public required double Confidence { get; init; }
    public required double AreaRatio { get; init; }
    public required double AspectRatio { get; init; }
    public required double AreaScore { get; init; }
    public required double GeometryScore { get; init; }
    public required double EdgeContinuityScore { get; init; }
    public required double ContrastScore { get; init; }
    public required double TextureScore { get; init; }
    public required double AspectRatioScore { get; init; }
}
