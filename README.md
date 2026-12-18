# Mayday Airways Mods (`ka5umi-labs`)

Client-side & co-op Quality-of-Life mod collection for **Mayday Airways** (Unity 6.3 / Mono), built with a **single-codebase dual-loader architecture** that compiles every mod for both **BepInEx 5** and **MelonLoader 0.7.3 (`Mayday-MOD-Manager`)** simultaneously.

面向 **Mayday Airways（正式版 Unity 6.3 / Mono）** 的模组开发仓库，采用**一套核心源码 + 双加载器编译架构**，一次构建同时产出 **BepInEx 5 (`.zip`)** 与 **MelonLoader / Mayday-MOD-Manager (`.maydaymod` & `.zip`)** 安装包。

> Shared helpers (`src/Mayday.Common/`) are compiled directly into each mod assembly — **zero extra dependency DLLs for players**.

---

## Mods & Roadmap / 模组清单与路线图

| Mod | Description / 说明 | Scope / 端要求 | Hotkeys / 默认热键 | Status |
| --- | --- | --- | --- | --- |
| [`Mayday.CabinTriageHUD`](src/Mayday.CabinTriageHUD) | Collapsible real-time cabin triage & crisis HUD (fires, loose doors, breaches, galley timers, toilet clogs, passenger requests, messes) / 客舱待办与危机看板 | Client-side / 纯客户端 | `F6` 显隐, `F11` 折叠 | **v1.0.0** |
| [`Mayday.FaultHighlighter`](src/Mayday.FaultHighlighter) | Through-wall 3D fault markers, live distance readouts, and off-screen directional arrows / 机身故障 3D 透视高亮 | Client-side / 纯客户端 | `F5` 开关 | **v1.0.0** |
| `Mayday.TetherSafetyGuard` | Warning / safety guard when stepping onto wings without a tether / 未挂安全绳警示与防呆 | Client-side / 纯客户端 | — | Planned |
| `Mayday.SmartShoppingList` | Supermarket stock vs. aircraft inventory & target deficit overlay / 机场超市库存对照表 | Client-side / 纯客户端 | — | Planned |
| `Mayday.SoloDuoRebalance` | Dynamic 8-channel difficulty scaling based on lobby player count / 人数动态难度平衡 | Host-only / 仅房主 | — | Planned |
| `Mayday.CustomLiveries` | Local PNG aircraft livery & cabin poster loader / 自定义涂装与海报加载器 | Client-side / 纯客户端 | — | Planned |

See [docs/REVERSE_ENGINEERING.md](docs/REVERSE_ENGINEERING.md) for game architecture & Mirror `[SyncVar]` notes.

---

## Building from Source / 从源码构建

### Prerequisites
- **.NET 8 SDK** or **.NET 10 SDK**
- Steam release copy of **Mayday Airways** (Mono build)

### Configure Local Game Path (Optional)
If your game is not installed at `F:\SteamLibrary\steamapps\common\Mayday Airways`, create a gitignored `Directory.Build.user.props` in the repository root:

```xml
<Project>
  <PropertyGroup>
    <GameDir>C:\Path\To\Mayday Airways</GameDir>
  </PropertyGroup>
</Project>
```

### Build & Package Both Loaders
```powershell
# Build & package all mods into dist/ (BepInEx5 .zip + MelonLoader .zip & .maydaymod)
.\scripts\build-all.ps1

# Build a single mod only
.\scripts\build-all.ps1 -Project CabinTriageHUD

# Build and deploy directly into local game folder for testing
.\scripts\build-all.ps1 -DeployMelon
.\scripts\build-all.ps1 -DeployBepInEx
```

### Switch Local Loader Without Uninstalling
```powershell
.\scripts\switch-loader.ps1 -Mode Status
.\scripts\switch-loader.ps1 -Mode MelonLoader
.\scripts\switch-loader.ps1 -Mode BepInEx5
```

---

## Feedback & Bug Reports / 反馈与报 Bug
Please open an issue using the structured templates under the **[Issues](../../issues)** tab and attach relevant logs (`BepInEx/LogOutput.log` or `MelonLoader/Latest.log`).

## License
All Rights Reserved — see [LICENSE](LICENSE).
