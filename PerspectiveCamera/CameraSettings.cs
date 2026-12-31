using System;
using UnityEngine;

namespace PerspectiveCamera
{
    /// <summary>Kept in PlayerPrefs under the names that earlier versions used.</summary>
    internal static class CameraSettings
    {
        public const int DefaultViewDistance = 1000;
        private const string ViewDistanceKey = "PerspectiveCamera.ViewDistance";

        public static bool Smoothing;
        public static float Smoothness;
        public static float MoveSpeed;
        public static float RotateSpeed;
        public static float ZoomSpeed;
        public static int ViewDistance;
        public static bool FollowTerrain;

        static CameraSettings() { Reset(); }

        public static void Reset()
        {
            Smoothing = true;
            Smoothness = 7f;
            MoveSpeed = 15f;
            RotateSpeed = 360f;
            ZoomSpeed = 5f;
            ViewDistance = DefaultViewDistance;
            FollowTerrain = true;
        }

        public static void Save()
        {
            PlayerPrefs.SetInt("Smooth", Convert.ToInt32(Smoothing));
            PlayerPrefs.SetFloat("Smoothness", Smoothness);
            PlayerPrefs.SetFloat("MoveSpeed", MoveSpeed);
            PlayerPrefs.SetFloat("RotateSpeed", RotateSpeed);
            PlayerPrefs.SetFloat("ZoomSpeed", ZoomSpeed);
            PlayerPrefs.SetInt("FollowTerrain", Convert.ToInt32(FollowTerrain));
            PlayerPrefs.SetInt(ViewDistanceKey, ViewDistance);
        }

        public static void Load()
        {
            Reset();
            Smoothing = PlayerPrefs.GetInt("Smooth", 1) != 0;
            Smoothness = Mathf.Clamp(PlayerPrefs.GetFloat("Smoothness", Smoothness), 1f, 10f);
            MoveSpeed = PlayerPrefs.GetFloat("MoveSpeed", MoveSpeed);
            RotateSpeed = PlayerPrefs.GetFloat("RotateSpeed", RotateSpeed);
            ZoomSpeed = PlayerPrefs.GetFloat("ZoomSpeed", ZoomSpeed);
            FollowTerrain = PlayerPrefs.GetInt("FollowTerrain", 1) != 0;

            // Earlier versions only used the distance someone had chosen when the target frame rate was off.
            int chosen = PlayerPrefs.GetInt("TargetFrameRate", 60) <= 0 ? PlayerPrefs.GetInt("RenderDistance", DefaultViewDistance) : DefaultViewDistance;
            ViewDistance = Mathf.Max(50, PlayerPrefs.GetInt(ViewDistanceKey, chosen));
        }
    }
}
