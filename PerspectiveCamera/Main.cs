using System;
using UnityEngine;

namespace PerspectiveCamera
{
    public class Main : AbstractMod, IModSettings
    {
        public const string Id = "H-POPS@PerspectiveCamera";
        public const string SwitchKey = Id + "/switchMode";

        private CameraSwitch _switch;

        public override string getName() { return "Perspective Camera"; }
        public override string getDescription() { return "Perspective camera for your game"; }
        public override string getVersionNumber() { return "1.1.0"; }
        public override string getIdentifier() { return Id; }
        public override bool isMultiplayerModeCompatible() { return true; }
        public override bool isRequiredByAllPlayersInMultiplayerMode() { return false; }

        public Main()
        {
            var group = new KeyGroup(Id);
            group.keyGroupName = getName();
            InputManager.Instance.registerKeyGroup(group);

            RegisterKey(SwitchKey, KeyCode.F10, "Switch camera",
                "Switches between the camera of the game and the perspective camera");
            RegisterKey(Id + "/CameraTiltUp", KeyCode.R, "Tilt camera up", "");
            RegisterKey(Id + "/CameraTiltDown", KeyCode.F, "Tilt camera down", "");
        }

        private static void RegisterKey(string identifier, KeyCode keyCode, string name, string description)
        {
            var key = new KeyMapping(identifier, keyCode, KeyCode.None);
            key.keyGroupIdentifier = Id;
            key.keyName = name;
            key.keyDescription = description;
            InputManager.Instance.registerKeyMapping(key);
        }

        public override void onEnabled()
        {
            CameraSettings.Load();
            EventManager.Instance.OnStartPlayingPark += Begin;
            if (GameController.Instance != null && GameController.Instance.isPlayingPark) Begin();
        }

        public override void onDisabled()
        {
            if (EventManager.Instance != null) EventManager.Instance.OnStartPlayingPark -= Begin;
            if (_switch != null) _switch.End();
            _switch = null;
        }

        private void Begin()
        {
            if (_switch != null || GameController.Instance == null || GameController.Instance.cameraController == null) return;
            try
            {
                GameCamera.Check();
            }
            catch (Exception e)
            {
                // A game update changed the camera: the game's own keeps working.
                Debug.LogError("[PerspectiveCamera] Does not fit this version of Parkitect: " + (e.InnerException ?? e).Message);
                return;
            }
            var go = new GameObject(Id);
            go.AddComponent<BehindCameraLabels>();
            _switch = go.AddComponent<CameraSwitch>();
            _switch.Begin();
        }

        public void onDrawSettingsUI() { CameraSettingsUi.Draw(); }
        public void onSettingsOpened() { }
        public void onSettingsClosed() { CameraSettings.Save(); }
    }
}
