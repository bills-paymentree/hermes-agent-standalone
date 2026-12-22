export const isTalkCommand = (text: string) => /^let['’]?s\s+talk[.!?,]*$/i.test(text.trim())

// Inspect only the first short utterance. Normal recording continues unchanged.
export function talkProbe(check: (pcm: Uint8Array) => Promise<boolean>, enter: () => void) {
  let rate = 0
  let chunks: Int16Array[] = []
  let count = 0
  let first = -1
  let last = -1
  let pending = false
  let ended = false
  const stop = () => { ended = true; chunks = [] }
  function push(buffer: ArrayBuffer) {
    if (ended || rate < 16000) return
    const samples = new Int16Array(buffer)
    let energy = 0
    for (const sample of samples) energy += sample * sample
    const speech = energy > samples.length * 260 * 260
    if (pending) {
      if (speech) stop()
      return
    }
    count += samples.length
    if (count > rate * 5) { stop(); return }
    chunks.push(samples.slice())
    if (speech) {
      if (first < 0) first = count - samples.length
      last = count
    }
    if (first < 0 || count - last < rate * 0.7) return
    if (last - first > rate * 2.5) { stop(); return }
    pending = true
    const input = new Int16Array(count)
    let offset = 0
    for (const chunk of chunks) { input.set(chunk, offset); offset += chunk.length }
    chunks = []
    const out = new Int16Array(Math.floor(count * 16000 / rate))
    for (let i = 0; i < out.length; i++) out[i] = input[Math.floor(i * rate / 16000)]
    void check(new Uint8Array(out.buffer)).then(match => {
      if (!ended && match) enter()
      stop()
    }, stop)
  }
  return { open: (hz: number) => { rate = hz }, push, stop }
}
