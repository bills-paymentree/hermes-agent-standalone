# Hermes Accessibility Toolbar audio requirements

December 21, 2026

## Release status

Preview 1.00 forwards button actions. It does not enforce the following requirements. Do not use it as a replacement for the tested customization. The original implementation and complete button specification still need to be located.

## Required behaviour

Only one participant may speak at a time. While Bill dictates, all automatic speech must wait. While Bill listens to NaturalReader, Hermes reading, or another message, no assistant or worker may interrupt. A worker may finish work and deliver text silently. A popup must not take the speaker or disrupt dictation.

Apply this across agents and windows, including when Hermes loses focus. A toolbar that watches the active chat alone cannot enforce this. Check every path that starts automatic speech before playback begins.

## Proposed defaults pending comparison with original

- Hold the speaking turn throughout a dictation session, including pauses for thought. Preserve the draft.
- Hold a reading session through sentence gaps and explicit pauses. Release on confirmed completion or stop. A quiet interval alone is insufficient.
- Keep pending announcements with their source and message ID. Play one at a time in order, rechecking before each starts. Never replay an already spoken message.
- If reader state is unknown, keep announcements silent and available as text. Provide a manual way to release the hold.
- Verify whether NaturalReader is a desktop application, browser extension or web player and what playback events it exposes. Do not assume external speech can be paused or controlled.
- Recover original Mic, Accept, Send, Read, Pause and Stop semantics before assigning actions. Confirm how an explicit user request interrupts current speech.

## Live acceptance tests

1. Dictate, pause mid-sentence and resume while two workers finish. No announcement, focus change, lost words or spoken text in the draft.
2. Read with NaturalReader, pause and resume across a change of window. Trigger both a Hermes reply and a worker announcement. Neither may interrupt.
3. Repeat with the Hermes reader. Check that queued speech starts only after release and never overlaps.
4. Deliver two worker messages simultaneously. Verify each plays once and a new dictation session delays the next message.
5. Test reader disconnect, toolbar restart and loss of playback status. Verify no unexpected speech and no lost messages.
6. Test all of the above on standard Hermes Desktop before replacing the existing installation. Record app versions and results.
