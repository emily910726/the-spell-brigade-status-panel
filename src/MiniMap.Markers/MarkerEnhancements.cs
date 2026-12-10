using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using MiniMap;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MiniMapMarkers
{
    public static class MarkerEnhancements
    {
        static ManualLogSource log;
        static ConfigEntry<bool> showExperience;
        static ConfigEntry<int> maxExperience;
        static readonly Dictionary<int, HashSet<IntPtr>> seen = new Dictionary<int, HashSet<IntPtr>>();
        static GameplayPlayerIdentity local;
        static Sprite healthIcon, chestIcon, experienceIcon, selfBadge, friendBadge;
        static float nextIcons, nextExperience;
        static bool reportedSprites, warned;
        static readonly List<Mark> experienceMarks = new List<Mark>();

        public static void Initialize(ManualLogSource logger, ConfigFile config)
        {
            log = logger;
            showExperience = config.Bind<bool>("Markers", "ExperienceOrbs", true, "显示经验球；密集经验球合并到邻近图标，避免遮住其他标记");
            maxExperience = config.Bind<int>("Markers", "MaxExperienceMarkers", 160, "经验球图标数量上限（16~512），优先显示附近的经验球");
            log.LogInfo("Marker enhancements ready: gold self badge, blue teammates and game pickup icons.");
        }

        public static void BeginRefresh()
        {
            foreach (var set in seen.Values) set.Clear();
            local = Radar._identity;
        }

        public static void Add(Transform target, Kind kind, Sprite icon)
        {
            if (target == null || !target.gameObject.activeInHierarchy) return;
            if (kind == Kind.Player && IsLocal(target)) return;
            HashSet<IntPtr> set;
            if (!seen.TryGetValue((int)kind, out set)) { set = new HashSet<IntPtr>(); seen[(int)kind] = set; }
            if (!set.Add(target.Pointer)) return;
            Radar.Marks.Add(new Mark { T = target, Kind = kind, Icon = icon, Seen = target.position });
        }

        static bool IsLocal(Transform target)
        {
            if (local == null) return false;
            var player = local.currentGameplayPlayer;
            if (player != null && (target == player.transform || target.IsChildOf(player.transform))) return true;
            // Gameplay objects can be server-owned; use the actual local avatar hierarchy here.
            return target == local.transform;
        }

        public static bool UseIcon(bool enabled, Mark mark)
        { return enabled && mark != null && mark.Kind != Kind.Player && mark.Icon != null; }

        public static void Style(Kind kind, ref Color color, ref string label, ref float size)
        {
            if (kind == Kind.Experience) { color = new Color(0.35f, 0.95f, 0.75f); label = "经"; size = 10; }
            else if (kind == Kind.Player) { color = new Color(0.22f, 0.65f, 1f); label = "友"; size = 18; }
            else if (kind == Kind.Chest || kind == Kind.Health) size = 22;
        }

        public static void Enhance()
        {
            try
            {
                // Pointer targets can include the owner and can omit nearby allies. Rebuild from identities.
                Radar.Marks.RemoveAll(m => m.Kind == Kind.Player);
                HashSet<IntPtr> playerTargets;
                if (seen.TryGetValue((int)Kind.Player, out playerTargets)) playerTargets.Clear();
                if (Plugin.ShowPlayers.Value)
                {
                    var players = UnityEngine.Object.FindObjectsOfType<GameplayPlayerIdentity>();
                    foreach (var identity in players)
                    {
                        if (identity == null || !identity.IsSpawned || identity.IsOwner) continue;
                        if (local != null && identity.OwnerClientId == local.OwnerClientId) continue;
                        var player = identity.currentGameplayPlayer;
                        if (player != null && player.gameObject.activeInHierarchy) Add(player.transform, Kind.Player, null);
                    }
                }
                RefreshIcons();
                foreach (var mark in Radar.Marks)
                {
                    if (mark.Kind == Kind.Health) mark.Icon = healthIcon != null ? healthIcon : mark.Icon;
                    else if (mark.Kind == Kind.Chest) mark.Icon = chestIcon != null ? chestIcon : mark.Icon;
                }
                if (showExperience != null && showExperience.Value) AddExperience();
            }
            catch (Exception ex) { Warn(ex); }
        }

        static void AddExperience()
        {
            Vector3 center;
            if (!Radar.TryGetPlayer(out center)) return;
            float range = Math.Max(5, Plugin.Range.Value);
            if (Time.unscaledTime >= nextExperience)
            {
                nextExperience = Time.unscaledTime + 0.5f;
                experienceMarks.Clear();
                var orbs = ExperienceOrb.AllOrbs;
                if (orbs == null) return;
                var nearby = new List<ExperienceOrb>();
                for (int i = 0; i < orbs.Count; ++i)
                {
                    var orb = orbs[i];
                    if (orb == null || !orb.gameObject.activeInHierarchy || orb.NumberOfExperience <= 0) continue;
                    Vector3 d = orb.transform.position - center;
                    if (d.x * d.x + d.z * d.z <= range * range) nearby.Add(orb);
                }
                nearby.Sort((a, b) => (a.transform.position - center).sqrMagnitude.CompareTo((b.transform.position - center).sqrMagnitude));
                float cell = Math.Max(0.8f, range * 20 / Math.Max(100, Plugin.Size.Value));
                var cells = new HashSet<long>();
                int limit = Math.Max(16, Math.Min(512, maxExperience.Value));
                foreach (var orb in nearby)
                {
                    Vector3 pos = orb.transform.position;
                    int x = (int)Math.Floor(pos.x / cell), z = (int)Math.Floor(pos.z / cell);
                    long key = ((long)x << 32) | (uint)z;
                    if (!cells.Add(key)) continue;
                    if (experienceIcon == null)
                    {
                        var spriteRenderer = orb.GetComponentInChildren<SpriteRenderer>();
                        if (spriteRenderer != null) experienceIcon = spriteRenderer.sprite;
                    }
                    experienceMarks.Add(new Mark { T = orb.transform, Kind = Kind.Experience, Icon = experienceIcon, Seen = pos });
                    if (experienceMarks.Count >= limit) break;
                }
            }
            foreach (var mark in experienceMarks)
                if (mark.T != null && mark.T.gameObject.activeInHierarchy) { mark.Icon = experienceIcon; Radar.Marks.Add(mark); }
        }

        static Sprite PointerIcon(GameObject prefab)
        {
            if (prefab == null) return null;
            var pointer = prefab.GetComponent<ScreenPointer>();
            if (pointer != null && pointer.iconImages != null)
                for (int i = 0; i < pointer.iconImages.Count; ++i)
                { var image = pointer.iconImages[i]; if (image != null && image.sprite != null) return image.sprite; }
            return null;
        }

        static void RefreshIcons()
        {
            if (Time.unscaledTime < nextIcons || (healthIcon != null && chestIcon != null && experienceIcon != null)) return;
            nextIcons = Time.unscaledTime + 4;
            var manager = Radar._pointers;
            if (manager != null && healthIcon == null) healthIcon = PointerIcon(manager.healthPotionScreenPointerPrefab);
            var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
            foreach (var sprite in sprites)
            {
                if (sprite == null) continue;
                string name = sprite.name.ToLowerInvariant().Replace("_", "").Replace("-", "").Replace(" ", "");
                // Exact game asset names verified in the running game; no spell or upgrade icons.
                if (name == "uipinghealthpickup" && healthIcon == null) healthIcon = sprite;
                else if (name == "uirewardartifactchest") chestIcon = sprite;
                else if (name == "uistaticonxpgain") experienceIcon = sprite;
            }
            if (!reportedSprites || (healthIcon != null && chestIcon != null && experienceIcon != null))
                if (log != null) log.LogInfo("Pickup icons: health=" + Name(healthIcon) + ", chest=" + Name(chestIcon) + ", experience=" + Name(experienceIcon));
            reportedSprites = true;
        }

        static string Name(Sprite sprite) { return sprite == null ? "pending" : sprite.name; }

        static Sprite Badge(bool diamond)
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = diamond ? "MiniMapSelfDiamond" : "MiniMapAllyCircle";
            var pixels = new Color[size * size];
            for (int y = 0; y < size; ++y) for (int x = 0; x < size; ++x)
            {
                float dx = Math.Abs(x - 15.5f), dy = Math.Abs(y - 15.5f);
                bool inside = diamond ? dx + dy <= 15 : dx * dx + dy * dy <= 225;
                bool border = diamond ? dx + dy > 12 : dx * dx + dy * dy > 169;
                pixels[y * size + x] = !inside ? Color.clear : border ? new Color(0.04f, 0.05f, 0.08f, 1) : Color.white;
            }
            texture.SetPixels(pixels); texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        }

        public static void DrawSelf(Image image, TMP_Text label, RectTransform rect, float scale)
        {
            try
            {
                if (selfBadge == null) selfBadge = Badge(true);
                image.sprite = selfBadge; image.color = new Color(1, 0.84f, 0.24f, 1);
                image.preserveAspect = true;
                rect.sizeDelta = new Vector2(23 * scale, 23 * scale);
                label.gameObject.SetActive(true); label.text = "我"; label.fontSize = Math.Max(9, 12 * scale);
                label.color = new Color(0.06f, 0.07f, 0.09f, 1);
            }
            catch (Exception ex) { Warn(ex); }
        }

        public static void DrawFriend(Image image, Kind kind)
        {
            if (kind != Kind.Player) return;
            try
            {
                if (friendBadge == null) friendBadge = Badge(false);
                image.sprite = friendBadge;
            }
            catch (Exception ex) { Warn(ex); }
        }

        static void Warn(Exception ex)
        { if (!warned) { warned = true; if (log != null) log.LogWarning("Marker enhancements: " + ex); } }
    }
}
