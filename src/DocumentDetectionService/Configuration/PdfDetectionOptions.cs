namespace DocumentDetectionService.Configuration;

/// <summary>Controls PDF page rendering before document detection.</summary>
public sealed class PdfDetectionOptions
{
    /// <summary>PDF rasterization resolution. 150 DPI balances speed and legibility.</summary>
    public int RenderDpi { get; set; } = 150;

    /// <summary>Maximum number of pages accepted from a single PDF.</summary>
    public int MaxPages { get; set; } = 100;

    public PdfDetectionOptions Validate()
    {
        if (RenderDpi is < 72 or > 300)
            throw new ArgumentOutOfRangeException(nameof(RenderDpi), "PDF render DPI must be between 72 and 300.");
        if (MaxPages is < 1 or > 1000)
            throw new ArgumentOutOfRangeException(nameof(MaxPages), "Maximum PDF page count must be between 1 and 1000.");
        return this;
    }
}