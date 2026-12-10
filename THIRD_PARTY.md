# 文件来源

本合集包含多个独立插件。打包、配置示例和文档不改变各上游作品原有的版权与许可；不为这些二进制统一附加新的许可。

| 组件 | 来源 | 备注 |
| --- | --- | --- |
| StatusPanel 0.4.4（基于 0.4.0） | 用户提供的 StatusPanel / TSB 插件包 | 上游原始源码及独立许可未随包提供；本仓库增加本局计时、元素汇总、护甲减伤、升级软限与单面板滚动布局，补丁脚本随仓库提供 |
| StatusPanel.Elements | 本仓库新增组件 | 按事件记录元素伤害及生成汇总文本；源码和模拟测试随仓库提供 |
| MiniMap 0.2.3（基于 0.2.2，`local.minimap`） | 用户提供的 TSB-Mods-plugins-only.zip | 原始源码及独立许可未随包提供；本仓库增加玩家身份区分及拾取物图标；原中文说明见 docs/upstream/TSB-README_CN.txt |
| Mod Menu 1.1.0 | [Zamos / Thunderstore](https://thunderstore.io/c/the-spell-brigade/p/Zamos/Mod_Menu/) | 原 README 随仓库保留 |
| Scroll Counter 1.2.1 | [Zamos / Thunderstore](https://thunderstore.io/c/the-spell-brigade/p/Zamos/Scroll_Counter/) | 原 README 随仓库保留；依赖 Mod Menu |
| BepInEx 6 IL2CPP | [BepInEx](https://github.com/BepInEx/BepInEx) / [BepInExPack IL2CPP](https://thunderstore.io/c/the-spell-brigade/p/BepInEx/BepInExPack_IL2CPP/) | 运行依赖，不包含在本仓库下载包内；许可参见上游 |

旧的 [StrayingFox Minimap](https://thunderstore.io/c/the-spell-brigade/p/StrayingFox/Minimap/) 不在本次合集内。它与本包 MiniMap 是不同插件。

本仓库不包含游戏本体、Unity 运行时、游戏接口缓存、游戏存档、运行日志或 Mod Menu 录制的游戏 HUD。

MiniMap.Markers 为本仓库新增的小地图增强组件，源码与补丁脚本随仓库提供；游戏图标仅在运行时读取，不随包发布。
