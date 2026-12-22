import { describe, expect, it, vi } from 'vitest'
import { isTalkCommand, talkProbe } from './talk-command'

describe('MIC conversation entry', () => {
  it('requires the whole command', () => {
    for (const text of ["Let's talk.", ' LET’S TALK! ', 'lets talk']) expect(isTalkCommand(text)).toBe(true)
    for (const text of ["Let's talk later", 'she says lets talk', 'talk', '']) expect(isTalkCommand(text)).toBe(false)
  })
  it.each(['match', 'cancel', 'continued', 'miss'])('handles %s without submitting', async mode => {
    const enter = vi.fn()
    const check = vi.fn(async (_pcm: Uint8Array) => mode !== 'miss')
    const probe = talkProbe(check, enter)
    probe.open(48000)
    const speech = new Int16Array(4800).fill(2000).buffer
    for (let i = 0; i < 9; i++) probe.push(speech)
    expect(check).not.toHaveBeenCalled()
    for (let i = 0; i < 8; i++) probe.push(new Int16Array(4800).buffer)
    if (mode === 'cancel') probe.stop()
    if (mode === 'continued') probe.push(speech)
    await Promise.resolve()
    expect(check).toHaveBeenCalledTimes(1)
    expect(enter).toHaveBeenCalledTimes(mode === 'match' ? 1 : 0)
  })
})
