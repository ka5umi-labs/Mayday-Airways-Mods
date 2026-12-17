# Mayday Airways 模组开发逆向摸底与可行性报告

> 基于本地正式版 `MaydayAirways.exe`（Unity `6000.3` / Mono，`Assembly-CSharp.dll` 共 2,754 个顶层类型）实测分析。

## 一、底层技术栈实测结论

| 项目 | 实测结果 | 对模组开发的意义 |
| --- | --- | --- |
| 引擎与运行时 | Unity `6000.3` + **Mono (`MonoBleedingEdge`)** | 非 IL2CPP，代码未混淆，可直接反编译并用 HarmonyX 稳定 Hook |
| 目标编译框架 | **`net472`**（对应 Unity Mono `mscorlib 4.0.0.0`） | 同时兼容 **BepInEx 5** 与 **MelonLoader 0.7.3** |
| 联机网络层 | **Mirror + FizzySteamworks + Steamworks.NET** | `[SyncVar]`、`[Command]`、`[ClientRpc]`、`Mirror.NetworkTime.time` 边界清晰 |
| 输入系统 | `Unity.InputSystem` + `UnityEngine.InputLegacyModule` | 快捷键与外设映射均具备成熟入口 |
| UI 与多语言 | `Unity.TextMeshPro` + 内置 11 种语言 (`Mayday.Loc`) | 可直接读取 `Mayday.Loc.Lang` 跟随游戏语言，也可接入管理器 `Mayday.Localization.dll` |

---

## 二、8 项计划模组的核心类映射与可行性评估

### 1. 客舱待办与危机看板（Cabin Triage HUD）—— ⭐⭐⭐⭐⭐ 可行性极高（纯客户端）
客机端同步的 `[SyncVar]` 完整度远超预期，核心数据几乎全部可直接只读获取：

- **乘客需求与状态**：`Mayday.Passengers.PassengerDirector.Instance.Passengers`（`IReadOnlyList<Passenger>`）
  - 关键 `[SyncVar]`：`SeatIndex`（`RowNumber`）、`DisplayName`、`Request`（`RequestType` 枚举：Coffee/Tea/Water/Soda/Juice/Snack/Burger/Cheeseburger/Pizza/Noodles/Blanket/AirsickBag/Toy/Toilet/Calm/Beer）、`RequestDeadline`（基于 `Mirror.NetworkTime.time` 的精确截止时间）、`RequestPatience`、`RequestLeft01`、`Mood`、`Panic`、`State`（`PaxState`：Panicking/Hijacking/Drunk/Brat/Raging/Karate/Overboard 等）、`Flags`（`PaxFlags`：Smoking/Crying/Overdue 等）。
- **厨房设备**：`Mayday.Service.GalleySystem.Instance`
  - 关键 `[SyncVar]`：
    - `Oven`（`OvenState`：`phase` [0=Idle, 1=Cook, 2=Hum, 3=Rumble]、`endTime`、`duration`、`jammed`、`blasted`、`door`）
    - `HotWater`（`HotWaterState`：`running`、`since`、`jammed`、`blasted`）
    - `Coffee`（`CoffeeState`：`phase`、`endTime`、`duration`、`jammed`）
    - `FireWarn`（起火预警掩码）、`BrkOven` / `BrkHotWater` / `BrkCoffee` / `BrkOutlet`、`OverloadUntil` / `Overloading`、`CupsLeft`、`CapsuleDoses`。
- **厕所状态**：`Mayday.Service.LavSystem.Instance`
  - 关键 `[SyncVar]`：`IsClogged` (`Clog`)、`FilthStage`、`Dirt` (`Dirt01`)、`BowlMuck`、`LightBroken`、`BulbBurstNow`、`IsOccupied`。
  - **注意**：`clogAge` / `filthAge` / `overflowT` 为非 SyncVar（仅房主侧推进）。房主端可直接读取精确值；**客机端需监测 `Clog` / `FilthStage` 变为激活的时刻，在客户端本地记录起始时间估算已堵塞时长**。
