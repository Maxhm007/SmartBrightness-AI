# SmartBrightness AI

A local-first Windows brightness utility. This version includes manual brightness for internal displays exposed by Windows WMI, automatic brightness using webcam, screen-content, and time-of-day inputs, an adjustable transparent window, and close-to-notification-area behavior.

## Install

Download and run [SmartBrightnessAI-Setup-0.8.0.exe](https://github.com/Maxhm007/SmartBrightness-AI/releases/download/v0.8.0/SmartBrightnessAI-Setup-0.8.0.exe). It installs per-user under `%LOCALAPPDATA%\Programs\SmartBrightnessAI`, creates a Start menu shortcut, and offers an optional desktop shortcut. It is self-contained, so a separate .NET runtime install is not needed. Uninstall preserves settings and numeric history in `%LOCALAPPDATA%\SmartBrightnessAI`.

Versions installed from 0.4.0 onward check the latest public GitHub release at startup and every six hours while the app is running, including when it is in the notification area. A newer installer downloads in the background, its SHA-256 digest is checked against GitHub's release asset metadata, and it installs silently per-user. The app may close briefly and restart to finish the update. Version 0.5.0 starts with Windows in the notification area by default so update checks run after sign-in; uncheck **Start with Windows** to disable it. Automatic brightness starts on by default and camera access is used only while automatic mode is enabled. Versions older than 0.4.0 need a one-time manual upgrade to 0.8.0.

Pushing a `vX.Y.Z` tag builds a Windows x64 installer and publishes it as a GitHub release automatically. Only published stable releases are used for updates.

The development installer is unsigned and may trigger a Windows SmartScreen warning. Code signing has not been configured.

## Use

- Adjust **Window transparency** between 60% and 100%; the custom title bar provides drag, minimize, maximize, and close-to-tray controls.
- **Automatic on** starts enabled by default and can be turned off at any time. It checks for a camera, then samples room light and screen content every five seconds. Camera frames and sampled screen pixels are disposed after measurement.
- Use **Eye protection on/off** to apply a gentle 10% reduction to the selected brightness target, respecting the configured minimum. This applies to manual and automatic levels and stays off by default.
- Choose **Automatic off** to stop both sensors and keep automatic mode off after restart until enabled again.
- Close or minimize the window to keep SmartBrightness AI available from its notification-area icon. Choose **Exit** in the tray menu to stop the process.
- Manual brightness works only when Windows exposes a compatible internal display through WMI. External monitors are not yet controlled.

If the webcam is unavailable or permission is denied, automatic mode uses the remaining screen and time inputs. Allow desktop apps to access the camera in Windows privacy settings. The camera value is affected by automatic exposure and is only a rough room-light proxy.

## Build and tests

Requires Windows and the .NET 8 SDK.

```powershell
dotnet build SmartBrightness.sln
dotnet test SmartBrightness.sln
```

To build the Windows x64 installer, install Inno Setup 6 or 7 and run:

```powershell
.\scripts\build-windows-installer.ps1
```

The installer is generated at `artifacts/windows/installer/SmartBrightnessAI-Setup-0.8.0.exe` by default. Pass `-Version X.Y.Z` to build another release version.

## Known limitations

- WMI control is limited to compatible internal displays; DDC/CI for external monitors is not implemented.
- Webcam pixel brightness is not calibrated to lux. Automatic exposure can change its reading.
- Screen pixel luminance is a content estimate, not measured panel output. Its influence is deliberately limited to reduce readability changes on dark content.
- Sensor weights, time profile, and adjustment interval are initial values and need broader hardware testing.
- Camera selection/calibration, manual-override expiration, battery profiles, and portable ZIP packaging remain future work.
- Actual automatic brightness writes, sleep/resume, and behavior on other Windows devices remain unverified.
- The 0.4.0-to-future-version update cycle has not yet been exercised end-to-end on a separate installed machine.
