using Parkitect.UI;
using UnityEngine;

namespace PerspectiveCamera
{
    /// <summary>
    /// Flies the game's own camera with a wide lens. Only the controller is replaced, not the camera, so everything the
    /// game and other mods attached to the camera keeps working.
    /// </summary>
    public class PerspectiveCamera : CameraController, IUpdateEvent, IStartEvent
    {
        public const float Lens = 60f;
        public const float MinDistance = .2f;
        public const float MaxDistance = 42f;
        private const float MinTilt = 2f;
        private const float MaxTilt = 85f;
        private const float MinHeight = 3f;
        private const float Edge = .6f;
        private const float AboveGround = .2f;
        private const float BlendSeconds = .45f;
        private const float ShadowDistance = 250f;

        private static readonly float LensTan = Mathf.Tan(Lens * .5f * Mathf.Deg2Rad);

        public Vector3 LookAt;
        public float Distance;
        public float Rotation;
        public float Tilt;

        private Camera _camera;
        private Ears _ears;
        private bool _used;

        // What is on the screen, on its way to the values above.
        private Vector3 _focus;
        private float _currDistance;
        private float _currRotation;
        private float _currTilt;

        // The view of the game's camera, and how far we are from it: 0 is the game's view, 1 is ours.
        private float _gameTilt;
        private float _gameRotation;
        private float _gameHeight;
        private float _gameTan;
        private float _blend;

        private GameObject _followed;
        private Vector3 _lag;

        private float _sentZoom;
        private float _near;
        private float _far;
        private float _shadows;

        public bool IsLeaving { get; private set; }

        /// <summary>True when the picture is back at the view of the game's camera.</summary>
        public bool HasLeft { get { return IsLeaving && _blend <= 0f; } }

        public bool IsFollowing { get { return lockedOnto != null; } }

        private void Setup()
        {
            if (_camera != null) return;
            _camera = GetComponent<Camera>();
            _ears = new Ears();
        }

        /// <summary>Starts from what the game's camera shows and moves on to our own view.</summary>
        public void TakeOver(Vector3 focus, Vector3 position, Vector3 angles, float lens)
        {
            Setup();
            LookAt = _focus = ToGround(focus, Quaternion.Euler(angles), float.MaxValue);
            _gameTan = Mathf.Tan(lens * .5f * Mathf.Deg2Rad);
            _gameTilt = angles.x;
            _gameRotation = angles.y;
            _gameHeight = (position - LookAt).magnitude * _gameTan;
            if (!_used)
            {
                _used = true;
                Distance = Mathf.Clamp(_gameHeight / LensTan, MinDistance, MaxDistance);
                Rotation = angles.y;
                Tilt = Mathf.Clamp(angles.x, MinTilt, MaxTilt);
            }
            _currDistance = Distance;
            _currRotation = Rotation;
            _currTilt = Tilt;
            _blend = 0f;
            _near = _far = _shadows = _sentZoom = -1f;
            _followed = null;
            IsLeaving = false;
            GameCamera.HearWith(_ears.Camera);
            Place();
            SendZoom();
        }

        /// <summary>Starts moving to the view that the game's camera is going to have.</summary>
        public void Leave(float gameDistance)
        {
            _gameHeight = gameDistance * _gameTan;
            IsLeaving = true;
        }

        /// <summary>Undoes a Leave that has not finished.</summary>
        public void Stay() { IsLeaving = false; }

        public void Stop()
        {
            CursorAnchor.Update(false);
            GameCamera.HearWith(null);
            GameCamera.StopLocksAndPans(this);
        }

        private void OnDestroy()
        {
            if (_ears != null) _ears.Destroy();
        }

        // The game's camera would go to its own starting view here.
        void IStartEvent.eventStart() { }

        void IUpdateEvent.eventUpdate()
        {
            if (_camera == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);

            Vector3 target;
            if (GameCamera.TakePan(this, out target)) LookAt = ToGround(target, Quaternion.Euler(Tilt, Rotation, 0f), Distance * .5f);
            ReadZoom();

            // The options menu locks the camera of the game too.
            if (IsLeaving || GameController.Instance.isCameraControlLocked()) CursorAnchor.Update(false);
            else CameraControls.Read(this, dt);

            Tilt = Mathf.Clamp(Tilt, MinTilt, MaxTilt);
            Distance = Mathf.Clamp(Distance, MinDistance, MaxDistance);
            bool following = Follow(dt);
            if (!following)
            {
                LookAt.y = GetHeight();
                LookAt = Bound(LookAt);
            }

            float step = CameraSettings.Smoothing ? 1f - Mathf.Pow(1f - .02f * CameraSettings.Smoothness, dt * 60f) : 1f;
            _currRotation = Mathf.LerpAngle(_currRotation, Rotation, step);
            _currDistance = Mathf.Lerp(_currDistance, Distance, step);
            _currTilt = Mathf.LerpAngle(_currTilt, Tilt, step);
            if (!following) _focus = Vector3.Lerp(_focus, LookAt, step);
            _blend = Mathf.MoveTowards(_blend, IsLeaving ? 0f : 1f, dt / BlendSeconds);

            Place();
            SendZoom();
        }

        // Trains and people have moved since eventUpdate.
        private new void LateUpdate()
        {
            if (_camera == null || !Follow(0f)) return;
            GameController.Instance.park.checkForceEnableUndergroundMode(LookAt);
            Place();
        }

