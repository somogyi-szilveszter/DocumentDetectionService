namespace DocumentDetectionService.Models;

/// <summary>A point in the coordinate system of the original input image.</summary>
public readonly record struct DocumentPoint(double X, double Y);
