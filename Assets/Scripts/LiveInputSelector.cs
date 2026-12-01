using System.Linq;
using UnityEngine;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Device + channel dropdowns for live input. Feeds the chosen device/channel
// into a LaspSpectrum. Press H to hide/show the panel.
public class LiveInputSelector : MonoBehaviour
{
    public LaspSpectrum spectrum;
    public TMP_Dropdown deviceList;
    public TMP_Dropdown channelList;
    [Tooltip("Panel hidden/shown with the H key.")]
    public GameObject panel;

    string[] deviceIDs = new string[0];

    void Start()
    {
        deviceList.onValueChanged.AddListener(OnDeviceSelected);
        channelList.onValueChanged.AddListener(OnChannelSelected);
        RefreshDevices();
    }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        bool toggle = Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame;
#else
        bool toggle = Input.GetKeyDown(KeyCode.H);
#endif
        if (toggle && panel != null) panel.SetActive(!panel.activeSelf);
    }

    public void RefreshDevices()
    {
        var devices = Lasp.AudioSystem.InputDevices.ToArray();
        deviceIDs = devices.Select(d => d.ID).ToArray();

        deviceList.ClearOptions();
        if (devices.Length == 0)
        {
            deviceList.AddOptions(new[] { "No input devices" }.ToList());
            channelList.ClearOptions();
            return;
        }
        deviceList.AddOptions(devices.Select(d => d.Name).ToList());

        // Start on the first device LASP lists (what it treats as the default).
        deviceList.SetValueWithoutNotify(0);
        OnDeviceSelected(0);
    }

    void OnDeviceSelected(int index)
    {
        if (index < 0 || index >= deviceIDs.Length) return;

        var device = Lasp.AudioSystem.GetInputDevice(deviceIDs[index]);
        spectrum.SelectDevice(device.ID);

        channelList.ClearOptions();
        channelList.AddOptions(Enumerable.Range(1, Mathf.Max(1, device.ChannelCount)).Select(i => $"Channel {i}").ToList());
        channelList.SetValueWithoutNotify(0);
        spectrum.SelectChannel(0);
    }

    void OnChannelSelected(int index) => spectrum.SelectChannel(index);
}