- **客舱起火与脏污**：
  - `Mayday.Systems.FireNode.All`（静态列表，`Intensity`、`SourceTag`、`SprayPoint`）
  - `Mayday.Service.Mess.All`（静态列表，`Kind` [Vomit/Water/Coffee/Soda/Toilet/Oil/Trash/Tea]、`Alive`、`InWorld`、`Hp01`、`spot`）
- **舱门松动与失压**：
  - `Mayday.Systems.DoorSystem`（`AnyLoose`、`LooseSecondsLeft` [SyncVar `looseSecs`]、`LooseUrgent`、`Depressurized`、`CabinTemperature`）
  - `Mayday.Systems.HullSystem`（`AnyBreach`、`CabinPressure`、`PressureLow`、`Ice`）
- **全局阶段过滤**：`Mayday.GameState.Instance`（`Phase`: PreShift/Ground/Flight/GameOver，`AlertActive`、`AlertSecondsLeft`）。

---

### 2. 机身故障 3D 透视高亮（Fault Highlighter / ESP）—— ⭐⭐⭐⭐⭐ 可行性极高（纯客户端）
几乎所有故障系统类都统一暴露了 `ActiveCount`、`FailureIds` 及精确交互坐标：

| 故障系统 | 类名 | 关键同步状态 | 3D 坐标来源 |
| --- | --- | --- | --- |
| 引擎故障/起火/缺油/电池 | `Mayday.Systems.EngineUnit` | `state`, `cowl`, `faults`, `temp`, `fire`, `FireLive`, `OilLow`, `BatteryIn`, `Battery01` | `transform.position`, `SprayPoint`, `BatteryPos` |
| 电气/保险丝/自动驾驶模块 | `Mayday.Systems.ElectricalSystem` | `PanelTripBits`, `PartsOutBits`, `ApModuleNeedsCrew`, `BlazeBurning`, `BulbBurstMask`, `PanelBatteryOk` | 面板及子组件 Transform |
| 舱门松动/卡死 | `Mayday.Systems.DoorSystem` | `AnyLoose`, `LooseSecondsLeft`, `jammed`, `bombed` | 舱门 Transform |
| 油箱盖/漏油 | `Mayday.Systems.FuelSystem` | `leaks`, `caps`, `MainCapOpen`, `MainDry` | `FuelInlet` / 机翼油口 |
| 机身破洞/结冰 | `Mayday.Systems.HullSystem` | `AnyBreach`, `breaches`, `brkHoles`, `wingSplit`, `Ice` | `PanelCenters[]` / 破洞坐标 |
| 起落架卡死/轮损 | `Mayday.Flight.PlaneFlight` | `gearJammed`, `JammedWheel`, `WheelDamage`, `apFault` | 起落架部件位置 |
| 明火与导航屏故障 | `FireNode.All` / `NavScreenFault` / `GalleyFuseBox` | `Intensity` / `Broken` / `LidOpen` | `SprayPoint` / `RepairFocus` |

> **实现建议**：优先采用 `Camera.WorldToScreenPoint` 绘制 2D 图标 + 距离标尺 + 离屏边缘指向箭头，跨版本极稳且零渲染管线冲突。

---

### 3. 机场超市库存对照表（Smart Shopping List）—— ⭐⭐⭐⭐☆ 可行性高（纯客户端）
- **场景验证**：机场超市与飞机处于**同一联机场景**（`ShopCart` 甚至包含 `NearPlane`、`Aboard`、`FloorRamp` 字段），玩家在超市购物时，机舱物品均驻留在内存中可实时统计。
- **核心类**：
  - 区域检测：`Mayday.Airport.ShopRoom.Current` / `ShopBuyZone.Center` / `GameState.Instance.Phase == GamePhase.Ground`
  - 购物车与结账：`Mayday.Airport.ShopCart.All`（`UnpaidUnits`, `HasUnpaid`）、`Mayday.Airport.ShopCheckout.Instance`（`State.total`, `State.CartUnits`）
  - 机舱库存：`Mayday.Item`（`ItemId`, `Count`, `InWorld`, `InSocket`）、`Mayday.Service.DrinkTrolley.Instance.Stock`（`TrolleyStock`: burger/water/soda/beer/food）、`Mayday.Service.FridgeStation.Instance`、`Mayday.Service.ServiceDirector.Instance`。

