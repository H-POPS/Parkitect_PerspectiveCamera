using UnityEngine;

namespace PerspectiveCamera
{
    /// <summary>
    /// Changes between the game's controller and ours on the same camera. Everything the mod changes on the camera is
    /// put back when the game's controller takes over again.
    /// </summary>
    internal class CameraSwitch : MonoBehaviour
    {
        private CameraController _game;
        private PerspectiveCamera _ours;
        private Camera _camera;
        private bool _wanted;

        // The game's camera as we found it.
        private float _lens;
        private float _near;
        private float _far;
        private float _shadowDistance;
        private CameraClearFlags _clearFlags;
        private Color _background;
        private Quaternion _rotation;

        private bool IsOurs { get { return _ours != null && _ours.enabled; } }

        public void Begin()
        {
            _game = GameController.Instance.cameraController;
            _camera = _game.GetComponent<Camera>();
            _wanted = true;
            EventManager.Instance.OnNightModeChanged += OnNightModeChanged;
        }

        /// <summary>Gives the camera back to the game at once.</summary>
        public void End()
        {
            if (EventManager.Instance != null) EventManager.Instance.OnNightModeChanged -= OnNightModeChanged;
            if (_game != null && IsOurs) TurnOff();
            if (_ours != null)
            {
                ObjectEventManager.remove(_ours);
                DestroyImmediate(_ours);
            }
            Destroy(gameObject);
        }

        private void Update()
        {
            // The camera goes away together with the park.
            if (_game == null) return;
            if (!UIUtility.isInputFieldFocused() && InputManager.getKeyUp(Main.SwitchKey)) _wanted = !_wanted;

            if (!IsOurs)
            {
                if (_wanted && _game.isActiveAndEnabled && !GameCamera.IsTurning(_game)) TurnOn();
            }
            else if (_wanted) _ours.Stay();
            else if (_ours.HasLeft) TurnOff();
            else if (!_ours.IsLeaving) _ours.Leave(GetGameDistance());
        }

        private void TurnOn()
        {
            GameObject followed = _game.lockedOnto;
            GameCamera.StopLocksAndPans(_game);
            Vector3 focus = GameCamera.FocusPoint(_game);
            _lens = _camera.fieldOfView;
            _near = _camera.nearClipPlane;
            _far = _camera.farClipPlane;
            _shadowDistance = QualitySettings.shadowDistance;
            _clearFlags = _camera.clearFlags;
            _background = _camera.backgroundColor;
            _rotation = _camera.transform.rotation;

            _game.enabled = false;
            if (_ours == null) _ours = _camera.gameObject.AddComponent<PerspectiveCamera>();
            else _ours.enabled = true;
            GameController.Instance.cameraController = _ours;
            _ours.TakeOver(focus, _camera.transform.position, _rotation.eulerAngles, _lens);
            if (followed != null) _ours.lockOnto(followed);
            SetSky(GameController.Instance.park.weatherController.IsNight);
        }

        private void TurnOff()
        {
            GameObject followed = _ours.lockedOnto;
            Vector3 focus = _ours.LookAt;
            _ours.Stop();
            _ours.enabled = false;

            _camera.fieldOfView = _lens;
            _camera.nearClipPlane = _near;
            _camera.farClipPlane = _far;
            QualitySettings.shadowDistance = _shadowDistance;
            _camera.clearFlags = _clearFlags;
            _camera.backgroundColor = _background;
            _camera.transform.rotation = _rotation;
            GameController.Instance.cameraController = _game;
            _game.enabled = true;
            _game.focusOn(focus);
            if (followed != null) _game.lockOnto(followed);
        }

        // The game measures its zoom up to height 0, not up to the ground.
        private float GetGameDistance()
        {
            float down = Mathf.Sin(_rotation.eulerAngles.x * Mathf.Deg2Rad);
            return Mathf.Max(10f, GameCamera.GetZoom(_game) - _ours.LookAt.y / down);
        }

        // The game's camera never sees the sky, so it does not care what is there.
        private void SetSky(bool night)
        {
            _camera.clearFlags = night ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
            if (night) _camera.backgroundColor = Color.black;
        }

        private void OnNightModeChanged(bool night)
        {
            if (_camera != null && IsOurs) SetSky(night);
        }
    }
}
