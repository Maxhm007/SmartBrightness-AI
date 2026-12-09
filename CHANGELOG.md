# Changelog

v0.9.2 - 09-Dec-2026 - 10:19 PM - Refine dark-theme button colors

- Replaced pale active-toggle fills with a darker teal selected state, clearer slate off state, and matched hover, pressed, focus, and disabled styling.
- Gave the Apply action a consistent rounded teal button and styled the title-bar controls separately, including a restrained red close hover.
- Built the v0.9.2 self-contained Windows installer and installed it over v0.9.1. The running app visually shows the darker teal selected toggles, slate off state, distinct teal Apply action, and five-second Auto mode. GitHub Actions successfully published the v0.9.2 installer.

v0.9.1 - 09-Dec-2026 - 10:13 PM - Correct screen-content brightness direction

- Inverted the screen-luminance recommendation so dark content gently raises the target and light content gently lowers it.
- Updated the screen-sensor guidance and corresponding deterministic test expectation.
- Built the solution with zero warnings and errors and compiled the self-contained x64 installer. Installed v0.9.1 locally and confirmed the app UI shows the corrected guidance, Auto on, and five-second sampling. GitHub Actions published the v0.9.1 Windows installer. Tests were not run; physical panel response was not measured.

v0.9.0 - 09-Dec-2026 - 09:19 PM - Privacy-first sensor controls and readable transparency

- Redesigned the main screen around brightness, Auto, and sensor status with Start with Windows and transparency in a compact settings row.
- Added a persisted Webcam on/off switch that defaults off; Auto continues with screen and time signals, and the UI explains the camera activity light when webcam sensing is enabled.
- Changed transparency to adjust only window and card backgrounds so text and controls stay crisp.
- Built the full solution with zero warnings and errors.
- Installed v0.9.0 on this PC and verified Auto on, Webcam off, screen/time fallback, and readable text over translucent backgrounds.

v0.8.0 - 08-Dec-2026 - 11:58 PM - Automatic startup and working transparency

- Enabled automatic brightness by default for fresh installs and migrated existing settings once; subsequent on/off choices are remembered.
- Enabled WPF layered transparency with a custom title bar, desktop-visible window opacity, and minimize/maximize/close-to-tray controls.
- Built the solution with zero warnings and errors and compiled the self-contained Windows installer.
- Installed v0.8.0 on this PC. The active instance reports webcam and screen sensing every five seconds; duplicate process from installer restart was closed.
- Visually confirmed the desktop is visible through the app window at 81% opacity. Physical brightness changes remain unverified.

v0.7.0 - 08-Dec-2026 - 11:38 PM - Eye protection dimming

- Added a persisted Eye protection on/off toggle that reduces manual and automatic brightness targets by 10%, respecting the configured minimum.
- Kept eye protection off by default and surfaced the active state in the control and automatic status.
- The solution built with zero warnings and errors; the self-contained installer compiled locally and GitHub Actions published it with a SHA-256 release-asset digest.
- Installed v0.7.0 over the prior version on this PC; the app runs in the tray with sign-in startup enabled. The eye-protection toggle starts off, and hardware dimming behavior remains unverified.

v0.6.0 - 08-Dec-2026 - 11:20 PM - Five-second sensing and app icon

- Added a generated multi-resolution sun-and-display icon to the executable, WPF window, and notification-area tray.
- Changed automatic webcam and screen sampling to a five-second cadence and updated user-facing timing messages.
- The solution built with zero warnings and errors; the self-contained installer compiled locally and GitHub Actions published it with a SHA-256 release-asset digest.
- Installed v0.6.0 on this PC; the app runs hidden in the tray with the sign-in entry enabled. Automatic brightness stays off until selected, so physical five-second brightness changes remain unverified.

v0.5.0 - 08-Dec-2026 - 09:00 PM - Sign-in startup in notification area

- Added a Start with Windows preference that launches the app hidden in the notification area, keeping background update checks active after sign-in.
- Enabled sign-in startup by default on first run with an in-app opt-out; automatic brightness and webcam access stay off until enabled separately.
- Added uninstall cleanup for the per-user startup entry and preference marker.
- The application solution built with zero warnings and errors; GitHub Actions built and published the v0.5.0 installer with a release-asset SHA-256 digest.
- Installed v0.5.0 on this PC and confirmed the background launch stays hidden in the tray and registers the current-user sign-in entry. Cross-machine update behavior remains unverified.

v0.4.0 - 19-Nov-2026 - 09:04 AM - Background Windows updates

- Added startup and six-hour update checks against the public GitHub Releases feed while the app is running.
- Downloads only a newer versioned installer over HTTPS and verifies its SHA-256 digest against GitHub release metadata before silent per-user installation.
- Enabled graceful app close/restart during updates and added a GitHub Actions workflow to build and publish installers for `vX.Y.Z` tags.
- Published the v0.4.0 installer as a GitHub release; the automated release workflow completed successfully and GitHub exposes its SHA-256 asset digest.
- Built the 0.4.0 installer locally; a future-version update has not yet been exercised on a separate installed machine.

v0.3.0 - 19-Nov-2026 - 12:37 AM - Transparent tray app and automatic sensors

- Added adjustable window transparency and close/minimize to the notification area with reopen, pause, and exit actions.
- Added on-demand webcam and per-display screen sampling plus a one-minute auto-brightness loop using the existing WMI adapter.
- Kept automatic mode off at launch; sensor data stays local and image buffers are discarded after each measurement.
- Added damped screen-content recommendations and time-of-day input; all seven core tests pass.
- Built a self-contained x64 installer and verified temporary installation, app startup, and uninstall. Actual automatic brightness writes remain unverified.

v0.2.1 - 16-Nov-2026 - 10:42 AM - Windows x64 installation package

- Added a repeatable self-contained x64 publish and Inno Setup installer workflow.
- Built `SmartBrightnessAI-Setup-0.2.0.exe` and verified temporary install/uninstall; no administrator rights were required in the check.
- Installer remains unsigned; SmartScreen behavior and installation on a second machine are unverified.

v0.2.0 - 16-Nov-2026 - 09:33 AM - Internal display control and local preferences

- Added supported internal-display detection and manual brightness setting through the Windows WMI provider.
- Added validated local settings persistence and numeric-only activity history under LocalAppData.
- Rebuilt the WPF app with zero warnings and errors; all five core tests pass. Physical display behavior remains unverified.

v0.1.1 - 16-Nov-2026 - 09:30 AM - Brightness engine hysteresis and verification

- Corrected hysteresis to ignore small sensor fluctuations while allowing smoothed transitions to converge.
- Built the WPF app and passed all five core engine tests using the local .NET 8 SDK.

v0.1.0 - 16-Nov-2026 - 09:11 AM - Initial application foundation

- Added .NET 8 WPF shell, platform-independent brightness fusion engine, and deterministic engine tests.
- Recorded sensor and hardware-control integration as future work; no hardware behavior is claimed.

v0.0.0 - 16-Nov-2026 - 09:11 AM - Workspace audit

- Recorded the initial workspace state. No application source or buildable project was present.