---

### 4. 中文翻译润色 / 文本热重载补丁 —— ⭐⭐⭐☆☆ 技术极简（建议观察官中迭代节奏）
- 核心类：`Mayday.Loc`（提供 `Lang`, `T(string key)`, `Reload()`, `ForEachText(...)`, `TextsChanged()`）。
- 只需对 `Mayday.Loc.T` 或加载词典阶段做轻量覆盖即可热重载文本，无需自建全量 UI Text Hook。

---

### 5. 人数动态难度平衡（Solo / Duo Rebalance）—— ⭐⭐⭐⭐⭐ 架构原生契合（仅房主）
官方已内置完整的 8 通道难度倍率框架，简直像为本 Mod 预留的接口：
- `Mayday.DifficultyChannel`：`Failures`, `BigEvents`, `Weather`, `Birds`, `Autopilot`, `Passengers`, `Satisfaction`, `Panic`
- `Mayday.DifficultyTuning.Get/Set(DifficultyChannel, level, DifficultyMul)`
- `Mayday.WishBalance.Tune(level, rate, cap, toilet)`
- `Mayday.SatBalance`、`Mayday.RunDifficulty`、`Mayday.Airport.RunDifficultyState`
- 房主端（`NetworkServer.active`）监听房间连接人数动态调整上述通道倍率即可，逻辑干净且不易破坏客机表现。

---

### 6. 客舱防呆 / 安全绳拦截（Tether Safety Guard）—— ⭐⭐⭐⭐⭐ 纯客户端极简实现
- 本地安全绳状态直接由 `Mayday.PlayerNet.Local.Tethered`（`bool` SyncVar）暴露！
- 配合 `Mayday.Systems.TetherRescue.Instance` 与 `Mayday.Systems.DoorSystem`（甚至自带 `CloseVeto` 钩子风格），检测 `!PlayerNet.Local.Tethered` 且靠近开启的机翼出口/外门时弹出醒目 HUD 警示或临时拦截交互键（长按强行跳过），纯客户端即可生效。

---

### 7. 自定义涂装 / 客舱贴图加载器 —— ⭐⭐⭐⭐☆ 可行（需先核查材质 UV）
- 相关类：`Mayday.Systems.PlaneLookNet`、`Mayday.UI.PlanePartPaint`、`Mayday.Service.CowlPanelLivery`、`Mayday.Flight.CockpitPaint`。
- 建议先做纯客户端本地 PNG 替换并随包导出 UV 模板图。

---

### 8. 飞行摇杆 / 手柄深度映射（HOTAS Support）—— ⭐⭐⭐☆☆ 入口清晰（工作量偏大，放后期）
- 核心类：`Mayday.GameInput`、`Mayday.InputDevices`、`Mayday.PadMap`、`Unity.InputSystem`、`Mayday.Flight.PlaneFlight`（`CombineYokes`、`ThrottleLever`）。

---

## 三、双加载器仓库架构规划

- **共享核心代码**：所有业务逻辑放在 `src/Mayday.Common` 及各 Mod 的核心代码目录中（仅依赖 Unity、Mirror、Harmony、游戏 DLL），与加载器解耦。
- **双端薄入口**：每个 Mod 同时提供 `BepInEx`（`BaseUnityPlugin` + `ConfigEntry`）和 `MelonLoader`（`MelonMod` + `MelonPreferences`）两个入口编译目标，一次构建同时产出：
  - `dist/<ModName>-BepInEx5.zip`（丢进 `BepInEx/plugins/`）
  - `dist/<ModName>-MelonLoader.maydaymod`（直接导入 `Mayday-MOD-Manager 2.2.0` 或解压进 `Mods/`）
- **本地双环境无损切换**：通过 `scripts/switch-loader.ps1` 切换启用 `version.dll`（MelonLoader）或 `winhttp.dll`（BepInEx 5），无需卸载现有环境。
