using DocumentDetectionService.Configuration;
using DocumentDetectionService.Models;

namespace DocumentDetectionService.Processing;

internal sealed class CandidateScorer(DetectionOptions options)
{
    public DetectionCandidate Score(CandidateMetrics metrics, double coordinateScale)
    {
        var confidence =
            metrics.AreaScore * options.AreaWeight +
            metrics.GeometryScore * options.GeometryWeight +
            metrics.EdgeContinuityScore * options.EdgeContinuityWeight +
            metrics.ContrastScore * options.ContrastWeight +
            metrics.TextureScore * options.TextureWeight +
            metrics.AspectRatioScore * options.AspectRatioWeight;

        // A malformed intermediate metric must never leak NaN into public results.
        confidence = double.IsFinite(confidence) ? Math.Clamp(confidence, 0, 1) : 0;

        var corners = metrics.Corners
            .Select(p => new DocumentPoint(p.X * coordinateScale, p.Y * coordinateScale))
            .ToArray();

        return new DetectionCandidate
        {
            Corners = OrderClockwise(corners),
            Confidence = confidence,
            AreaRatio = FiniteOrZero(metrics.AreaRatio),
            AspectRatio = FiniteOrZero(metrics.AspectRatio),
            AreaScore = FiniteOrZero(metrics.AreaScore),
            GeometryScore = FiniteOrZero(metrics.GeometryScore),
            EdgeContinuityScore = FiniteOrZero(metrics.EdgeContinuityScore),
            ContrastScore = FiniteOrZero(metrics.ContrastScore),
            TextureScore = FiniteOrZero(metrics.TextureScore),
            AspectRatioScore = FiniteOrZero(metrics.AspectRatioScore)
        };
    }

    private static double FiniteOrZero(double value) => double.IsFinite(value) ? value : 0;

    private static IReadOnlyList<DocumentPoint> OrderClockwise(IReadOnlyList<DocumentPoint> points)
    {
        var centerX = points.Average(p => p.X);
        var centerY = points.Average(p => p.Y);
        return points.OrderBy(p => Math.Atan2(p.Y - centerY, p.X - centerX)).ToArray();
    }
}
