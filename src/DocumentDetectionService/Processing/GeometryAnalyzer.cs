using OpenCvSharp;

namespace DocumentDetectionService.Processing;

internal sealed class GeometryAnalyzer
{
    public CandidateMetrics Analyze(Mat gray, Mat edges, ContourCandidate candidate)
    {
        var rect = Cv2.MinAreaRect(candidate.Contour);
        var corners = rect.Points().Select(p => new Point(
            (int)Math.Round(p.X), (int)Math.Round(p.Y))).ToArray();

        var geometry = GeometryScore(candidate.Polygon);
        var edgeCoverage = EdgeCoverage(edges, corners);
        var (contrast, texture) = AppearanceScores(gray, corners);
        var areaScore = Math.Clamp(candidate.AreaRatio / 0.25, 0, 1);
        var aspectScore = AspectScore(candidate.AspectRatio);

        return new CandidateMetrics(corners, candidate.AreaRatio, candidate.AspectRatio,
            areaScore, geometry, edgeCoverage, contrast, texture, aspectScore);
    }

    private static double GeometryScore(Point[] polygon)
    {
        if (polygon.Length < 4)
            return 0;

        var vertexScore = polygon.Length switch
        {
            4 => 1.0, 5 => 0.90, 6 => 0.82, 7 => 0.74,
            8 => 0.68, _ => 0.55
        };

        var angleScores = new List<double>();
        for (var i = 0; i < polygon.Length; i++)
        {
            var a = polygon[(i - 1 + polygon.Length) % polygon.Length];
            var b = polygon[i];
            var c = polygon[(i + 1) % polygon.Length];
            var angle = Angle(a, b, c);
            angleScores.Add(Math.Clamp(1 - Math.Abs(angle - 90) / 90, 0, 1));
        }

        return Math.Clamp(vertexScore * 0.65 + angleScores.Average() * 0.35, 0, 1);
    }

    private static double Angle(Point a, Point b, Point c)
    {
        var abx = (double)a.X - b.X;
        var aby = (double)a.Y - b.Y;
        var cbx = (double)c.X - b.X;
        var cby = (double)c.Y - b.Y;
        var denominator = Math.Sqrt((abx * abx + aby * aby) * (cbx * cbx + cby * cby));
        if (denominator <= 0 || !double.IsFinite(denominator)) return 0;
        var cosine = Math.Clamp((abx * cbx + aby * cby) / denominator, -1, 1);
        return Math.Acos(cosine) * 180 / Math.PI;
    }

    private static double EdgeCoverage(Mat edges, Point[] corners)
    {
        var hits = 0;
        var samples = 0;
        for (var side = 0; side < corners.Length; side++)
        {
            var start = corners[side];
            var end = corners[(side + 1) % corners.Length];
            var length = Math.Sqrt(Math.Pow(end.X - start.X, 2) + Math.Pow(end.Y - start.Y, 2));
            var count = Math.Max(2, (int)(length / 4));

            for (var i = 0; i <= count; i++)
            {
                var t = i / (double)count;
                var x = (int)Math.Round(start.X + (end.X - start.X) * t);
                var y = (int)Math.Round(start.Y + (end.Y - start.Y) * t);
                if (x < 0 || y < 0 || x >= edges.Width || y >= edges.Height)
                    continue;

                samples++;
                var found = false;
                for (var dy = -2; dy <= 2 && !found; dy++)
                for (var dx = -2; dx <= 2 && !found; dx++)
                {
                    var px = x + dx;
                    var py = y + dy;
                    if (px >= 0 && py >= 0 && px < edges.Width && py < edges.Height &&
                        edges.At<byte>(py, px) > 0)
                        found = true;
                }
                if (found) hits++;
            }
        }

        return samples == 0 ? 0 : (double)hits / samples;
    }

    private static (double Contrast, double Texture) AppearanceScores(Mat gray, Point[] corners)
    {
        using var mask = new Mat(gray.Size(), MatType.CV_8UC1, Scalar.Black);
        Cv2.FillConvexPoly(mask, corners, Scalar.White);
        var insidePixels = Cv2.CountNonZero(mask);
        if (insidePixels == 0)
            return (0, 0);

        using var expanded = new Mat();
        using var kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new Size(9, 9));
        Cv2.Dilate(mask, expanded, kernel);
        using var ring = new Mat();
        Cv2.Subtract(expanded, mask, ring);

        var inside = Cv2.Mean(gray, mask).Val0;
        var ringPixels = Cv2.CountNonZero(ring);
        var outside = ringPixels > 0 ? Cv2.Mean(gray, ring).Val0 : inside;
        var contrast = Math.Clamp(Math.Abs(inside - outside) / 70d, 0, 1);

        Cv2.MeanStdDev(gray, out _, out var std, mask);
        var texture = Math.Clamp(std.Val0 / 55d, 0, 1);
        return (FiniteOrZero(contrast), FiniteOrZero(texture));
    }

    private static double AspectScore(double ratio)
    {
        if (!double.IsFinite(ratio) || ratio <= 0) return 0;
        if (ratio >= 0.30 && ratio <= 0.95) return 1;
        if (ratio < 0.30) return Math.Clamp(ratio / 0.30, 0, 1);
        return Math.Clamp((1 - ratio) / 0.05, 0, 1);
    }

    private static double FiniteOrZero(double value) => double.IsFinite(value) ? value : 0;
}

internal sealed record CandidateMetrics(
    Point[] Corners, double AreaRatio, double AspectRatio,
    double AreaScore, double GeometryScore, double EdgeContinuityScore,
    double ContrastScore, double TextureScore, double AspectRatioScore);
