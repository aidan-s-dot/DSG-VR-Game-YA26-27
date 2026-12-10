using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Management;

namespace DSG.VR
{
    /// <summary>
    /// Lets the same scenes run with or without a headset.
    /// If no headset is running (e.g. on a MacBook, or a PC with nothing plugged in), it hides the
    /// XR Origin, turns on a normal mouse-and-keyboard camera, and makes the menus clickable with the mouse.
    /// </summary>
    public class DesktopModeSwitcher : MonoBehaviour
    {
        public enum Mode { Auto, ForceVR, ForceDesktop }

        [Tooltip("Auto = use the headset if one is running, otherwise desktop mode.")]
        public Mode mode = Mode.Auto;

        [Tooltip("How long to wait for a headset to start before falling back to desktop mode.")]
        public float headsetWaitSeconds = 2f;

        [Header("Filled in by the scene builder")]
        public GameObject xrRig;
        public GameObject desktopRig;
        public Camera desktopCamera;

        /// <summary>True once the mode has been decided (other scripts can wait for this).</summary>
        public static bool Decided { get; private set; }
        /// <summary>True when running with mouse and keyboard instead of a headset.</summary>
        public static bool IsDesktop { get; private set; }

        static bool rememberedChoice; // decide once per app run, not on every scene load

        IEnumerator Start()
        {
            if (!rememberedChoice)
            {
                Decided = false;
                if (mode == Mode.ForceDesktop) IsDesktop = true;
                else if (mode == Mode.ForceVR) IsDesktop = false;
                else if (!XrLoaderRunning()) IsDesktop = true; // no XR at all (e.g. macOS): switch at once
                else
                {
                    // A loader is running; give the headset a moment to report in.
                    float until = Time.realtimeSinceStartup + headsetWaitSeconds;
                    while (!XRSettings.isDeviceActive && Time.realtimeSinceStartup < until) yield return null;
                    IsDesktop = !XRSettings.isDeviceActive;
                }
                rememberedChoice = true;
            }

            Apply(IsDesktop);
            Decided = true;
            Debug.Log("[DSG] Running in " + (IsDesktop ? "DESKTOP (mouse and keyboard)" : "VR") + " mode");
        }

        void OnDestroy()
        {
            Decided = false; // the next scene's switcher sets it again
        }

        static bool XrLoaderRunning()
        {
            var settings = XRGeneralSettings.Instance;
            return settings != null && settings.Manager != null && settings.Manager.activeLoader != null;
        }

        void Apply(bool desktop)
        {
            if (xrRig) xrRig.SetActive(!desktop);
            if (desktopRig) desktopRig.SetActive(desktop);

            Camera xrCamera = xrRig ? xrRig.GetComponentInChildren<Camera>(true) : null;

            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas.renderMode != RenderMode.WorldSpace) continue;
                canvas.worldCamera = desktop ? desktopCamera : xrCamera;

                // Controller lasers use TrackedDeviceGraphicRaycaster; the mouse uses the normal GraphicRaycaster.
                var tracked = canvas.GetComponent<TrackedDeviceGraphicRaycaster>();
                if (tracked) tracked.enabled = !desktop;

                foreach (var raycaster in canvas.GetComponents<GraphicRaycaster>())
                    if (raycaster.GetType() == typeof(GraphicRaycaster))
                        raycaster.enabled = desktop;
            }

            if (desktop)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
    }
}
