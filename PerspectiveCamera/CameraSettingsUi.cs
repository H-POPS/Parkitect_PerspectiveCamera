using UnityEngine;

namespace PerspectiveCamera
{
    /// <summary>Drawn inside the game's own window with mod settings.</summary>
    internal static class CameraSettingsUi
    {
        private const float LabelWidth = 190f;

        public static void Draw()
        {
            CameraSettings.Smoothing = GUILayout.Toggle(CameraSettings.Smoothing, " Smooth movement");
            if (CameraSettings.Smoothing)
            {
                // More to the right is smoother, thus slower to follow.
                CameraSettings.Smoothness = Slider("Smoothness", CameraSettings.Smoothness, 10f, 1f, "");
            }
            CameraSettings.FollowTerrain = GUILayout.Toggle(CameraSettings.FollowTerrain, " Follow the height of the terrain");
            GUILayout.Space(8f);
            CameraSettings.MoveSpeed = Slider("Move speed", CameraSettings.MoveSpeed, 1f, 40f, CameraSettings.MoveSpeed.ToString("F0"));
            CameraSettings.RotateSpeed = Slider("Rotate speed", CameraSettings.RotateSpeed, 150f, 570f, CameraSettings.RotateSpeed.ToString("F0"));
            CameraSettings.ZoomSpeed = Slider("Zoom speed", CameraSettings.ZoomSpeed, 1f, 30f, CameraSettings.ZoomSpeed.ToString("F0"));
            CameraSettings.ViewDistance = Mathf.RoundToInt(Slider("View distance", CameraSettings.ViewDistance, 50f, 1000f, CameraSettings.ViewDistance.ToString()) / 10f) * 10;
            GUILayout.Space(8f);
            if (GUILayout.Button("Default settings")) CameraSettings.Reset();
        }

        private static float Slider(string name, float value, float left, float right, string shown)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(shown.Length > 0 ? name + ": " + shown : name, GUILayout.Width(LabelWidth));
            value = GUILayout.HorizontalSlider(value, left, right);
            GUILayout.EndHorizontal();
            return value;
        }
    }
}
