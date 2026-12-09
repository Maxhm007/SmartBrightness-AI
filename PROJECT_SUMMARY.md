# SmartBrightness AI — Project Summary

## Purpose

SmartBrightness AI is a local-first Windows 10/11 x64 brightness controller built with C# and .NET 8 WPF. The current app combines a webcam light estimate, screen pixel-luminance estimate, a simple time-of-day preference, and supported internal-display brightness control.

## Architecture

- `src/SmartBrightness.Core` contains the platform-independent weighted fusion, smoothing, hysteresis, and bounded brightness policy.
- `src/SmartBrightness.App` contains the WPF shell, local settings/history, Windows WMI internal-display adapter, sensor samplers, a layered transparent custom-framed window with readable opaque text, and notification-area lifecycle.
- Shared WPF button styles keep the Apply action teal, use a darker teal for selected mode toggles, and use slate controls for off states; title-bar buttons have their own hover behavior.
- `scripts/SmartBrightness.IconGenerator` draws the sun-and-display application mark and writes a multi-resolution Windows icon; the icon is embedded in the executable and used by the WPF window and tray.
- Webcam sensing is an independent persisted opt-in toggle, off by default. When enabled during Auto, webcam frames are sampled with OpenCvSharp every five seconds and the user is told that the camera activity light may illuminate. Camera handles and image buffers are disposed after each sample.
- Screen content uses a 48 × 36 in-memory sample for each connected display, excluding the app window region; the sample buffer is discarded after computing a numeric value.
- The screen-content recommendation is an inverse, deliberately small bias: dark content raises the recommendation and light content lowers it around neutral.
- Numeric measurements and brightness history are stored under `%LOCALAPPDATA%\SmartBrightnessAI`; images, screenshots, and telemetry are not stored or uploaded.
- Automatic mode is on by default, including after migrating pre-0.8 settings once. Afterward the user's on/off choice is persisted. Screen sampling and time signals run on a five-second cadence; webcam sampling is independent and runs only when its toggle is enabled. Sampling stops when Auto is turned off or the process exits.
- Closing or minimizing hides the main window and leaves the app in the notification area. The tray menu can reopen it or exit.
- `tests/SmartBrightness.Core.Tests` contains deterministic sensor-fusion tests.
- `scripts/build-windows-installer.ps1` publishes the app self-contained for x64 and compiles the per-user Inno Setup installer.
- `BackgroundUpdateService` checks public GitHub Releases at launch and every six hours while running, downloads only the installer matching a newer semantic version, verifies GitHub's SHA-256 release-asset digest, then launches a silent per-user upgrade. Inno Setup uses Windows Restart Manager to close and restart the app around file replacement.
- Windows sign-in startup is controlled by the **Start with Windows** checkbox and uses the current user's Run registry key. It is enabled by default on first launch; its `--background` launch argument opens the process hidden in the notification area. Automatic brightness defaults on; webcam sensing defaults off and must be explicitly enabled.
- Eye protection is an independent, persisted toggle. When enabled, it applies a 10% relative reduction to manual or automatic target brightness while respecting the configured minimum; it defaults off.
- `.github/workflows/release-windows.yml` builds and publishes the installer when a `vX.Y.Z` tag is pushed.

Sensor weights, camera exposure mapping, screen-content bias, and time-of-day values are provisional. The webcam is not a lux meter and the screen sample is not measured physical panel luminance.

## Setup

Requires Windows and the .NET 8 SDK to build. Run `dotnet build SmartBrightness.sln` and `dotnet test SmartBrightness.sln`. For an installer, install Inno Setup 6 or 7 and run `scripts/build-windows-installer.ps1`.

## Verified state

- The v0.9.2 solution and self-contained x64 installer built successfully and v0.9.2 is installed locally. Visually verified darker teal active toggles, slate off controls, rounded teal Apply button, and separate title-bar hover styles. The running UI shows Auto on and five-second sampling. GitHub Actions successfully published the v0.9.2 installer.
- The v0.9.1 solution built with zero warnings and errors, and the self-contained x64 installer was built and installed locally over v0.9.0. GitHub Actions published the v0.9.1 release installer. The installed app UI confirms dark screen content nudges brightness up and light content nudges it down; actual panel response remains hardware-dependent and was not measured in this check.
- The installed v0.9.1 UI confirms automatic mode on and five-second sampling. Current local settings show webcam sensing on and eye protection on; webcam may illuminate its activity LED while sampling. The default remains webcam off for new or migrated profiles.
- The v0.9.0 solution built with zero warnings and errors and the self-contained x64 installer compiled locally.
- Installed v0.9.0 on this PC before v0.9.1. At that time the active app showed Auto on and Webcam off, and continued using screen/time inputs. The webcam setting defaults off for new or migrated profiles unless changed by the user.
- Verified the webcam toggle state is saved and the transparency slider updates only background/card brush alpha; text and controls remain fully opaque.
- The v0.8.0 solution built with zero warnings and errors; the self-contained x64 installer compiled locally.
- Installed v0.8.0 over v0.7 on this PC. Existing settings migrated to automatic brightness on and the preference marker is saved; the active instance reports five-second webcam and screen sampling. An installer restart briefly left a duplicate app process; the failed duplicate was closed.
- Visually confirmed the layered window shows the desktop through it at the stored 81% opacity. The custom title bar exposes minimize, maximize, and close-to-tray controls.
- Automatic sampling and WMI brightness updates worked in the active v0.8 instance during UI inspection; physical panel brightness change remains unverified.
- Full solution build succeeded with zero warnings and errors after the current changes.
- All 7 core tests passed.
- This Windows machine returned numeric webcam and screen samples from a one-shot local probe.
- A close-message check confirmed the app window hides while its process remains running; it was then stopped for cleanup.
- The self-contained installer successfully installed to a temporary directory, launched the app window, uninstalled successfully, and removed that directory.
- The 0.4.0 app and installer build succeeded locally with zero warnings and errors; the v0.4.0-to-future-version update path has not yet been exercised on a separate installed machine.
- The v0.5.0 solution build succeeded with zero warnings and errors, and its self-contained x64 installer compiled locally. Sign-in launch visibility and startup preference behavior remain to be verified at runtime.
- GitHub Actions successfully built and published `SmartBrightnessAI-Setup-0.5.0.exe` for tag `v0.5.0`; GitHub returned the SHA-256 release-asset digest used by the updater.
- Installed the local v0.5.0 installer on this PC. The registered app version reads 0.5.0; launching with `--background` left the process running with no visible main window and wrote the expected per-user Windows sign-in Run entry.
- Generated and inspected the SmartBrightness sun-and-display icon. The v0.6.0 app solution built with zero warnings and errors, the self-contained installer compiled locally, and GitHub Actions published the release with a valid SHA-256 asset digest.
- Installed v0.6.0 on this PC and confirmed the app runs hidden in the tray with the sign-in entry still pointing to it. Automatic brightness remains off until enabled; the five-second sensor cadence and physical brightness changes have not been hardware-verified.
- The v0.7.0 solution built with zero warnings and errors; its self-contained installer compiled locally and GitHub Actions published it with a SHA-256 release-asset digest.
- Installed the local v0.7.0 installer over v0.6. The app was running from the per-user install in the notification area, and the Windows sign-in Run entry remained enabled. Physical eye-protection dimming was unverified on this display.
- The WMI provider detected a supported internal display, but changing physical brightness from the new automatic loop has not been hardware-verified.
- Visual opacity quality, Windows sleep/resume, multi-monitor protected content, and installation on another machine remain unverified.
- Installer is unsigned; SmartScreen and code-signing behavior remain unverified.
