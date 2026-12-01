using UnityEngine;

// Spectrum of whatever the attached AudioSource is playing (e.g. a song).
[RequireComponent(typeof(AudioSource))]
public class AudioSourceSpectrum : SpectrumSource
{
    [Tooltip("FFT size: power of two between 64 and 8192.")]
    public int fftSize = 4096;
    public FFTWindow window = FFTWindow.Hanning;

    AudioSource source;
    float[] samples;
    float amplitude;

    public override int BinCount => samples != null ? samples.Length : 0;
    public override float SampleRate => AudioSettings.outputSampleRate;
    public override float GetBin(int index) => samples[index];
    public override float Amplitude => amplitude;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        samples = new float[Mathf.ClosestPowerOfTwo(Mathf.Clamp(fftSize, 64, 8192))];
    }

    void Update()
    {
        source.GetSpectrumData(samples, 0, window);

        amplitude = 0f;
        for (int i = 0; i < samples.Length; i++) amplitude += samples[i];
    }
}
