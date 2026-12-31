using UnityEngine;

namespace PerspectiveCamera
{
    /// <summary>Keyboard and mouse. Speeds are per second, so they do not depend on the frame rate.</summary>
    internal static class CameraControls
    {
        private const string Id = Main.Id + "/";
        private const float EdgeSpeed = 24f;
        private const float PanSpeed = 1f;
        private const float TiltSpeed = 4f;
        private const int EdgeWidth = 4;

        // The settings are per frame of 1/50 second, at 60 frames per second.
        private const float PerFrame = .02f;
        private const float PerSecond = 60f * PerFrame;

        public static void Read(PerspectiveCamera camera, float dt)
        {
            float zoom = camera.Distance / PerspectiveCamera.MaxDistance;
            if (!UIUtility.isInputFieldFocused()) Keys(camera, dt, zoom);
            Mouse(camera, dt, zoom);
        }

        private static void Keys(PerspectiveCamera camera, float dt, float zoom)
        {
            int side = InputManager.getAxisRaw("CameraMoveLeft", "CameraMoveRight");
            int forward = InputManager.getAxisRaw("CameraMoveDown", "CameraMoveUp");
            if (side != 0 || forward != 0)
            {
                float speed = CameraSettings.MoveSpeed * PerSecond * 2f * Mathf.Sqrt(zoom) * (IsShiftDown() ? 2f : 1f);
                camera.Move(new Vector3(side, 0f, forward) * (speed * dt));
            }

            camera.Rotation += InputManager.getAxisRaw("CameraRotateRight", "CameraRotateLeft") * (CameraSettings.RotateSpeed - 100f) * PerSecond * dt;
            camera.Distance += InputManager.getAxisRaw("CameraZoomIn", "CameraZoomOut") * CameraSettings.ZoomSpeed * PerSecond * (zoom * 7f + .1f) * dt;
            camera.Tilt += InputManager.getAxisRaw(Id + "CameraTiltDown", Id + "CameraTiltUp") * 90f * PerSecond * dt;
        }

        // The mouse axes already are the movement since the previous frame, so they need no time.
        private static void Mouse(PerspectiveCamera camera, float dt, float zoom)
        {
            float wheel = Input.GetAxisRaw("Mouse ScrollWheel");
            if (wheel != 0f && !IsOverWindow()) camera.Distance += wheel * CameraSettings.ZoomSpeed * PerFrame * (zoom * 5f + .1f);

            bool middle = Input.GetMouseButton(2);
            bool pan = middle && IsShiftDown() || IsDragging("CameraPanDrag");
            bool rotate = !pan && (middle || IsDragging("CameraRotateDrag"));
            if (pan)
            {
                float speed = PanSpeed * Mathf.Clamp(camera.Distance / 10f, .2f, 4f);
                var move = new Vector3(Input.GetAxisRaw("Mouse X"), 0f, Input.GetAxisRaw("Mouse Y")) * -speed;
                if (move.sqrMagnitude > 1e-6f) camera.Move(move);
            }
            else if (rotate)
            {
                camera.Tilt -= Input.GetAxisRaw("Mouse Y") * TiltSpeed;
                camera.Rotation += Input.GetAxisRaw("Mouse X") * CameraSettings.RotateSpeed * PerFrame;
            }
            CursorAnchor.Update(pan || rotate);

            if (Settings.Instance.controlsEdgeScrolling && !pan && !rotate && Application.isFocused) EdgeScroll(camera, dt, zoom);
        }

        private static void EdgeScroll(PerspectiveCamera camera, float dt, float zoom)
        {
            Vector3 mouse = Input.mousePosition;
            int side = mouse.x > Screen.width - EdgeWidth ? 1 : mouse.x < EdgeWidth ? -1 : 0;
            int forward = mouse.y > Screen.height - EdgeWidth ? 1 : mouse.y < EdgeWidth ? -1 : 0;
            if (side != 0 || forward != 0) camera.Move(new Vector3(side, 0f, forward) * (EdgeSpeed * Mathf.Sqrt(zoom) * dt));
        }

        // The game's own drag keys work too, except on the middle button: that one rotates here.
        private static bool IsDragging(string key)
        {
            return Settings.Instance.getKeyMapping(key) != KeyCode.Mouse2 && InputManager.getKey(key);
        }

        private static bool IsOverWindow()
        {
            GameObject hovered;
            return UIUtility.isMouseOverUIElement(out hovered) && (hovered == null || hovered.GetComponent<NonBlockingUIElement>() == null);
        }

        private static bool IsShiftDown() { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); }
    }
}
