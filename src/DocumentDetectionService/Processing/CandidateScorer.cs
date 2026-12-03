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

        var corners = metrics.Corners
            .Select(p => new DocumentPoint(p.X * coordinateScale, p.Y * coordinateScale))
            .ToArray();

        return new DetectionCandidate
        {
            Corners = OrderClockwise(corners),
            Confidence = Math.Clamp(confidence, 0, 1),
            AreaRatio = metrics.AreaRatio,
            AspectRatio = metrics.AspectRatio,
            AreaScore = metrics.AreaScore,
            GeometryScore = metrics.GeometryScore,
            EdgeContinuityScore = metrics.EdgeContinuityScore,
            ContrastScore = metrics.ContrastScore,
            TextureScore = metrics.TextureScore,
            AspectRatioScore = metrics.AspectRatioScore
        };
    }

    private static IReadOnlyList<DocumentPoint> OrderClockwise(IReadOnlyList<DocumentPoint> points)
    {
        var centerX = points.Average(p => p.X);
        var centerY = points.Average(p => p.Y);
        return points.OrderBy(p => Math.Atan2(p.Y - centerY, p.X - centerX)).ToArray();
    }
}
