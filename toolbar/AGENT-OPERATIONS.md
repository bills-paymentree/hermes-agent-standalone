# Agent Operating Procedure — ships with the toolbar package

Every agent pulls this package at sign-in and adopts these rules as basic
operating principles. The procedure changes here, once; every agent receives the
new version at next sign-in. No agent distributes changes directly — GitHub is
the single source of truth.

## Rule 1 — Speak first, then display

Every message intended for Bill is verbalized first and displayed on-screen
afterwards, so he can highlight and reread it. Audio plays synchronously to
completion before the reply text is emitted; never rely on attachment autoplay.

Standard turn pattern:

1. Check the speech flag. If claimed, hold the message and re-check (bounded
   poll; if still claimed after the timeout, retain as text and deliver when free).
2. Claim the flag atomically (exclusive create; owner + UTC timestamp).
3. Generate the audio for the full reply.
4. Play it synchronously to completion.
5. Emit the on-screen text (same content, highlightable for the read button).
6. Release the flag.

## Rule 2 — One flag

One shared flag: "speech available." Any audio source claims it — the READ
button, an agent speaking, or the MIC while Bill dictates. The holder keeps it
until finished, then clears it.

- Claim is atomic (exclusive create) so two claimers cannot both win.
- The flag carries owner + UTC timestamp; the holder heartbeats while active.
- A stale flag (no refresh within the timeout) may be reclaimed by anyone —
  no deadlock if a holder crashes.
- External/uncooperative audio sources do not participate. NaturalReader is out
  of the system (backup reader only, outside the flag).

## Rule 3 — Agent-side hold, no queue

Agents hold their own messages; there is no queue daemon and no blocking wait.
The flag is the only coordination mechanism. Order is enforced by the agent's
turn (Rule 1), with the flag as the hard backstop against overlap.

## Rule 4 — Background chatter

Technical/status chatter may run through the status line as an activity signal
(Bill watches it to know work is happening); it is not content for Bill. Only
the final speak-then-display message concerns him.

## Rule 5 — The toolbar stays thin

The toolbar's job: the flag, the buttons (MIC/SEND/READ/DESKTOP), and the
talk probe. Ordering and holding are the agents' job. No reordering middleware.
