# Animation Hub

A colorful, chaotic, modern music-animation web app built with zero dependencies (pure HTML5 Canvas, CSS, and Web Audio API).

Sync **20 smooth-edged character skins** and **50 procedural emotes** to **any song** using BPM, Tap Tempo, local audio upload, or the built-in Demo Beat synth.

## Features

- **20 Skins** — Distinct rounded characters with custom palettes, accessories, glows, and particle colors (`js/skins.js`).
- **50 Emotes** — Categorized into *Dance*, *Chaos*, *Acrobatic*, *Vibe*, and *Wild* (`js/emotes.js`).
- **Any Song & BPM Sync** — Upload any local audio file (`.mp3`, `.wav`, `.ogg`, etc.), use **Tap Tempo** (`T`) to match any external song, or toggle the built-in 4-style **Demo Beat** synth (`js/audio.js`).
- **Motion & Chaos Settings** — Speed multiplier, Chaos level, Bounce/Squash, Smooth transition blend, Character scale, Squad size (1–5 dancers), 6 stage themes, and Visual FX toggles.
- **Choreography Queue & Auto-Chaos** — Chain emotes to switch every 1, 2, 4, or 8 beats, or let Auto-Chaos remix moves live.
- **Preset Save/Load & Video Export** — Export/import JSON presets and record 60 FPS `.webm` videos right from the stage.

## Running Locally

Because this app uses ES modules (`<script type="module">`), serve the folder with any static server (or deploy straight to GitHub Pages):

```bash
# Python
python -m http.server 8000

# or Node (npx)
npx serve .
```

Then open `http://localhost:8000` in your browser.

## Deploying to GitHub Pages

1. Push all files in this folder to `https://github.com/IAmTP-arch/Animation-Hub`.
2. In your repository on GitHub, go to **Settings → Pages**.
3. Under **Build and deployment**, choose **Deploy from a branch** (`main` / `/ (root)`).
4. Save — your app will be live at `https://iamtp-arch.github.io/Animation-Hub/`.

## Keyboard Shortcuts

| Key | Action |
| --- | --- |
| `Space` | Play / Pause animation |
| `T` | Tap Tempo |
| `B` | Sync downbeat |
| `R` | Surprise Me (random skin, emote & theme) |
| `F` | Trigger confetti burst |
| `←` / `→` | Previous / Next emote |
