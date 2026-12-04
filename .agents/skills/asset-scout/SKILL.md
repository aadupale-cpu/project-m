---
name: asset-scout
description: >-
  Scouts and vets free or free-tier services that generate NEW game assets for project-m
  (creature body-part art, sprites, tilesets, UI and icons, SFX, music, 3D) at the quality
  of the existing reference assets, which came from Antigravity's in-app image generator,
  and writes ready-to-paste prompts plus a cleanup pipeline for each. Use whenever the user
  asks where or how to make an asset for free, wants a free generator or tool, hits
  Antigravity's image limit, or says "scout assets", even if they don't name a service.
  Don't use to regenerate, edit, or re-export existing reference assets, to write game code,
  or for research unrelated to assets.
---

# Asset Scout

Find the best free way to make each NEW in-game asset at the same quality as the existing reference assets, check it live, and hand back prompts the user can paste straight into that service. This skill finds and prepares. It does not make the final art.

Invoke with `/asset-scout creature heads`, or just ask "find a free tool for battle SFX".

## Ground rules

- The recently generated assets are the standard, and they are locked. Never edit, overwrite, regenerate, rename, move, delete, re-export, compress, resize, or "clean up" any of them, and never write into their folder. New assets are made to match them and never replace them. If a target filename already exists, pick a new suffix; never overwrite.
- They came from Antigravity's in-app image generator, so that is the quality bar. Scouting spends no image quota: don't generate batches during a scout run. If the user explicitly asks you to generate with the in-app generator, make one test image first and save it to a new folder.
- Read-only everywhere except `ASSET_SOURCES.md` at the repo root (create it if missing).
- Save credits: read as few files as possible (the registry, the relevant brief sections, and at most 2 reference images to write the Style lock), at most 8 search/fetch calls per run (ask before going past that), never read the whole brief.
- Free only. Don't recommend paid plans or quote prices. If nothing free fits, say so and name the closest free workaround.
- Never create accounts, log in, accept terms, or handle payment for the user. Give the sign-up link and the exact steps. Keys go in environment variables, never in tracked files.
- No credit farming, multi-account tricks, or scraping. Never recommend unofficial tools that borrow Antigravity's sign-in, proxy its API, or work around its quotas: they risk the user's account and break its terms. Don't run third-party binaries or scripts without saying what they are and where they come from.
- Prompts never name trademarked games, characters, or living artists. Describe the look instead: shapes, palette, lighting, mood.
- No web tools available? Say so, use the candidate table below, and mark every entry UNVERIFIED.

## 1. Load minimal context

1. Find the reference set: the most recently generated asset batch. Run `ls -lt` (names only) on `DesignGenRef/` (or `design gen ref/`) and on the asset output folder named in the brief. Quote paths in shell commands, they may have spaces. If it isn't obvious which folder or batch is the standard, ask the user once, then record the path under `## Reference set` in the registry and never ask again.
2. From the brief at the repo root (`gamebrief.md` or `GAME_BRIEF.md`), pull only the relevant parts with `grep -n -i -E "art|style|pixel|engine|resolution|asset|audio|music"` and `sed -n` on those line ranges: art direction, engine and target platform, canvas and sprite sizes, asset categories. Don't assume the engine; confirm it from the brief.
3. If `ASSET_SOURCES.md` exists, read it and reuse any entry verified in the last 30 days instead of searching again.

Reference generator: Antigravity's in-app image generator, which runs on Google's Gemini image models (the Nano Banana family). Leads to verify: Antigravity's blog confirms Nano Banana and Nano Banana Pro, and a community post from Aug 2026 says the default is now Gemini 3.1 Flash Image with a tight per-window image limit. Confirm the current default from Antigravity's docs, changelog, or model list and record it in the registry. If it can't be confirmed, record `"Gemini image model (Nano Banana family), version unconfirmed"`.

