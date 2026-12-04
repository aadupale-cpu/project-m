# Credits — Liela

## Original IP & Design
- **Liela** (formerly codenamed *Project Menagerie*): 100% original creatures, parts, cards, worldbuilding (Year 3337 biotech megacity-catacombs), and story co-authored by the Creative Director and Lead Engineer.
- Zero third-party franchise IP, zero blockchain/crypto/NFTs, zero real-money purchases.

## Engine & Runtime
- **Godot Engine 4.7.2 Mono** (MIT License)
- **.NET 10 SDK / Runtime** (MIT License)
- **Offline NuGet Packages**: Bundled locally via `godot/nuget.config` (`Godot.NET.Sdk/4.7.2`).

## Audio & Typography
- **Synthesized Audio**: 100% procedural in-memory PCM waveform synthesis via `godot/Game/SynthAudio.cs` (`AudioStreamGenerator`). Zero external audio files.
- **Typography**: System font stack only.

## Art & Placeholder Status
- **Procedural 3D Dioramas & Modular Creature Rigs**: Rendered locally via `BiopunkDioramaArena.cs`, `ModularCreature3D.cs`, `PlaceholderPartTextures.cs`, and custom `.gdshader` files.
- **Reference Design Pack**: `DesignGenRef/` retained for optional future human artist commission.
- **Overworld Art Tooling (Optional Build-Time)**: `Sunghwan0112/spritecast` (MIT) documented as an optional Windows desktop tool for static overworld sprites & props.
