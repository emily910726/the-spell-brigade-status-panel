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

4. 再把 0.4.1 主 DLL 与同一组件应用单面板补丁：

```powershell
./tools/Add-CompactPanel.ps1 -GameDirectory "D:\SteamLibrary\steamapps\common\The Spell Brigade" -InputDll "./StatusPanel-0.4.1.dll" -HelperDll "./src/StatusPanel.Elements/bin/Release/net6.0/StatusPanel.Elements.dll" -OutputDll "./StatusPanel-0.4.4.dll"
```

第三步的输出应命名为 `StatusPanel-0.4.1.dll` 作为此步输入。补丁校验其 SHA-256，只接受仓库 `9b4d62a` 发布的 0.4.1 主文件。最终将 0.4.4 主文件改名为 `StatusPanel.dll`，与配套组件一起安装。

## 单面板布局

`PanelTabs` 是为保持内部接口兼容而保留的类名，实际界面没有标签页。Capture 重排原有 RowData，保留咒语的 TMP 富文本、图标及 IconScale；神器仅取名称和层数所在首行。Fit 为正文建立 RectMask2D 裁切区，沿用原行的字号、自动换行和图标布局，限制面板高度并通过像素偏移滚动。计时与操作提示留在裁切区外。没有把正文转成纯文字重画。

护甲比例调用本地玩家 HealthContainer 的 CalculateDamageAfterArmor；升级阈值来自 StoreItemDataRepository 中 CharacterImprovementData 的 statLimitForOffer。阈值用于升级是否继续提供，不是属性硬上限。

## 统计定义

- 每个伤害事件只进入其 DamageInfo.Element 对应的一格。
- 每帧维护事件订阅、玩家归属和对局生命周期；生成文本与统计事件分开，所以隐藏 HUD 不会暂停统计。
- 新 RunManager 或时间回退会清空统计；普通暂停不会清空。
- 技能增伤由当前 GetSpellValue(Damage) / Stat.BaseValue - 1 计算。相同元素不同技能显示最小到最大范围。
- 元素占比由单类事件伤害除以全部事件伤害计算；总 DPS 和各元素 DPS 分别由对应累计伤害除以游戏计时。
- 元素效果强度读取角色的 ElementStrengthMultiplier，是通用属性，不伪造每元素独立数值。
- 无法补录组件启用前的伤害，联机可见范围取决于游戏向本机发出的 LocalEvents.OnDamageDealt。

## 队伍输出与标题（0.4.4）

TeamSummary 在房主端读取 PlayerGameplayStatsProvider.playerStatsTracker.GetStatsFor 的 EnemyDamageDealt；在客户端读取游戏现有 gameplayStats 同步快照。仅已生成的玩家身份进入队伍列表，不主动调用任何同步 RPC。客户端快照使用接收时的本局秒数计算平均 DPS，并显示同步时间；网络延迟可能引入少量误差。未同步的行显示等待，占比在全员数据齐全后才计算。

TeamOutput 负责名字转义、Unicode 缩短、有效值检查和统计文本；其多玩家、缺失数据、零伤害和异常值情形包含在模拟测试中。TeamSummary 的完整联机客户端路径尚未实测；单人房主已验证与元素总伤和 DPS 一致。

标题 TMP 对象在 Reflow 中隐藏，计时从顶部 8 像素处开始，保留原顶部拖动区域。
