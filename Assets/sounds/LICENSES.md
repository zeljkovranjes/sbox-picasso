# Picasso sounds

Every sound Picasso ships was synthesised for Picasso from scratch (numpy, fixed seeds; no samples, recordings or
third-party packs), so there is nothing to credit. They carry the addon's own licence.

- `picasso/`: the menu's sounds, made by `Tools/PicassoAtmosphere/make_sounds.py` (see `picasso/LICENSES.md`).
- `picasso/fx/`: the effects' sounds, made by `Tools/PicassoEffectSounds/make_sounds.py`.

## Effect sounds (`picasso/fx/`)

Mono, 44.1 kHz, peak -6 dBFS; each `.sound` event is 3D with a 1,500 inch reach.

| File | Name in scripts | What | Source | Licence |
|---|---|---|---|---|
| `zap.wav` | zap | 0.25 s falling electric chirp | synthesised | the addon's own |
| `laser.wav` | laser | 0.35 s square-edged falling shot | synthesised | the addon's own |
| `pop.wav` | pop | 0.08 s pop | synthesised | the addon's own |
| `chime.wav` | chime | 1.1 s C6/G6/C7 chime | synthesised | the addon's own |
| `whoosh.wav` | whoosh | 0.6 s rising band of air | synthesised | the addon's own |
| `sparkle.wav` | sparkle | 0.7 s glittering ticks | synthesised | the addon's own |
| `thump.wav` | thump | 0.35 s low thump | synthesised | the addon's own |
| `buzz.wav` | buzz | 0.45 s filtered 110 Hz buzz | synthesised | the addon's own |
| `coin.wav` | coin | 0.45 s two-note pickup | synthesised | the addon's own |
| `powerup.wav` | power up | 0.7 s rising warble | synthesised | the addon's own |
| `powerdown.wav` | power down | 0.8 s falling sweep | synthesised | the addon's own |
| `boom.wav` | boom | 1.2 s deep noise boom | synthesised | the addon's own |
| `click.wav` | click | 0.04 s click | synthesised | the addon's own |
| `heartbeat.wav` | heartbeat | 0.8 s double beat | synthesised | the addon's own |
| `magic.wav` | magic | 1 s rising arpeggio with glitter | synthesised | the addon's own |
| `bell.wav` | bell | 1.2 s struck bell (C5 partials) | synthesised | the addon's own |
| `tone.wav` | (Sound.Tone, Sound.Sweep) | 2 s 440 Hz sine bed, pitched and stopped by the effect | synthesised | the addon's own |
| `noise.wav` | (Sound.Noise) | 2 s soft noise bed, stopped by the effect | synthesised | the addon's own |
