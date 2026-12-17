# Mayday Airways Mods Monorepo

面向 **Mayday Airways（正式版 Unity 6.3 / Mono）** 的模组开发仓库，采用**单套核心代码 + 双加载器编译架构**，一次构建同时产出：

- **BepInEx 5 版**（`dist/<Mod>-v<Ver>-BepInEx5.zip`，面向 Nexus 主流 BepInEx 玩家）
- **MelonLoader 0.7.3 / Mayday-MOD-Manager 版**（`dist/<Mod>-v<Ver>-MelonLoader.maydaymod`，支持一键导入管理器或直接解压至 `Mods/`）

> 共享代码（`src/Mayday.Common/`）在编译期直接打入各个模组 DLL，**玩家无需安装额外前置核心库**。

## 模组目录与路线图

| 模组 | 定位 | 端要求 | 状态 |
| --- | --- | --- | --- |
| `Mayday.CabinTriageHUD` | 客舱待办与危机看板（乘客需求、烤炉/热水/咖啡、厕所堵塞、明火/舱门/破洞/脏污排序） | 纯客户端 | v1.0.0 已编译 |
| `Mayday.FaultHighlighter` | 机身故障 3D 屏幕投影高亮 + 离屏方向箭头 + 距离标尺 | 纯客户端 | v1.0.0 已编译 |
| `Mayday.TetherSafetyGuard` | 未系安全绳靠近外门/机翼出口警示与防呆拦截 | 纯客户端 | 计划中 |
| `Mayday.SmartShoppingList` | 机场超市库存对照表（机舱现货 vs 购物车 vs 目标差额） | 纯客户端 | 计划中 |
| `Mayday.SoloDuoRebalance` | 按房间实时人数自动缩放 8 通道难度倍率 | 仅房主 | 计划中 |
| `Mayday.CustomLiveries` | 本地 PNG 机身涂装 / 客舱海报热加载器 | 纯客户端（后续扩展双端） | 计划中 |

逆向摸底详情见 [docs/REVERSE_ENGINEERING.md](docs/REVERSE_ENGINEERING.md)。

## 快速构建与本地测试

1. 确保已安装 **.NET 8 SDK** 或 **.NET 10 SDK**。
2. 如游戏目录不是 `F:\SteamLibrary\steamapps\common\Mayday Airways`，可在根目录新建 `Directory.Build.user.props` 覆盖 `GameDir`：
   ```xml
   <Project>
     <PropertyGroup>
       <GameDir>你的游戏安装目录</GameDir>
     </PropertyGroup>
   </Project>
   ```
3. 一键构建双端发布包：
   ```powershell
   .\scripts\build-all.ps1
   ```
   构建并直接部署到本机 `Mayday-MOD-Manager`（MelonLoader）目录测试：
   ```powershell
   .\scripts\build-all.ps1 -DeployMelon
   ```
4. 本机无损切换 MelonLoader / BepInEx 5（无需卸载）：
   ```powershell
   .\scripts\switch-loader.ps1 -Mode Status
   .\scripts\switch-loader.ps1 -Mode MelonLoader
   .\scripts\switch-loader.ps1 -Mode BepInEx5
   ```
