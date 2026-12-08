# 元素统计组件

StatusPanel.Elements.dll 面向 .NET 6 / BepInEx 6 IL2CPP，读取游戏运行时数据并订阅本地伤害事件，不修改游戏数值。

## 构建

安装 .NET SDK（例如 8），先用 BepInEx 启动游戏一次，生成 `BepInEx/interop`。在仓库根目录运行：

```powershell
dotnet build src/StatusPanel.Elements/StatusPanel.Elements.csproj -c Release -p:GameDirectory="D:\SteamLibrary\steamapps\common\The Spell Brigade"
```

仅构建此组件不需要其他插件的源码，也不将游戏接口程序集随构建输出复制或发布。

## 测试

```powershell
dotnet run --project tests/StatusPanel.Elements/StatusPanel.Elements.Tests.csproj -c Release
```

测试使用模拟游戏 API，覆盖：元素归类、混合元素去重、无效输入、DPS、加成范围、玩家归属、友伤过滤、事件重绑、隐藏后统计和对局重置。模拟测试不能替代实际 IL2CPP 游戏中的验证。

## 接入状态面板

1. 使用 `tools/Add-RunTimer.ps1` 对原版 StatusPanel 0.4.0 应用计时补丁；也可以从仓库 `223e569` 提取之前发布的计时版 DLL。
2. 编译本目录组件。
3. 用 PowerShell 执行：

```powershell
./tools/Add-ElementSummary.ps1 -GameDirectory "D:\SteamLibrary\steamapps\common\The Spell Brigade" -InputDll "./StatusPanel-timer.dll" -HelperDll "./src/StatusPanel.Elements/bin/Release/net6.0/StatusPanel.Elements.dll" -OutputDll "./StatusPanel.dll"
```

`-InputDll` 校验只接受指定的计时版，避免重复注入。输出 DLL 与 StatusPanel.Elements.dll 必须一起放到 `BepInEx/plugins/StatusPanel/`。

## 统计定义

- 每个伤害事件只进入其 DamageInfo.Element 对应的一格。
- 每帧维护事件订阅、玩家归属和对局生命周期；生成文本与统计事件分开，所以隐藏 HUD 不会暂停统计。
- 新 RunManager 或时间回退会清空统计；普通暂停不会清空。
- 技能增伤由当前 GetSpellValue(Damage) / Stat.BaseValue - 1 计算。相同元素不同技能显示最小到最大范围。
- 元素效果强度读取角色的 ElementStrengthMultiplier，是通用属性，不伪造每元素独立数值。
- 无法补录组件启用前的伤害，联机可见范围取决于游戏向本机发出的 LocalEvents.OnDamageDealt。
