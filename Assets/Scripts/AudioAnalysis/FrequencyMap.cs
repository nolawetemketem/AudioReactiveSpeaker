using UnityEngine;

public enum FrequencyScale { Linear, Log, Mel }

// Maps a small number of display positions (e.g. speaker rings) onto FFT bins
// using a linear, logarithmic or mel frequency scale.
public class FrequencyMap
{
    public int DisplayBins { get; }
    public int FftSize { get; }
    public float Nyquist { get; }

    readonly float hzPerBin;
    readonly int[,] bins;   // [scale, displayIndex] -> FFT bin
    readonly float[,] hz;   // [scale, displayIndex] -> bin center frequency

    public FrequencyMap(int displayBins, int fftSize, float nyquist, float minLogHz = 20f)
    {
        DisplayBins = displayBins;
        FftSize = fftSize;
        Nyquist = nyquist;
        hzPerBin = nyquist / fftSize;

        bins = new int[3, displayBins];
        hz = new float[3, displayBins];

        float safeMinHz = Mathf.Clamp(minLogHz, hzPerBin, nyquist);
        float melMax = HzToMel(nyquist);

        for (int i = 0; i < displayBins; i++)
        {
            float t = i / (float)(displayBins - 1); // x position in [0, 1]

            Set(FrequencyScale.Linear, i, t * nyquist);
            Set(FrequencyScale.Log, i, t > 0f ? Log01ToHz(t, safeMinHz, nyquist) : 0f);
            Set(FrequencyScale.Mel, i, t > 0f ? MelToHz(Mathf.Lerp(0f, melMax, t)) : 0f);
        }
    }

    public bool Matches(int displayBins, int fftSize, float nyquist)
        => DisplayBins == displayBins && FftSize == fftSize && Mathf.Approximately(Nyquist, nyquist);

    public int Bin(FrequencyScale scale, int displayIndex) => bins[(int)scale, displayIndex];
    public float Hz(FrequencyScale scale, int displayIndex) => hz[(int)scale, displayIndex];

    // Speaker layout: the center ring gets the highest display index (highs),
    // outer rings walk down toward the lows; anything past the last ring uses 0.
    public int RadiusToDisplayIndex(float radius)
        => (int)radius > DisplayBins - 1 ? 0 : (DisplayBins - 1) - (int)radius;

    void Set(FrequencyScale scale, int displayIndex, float frequency)
    {
        int fftBin = Mathf.Clamp(Mathf.RoundToInt(frequency / hzPerBin), 0, FftSize - 1);
        bins[(int)scale, displayIndex] = fftBin;
        hz[(int)scale, displayIndex] = fftBin * hzPerBin;
    }

    static float Log01ToHz(float t, float minHz, float maxHz)
        => Mathf.Pow(10f, Mathf.Lerp(Mathf.Log10(minHz), Mathf.Log10(maxHz), t));

    // Standard mel conversion (Stevens, Volkmann, Newman approximation).
    public static float HzToMel(float hz) => 2595f * Mathf.Log10(1f + hz / 700f);
    public static float MelToHz(float mel) => 700f * (Mathf.Pow(10f, mel / 2595f) - 1f);
}
