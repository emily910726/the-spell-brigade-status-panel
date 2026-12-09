using System;
using System.Text;
using BepInEx.Logging;

namespace StatusPanelElements
{
    public static class ElementSummary
    {
        static readonly ElementTotals totals = new ElementTotals();
        static readonly object gate = new object();
        static readonly string[] names = { "无元素", "火", "双火", "雷", "双雷", "火+雷", "酸", "双酸", "酸+火", "酸+雷", "冰", "双冰", "火+冰", "酸+冰", "冰+雷", "暗", "双暗", "暗+火", "暗+雷", "酸+暗", "暗+冰" };
        static readonly int[] order = { 1, 10, 3, 6, 15, 0, 2, 4, 7, 11, 16, 5, 8, 9, 12, 13, 14, 17, 18, 19, 20 };
        static ManualLogSource logger;
        static GameplayPlayerIdentity player;
        static IntPtr runPointer;
        static float lastSeconds;
        static float elapsed;
        static bool warned;
        static GameEvent<DamageDealtEventArgs> damageEvent;
        static Il2CppSystem.Action<DamageDealtEventArgs> damageHandler;

        public static void Initialize(ManualLogSource log)
        {
            logger = log;
            PanelTabs.Initialize(log);
            logger.LogInfo("Element summary ready: per-hit element totals, run-average DPS and spell damage bonuses.");
        }

