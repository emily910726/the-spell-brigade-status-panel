# 咒语旅团 MOD 合集

《The Spell Brigade / 咒语旅团》的状态面板、小地图和卷轴计数合集，支持键鼠与手柄。

## 下载

**[下载当前插件安装包](downloads/TSB-Mods-plugins-only.zip)**（进入文件页面后点击 Download raw / 下载）。

此安装包只包含插件和配置示例，需要先安装 **BepInEx 6 IL2CPP x64（6.0.788）**。

## 包含内容

| 插件 | 版本 | 功能 |
| --- | --- | --- |
| Status Panel | 0.4.4（基于原版 0.4.0） | 保留原图标和配色的单面板；队伍输出、元素伤害、护甲减伤、升级软限及完整咒语说明；支持滚动 |
| Mini Map | 0.2.3 | 真实地形底图、任务目标、神器、血瓶、队友、Boss 和任务信息 |
| Scroll Counter | 1.2.1 | 地图上尚未拾取的卷轴数量，包含未开启的卷轴宝箱 |
| Mod Menu | 1.1.0 | 在游戏「选项 → Mods」中调整插件设置；Scroll Counter 的依赖 |

**本仓库使用的 Mini Map 0.2.3（基于 0.2.2） 是 `local.minimap` 插件，与 Thunderstore 的 StrayingFox Minimap 1.3.7 是两个不同的模组，版本号不能直接比较。请只启用其中一个。**

## Windows 安装