Creature body-part requests only: also list the contents of `creatures.unitypackage` (if present; don't unpack everything) to learn part and slot names, sprite size, and pivot conventions.

Style lock: write 3–5 lines describing the look of the reference set (open at most 2 representative images) plus the brief's art direction. The reference set wins any conflict with the brief. Save it at the top of the registry and reuse it in every prompt. If there is no reference set and the brief is silent, default to high-quality "pixel style" (not strict pixel art).

Base prompts: if the prompts that made the reference set are saved (in `DesignGenRef/` or the brief), reuse their wording as the starting point, since they are proven on the reference quality. If they aren't saved, say so and write from the Style lock.

## 2. Pick the mode

- Request names an asset type ("creature heads", "battle SFX") -> scout that category only.
- Request is vague or "everything" -> inventory mode: list the asset categories from the brief and the existing asset structure (one line each: count, size, format). Mark anything already in the reference set LOCKED. Scout only what is missing, and extend a LOCKED category only with new items that match it.
- Request names one service -> vet only that service against step 4 and suggest one alternative.
- Request is to redo, fix, or upgrade a LOCKED asset -> don't. Say it is locked and offer to scout a matching new variant instead.

## 3. Candidates (leads, not facts)

Free limits and licenses change often. Never repeat a limit from this table without checking the service's official limits and terms pages.

| Need | Check these |
|---|---|
| Same model family as the reference set (check first) | Google AI Studio, the Gemini app, and other Google surfaces that expose the same Gemini image model. Free third-party hosts of it only if their terms allow |
| 2D art, concepts, creature parts (other generators) | Leonardo.ai, Ideogram, Microsoft Designer / Image Creator, Hugging Face Spaces (FLUX and SDXL demos). Local: ComfyUI, Krita with the AI Diffusion plugin |
| Pixel-leaning art | Pixellab, Scenario, Retro Diffusion. Free editors: Piskel, LibreSprite, Pixelorama. Palettes: Lospec |
| Free GPU for open models | Kaggle notebooks, Google Colab (check each platform's rules on image-generation UIs) |
| Background removal, upscaling, cleanup | rembg, Upscayl, Real-ESRGAN, Photopea, GIMP, Krita, ImageMagick |
| Sprite sheets and atlases | free-tex-packer, the engine's own atlas tools |
| 2D rigging and animation | The engine's own 2D bone tools (verify for the engine in the brief), Rive |
| SFX | jsfxr / sfxr, Bfxr, ChipTone, ElevenLabs sound effects (free tier) |
| Music | BeepBox, LMMS, Suno (free tier), Stable Audio Open |
| 3D (only if the brief needs it) | Meshy, Tripo, Hunyuan3D and TRELLIS demos on Hugging Face, Blender, Mixamo |
| Free libraries (fill gaps, avoid generating what already exists) | Kenney (CC0), Quaternius (CC0), OpenGameArt, itch.io free packs, game-icons.net, Freesound |

Add better finds as you discover them. Drop anything that fails step 4.

## 4. Vet each shortlisted service (live)

Fetch only the official limits page and the terms page (max 2 fetches per service). Record:

1. Free allowance: credits or generations per day or month; permanent free tier or time-limited trial (label `TRIAL`).
2. License for game use: commercial OK, non-commercial only, or unclear. Note attribution and watermark rules.
3. Output: max resolution, transparent PNG, formats, batch size.
4. Match to the reference set: is the same model (or the closest Gemini image model) offered? The same model is the surest match. Otherwise: does it accept reference images (style or character reference, image-to-image)? Switching generators is the biggest style-drift risk.
5. Works from Vietnam: supported-regions page, sign-up without a US/EU-only phone number or payment method, no VPN. If unconfirmed, mark `region: unverified`.
6. Repeatability: API, batch mode, or a local run, for generating many variants.
7. Date verified (today's date).

Rank by: can match the reference set (same model first, then reference-image input), allowed for commercial use, free allowance covers the batch, works from Vietnam. Shortlist per category: Primary, Backup, Local/unlimited.

## 5. Prompt pack (per Primary service)

Adapt to the service's syntax (some take negative prompts and seeds, some don't). Keep each prompt under about 80 words.

- **Reference**: name the exact reference files (file names only) to attach as style reference. If the service has no reference input, say so and flag the match risk. If a service needs a resized or re-encoded reference, make a copy in a scratch folder; never alter the originals.
- **Style lock**: paste it.
- **Subject**: one asset or one body-part slot per prompt.
- **Framing**: camera angle from the brief and the reference set, centered, single object, flat solid background in a color absent from the art, no text, no ground shadow, consistent light direction.
- **Consistency**: same canvas size as the reference set every time; reuse the same reference image or seed; ask for 4–8 variants, never 1.
- **Negative**: text, watermark, extra limbs, cropped edges, busy background, photorealism.
- **Settings**: aspect ratio, size, seed, number of variants.
- **Match test**: end each category with one test: the first prompt, the reference file to compare against, and what to check side by side (silhouette, edge cleanliness, palette, shading). No mass generation until the user approves the test.

## 6. Cleanup and handoff

For NEW assets only. Give a short numbered pipeline per asset type using free tools. Example: generate on flat color, remove background (rembg), upscale only if needed (Upscayl), trim to the canvas, snap to the project palette if the brief asks for one, export transparent PNG, pack into an atlas. Name files to match the naming already used in the repo's asset structure (don't invent a new scheme) and say where each file goes, always a new folder or new filenames, never the reference set's. If the user asks you to run the pipeline, work only on the newly generated files and leave the reference set untouched.

## 7. Write the registry

Create or update `ASSET_SOURCES.md` at the repo root. Keep it compact and update rows in place (no duplicates):

- `## Reference set (LOCKED)`: folder path, batch date, generator (Antigravity in-app image generator) and its model if confirmed, file names only
- `## Style lock` with the brief's last-modified date
- `## Services`: `service | category | free allowance | license for games | region | verified on | link`
- `## Provenance`: `asset batch | service | date | license note`. Append a row each time the user reports generating a batch.

Then print a summary of 15 lines or fewer: per category, the Primary pick, one line on why, and the first prompt to paste. Point to the registry for the rest.

## Flags to raise

- A service that can't take a reference image, or a different model from the one behind the reference set: warn about style drift.
- Non-commercial or unclear license on anything the user plans to ship.
- A "free tier" that is really a trial, or that needs a card to start.
- Ownership of purely AI-generated art can be unsettled depending on country and service terms. Recommend keeping prompts, source images, and edits in the Provenance table.
