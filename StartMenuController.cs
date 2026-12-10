using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR;

namespace DSG.VR
{
    /// <summary>
    /// Drives the VR start menu: Start, Settings (with a headset check), and Quit.
    /// The buttons are wired to these public methods by the DSG > Build Start Menu Scenes tool.
    /// </summary>
    public class StartMenuController : MonoBehaviour
    {
        [Tooltip("Scene loaded by the Start button. It must be in the build's scene list.")]
        public string gameSceneName = "TestRoom";

        [Header("UI (filled in by the scene builder)")]
        public GameObject mainPanel;
        public GameObject settingsPanel;
        public Text statusText;
        public Text headsetInfoText;

        float nextInfoRefresh;

        IEnumerator Start()
        {
            ShowMain();
            SetStatus("Starting...");

            // Wait for VR/desktop mode to be decided, then give controllers a moment to connect.
            float until = Time.realtimeSinceStartup + 4f;
            while (!DesktopModeSwitcher.Decided && Time.realtimeSinceStartup < until) yield return null;
            if (DesktopModeSwitcher.IsDesktop)
            {
                SetStatus("Desktop mode (no headset): click buttons. Hold right mouse or use arrow keys to look, WASD to move.");
            }
            else
            {
                yield return new WaitForSeconds(1f);
                SetStatus("Headset: " + GetHeadsetName() + "   |   Pull the trigger on a button.");
            }
            Debug.Log("[DSG] Headset check\n" + BuildHeadsetInfo()); // visible in adb logcat / Player.log
        }

        void Update()
        {
            // Keep the headset check live while Settings is open (controllers can connect late).
            if (settingsPanel != null && settingsPanel.activeSelf && Time.unscaledTime >= nextInfoRefresh)
            {
                RefreshHeadsetInfo();
                nextInfoRefresh = Time.unscaledTime + 1f;
            }
        }

        // ---------- Button actions ----------

        public void StartGame()
        {
            if (Application.CanStreamedLevelBeLoaded(gameSceneName))
                SceneManager.LoadScene(gameSceneName);
            else
                SetStatus("Start works! (No scene called '" + gameSceneName + "' is in the build yet.)");
        }

        public void OpenSettings()
        {
            if (mainPanel) mainPanel.SetActive(false);
            if (settingsPanel) settingsPanel.SetActive(true);
            RefreshHeadsetInfo();
        }

        public void ShowMain()
        {
            if (settingsPanel) settingsPanel.SetActive(false);
            if (mainPanel) mainPanel.SetActive(true);
        }

        public void Recenter()
        {
            var subsystems = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(subsystems);
            bool ok = false;
            foreach (var s in subsystems) ok |= s.TryRecenter();

            // Many OpenXR runtimes (including Quest) only recenter from the system menu,
            // so a "not supported" result here is normal, not a bug.
            if (headsetInfoText)
                headsetInfoText.text = (ok ? "Recentered.\n\n" : "Recenter not supported by this runtime. Hold the headset's Meta/system button to recenter.\n\n")
                                       + BuildHeadsetInfo();
            nextInfoRefresh = Time.unscaledTime + 3f;
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Headset check ----------

        public void RefreshHeadsetInfo()
        {
            if (headsetInfoText) headsetInfoText.text = BuildHeadsetInfo();
        }

        void SetStatus(string message)
        {
            if (statusText) statusText.text = message;
        }

        static string GetHeadsetName()
        {
            var devices = new List<InputDevice>();
            InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, devices);
            return devices.Count > 0 ? devices[0].name : "not detected";
        }

        static string GetControllerName(InputDeviceCharacteristics side)
        {
            var devices = new List<InputDevice>();
            InputDevices.GetDevicesWithCharacteristics(side | InputDeviceCharacteristics.Controller, devices);
            return devices.Count > 0 ? devices[0].name : "not detected";
        }

        public static string BuildHeadsetInfo()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Mode: " + (DesktopModeSwitcher.IsDesktop ? "Desktop (mouse and keyboard)" : "VR headset"));
            sb.AppendLine("XR running: " + (XRSettings.isDeviceActive ? "yes" : "NO"));
            sb.AppendLine("OpenXR runtime: " + OpenXRRuntime.name + " " + OpenXRRuntime.version);
            sb.AppendLine("Headset: " + GetHeadsetName());
            sb.AppendLine("Left controller: " + GetControllerName(InputDeviceCharacteristics.Left));
            sb.AppendLine("Right controller: " + GetControllerName(InputDeviceCharacteristics.Right));

            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            if (displays.Count > 0 && displays[0].TryGetDisplayRefreshRate(out float hz))
                sb.AppendLine("Refresh rate: " + Mathf.RoundToInt(hz) + " Hz");

            sb.AppendLine("Device: " + SystemInfo.deviceModel + " (" + Application.platform + ")");
            sb.Append("Unity: " + Application.unityVersion + "   Build: " + Application.version);
            return sb.ToString();
        }
    }
}
