using UnityEngine;

// Anything that can provide an FFT magnitude spectrum to the speaker visuals.
// Bins are linearly spaced from 0 Hz up to Nyquist (half the sample rate).
//
// Implementations:
//   AudioSourceSpectrum - a song playing through a Unity AudioSource
//   LaspSpectrum        - live input from an audio device (mic / interface)
//
// Sources run before default scripts so visuals always read this frame's data.
[DefaultExecutionOrder(-100)]
public abstract class SpectrumSource : MonoBehaviour
{
    // Number of spectrum bins currently available (0 = no data yet).
    public abstract int BinCount { get; }

    // Sample rate of the analyzed signal, in Hz.
    public abstract float SampleRate { get; }

    // Magnitude of one bin, roughly on the scale of AudioSource.GetSpectrumData.
    public abstract float GetBin(int index);

    // Sum of all bin magnitudes this frame (overall loudness).
    public abstract float Amplitude { get; }

    public float Nyquist => SampleRate * 0.5f;
    public bool HasData => BinCount > 0;
}
