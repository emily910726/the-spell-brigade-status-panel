咒语旅团（The Spell Brigade）状态面板 + 小地图 合集
  状态面板 StatusPanel v0.4.0
  小地图   MiniMap     v0.2.2
====================================================

这是什么
--------
两个互相独立的游戏内悬浮界面，可以一起用，也可以只留一个：

【状态面板】局内实时显示：
  - 每个技能：图标、名称、等级、元素、DPS、总伤害、各项属性
  - 本局选择带来的属性加成（绿色 +xx），包括"所有技能暴击伤害"这类全局升级
  - 已选的技能增强（变体）及其效果描述
  - 已获得的神器：图标、名称、层数、效果描述

【小地图】以自己为中心的俯视小地图：
  - 底图是周围的真实地形（俯视拍摄，默认每 0.5 秒刷新一次）
  - 标记：任务目标及其部件（任）、神器（神）、神器宝箱（箱）、磁铁（磁）、
    血瓶（血）、队友（友）、复活点（救）、Boss（王）、危险（!）
  - 超出范围的标记会贴在地图边缘，指示方向
  - 地图下方显示当前任务名称、剩余时间、进度、已完成任务数
  - 地图上方 = 游戏镜头的前方

两个界面都只读取数据并显示，不修改任何游戏数值。
Windows 和 Steam Deck 用的是同一个包，键盘鼠标和手柄都能操作。
两者都只在局内出现，主菜单里不显示；屏幕高度低于 1080 时自动按比例缩小。


操作
----
状态面板
  键盘鼠标：
    F6              显示 / 隐藏面板
    F7              切换字号
    拖动顶部标题栏   移动面板（位置自动保存）
  手柄：
    L3 + R3 同时按下            显示 / 隐藏面板
    按住 Select + 十字键 左/右   字号 减小 / 增大
    按住 Select + 十字键 上/下   面板在屏幕四个角之间切换

小地图
  键盘鼠标：
    F8              显示 / 隐藏小地图
    F9              切换范围：10 / 15 / 25 / 40 / 70 / 110 / 160（数字越小越近）
    F10             开 / 关地形底图（关掉后只剩标记，最省性能）
    鼠标拖动小地图   移动位置（自动保存）
  手柄：
    按住 Select + R3        显示 / 隐藏小地图
    按住 Select + L1 / R1   范围 缩小 / 放大
    按住 Select + L3        小地图在屏幕四个角之间切换

（Select 即 Xbox 的"视图"键、PS 的"创建/分享"键、Steam Deck 左上的小键）


Windows 安装（完整包 TSB-Mods-full.zip）
---------------------------------------
1. 完全退出游戏。
2. 在 Steam 里右键游戏 → 管理 → 浏览本地文件，打开游戏目录
   （里面能看到 TheSpellBrigade.exe）。
3. 把压缩包里的所有内容解压到这个目录，和 TheSpellBrigade.exe 放在同一层。
   解压后目录里应该多出：winhttp.dll、doorstop_config.ini、BepInEx 文件夹、dotnet 文件夹。
4. 从 Steam 正常启动游戏。

第一次启动要多等几分钟：加载器会联网下载 Unity 基础库并生成接口文件，
期间会多出一个黑色的日志窗口，属于正常现象。之后启动就是正常速度。


Steam Deck 安装（同一个完整包）
------------------------------
游戏在 Deck 上是通过 Proton 运行的 Windows 版，所以用的文件和 Windows 完全一样，
只多一步启动选项设置。

1. 切到桌面模式（Steam 键 → 电源 → 切换到桌面）。
2. 把 TSB-Mods-full.zip 传到 Deck 上（U 盘、网盘、局域网共享都行）。
3. 打开游戏目录，默认在：
     ~/.local/share/Steam/steamapps/common/The Spell Brigade/
   装在 SD 卡上的话在：
     /run/media/mmcblk0p1/steamapps/common/The Spell Brigade/
   也可以在 Steam 里：游戏 → 齿轮 → 管理 → 浏览本地文件。
4. 用 Dolphin 文件管理器把压缩包里的所有内容解压到这个目录，
   和 TheSpellBrigade.exe 放在同一层。