1. 完全退出游戏。
2. 在 Steam 中右键游戏 → **管理 → 浏览本地文件**，找到 `TheSpellBrigade.exe` 所在目录。
3. 如果没有加载器，先安装 [BepInExPack IL2CPP 6.0.788](https://thunderstore.io/c/the-spell-brigade/p/BepInEx/BepInExPack_IL2CPP/)。加载器的 `winhttp.dll`、`doorstop_config.ini`、`BepInEx` 和 `dotnet` 应位于游戏根目录。不要与 MelonLoader 混用。
4. 下载上方安装包，将其中的 **BepInEx 文件夹**合并到游戏根目录。
5. 从 Steam 正常启动游戏。

最终目录示例：

```text
The Spell Brigade/
├── TheSpellBrigade.exe
├── winhttp.dll
├── doorstop_config.ini
├── dotnet/
└── BepInEx/
    ├── core/
    ├── config/
    │   ├── local.statuspanel.cfg
    │   ├── local.minimap.cfg
    │   └── SpellBrigade.ScrollCounter.cfg
    └── plugins/
        ├── StatusPanel/
        │   ├── StatusPanel.dll
        │   └── StatusPanel.Elements.dll
        ├── Minimap/
        │   ├── MiniMap.dll
        │   └── MiniMap.Markers.dll
        ├── ScrollCounter/ScrollCounter.dll
        └── ModMenu/BrigadeModMenu.dll
```

首次运行 BepInEx 可能需要联网下载 Unity 基础库并生成接口文件，启动时间较长，出现日志窗口属于正常现象。面板和小地图主要在对局内显示。

## 更新已有安装

1. 退出游戏，备份 `BepInEx/plugins` 和 `BepInEx/config`。
2. 将安装包里的 `BepInEx/plugins` 合并到原目录，覆盖同名插件 DLL。
3. **要保留自己的位置、字号等设置，只更新 plugins，不覆盖 config。** 安装包中的 config 是可选示例。
4. 如果装过 StrayingFox Minimap，将 `SpellBrigadeMinimap.dll` 移出 `BepInEx/plugins`，避免与本包的小地图同时显示。Windows 不区分 `Minimap` / `MiniMap` 文件夹大小写，请按 DLL 文件名辨认。
5. 重启游戏。

## 状态面板操作

| 操作 | 键鼠 | 手柄 |
| --- | --- | --- |
| 显示 / 隐藏 | F6 | 同时按下 L3 + R3 |
| 滚动长内容 | 鼠标放在面板上滚动；或 Page Up / Page Down | 按住 Select + 右摇杆上 / 下（拨动，不是按下） |
| 调整字号 | F7 循环切换 | 按住 Select + 十字键左 / 右 |
| 调整位置 | 拖动顶部标题栏 | 按住 Select + 十字键上 / 下，切换屏幕四角 |

面板第一行显示 **本局时间 MM:SS**，使用游戏的本局计时；升级选择等游戏计时暂停时也会停止。超过一小时后分钟继续累计，例如 `60:00`。

### 单面板布局（0.4.4）

- **保留原 UI**：字体、配色、图标、咒语标题和强化说明继续使用原版排版；没有分页，也没有切页快捷键。
- **顶部**：移除「状态面板」标题文字，固定显示本局时间。顶部区域仍可拖动。正文依次显示队伍输出、元素统计、护甲减伤、升级软限、神器、咒语。
- **元素统计**：总伤和全局平均 DPS 合并到标题；每个元素一行显示技能增伤、伤害、占比及该元素的平均 DPS。只显示已装备或产生过伤害的元素。
- **神器**：保留原图标、名称和层数，省略长描述。
- **咒语**：默认显示完整属性、强化及说明，不折叠、不截断；移除多余空行，行间距更紧凑。可选的角色加成、终极升级仍由原配置控制。
- **防溢出**：面板最高占屏幕高度约 78%；正文超出时滚动，计时与底部操作提示固定。面板位置、字号、宽度和透明度仍沿用用户配置。
- **软限**：`暴 / 运 / 闪 / 经验` 分别表示暴击率、幸运、闪避和经验属性；数字为 `当前值/升级提供阈值`。接近或达到阈值时用黄色标注。此处经验为游戏原始经验属性（包含基础值），不是只显示额外加成。
- 软限读取 `CharacterImprovementData.statLimitForOffer`，不使用固定猜测值；它表示升级停止提供的阈值，不是属性硬上限。
- **减伤**：调用当前玩家的 `CalculateDamageAfterArmor` 计算比例，仅代表护甲项，不包含闪避、无敌等效果。
- 手柄 `Select` 在 **Switch Pro 上是「−」键**；滚动需按住该键并上下拨动右摇杆，不是按下摇杆。
- 不新增实际暴击率、暴击伤害占比。原来的 STATS 照常使用。

### 队伍输出（0.4.4）

每位玩家一行显示名字、对敌总伤害、平均 DPS 和队伍伤害占比。自己显示「我」，队友名字沿用游戏中的玩家颜色。

- 房主直接读取游戏服务器统计；普通客户端读取游戏已有的同步快照，并标注 `同步 MM:SS`。
- 同步快照的 DPS 使用该快照被本机收到时的游戏计时计算，不随着未更新的计数持续下降。网络延迟仍会造成少量计时误差。
- 数据未到时显示「等待同步」，不会当作 0。只有全员数据齐全时才计算占比；未齐全时显示 `—`。真实的零伤害会显示 0。
- 只读取游戏统计，不主动请求或发送额外同步消息；游戏的同步频率决定客户端更新速度，部分阶段可能需要等到下一次游戏自然同步。
- 此功能不要求队友安装模组。普通客户端和完整联机场景仍需实际联机验证；不会将本机仅观察到的部分队友伤害冒充完整统计。

### 顶部元素统计（0.4.1）

顶部原有的快捷键提示已移除，拖动标题栏和原快捷键仍然有效。本局时间下面新增：

- **技能增伤**：该元素当前已装备技能的伤害属性相对技能基础伤害的提升。同元素多个技能加成不同时显示范围，例如 `+20%~+50%`；没有对应技能时显示 `—`。这是伤害属性加成，不包含敌人抗性、暴击和命中条件导致的最终伤害变化。
- **元素效果加成（通用）**：游戏的 ElementStrengthMultiplier 相对基础值的提升，是所有元素共用的属性，并非五种独立加成。
- **总伤**：按本机收到的实际对敌伤害事件累加，只记录自己的伤害，排除队友和可破坏物。无元素、双重及混合元素按命中时的元素分别统计；例如火+雷单独一行，不重复计入火和雷。
- **占比**：该元素累计伤害 ÷ 已统计的全部元素伤害；无伤害时显示 0%。混合元素只计算一次。
- **平均 DPS**：汇总标题显示全部元素累计伤害 ÷ 本局已进行秒数；各元素行显示该元素累计伤害 ÷ 同一本局秒数。菜单暂停期间不增加游戏时间，不是最近几秒的瞬时 DPS。

只显示已装备或产生过伤害的元素，自动隐藏空行；额外元素强度为零时也隐藏。隐藏面板仍会记录，开始新对局自动清零；已经统计的旧元素伤害不会因为技能后来灌注而改归其他元素。

更新时请同时复制 **StatusPanel.dll 和 StatusPanel.Elements.dll**，缺少后者会导致面板无法加载。恢复到进行中的存档或游戏未向本机发送的远端伤害事件，无法补录为完整的历史统计。

## 小地图操作

| 操作 | 键鼠 | 手柄 |
| --- | --- | --- |
| 显示 / 隐藏 | F8 | 按住 Select + R3 |
| 调整显示范围 | F9 循环切换 | 按住 Select + L1 / R1，缩小 / 放大范围 |
| 开关地形底图 | F10 | 在「选项 → Mods」中修改 ShowTerrain |
| 调整位置 | 鼠标拖动小地图 | 按住 Select + L3，切换屏幕四角 |

F9 范围依次为 `10 / 15 / 25 / 40 / 70 / 110 / 160`，数字越小看得越近。

小地图显示任务目标、神器、宝箱、磁铁、血瓶、队友、复活点、Boss 和危险标记。超出范围的标记贴在地图边缘；地图下方显示任务信息。

### 玩家和拾取物标记（0.2.3）

- **自己**：地图中心为金色菱形「我」。**队友**：蓝色圆形「友」，按玩家身份区分，靠近自己或其他物品也不会被距离判断误隐藏。倒地复活标记继续使用原来的「救」。
- **血瓶 / 宝箱 / 经验球**：使用游戏自带的血瓶提示、宝箱奖励和经验图标。保留 `UseGameIcons = true`；关闭后使用原有文字标记。
- 经验球只显示当前地图范围内的有效对象；密集区域合并相邻图标，默认最多 160 个，优先附近的经验球，避免铺满地图。可在 `Markers` 中调整 `ExperienceOrbs` 和 `MaxExperienceMarkers`。
- 更新小地图需要同时复制 `MiniMap.dll` 与 `MiniMap.Markers.dll` 到 `BepInEx/plugins/Minimap/`，保留自己的配置文件即可。无需修改原来的显示、缩放或移动快捷键。
- 图标从运行中的游戏资源读取，不把游戏图片打包进仓库。游戏版本改变资源名称时会保留文字标记作为后备。

### 手柄按键名称

- **L3 / R3**：按下左 / 右摇杆，不是拨动摇杆。
- **L1 / R1**：左 / 右肩键；Xbox 上是 LB / RB，Switch Pro 上是 L / R。
- **Select**：Xbox 视图键、PS 分享 / 创建键、Switch Pro 的 **− 键**、Steam Deck 左侧视图键。
- 组合键先按住 Select，再按另一个按键。Switch Pro 在 PC 上使用时，请在 Steam 控制器设置中启用 Steam 输入；自定义映射可能改变对应按键。

## 卷轴计数与模组设置

Scroll Counter 默认自动显示在右下角已收集卷轴图标上方，不需要按键开启。

进入 **选项 → Mods → Scroll Counter**（对局中可从暂停菜单进入）：

- **Show Scroll Counter**：显示 / 隐藏计数。
- **Show Exact Count**：默认开启，显示精确数量；关闭后，在宝箱可能生成的时间窗口内显示数量范围。
- **Hide When None**：没有卷轴时隐藏。
- **Size / Move Left–Right / Move Up–Down**：调整大小和位置。
- **Edit Position & Size**：打开 HUD 布局编辑器。鼠标拖动；手柄用 Y 选择元素、左摇杆 / 十字键移动、LB / RB 缩放、A / B 退出。Switch Pro 经 Steam 输入时，按游戏实际提示操作。

Mod Menu 支持手柄导航，也会为其他 BepInEx 插件的配置生成设置页面。布局编辑器在非对局状态下使用录制的 HUD，需要安装后先进入一次任务并等待约 10 秒。

## 配置文件

配置位于游戏目录 `BepInEx/config/`。手动编辑前退出游戏，修改后重启。

| 文件 | 常用设置 |
| --- | --- |
| `local.statuspanel.cfg` | Width 宽度（本包 400）、FontSize 字号、Opacity 不透明度、Corner 位置、GamepadHotkeys 手柄快捷键 |
| `local.minimap.cfg` | Size 大小、Range 范围、Corner 位置、ObjectiveText 任务文字、ShowTerrain 地形、RefreshSeconds 刷新间隔、Resolution 底图分辨率 |
| `SpellBrigade.ScrollCounter.cfg` | Enabled 开关、ShowExact 精确数量、Size 大小、OffsetX / OffsetUp 位置 |

Corner：`0` 自由位置，`1` 左上，`2` 右上，`3` 右下，`4` 左下。本包示例让状态面板位于左上附近、小地图位于右上，卷轴计数使用插件默认位置；游戏内可以继续调整。

小地图地形底图需要额外渲染场景。如果影响帧率，按 **F10** 关闭底图，或增大 RefreshSeconds、降低 Resolution。

## Steam Deck

将文件安装到 Proton 使用的 Windows 游戏目录，安装方式相同。Steam 游戏属性的启动选项设置为：

```text
WINEDLLOVERRIDES="winhttp=n,b" %command%
```

此方式来自原包说明，未在 Steam Deck 实机验证。原作者标注的测试环境为 Windows、游戏 1.3.2、Unity 6000.0.74f1、BepInEx 6.0.0-be.788；游戏更新后可能需要相应更新插件。

## 卸载与排错

- 只卸载某个功能：退出游戏，将对应插件目录移出 `BepInEx/plugins`。
- 保留 Scroll Counter 时也要保留 Mod Menu。
- 主菜单没有面板 / 地图：先进入对局，并检查显示开关。
- 出现两个小地图：检查并移出旧的 `SpellBrigadeMinimap.dll`。
- 插件没有加载：确认是 BepInEx **6 IL2CPP**，检查 `BepInEx/LogOutput.log`。
- 不要把旧版 StatusPanel 覆盖到本仓库版本上，否则会丢失本局计时补丁。

## 文件来源与补丁

此仓库提供已编译插件、配置示例、计时与面板集成补丁脚本，以及元素统计组件的完整源码和模拟测试；并非所有插件的原始源码仓库。各插件来源、上游链接及版权说明见 [THIRD_PARTY.md](THIRD_PARTY.md)。原包说明保存在 [docs/upstream](docs/upstream)。

`tools/Add-RunTimer.ps1` 可对原版 StatusPanel 0.4.0 应用计时补丁，要求本地已有 BepInEx 的 Mono.Cecil 和游戏生成的 `interop/Runtime.dll`；操作方法见脚本参数。仓库中的 DLL 已打好补丁，普通安装无需运行脚本。

元素组件源码与测试说明见 [src/StatusPanel.Elements](src/StatusPanel.Elements)。`tools/Add-ElementSummary.ps1` 将编译后的组件接入本仓库原有的计时版 0.4.0，生成状态面板 0.4.1。

`tools/Add-CompactPanel.ps1` 将单面板滚动布局接入原 0.4.1 主 DLL，生成 0.4.4。所有版本均需要与更新包内配套的 StatusPanel.Elements.dll 一起更新。

发布内容的 SHA-256 校验值见 [SHA256SUMS.txt](SHA256SUMS.txt)。