        public void Move(Vector3 sideAndForward)
        {
            LookAt += Quaternion.Euler(0f, Rotation, 0f) * sideAndForward;
            if (_followed != null) GameCamera.StopLocks(this);
        }

        private bool Follow(float dt)
        {
            if (lockedOnto == null)
            {
                // What we followed may have left the park.
                if (!ReferenceEquals(_followed, null)) GameCamera.StopLocks(this);
                _followed = null;
                return false;
            }

            Person person = lockedOnto.GetComponent<Person>();
            LookAt = person != null ? person.getCurrentWorldPositionForVisualization() : lockedOnto.transform.position;
            if (_followed != lockedOnto)
            {
                _followed = lockedOnto;
                _lag = _focus - LookAt;
            }
            _lag *= Mathf.Exp(-5f * dt);
            _focus = LookAt + _lag;
            return true;
        }

        private float GetHeight()
        {
            // Dragging the ground up or down must not take the camera along.
            if (GameController.Instance.getActiveMouseTool() is Terraformer && Input.GetMouseButton(0)) return LookAt.y;
            float ground = CameraSettings.FollowTerrain ? GameController.Instance.park.getHeightAt(Bound(LookAt)) : 0f;
            return ground + AboveGround;
        }

        // We look a little above the ground. Going there along the view keeps the same place in the middle of the picture.
        private Vector3 ToGround(Vector3 point, Quaternion view, float farthest)
        {
            LookAt = point;
            Vector3 forward = view * Vector3.forward;
            float down = (point.y - Bound(new Vector3(point.x, GetHeight(), point.z)).y) / -forward.y;
            return Bound(point + forward * Mathf.Clamp(down, -farthest, farthest));
        }

        private static Vector3 Bound(Vector3 point)
        {
            Park park = GameController.Instance.park;
            return new Vector3(Mathf.Clamp(point.x, Edge, park.xSize - Edge), Mathf.Clamp(point.y, MinHeight, park.ySize),
                Mathf.Clamp(point.z, Edge, park.zSize - Edge));
        }

        private void Place()
        {
            // Both ends show the same height of the park around the focus, whatever the lens. That keeps the change calm.
            float s = Mathf.SmoothStep(0f, 1f, _blend);
            float tan = s >= 1f ? LensTan : _gameTan * Mathf.Pow(LensTan / _gameTan, s);
            float distance = Mathf.Lerp(_gameHeight, _currDistance * LensTan, s) / tan;
            Quaternion rotation = Quaternion.Euler(Mathf.Lerp(_gameTilt, _currTilt, s), Mathf.LerpAngle(_gameRotation, _currRotation, s), 0f);
            Vector3 position = _focus - rotation * Vector3.forward * distance;
            transform.SetPositionAndRotation(position, rotation);

            float lens = s >= 1f ? Lens : 2f * Mathf.Rad2Deg * Mathf.Atan(tan);
            if (_camera.fieldOfView != lens) _camera.fieldOfView = lens;
            SetRange(Mathf.Min(distance, position.y - _focus.y + 1f), distance);
            _ears.Place(_focus, rotation.eulerAngles.y, distance * tan, _camera.aspect);
        }

        /// <summary>
        /// How near and how far the camera draws. The near limit grows with the height, in steps, which leaves more
        /// precision for what is far away. The far limit stays the same: shadows and fog may depend on it.
        /// </summary>
        private void SetRange(float height, float distance)
        {
            // Below the highest setting the game shortens the shadows to what its own camera needs, which is too short here.
            float shadows = Settings.Instance.graphicsShadowFadeoutDistance;
            if (shadows != _shadows)
            {
                _shadows = shadows;
                QualitySettings.shadowDistance = shadows >= 1f ? float.MaxValue : ShadowDistance * shadows;
            }

            float near = .1f * Mathf.Pow(1.5f, Mathf.Max(0f, Mathf.Floor(Mathf.Log(height * .4f, 1.5f))));
            float far = CameraSettings.ViewDistance;
            if (_blend < 1f) far = Mathf.Ceil((far + distance) / 100f) * 100f;
            // Only on a change: others, such as Better Graphics, may look further than we ask. The game sets both when it zooms.
            if (near == _near && far == _far && _camera.nearClipPlane == near) return;
            _camera.nearClipPlane = _near = near;
            _camera.farClipPlane = _far = far;
        }

        // The tutorial and the land generator set the zoom of the game's camera.
        private void ReadZoom()
        {
            float asked = GameCamera.GetTargetZoom(this);
            if (_sentZoom < 0f || Mathf.Abs(asked - _sentZoom) < .01f) return;
            Distance = Mathf.Lerp(MinDistance, MaxDistance, Mathf.InverseLerp(GameCamera.MinZoom(this), GameCamera.MaxZoom(this), asked));
        }

        // Sound, outlines, tilt shift and the savegame read the zoom of the game's camera.
        private void SendZoom()
        {
            float zoom = Mathf.Lerp(GameCamera.MinZoom(this), GameCamera.MaxZoom(this), Mathf.InverseLerp(MinDistance, MaxDistance, _currDistance));
            if (Mathf.Abs(zoom - _sentZoom) > .005f || GameCamera.GetTargetZoom(this) != _sentZoom)
            {
                _sentZoom = zoom;
                GameCamera.SetZoom(this, zoom);
                updateTiltShift();
            }
            updateAudioMix();
        }
    }
}