5. 在 Steam 里：游戏 → 齿轮 → 属性 → 通用 → 启动选项，填入下面这一整行：

     WINEDLLOVERRIDES="winhttp=n,b" %command%

   这一步必须做。不设置的话 Proton 不会加载 winhttp.dll，模组不生效。
6. 回到游戏模式，启动游戏。第一次启动要等几分钟并且需要联网。

提示：
- 如果启动后没有任何变化，先检查第 5 步的启动选项有没有拼错（引号是英文半角）。
- Steam Deck 上的安装步骤是按 BepInEx 在 Proton 下的通用做法写的，作者手头没有 Deck，未做实机测试。
- 小地图的地形底图要多渲染一遍场景，Deck 上如果掉帧，按 F10 关掉底图，
  或者把配置里的 RefreshSeconds 调大、Resolution 调小。


已经装过 BepInEx 的人（仅插件包 TSB-Mods-plugins-only.zip）
---------------------------------------------------------
适合已经装好 BepInEx 6 IL2CPP 的人（包括之前装过旧版状态面板的人）：
把压缩包里的 StatusPanel 和 MiniMap 两个文件夹放进  游戏目录/BepInEx/plugins/  即可，
有同名文件就覆盖。只想要其中一个就只放那一个文件夹。


配置文件
--------
第一次运行后生成，在  游戏目录/BepInEx/config/  下。

local.statuspanel.cfg（状态面板）
  FontSize / Width / Opacity   字号、面板宽度、背景不透明度
  AutoScale        = true      小屏自动缩小
  Corner           = 0         0 自由位置，1 左上，2 右上，3 右下，4 左下
  GamepadHotkeys   = true      手柄快捷键开关（和游戏按键冲突时可以关掉）
  AttributeBonuses = false     显示角色属性加成（自带 + 本局选择）
  FinalUpgrades    = false     显示已拥有的终极升级

local.minimap.cfg（小地图）
  [Display]
  Visible        = true    是否显示
  Corner         = 2       0 自由位置（鼠标拖动），1 左上，2 右上，3 右下，4 左下
  Size           = 260     小地图边长（像素）
  Range          = 70      地图半径对应的游戏内距离，可以填任意数值，最小 5
  Opacity        = 0.55    背景不透明度
  AutoScale      = true    小屏自动缩小
  UseGameIcons   = true    任务目标 / Boss 优先用游戏自带图标
  ObjectiveText  = true    地图下方显示当前任务信息
  [General]
  GamepadHotkeys = true    手柄快捷键开关
  [Markers]
  Objectives / Artifacts / HealthPotions / Magnets / Players / Boss   各类标记的开关
  [Terrain]
  ShowTerrain    = true    地形底图开关
  RefreshSeconds = 0.5     底图重拍间隔，越大越省性能
  Resolution     = 384     底图分辨率 128~1024
  CameraHeight   = 0       俯视相机高度，0 = 自动；底图整片被雾色盖住时可以调小试试


卸载
----
删除游戏目录里的：winhttp.dll、doorstop_config.ini、.doorstop_version、changelog.txt，
以及 BepInEx 和 dotnet 两个文件夹。游戏本体文件没有被改动，删除后即恢复原样。
Steam Deck 上记得把启动选项也清空。
只想去掉其中一个，删对应的文件夹即可：
  BepInEx/plugins/StatusPanel   或   BepInEx/plugins/MiniMap


注意事项
--------
- 制作与测试环境：Windows，游戏版本 1.3.2，Unity 6000.0.74f1，BepInEx 6.0.0-be.788（IL2CPP）。
- 游戏更新后内部结构可能变化，某一栏或某类标记可能不显示或整个失效，需要等插件更新。
- 小地图的任务目标标记依赖游戏自己的屏幕指示器，没有指示器的任务类型可能不显示。
- 这是第三方模组，不是官方功能。是否在联机中使用请自行判断。
- 不要和 MelonLoader 同时安装，两个加载器会冲突。
- 完整包里附带的 BepInEx 来自 Thunderstore 的 BepInExPack_IL2CPP 6.0.788，
  版权归 BepInEx 项目所有（LGPL-2.1），项目地址 https://github.com/BepInEx/BepInEx
