using DocumentDetectionService.Configuration;
using OpenCvSharp;

namespace DocumentDetectionService.Processing;

internal sealed class ContourDetector(DetectionOptions options)
{
    public IReadOnlyList<ContourCandidate> Find(Mat edgeMap)
    {
        using var working = edgeMap.Clone();
        Cv2.FindContours(working, out Point[][] contours, out _,
            RetrievalModes.External, ContourApproximationModes.ApproxSimple);

        var imageArea = (double)edgeMap.Width * edgeMap.Height;
        var found = new List<ContourCandidate>();

        foreach (var contour in contours)
        {
            if (contour.Length < 4)
                continue;

            var area = Math.Abs(Cv2.ContourArea(contour));
            var areaRatio = area / imageArea;
            if (areaRatio < options.MinAreaRatio || areaRatio > options.MaxAreaRatio)
                continue;

            var perimeter = Cv2.ArcLength(contour, true);
            if (perimeter <= 0)
                continue;

            var polygon = Cv2.ApproxPolyDP(contour,
                options.ApproximationEpsilonRatio * perimeter, true);

            if (polygon.Length < 4 || polygon.Length > 12)
            {
                var hull = Cv2.ConvexHull(contour);
                var hullPerimeter = Cv2.ArcLength(hull, true);
                polygon = Cv2.ApproxPolyDP(hull,
                    options.ApproximationEpsilonRatio * hullPerimeter, true);
            }

            if (polygon.Length < 4 || polygon.Length > 12 ||
                !Cv2.IsContourConvex(polygon))
                continue;

            var rect = Cv2.MinAreaRect(contour);
            if (rect.Size.Width < 1 || rect.Size.Height < 1)
                continue;

            var shortSide = Math.Min(rect.Size.Width, rect.Size.Height);
            var longSide = Math.Max(rect.Size.Width, rect.Size.Height);
            var aspect = shortSide / longSide;

            // Accept narrow receipts as well as common paper formats.
            if (aspect < 0.08 || aspect > 1)
                continue;

            found.Add(new ContourCandidate(contour, polygon, area, areaRatio, aspect));
        }

        return found.OrderByDescending(c => c.Area).Take(options.MaxCandidates).ToArray();
    }
}

internal sealed record ContourCandidate(
    Point[] Contour, Point[] Polygon, double Area, double AreaRatio, double AspectRatio);
