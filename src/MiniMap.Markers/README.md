# 小地图玩家与拾取物标记

MiniMap.Markers.dll 为用户提供的 local.minimap 0.2.2 增加玩家身份区分及游戏拾取物图标。更新后主插件版本为 0.2.3，需要两个 DLL 一起安装。

## 构建与接入

依赖 .NET 6 目标框架（可使用 .NET 8 SDK）、BepInEx 6 IL2CPP，以及游戏生成的 interop 程序集。原版 MiniMap.dll 可从本仓库提交 `9952393` 获取，SHA-256 为 `e4ec706400d063510e7a382ee042c9ef30c3e8fc04b4a5f106a74146e4975aec`。

```powershell
./tools/Prepare-MiniMapReference.ps1 -GameDirectory "D:\SteamLibrary\steamapps\common\The Spell Brigade" -InputDll "./MiniMap-0.2.2.dll" -OutputDll "./MiniMap-reference.dll" -ForCompilation
dotnet build src/MiniMap.Markers/MiniMap.Markers.csproj -c Release -p:GameDirectory="D:\SteamLibrary\steamapps\common\The Spell Brigade" -p:MiniMapReference="$PWD/MiniMap-reference.dll"
./tools/Add-MiniMapMarkers.ps1 -GameDirectory "D:\SteamLibrary\steamapps\common\The Spell Brigade" -InputDll "./MiniMap-0.2.2.dll" -HelperDll "./src/MiniMap.Markers/bin/Release/net6.0/MiniMap.Markers.dll" -OutputDll "./MiniMap.dll"
```

编译用 reference DLL 只用于构建，不能安装到游戏；它将原插件使用的 CoreLib 引用规范到 .NET 6 参考程序集。最终补丁保留原插件的运行时依赖。

## 行为

- 自己使用金色菱形和「我」字，队友使用蓝色圆形和「友」字；不依赖颜色单独区分。
- 通过 GameplayPlayerIdentity.IsOwner、OwnerClientId 和本地 avatar 层级排除自己；游戏实体可能由服务器拥有，所以不使用实体 NetworkObject.OwnerClientId 判定远端玩家身份。
- 队友由当前已生成的玩家身份重新生成，补齐屏幕指针未包含的近处队友。移除原 Draw 的近距离排除条件。
- 标记按种类及 Transform 指针去重，不再按世界坐标距离去重，避免贴近的队友或物品互相覆盖。
- 血瓶、宝箱和经验分别读取 `ui_ping_healthpickup`、`ui_reward_artifact_chest`、`ui_stat_icon_xpgain`；血瓶也支持从 ScreenPointerManager 原生 prefab 的 iconImages 取得。
- 每 0.5 秒读取 ExperienceOrb.AllOrbs，筛选范围内、激活且有经验值的对象。优先近处对象，在世界空间网格合并密集标记，默认最多 160 个。此数量是图标预算，不表示实际经验球数量。
- UseGameIcons 关闭或游戏资源缺失时使用文字后备。拾取物图像从游戏运行时读取，不提取或分发游戏图片。
- 原地形相机、快捷键、面板位置和目标信息沿用原插件。

Windows 单人对局可检查自己与拾取物显示；完整联机队友场景仍需两位实际玩家验证。补丁结构检查覆盖新增钩子、禁用目标文字时的返回分支及原始 DLL 哈希限制。

可执行 `tools/Test-MiniMapPatch.ps1 -GameDirectory <游戏目录> -PluginDll <打补丁后的MiniMap.dll>` 检查钩子与返回分支，以及重建队友时是否重置去重记录。
