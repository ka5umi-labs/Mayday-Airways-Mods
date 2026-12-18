# AGENTS.md — Mayday Airways Mods Monorepo

> Working instructions and verified technical context for AI agents and contributors developing mods in `ka5umi-labs/Mayday-Airways-Mods`.

---

## 1. Repository Overview & Policy

- **GitHub**: `https://github.com/ka5umi-labs/Mayday-Airways-Mods`
- **Target Distribution**: Nexus Mods (`https://www.nexusmods.com/maydayairways`)
- **License**: **All Rights Reserved (ARR)** — see `LICENSE`. Do **not** replace `LICENSE` with MIT/Apache or describe the repo as "open-source".
- **Compliance Boundary**: Never implement bypasses for `Mayday.UI.DevAccess` / `AllowedSteamIds` (official developer `F8` menu / unlimited miles). Keep all mods legitimate QoL, rebalance, or customization tools.
- **Nexus AI Disclosure**: When preparing Nexus upload metadata/descriptions, remind the author to accurately declare Generative AI usage per Nexus policy.

---

## 2. Verified Game Environment (Mayday Airways 1.0 Steam Release)

- **Default Local `GameDir`**: `F:\SteamLibrary\steamapps\common\Mayday Airways` (override per-machine via gitignored `Directory.Build.user.props`).
- **Engine & Runtime**: Unity **6.3 (`6000.3.26f1`)** + **Mono (`MonoBleedingEdge`)**.
  - Release 1.0 is **Mono** (`MaydayAirways_Data\Managed\Assembly-CSharp.dll`, unobfuscated, 2,754 types). Do not assume IL2CPP (only the old Steam Demo used IL2CPP).
- **Target Framework**: `net472` (`mscorlib 4.0.0.0`), built with locally installed **.NET 10 SDK**.
- **Networking**: **Mirror + FizzySteamworks + Steamworks.NET** (`[SyncVar]`, `Mirror.NetworkTime.time`, `Mirror.NetworkServer.active`).
- **Fast Reflection / Inspection**: `Mono.Cecil.dll` is bundled at `<GameDir>\MelonLoader\net35\Mono.Cecil.dll` and can be loaded directly from PowerShell to inspect `Assembly-CSharp.dll` without installing external decompilers.
- **Full Reverse-Engineering Map**: See `docs/REVERSE_ENGINEERING.md` before writing new mods.

---

## 3. Dual-Loader Architecture & Coding Rules

Every mod in `src/Mayday.<ModName>/` is compiled from **one single codebase** into both:
1. **MelonLoader 0.7.3 / Mayday-MOD-Manager 2.2.0** (`-p:ModLoader=MelonLoader`, defines `MELONLOADER`)
2. **BepInEx 5** (`-p:ModLoader=BepInEx5`, defines `BEPINEX`, references `BepInEx.Core 5.4.21` via `nuget.config`)

### Mandatory Conventions
- **Zero External Dependency DLLs for Players**: Shared code in `src/Mayday.Common/` is compiled directly into each mod via:
  ```xml
  <Compile Include="..\Mayday.Common\**\*.cs" LinkBase="Common" />
  ```
- **Shared Adapters (`src/Mayday.Common/`)**:
  - Logging: `IModLogger` (`BepInExLogAdapter` / `MelonLogAdapter` — do **not** name classes `MelonModLogger`, which collides with `MelonLoader.MelonModLogger`).
  - Config: `IModConfig` (`BepInExModConfig` / `MelonModConfig`). Note: changing default values in code does **not** overwrite existing `UserData\MelonPreferences.cfg` or `BepInEx\config\*.cfg` entries on already-tested machines.
  - Language: `ModLanguage.IsChinese(pref)` reads `Mayday.Loc.Lang` directly (`"Auto"` default, supports `"EN"` / `"ZH"`). Do not add a hard dependency on `Mayday.Localization.dll` so BepInEx 5 builds remain self-contained.
  - Input: `ModInput.WasKeyPressedThisFrame(keyName)` uses `Unity.InputSystem.Keyboard.current` and respects `Mayday.UIState.TextInputFocused`.
  - UI: `UguiHudKit` creates non-blocking `ScreenSpaceOverlay` canvases (`layer = 5`, `raycastTarget = false`) using **`TMPro.TextMeshProUGUI`** and the game's native **`Mayday.UI.UIFonts.Body`** font asset.

### Hard-Won Unity 6.3 / Game API Gotchas
1. **Do NOT use legacy IMGUI for CJK text**: Unity 6.3 removed `Font.CreateDynamicFontFromOSFont`. Always use uGUI + `TextMeshProUGUI` with `Mayday.UI.UIFonts.Body` (full 11-language CJK support).
2. **TMP API**: Use `TextAlignmentOptions.Center` (there is no `MidlineCenter`) and `TextWrappingModes.NoWrap`. Avoid `Mathf.Rad2Deg` if stripped/unavailable; use `57.29578f`.
3. **Gameplay & Phase Gating**:
   - Gate HUDs with `UIState.InGameplay && !UIState.AnyModal`.
   - Pre-flight ground prep (before choosing a route on the tablet) is **`GamePhase.PreShift`**, **not** `GamePhase.Ground`. Ground-visible overlays must allow **both `GamePhase.PreShift` and `GamePhase.Ground`**.
   - On `PreShift` / `Ground`, the vanilla Day + Money card occupies Top-Right (`~124px` tall). Top-Right HUDs should shift downward (`+126px`) whenever `Phase != GamePhase.Flight`.
