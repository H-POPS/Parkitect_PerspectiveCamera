# Perspective Camera

A flying perspective camera with easy controls for Parkitect. On [the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=1291489658).

## Controls

| | |
|---|---|
| F10 | Switch between the camera of the game and the perspective camera |
| Middle mouse button | Look around |
| Shift + middle mouse button | Move |
| Mouse wheel | Zoom |
| R / F | Tilt |
| Shift + move keys | Move faster |

Moving, rotating and zooming use the camera keys of the game. All keys can be changed in the game's settings, the speeds and the view distance in the settings of the mod.

## How it works

- `CameraSwitch` turns the game's `CameraController` off and puts `PerspectiveCamera`, which inherits from it, on the same camera. The camera itself stays, with everything the game and other mods attached to it. Turning it off puts the lens, range, sky and angle back.
- `GameCamera` holds every private part of the game that is used. If a game update removes one, the mod logs it and leaves the game's camera alone.
- `Ears` places the sounds: the game fades them by their place on the screen, which does not work with a horizon in view.
- `BehindCameraLabels` and `CursorAnchor` are by Leandro Voltolino.

## Building

```powershell
.\build.ps1
```

This uses the C# compiler that comes with Windows, finds Parkitect through Steam and installs the mod in `Documents\Parkitect\Mods`. Pass `-ParkitectPath` or `-OutPath` for other folders. The project file also builds with the .NET SDK (`/p:ParkitectPath=...`).
