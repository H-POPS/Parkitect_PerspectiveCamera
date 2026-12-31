using UnityEngine;

namespace PerspectiveCamera
{
    /// <summary>
    /// Where the sounds of the park are heard. The game fades and pans a sound by its place on the screen, which works for
    /// its own camera: that always looks down on a small part of the park. With a wide lens everything up to the horizon,
    /// and even what is behind the camera, would be on the screen and thus loud. So the sounds are placed with a camera
    /// that looks down on what we look at, and never draws anything.
    /// </summary>
    internal class Ears
    {
        private const float Margin = 4f;

        public readonly Camera Camera;

        public Ears()
        {
            var go = new GameObject(Main.Id + " | Ears");
            Camera = go.AddComponent<Camera>();
            Camera.enabled = false;
            Camera.orthographic = true;
            Camera.nearClipPlane = 1f;
            Camera.farClipPlane = 1000f;
        }

        /// <param name="height">Half of what the picture shows at the focus, from top to bottom.</param>
        public void Place(Vector3 focus, float yaw, float height, float aspect)
        {
            Quaternion rotation = Quaternion.Euler(45f, yaw, 0f);
            Camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * 500f, rotation);
            Camera.orthographicSize = height + Margin;
            Camera.aspect = aspect;
        }

        public void Destroy()
        {
            if (Camera != null) Object.Destroy(Camera.gameObject);
        }
    }
}
