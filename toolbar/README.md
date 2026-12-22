# Hermes Accessibility Toolbar 1.10 RC3

Windows x64 with .NET Framework 4.8 and English Hermes Desktop. Test with a disposable draft. This build needs live verification before daily use.

Extract the ZIP and open Install-Toolbar.exe once. It copies the toolbar into your local AppData folder and starts it at sign-in. Exit a previous toolbar first. Open Toolbar.exe directly to try it without installing. Right-click the status strip and choose Exit toolbar before running uninstall.cmd from the extracted folder. Hermes itself is unchanged.

With Hermes in front, highlight text and press READ to play, pause or resume through Windows speech. Click the status strip to cancel playback and clear toolbar tracking. This keeps the draft and does not stop a native recording. MIC starts dictation. Press again to stop. Wait for SEND and review the text before pressing it. If tracking is lost, use Hermes to review and send manually. DESKTOP toggles the Windows desktop.

The companion relies on Windows accessibility information. It cannot guarantee chat identity when Hermes reuses an editor and window title. It declines ambiguous controls. It does not control speech from other processes, enforce silence across agents or patch Hermes recorder internals. Verify paused reading, interrupted dictation, chat changes and real submission before deployment. Use only one reader at a time.

## Audio ownership
READ and MIC take the same Windows session mutex before starting. Pause keeps it. A stopped microphone releases on observed transcription or return to an idle control after recording. Losing focus alone does not release the lock. A failed start without observed recording can be cleared by resetting after confirming the microphone is off.

For cooperating workers, launch Toolbar.exe --speak with redirected UTF-8 standard input, write the message and close the stream. The child waits for ownership, speaks once with Windows speech and exits. Exit 0 means completed. Do not also speak the same reply through another channel. Standard Hermes automatic speech does not use this interface by default.

## Live check with default Hermes
Leave George closed. Turn off automatic reply playback and voice conversation. Open a fresh test chat in the default profile, launch Toolbar.exe without installing and keep Hermes in front. Press MIC, dictate "Reply with the word ready", stop, verify text and destination, then press SEND. Highlight the reply. Press READ, pause, check MIC cannot start while paused, resume and let it finish. Check DESKTOP leaves the chat intact. Windows process contention tests do not verify real audio hardware or the Hermes accessibility tree.

For patched Hermes only, close the startup toolbar and run the installed Toolbar.exe with --integrated. This delegates the microphone lock to Hermes. The patched desktop must run with HERMES_TOOLBAR_AUDIO=1. STOP on the left cancels a bridged reply. Do not enable integrated mode on standard Hermes.
