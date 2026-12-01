using Lasp;
using UnityEngine;

// Spectrum of a live audio input device (microphone, audio interface, loopback)
// using LASP (https://github.com/keijiro/Lasp).
//
// LASP cannot switch devices on a running analyzer, so SelectDevice() replaces
// the SpectrumAnalyzer component with a fresh one bound to the new device.
public class LaspSpectrum : SpectrumSource
{
    [Tooltip("Spectrum bins (power of two). 2048 keeps low frequencies detailed.")]
    public int resolution = 2048;

    [Tooltip("Scales the live signal to match song levels. Tune by ear.")]
    public float gain = 0.2f;

    [Tooltip("Dynamic range (dB) passed to the LASP analyzer.")]
    [Range(1, 120)] public float dynamicRange = 80f;

    SpectrumAnalyzer analyzer;
    DeviceDescriptor device;
    int channel;
    float amplitude;
    float[] bins = new float[0];

    public string DeviceID => device.IsValid ? device.ID : null;
    public int Channel => channel;

    public override int BinCount => bins.Length;
    public override float SampleRate => device.IsValid ? device.SampleRate : AudioSettings.outputSampleRate;
    public override float GetBin(int index) => bins[index];
    public override float Amplitude => amplitude;

    void Start()
    {
        // Default to the system input if nothing chose a device yet.
        if (analyzer == null) SelectDevice(AudioSystem.DefaultDevice.IsValid ? AudioSystem.DefaultDevice.ID : null);
    }

    // Pass null/empty to use the system default input device.
    public void SelectDevice(string deviceID)
    {
        if (analyzer != null) Destroy(analyzer);

        device = string.IsNullOrEmpty(deviceID) ? AudioSystem.DefaultDevice : AudioSystem.GetInputDevice(deviceID);
        channel = 0;

        analyzer = gameObject.AddComponent<SpectrumAnalyzer>();
        if (!string.IsNullOrEmpty(deviceID)) analyzer.deviceID = deviceID;
        analyzer.resolution = resolution;
        analyzer.dynamicRange = dynamicRange;
        analyzer.channel = channel;
    }

    public void SelectChannel(int newChannel)
    {
        channel = Mathf.Max(0, newChannel);
        if (analyzer != null) analyzer.channel = channel;
    }

    // Runs after SpectrumAnalyzer.Update so we read this frame's FFT.
    void LateUpdate()
    {
        amplitude = 0f;
        if (analyzer == null || !device.IsValid) return;

        var spectrum = analyzer.spectrumArray;
        if (bins.Length != spectrum.Length) bins = new float[spectrum.Length];

        // LASP gives 0..1 on a dB scale (0 = floor, 1 = recent peak).
        // Convert back to linear magnitude so it behaves like GetSpectrumData.
        float range = analyzer.dynamicRange;
        for (int i = 0; i < bins.Length; i++)
        {
            // A freshly created analyzer can hand back uninitialized values
            // for a frame, so anything outside 0..1 (or NaN) is ignored.
            float v = spectrum[i];
            bins[i] = !(v > 0f) || v > 1f ? 0f : Mathf.Pow(10f, (v - 1f) * range / 20f) * gain;
            amplitude += bins[i];
        }
    }
}
