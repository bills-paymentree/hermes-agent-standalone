# Hermes Accessibility Toolbar 1.00 preview

Windows x64, .NET Framework 4.8, English Hermes Desktop (Hermes.exe).
Use your existing Hermes sign-in, microphone and speech settings.
This experimental companion uses Windows UI Automation. No model, API key, audio capture or Hermes rebuild is included.

## Install and remove

Extract the GitHub Actions artifact to a folder. Run install.cmd once per Windows user.
It copies Toolbar.exe into %LOCALAPPDATA%\HermesAccessibilityToolbar, starts it and registers it at user sign-in. The toolbar appears when Hermes is active.
For portable use run Toolbar.exe directly. Right-click the bar and choose Exit toolbar before updating or running uninstall.cmd from the extracted folder. Exit code 2 means already running.
The executable is unsigned. Verify the build source and executable hash in the Actions log before installing. Keep normal Windows protections enabled.

## Controls

- Mic starts dictation. Stop mic leaves the transcript for review.
- Send invokes Send or, when offered during recording, Stop and send. This can submit a real message. Test with a harmless draft.
- Read invokes the last visible Read aloud button in document order. Stop read invokes Stop reading.
- Only enabled, onscreen buttons exposed by the active Hermes window are considered. Some Hermes versions may hide message controls until hovered. The toolbar cannot start those hidden actions. If it covers the composer, resize the Hermes window above it.
- A different window or unsupported label should prevent action. Switch agents inside the same Hermes desktop to use the same bar. No background or remote session control.

## Verification

Run build.ps1 on Windows to compile, test control matching and smoke-test the form. Before rollout, check on a fresh Windows account with stock Hermes. Verify the selected chat, start and stop dictation, inspect the draft, send a test message, read and stop its reply, switch agents and repeat. Check focus loss, scaling, sign-in restart, updates and removal. Do not assume desktop compatibility until this passes.

Controls.cs is independent of Windows. Toolbar.cs implements window tracking, accessibility, UI and installation. A future Linux adapter needs AT-SPI and desktop-specific positioning and startup support.

## Installation by a local Hermes agent

With authenticated GitHub CLI and Windows script permission, retrieve toolbar/setup.ps1 from branch accessibility/toolbar-windows. Review and run it as the current user. It downloads preview 1 from Actions run 50904137786 and checks the executable SHA-256 before installing. The artifact expires January 20, 2027. After expiry use build.ps1 and out/install.cmd from this project. Update the pinned run and hash together for future releases.