        public static void Tick(GameplayPlayerIdentity identity)
        {
            try
            {
                PanelTabs.HandleInput();
                // Rebind if the game's static event is replaced between sessions.
                GameEvent<DamageDealtEventArgs> current = LocalEvents.OnDamageDealt;
                if (current != null && (damageEvent == null || current.Pointer != damageEvent.Pointer))
                {
                    if (damageEvent != null && damageHandler != null) damageEvent.Unsubscribe(damageHandler);
                    if (damageHandler == null) damageHandler = (Il2CppSystem.Action<DamageDealtEventArgs>)(Action<DamageDealtEventArgs>)OnDamage;
                    current.Subscribe(damageHandler);
                    damageEvent = current;
                    if (logger != null) logger.LogInfo("Element damage listener attached.");
                }
                RunManager run = RunManager.Instance;
                lock (gate)
                {
                    if (identity == null || run == null)
                    {
                        if (runPointer != IntPtr.Zero) totals.Reset();
                        runPointer = IntPtr.Zero; player = null; elapsed = 0; lastSeconds = 0;
                        return;
                    }
                    float seconds = run.GetCurrentRunTimeInSeconds();
                    if (float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
                    if (runPointer != run.Pointer || seconds + 0.5f < lastSeconds) totals.Reset();
                    runPointer = run.Pointer; player = identity;
                    lastSeconds = seconds; elapsed = Math.Max(0, seconds);
                }
            }
            catch (Exception ex) { Warn(ex); }
        }

        static bool IsEnemyOrDummy(SpellTargetType type)
        {
            switch (type)
            {
                case SpellTargetType.ArtifactChest: case SpellTargetType.BreakableProp: case SpellTargetType.CursedArtifact:
                case SpellTargetType.Reginald: case SpellTargetType.MoonMage: case SpellTargetType.SunMage:
                case SpellTargetType.KeyMage: case SpellTargetType.Ludwig: case SpellTargetType.Campanelli:
                case SpellTargetType.Hatty: case SpellTargetType.WizardKing: case SpellTargetType.StarMage:
                case SpellTargetType.Smithy: case SpellTargetType.BirdMage: case SpellTargetType.PlantMage:
                case SpellTargetType.FluteMage: case SpellTargetType.VampireMage: case SpellTargetType.TestCharacter:
                case SpellTargetType.BellMage: case SpellTargetType.IllusionMage: case SpellTargetType.PotatoMage:
                    return false;
                default: return true;
            }
        }

        static void OnDamage(DamageDealtEventArgs args)
        {
            try
            {
                if (args == null || !IsEnemyOrDummy(args.SpellTargetType)) return;
                PlayerDamageInfo info = args.PlayerDamageInfo;
                if (info == null) return;
                lock (gate)
                {
                    if (player == null || info.OwnerClientId != player.OwnerClientId) return;
                    totals.Add((int)info.Element, args.DamageDealt);
                }
            }
            catch (Exception ex) { Warn(ex); }
        }

        public static string Build(PlayerStats stats)
        {
            try
            {
                double[] minimum = new double[21], maximum = new double[21];
                bool[] equipped = new bool[21], bonusKnown = new bool[21];
                double elementBonus = double.NaN;
                if (stats != null)
                {
                    var character = stats.GetPlayerStats();
                    if (character != null)
                    {
                        for (int i = 0; i < character.Count; ++i)
                        {
                            Stat stat = character[i];
                            if (stat != null && stat.StatType == StatType.ElementStrengthMultiplier)
                                elementBonus = ElementTotals.Bonus(stat.GetValue(), stat.BaseValue);
                        }
                    }
                    var spells = stats.GetEquippedSpells();
                    var attributes = stats.attributeForSpells;
                    if (spells != null && attributes != null)
                    {
                        for (int i = 0; i < spells.Count; ++i)
                        {
                            SpellType spell = spells[i];
                            int element = (int)stats.GetElement(spell);
                            if (element < 0 || element >= 21) continue;
                            equipped[element] = true;
                            if (!attributes.ContainsKey(spell)) continue;
                            SpellAttributes attr = attributes[spell];
                            if (attr == null) continue;
                            Stat damage = attr.GetStat(StatType.Damage);
                            if (damage == null) continue;
                            double bonus = ElementTotals.Bonus(stats.GetSpellValue(spell, StatType.Damage), damage.BaseValue);
                            if (double.IsNaN(bonus)) continue;
                            if (!bonusKnown[element]) { minimum[element] = maximum[element] = bonus; bonusKnown[element] = true; }
                            else { minimum[element] = Math.Min(minimum[element], bonus); maximum[element] = Math.Max(maximum[element], bonus); }
                        }
                    }
                }
                StringBuilder text = new StringBuilder(1024);
                if (!double.IsNaN(elementBonus) && Math.Abs(elementBonus) >= 0.05)
                    text.Append("<size=85%>额外元素强度 ").Append(ElementTotals.Percent(elementBonus)).Append("（通用）</size>\n");
                lock (gate)
                {
                    double allDamage = 0;
                    for (int e = 0; e < 21; ++e) allDamage += totals.Total(e);
                    text.Append("<color=#78dce8><b>元素伤害</b></color>  <size=85%>总伤 ")
                        .Append(ElementTotals.Number(allDamage)).Append(" · DPS ")
                        .Append(ElementTotals.Number(elapsed > 0 ? allDamage / elapsed : 0)).Append("</size>\n");
                    text.Append("<size=80%><color=#9aa0a6>元素 · 技能增伤 · 总伤（占比）· DPS</color></size>\n");
                    foreach (int e in order)
                    {
                        if (!equipped[e] && totals.Total(e) == 0) continue;
                        string bonus = bonusKnown[e] ? ElementTotals.Percent(minimum[e]) : "—";
                        if (bonusKnown[e] && maximum[e] - minimum[e] >= 0.1) bonus += "~" + ElementTotals.Percent(maximum[e]);
                        text.Append("<size=90%>").Append(names[e]).Append("  <color=#a9dc76>").Append(bonus)
                            .Append("</color>  ").Append(ElementTotals.Number(totals.Total(e)))
                            .Append("（").Append(ElementTotals.Number(allDamage > 0 ? totals.Total(e) / allDamage * 100 : 0)).Append("%）  DPS ")
                            .Append(ElementTotals.Number(totals.Dps(e, elapsed))).Append("</size>\n");
                    }
                }
                return text.ToString().TrimEnd();
            }
            catch (Exception ex) { Warn(ex); return "<color=#9aa0a6>元素统计暂不可用</color>"; }
        }

        public static GameplayPlayerIdentity CurrentPlayer() { lock (gate) return player; }

        static void Warn(Exception ex)
        {
            if (warned) return;
            warned = true;
            if (logger != null) logger.LogWarning("Element summary: " + ex);
        }
    }
}
