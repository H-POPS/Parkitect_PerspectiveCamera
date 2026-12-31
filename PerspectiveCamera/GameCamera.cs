using System;
using System.Reflection;
using UnityEngine;

namespace PerspectiveCamera
{
    /// <summary>
    /// The private parts of the game's CameraController that this mod needs. The perspective camera inherits from that
    /// class, so the rest of the game can keep asking it to follow, pan and zoom.
    /// </summary>
    internal static class GameCamera
    {
        private static readonly FieldInfo CurrentZoom = Field("currentZoom");
        private static readonly FieldInfo TargetZoom = Field("targetZoom");
        private static readonly FieldInfo PanCoroutine = Field("animatePanToCoroutine");
        private static readonly FieldInfo PanTarget = Field("cameraFocusPoint");
        private static readonly FieldInfo RemainingRotation = Field("remainingRotation");
        private static readonly FieldInfo MapViewRuns = Field("mapViewTransitionIsRunning");

        private static readonly Func<CameraController, float> MinZoomOf = Method<Func<CameraController, float>>("getActualMinZoom");
        private static readonly Func<CameraController, float> MaxZoomOf = Method<Func<CameraController, float>>("getActualMaxZoom");
        private static readonly Func<CameraController, Vector3> FocusOf = Method<Func<CameraController, Vector3>>("getCameraFocusPoint");
        private static readonly Action<CameraController> StopLocksAndPansOf = Method<Action<CameraController>>("stopLocksAndPans");
        private static readonly Action<CameraController> StopLocksOf = Method<Action<CameraController>>("stopLocks");

        // Moona pans and fades the sounds of the park by where they are on the screen of this camera.
        private static readonly FieldInfo HearingCamera =
            typeof(Moona.MFlatPanning).GetField("_cam", BindingFlags.Static | BindingFlags.NonPublic);

        /// <summary>Throws when a game update removed something, so that the mod can leave the game's camera alone.</summary>
        public static void Check()
        {
            if (HearingCamera == null) throw new MissingFieldException("MFlatPanning", "_cam");
        }

        public static float GetZoom(CameraController camera) { return (float)CurrentZoom.GetValue(camera); }
        public static float GetTargetZoom(CameraController camera) { return (float)TargetZoom.GetValue(camera); }

        public static void SetZoom(CameraController camera, float zoom)
        {
            CurrentZoom.SetValue(camera, zoom);
            TargetZoom.SetValue(camera, zoom);
        }

        public static float MinZoom(CameraController camera) { return MinZoomOf(camera); }
        public static float MaxZoom(CameraController camera) { return MaxZoomOf(camera); }
        public static Vector3 FocusPoint(CameraController camera) { return FocusOf(camera); }
        public static void StopLocks(CameraController camera) { StopLocksOf(camera); }

        /// <summary>Ends following and panning, and gives back the control locks that a pan took.</summary>
        public static void StopLocksAndPans(CameraController camera) { StopLocksAndPansOf(camera); }

        /// <summary>True while the game's camera is turning or going in or out of the map view.</summary>
        public static bool IsTurning(CameraController camera)
        {
            return (bool)MapViewRuns.GetValue(camera) || Mathf.Abs((float)RemainingRotation.GetValue(camera)) > 0.01f;
        }

        /// <summary>Takes over a pan that the game has just started.</summary>
        public static bool TakePan(CameraController camera, out Vector3 target)
        {
            target = Vector3.zero;
            if (PanCoroutine.GetValue(camera) == null) return false;
            target = (Vector3)PanTarget.GetValue(camera);
            StopLocksAndPansOf(camera);
            return true;
        }

        /// <summary>The camera the sounds are placed with, or null for the main camera.</summary>
        public static void HearWith(Camera camera) { HearingCamera.SetValue(null, camera); }

        private static FieldInfo Field(string name)
        {
            FieldInfo field = typeof(CameraController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException("CameraController", name);
            return field;
        }

        private static T Method<T>(string name) where T : class
        {
            MethodInfo method = typeof(CameraController).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (method == null) throw new MissingMethodException("CameraController", name);
            return (T)(object)Delegate.CreateDelegate(typeof(T), method);
        }
    }
}
