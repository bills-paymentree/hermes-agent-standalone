# Hermes Accessibility Toolbar 1.10 RC1

Windows x64 with .NET Framework 4.8 and English Hermes Desktop. Test with a disposable draft. This build needs live verification before daily use.

Extract the ZIP and open Install-Toolbar.exe once. It copies the toolbar into your local AppData folder and starts it at sign-in. Exit a previous toolbar first. Open Toolbar.exe directly to try it without installing. Right-click the status strip and choose Exit toolbar before running uninstall.cmd from the extracted folder. Hermes itself is unchanged.

With Hermes in front, highlight text and press READ to play, pause or resume through Windows speech. Click the status strip to cancel playback and clear toolbar tracking. This keeps the draft and does not stop a native recording. MIC starts dictation. Press again to stop. Wait for SEND and review the text before pressing it. If tracking is lost, use Hermes to review and send manually. DESKTOP toggles the Windows desktop.

The companion relies on Windows accessibility information. It cannot guarantee chat identity when Hermes reuses an editor and window title. It declines ambiguous controls. It does not control speech from other processes, enforce silence across agents or patch Hermes recorder internals. Verify paused reading, interrupted dictation, chat changes and real submission before deployment. Use only one reader at a time.
