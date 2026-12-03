namespace DocumentDetectionService.Configuration;

/// <summary>Configurable thresholds and optional document-type validation.</summary>
public sealed class DetectionOptions
{
    /// <summary>When enabled, a detected document must also contain vehicle-registration wording.</summary>
    public bool RequireVehicleRegistration { get; set; }

    public int MaxImageDimension { get; set; } = 1000;
    public int GaussianBlurKernelSize { get; set; } = 5;
    public int MorphologyKernelSize { get; set; } = 5;
    public int MorphologyIterations { get; set; } = 2;

    public double CannyLowThreshold { get; set; } = 40;
    public double CannyHighThreshold { get; set; } = 120;
    public double SecondPassCannyLowThreshold { get; set; } = 25;
    public double SecondPassCannyHighThreshold { get; set; } = 90;

    public int AdaptiveThresholdBlockSize { get; set; } = 31;
    public double AdaptiveThresholdConstant { get; set; } = 10;

    public double MinAreaRatio { get; set; } = 0.015;
    public double MaxAreaRatio { get; set; } = 0.98;
    public int MaxCandidates { get; set; } = 10;
    public double ApproximationEpsilonRatio { get; set; } = 0.02;

    public double DetectedThreshold { get; set; } = 0.65;
    public double UncertainThreshold { get; set; } = 0.40;

    public double AreaWeight { get; set; } = 0.20;
    public double GeometryWeight { get; set; } = 0.20;
    public double EdgeContinuityWeight { get; set; } = 0.20;
    public double ContrastWeight { get; set; } = 0.15;
    public double TextureWeight { get; set; } = 0.15;
    public double AspectRatioWeight { get; set; } = 0.10;

    public DetectionOptions Validate()
    {
        if (MaxImageDimension < 100)
            throw new ArgumentOutOfRangeException(nameof(MaxImageDimension));
        if (GaussianBlurKernelSize < 1 || GaussianBlurKernelSize % 2 == 0)
            throw new ArgumentOutOfRangeException(nameof(GaussianBlurKernelSize));
        if (MorphologyKernelSize < 1 || MorphologyIterations < 0)
            throw new ArgumentOutOfRangeException(nameof(MorphologyKernelSize));
        if (CannyLowThreshold < 0 || CannyHighThreshold <= CannyLowThreshold ||
            SecondPassCannyLowThreshold < 0 ||
            SecondPassCannyHighThreshold <= SecondPassCannyLowThreshold)
            throw new ArgumentException("Canny thresholds are invalid.");
        if (AdaptiveThresholdBlockSize < 3 || AdaptiveThresholdBlockSize % 2 == 0)
            throw new ArgumentOutOfRangeException(nameof(AdaptiveThresholdBlockSize));
        if (MinAreaRatio <= 0 || MaxAreaRatio <= MinAreaRatio || MaxAreaRatio > 1)
            throw new ArgumentException("Area ratios must satisfy 0 < min < max <= 1.");
        if (MaxCandidates < 1)
            throw new ArgumentOutOfRangeException(nameof(MaxCandidates));
        if (ApproximationEpsilonRatio <= 0 || ApproximationEpsilonRatio > 0.1)
            throw new ArgumentOutOfRangeException(nameof(ApproximationEpsilonRatio));
        if (UncertainThreshold < 0 || DetectedThreshold > 1 ||
            DetectedThreshold <= UncertainThreshold)
            throw new ArgumentException("Confidence thresholds must satisfy 0 <= uncertain < detected <= 1.");

        var weights = new[] { AreaWeight, GeometryWeight, EdgeContinuityWeight,
            ContrastWeight, TextureWeight, AspectRatioWeight };
        if (weights.Any(w => w < 0 || w > 1) || Math.Abs(weights.Sum() - 1) > 0.001)
            throw new ArgumentException("Score weights must be non-negative and sum to 1.");

        return this;
    }
}