4. **World Coordinates**: The aircraft stays stationary in scene space; `DoorSystem.DoorPos`, `HullSystem.BreachPos` / `SectionCenter` / `WingSplitSpot`, `PlaneFlight.WheelPos` / `GearLegFixPoint`, `EngineUnit.HubPos` / `FirePos`, and `ElectricalSystem.PanelPos` all share Unity World Space directly.
5. **Static vs. Instance Members** (verified in `Assembly-CSharp.dll`):
   - Static: `GalleySystem.CupsLive`, `GalleySystem.CapsulesLive`, `EngineUnit.OilLive`, `EngineUnit.BatteryLive`, `HullSystem.PanelCenter(int)`, `PlaneFlight.WheelPos(int)`, `ElectricalSystem.PanelPlays`.
   - Engine fire check: use `eng.OnFire` and `eng.FireIntensity` (`fire` is private; `FireLive` only indicates the fire feature is active).
   - Electrical panel ground/flight faults: include `elec.ActiveCount > 0` in addition to `PanelTripBits` / `PartsOutBits`.
   - `LavSystem.clogAge` / `filthAge` are server-side private fields (not SyncVars); read via reflection on Host (`NetworkServer.active`) and fall back to client-side elapsed estimation (`~xxs`) on Clients.

---

## 4. Hotkey Registry (Avoid Collisions!)

### Reserved by Game / Popular Nexus Mods
- `F1`: Built-in Console
- `F2`: Report / `玩家管理` (PlayerAdmin)
- `F3`: Mark
- `F4`: Debug
- `F7`: Built-in `FlightDebugOverlay` / Better Autopilot
- `F8`: Built-in DevMenu / Crew Cheats Menu
- `F9`: Mod Config Menu
- `F10`: Unlock And Prosper
- `F12`: Steam Screenshot

### Assigned to Our Mods
- `Mayday.FaultHighlighter`: **`F5`** (toggle 3D ESP)
- `Mayday.CabinTriageHUD`: **`F6`** (toggle HUD), **`F11`** (fold/unfold)
- New mods should prefer context-aware activation (e.g., auto-show inside supermarket) or non-conflicting keys (`Backslash`, `RightBracket`, `Insert`, `Home`, `PageDown`).

---

## 5. Build, Packaging & Local Testing

### Build & Package
```powershell
# Build all mods for both MelonLoader and BepInEx 5 into dist/
.\scripts\build-all.ps1

# Build a single mod only
.\scripts\build-all.ps1 -Project CabinTriageHUD

# Deploy directly to local game install (ensure MaydayAirways.exe is CLOSED first!)
.\scripts\build-all.ps1 -DeployMelon
.\scripts\build-all.ps1 -DeployBepInEx
```

### Packaging Rules (Critical!)
- **POSIX Forward Slashes Only**: `Mayday-MOD-Manager 2.2.0` strictly rejects Windows backslashes (`\`) in archive paths (`包内路径不符合格式`). `scripts/build-all.ps1` uses `System.IO.Compression` to write `/` separators explicitly. Never revert to `ZipFile.CreateFromDirectory` on PowerShell 5.1.
- **Nexus Upload Extensions**: Nexus Mods only accepts `.zip` / `.rar` / `.7z` (not `.maydaymod`). `build-all.ps1` outputs both `*-MelonLoader.maydaymod` (local) and `*-MelonLoader.zip` (Nexus + Mod Manager compatible) plus `*-BepInEx5.zip`.

### Local Loader Switching (Never Mix Loaders!)
- **Never** leave both `version.dll` (MelonLoader) and `winhttp.dll` (BepInEx 5) enabled simultaneously.
- Switch cleanly via:
  ```powershell
  .\scripts\switch-loader.ps1 -Mode Status
  .\scripts\switch-loader.ps1 -Mode MelonLoader
  .\scripts\switch-loader.ps1 -Mode BepInEx5
  .\scripts\switch-loader.ps1 -Mode Vanilla
  ```
- Logs:
  - MelonLoader: `<GameDir>\MelonLoader\Latest.log`
  - BepInEx 5: `<GameDir>\BepInEx\LogOutput.log`

---

## 6. Git Workflow & Mod Status

- **Branching**: Single `master` branch. All mods are equal peers under `src/Mayday.<ModName>/`. Do not create long-lived per-mod branches.
- **Release Tagging**: Tag each mod independently as `<mod-slug>/v<semver>` (e.g. `cabin-triage-hud/v1.0.0`, `fault-highlighter/v1.0.0`).
- **GitHub Labels**: Pre-created `mod:cabin-triage-hud`, `mod:fault-highlighter`, `loader:bepinex5`, `loader:melonloader`, `new-mod`. Add a matching `mod:<slug>` label and update `.github/ISSUE_TEMPLATE/*.yml` whenever shipping a new mod.

### Current Mod Roster
| # | Project | Status | Notes |
| --- | --- | --- | --- |
| 1 | `src/Mayday.CabinTriageHUD` | **v1.0.0 Released** | Tagged `cabin-triage-hud/v1.0.0`, uploaded to Nexus |
| 2 | `src/Mayday.FaultHighlighter` | **v1.0.0 Built & Merged** | Tagged `fault-highlighter/v1.0.0`, ready for Nexus upload |
| 3 | `src/Mayday.SmartShoppingList` | **Planned (Next)** | Pure client-side: supermarket cart vs. aircraft stock + target deficit |
| 4 | `src/Mayday.TetherSafetyGuard` | **Planned** | Pure client-side: warn/guard before wing exit without `PlayerNet.Local.Tethered` |
| 5 | `src/Mayday.SoloDuoRebalance` | **Planned** | Host-only: dynamic scaling via `DifficultyChannel` / `DifficultyTuning` / `WishBalance` |
| 6 | `src/Mayday.CustomLiveries` | **Planned** | Client-side first: local PNG livery/poster loader + UV template |
| 7 | `src/Mayday.HOTAS` / Localization | **Backlog** | Lower priority |
