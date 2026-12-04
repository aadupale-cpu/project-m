# Liela

An **offline, single-player** 2.5D HD-2D creature-collecting tactical RPG (English + Filipino). Assemble 3v3 squads from swappable modular bio-parts, explore 9 biotech catacomb biomes + a hidden vault, tame wild vessels, summon at earned-currency-only shrines, and play through 12 chapters.

## Guarantees
- **100% Offline**: Zero network requests, accounts, analytics, or external CDNs at runtime.
- **Fair Summoning**: Earned in-game currency only (`Coins`, `Sigils`, `Echo`, `Essence`). Drop rates, pity counters (`10` Epic+ / `60` soft / `80` hard Legendary), and 200-pull history are visible in-game.
- **Deterministic Core**: Pure C# game logic (`godot/Core/`) with seeded PRNG streams saved in every slot.

## Controls
- **Desktop**: `WASD` / `Arrow Keys` to move, `E` / `Space` / `Enter` to interact, mouse/touch for Battle, Camp, Travel, Journal, Summon, and Settings modals.
- **Mobile**: On-screen `>=48dp` Touch D-Pad and `Interact` button.

## Running the Game (Godot 4.7.2 Mono)
```powershell
& "C:\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe" --path godot
```

## Running Tests & Validators (.NET 10 + Python 3)
```bash
dotnet build godot/ProjectMenagerie.csproj -c Debug
dotnet build godot/Tests/MenagerieTests.csproj -c Release -p:UseAppHost=false
dotnet exec godot/Tests/bin/Release/net10.0/MenagerieTests.dll
python3 tools/validate-maps.py
python3 tools/validate-story.py
```

## Save Export & Import
Open **Settings** in the world HUD to toggle volume, large text, colorblind palette, battle speed, or export/import checksummed JSON saves (`user://export_save.json`).
