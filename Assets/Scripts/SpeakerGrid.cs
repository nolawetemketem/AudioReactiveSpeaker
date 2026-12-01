using UnityEngine;

// Shared layout math for the speaker: a grid of shapes centered on (0, 0)
// whose distance from the center decides which frequency it reacts to.
public static class SpeakerGrid
{
    public static int RowCount(int size) => 2 * size + 1;
    public static int ColCount(int size) => (int)(3.25f * size + 1);

    // Grid cell -> centered integer coordinates.
    public static Vector2Int Cell(int row, int col, int rowCount, int colCount)
        => new Vector2Int(col - colCount / 2, row - rowCount / 2);

    public static float Radius(Vector2Int cell) => Mathf.Sqrt(cell.x * cell.x + cell.y * cell.y);

    // Displacement for one shape: how far the "cone" pushes toward the camera.
    public static float Displacement(SpectrumSource source, FrequencyMap map, FrequencyScale scale, float radius, float gain)
    {
        int fftBin = map.Bin(scale, map.RadiusToDisplayIndex(radius));
        return Mathf.Max(source.GetBin(fftBin) * gain * gain, 0.001f);
    }

    // Rebuilds the map when the source's FFT size or sample rate changes
    // (e.g. after switching live input devices). Returns null with no data.
    public static FrequencyMap EnsureMap(FrequencyMap map, SpectrumSource source, int size, float minLogHz)
    {
        if (source == null || !source.HasData) return null;

        int displayBins = Mathf.Clamp(size * 2, 16, source.BinCount);
        if (map != null && map.Matches(displayBins, source.BinCount, source.Nyquist)) return map;
        return new FrequencyMap(displayBins, source.BinCount, source.Nyquist, minLogHz);
    }
}
