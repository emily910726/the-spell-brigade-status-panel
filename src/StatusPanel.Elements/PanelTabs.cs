using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using BepInEx.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StatusPanelElements
{
    // Kept as PanelTabs for binary compatibility; the UI is a single scrolling panel.
    public static class PanelTabs
    {
        static ManualLogSource log;
        static bool warned;
        static float offset, fontSize = 18, repeatAt;
        static int displayedCount;
        static Type rowType;
        static FieldInfo textField, xField, yField, rowRectField;
        static RectTransform panel, viewport;
        static readonly Dictionary<StatType, float> limits = new Dictionary<StatType, float>();
        static float scanAt;
        static bool capLogged;

        public static void Initialize(ManualLogSource logger) { log = logger; TeamSummary.Initialize(logger); }

        public static void HandleInput()
        {
            try
            {
                Keyboard keyboard = Keyboard.current;
                Gamepad pad = Gamepad.current;
                bool select = pad != null && pad.selectButton.isPressed;
                if (keyboard != null && keyboard.pageDownKey.wasPressedThisFrame) offset += fontSize * 6;
                if (keyboard != null && keyboard.pageUpKey.wasPressedThisFrame) offset -= fontSize * 6;
                if (select && Time.unscaledTime >= repeatAt)
                {
                    float vertical = pad.rightStick.ReadValue().y;
                    if (Math.Abs(vertical) > 0.45f)
                    { offset += vertical > 0 ? -fontSize * 2 : fontSize * 2; repeatAt = Time.unscaledTime + 0.12f; }
                }
                Mouse mouse = Mouse.current;
                if (mouse != null && panel != null)
                {
                    Vector2 position = mouse.position.ReadValue(), origin = panel.anchoredPosition;
                    float x = position.x - origin.x, y = Screen.height - position.y + origin.y;
                    if (x >= 0 && x <= panel.rect.width && y >= 0 && y <= panel.rect.height)
                    {
                        float wheel = mouse.scroll.ReadValue().y;
                        if (Math.Abs(wheel) > 0.1f) offset += wheel > 0 ? -fontSize * 3 : fontSize * 3;
                    }
                }
            }
            catch (Exception ex) { Warn(ex); }
        }

        public static void Capture(IList rows, PlayerStats stats)
        {
            try
            {
                if (rows == null || rows.Count < 2) return;
                rowType = rows[0].GetType(); textField = rowType.GetField("Text");
                FieldInfo iconField = rowType.GetField("Icon");
                object timer = rows[0], elements = rows[1];
                List<object> spells = new List<object>(), items = new List<object>();
                for (int i = 2; i < rows.Count; ++i)
                {
                    object row = rows[i];
                    string raw = (string)textField.GetValue(row) ?? "";
                    if (raw.StartsWith("<size=125%>"))
                    {
                        // Preserve every spell attribute, variant and explanation, including all TMP tags.
                        textField.SetValue(row, Regex.Replace(raw.TrimEnd(), @"\n[ \t]*\n+", "\n"));
                        spells.Add(row);
                    }
                    else
                    {
                        var icon = iconField == null ? null : iconField.GetValue(row) as Sprite;
                        if (icon != null)
                        {
                            // Original artifact title contains the name and stack count, with closed color tags.
                            int newline = raw.IndexOf('\n');
                            if (newline >= 0) textField.SetValue(row, raw.Substring(0, newline));
                        }
                        if (!PanelTextLayout.Plain(raw).Contains("本局还没有")) items.Add(row);
                    }
                }
                rows.Clear(); rows.Add(timer);
                string team = TeamSummary.Build();
                if (!string.IsNullOrEmpty(team)) AddRow(rows, team);
                rows.Add(elements);
                AddRow(rows, DefenseAndCaps(stats));
                foreach (object item in items) rows.Add(item);
                if (spells.Count > 0) AddRow(rows, "<b><color=#ffd866>— 咒语 —</color></b>");
                foreach (object spell in spells) rows.Add(spell);
                AddRow(rows, "<size=75%><color=#9aa0a6>F6 / L3+R3：显隐\n滚轮 / PgUp·Dn / Select+右摇杆：滚动</color></size>");
                displayedCount = rows.Count;
            }
            catch (Exception ex) { Warn(ex); }
        }

        public static void Reflow(IList rows, TMP_Text text, RectTransform rect, float panelWidth, float panelFont)
        {
            panel = rect; fontSize = panelFont;
            if (text != null && text.gameObject.activeSelf) text.gameObject.SetActive(false);
        }

        static void AddRow(IList rows, string text)
        { object row = Activator.CreateInstance(rowType); textField.SetValue(row, text); rows.Add(row); }

        static RectTransform RowRect(IList renderedRows, int index)
        {
            object row = renderedRows[index];
            if (rowRectField == null) rowRectField = row.GetType().GetField("Rt");
            return (RectTransform)rowRectField.GetValue(row);
        }

        public static void Fit(RectTransform rect, IList renderedRows)
        {
            try
            {
                if (rect == null || renderedRows == null || displayedCount < 3 || renderedRows.Count < displayedCount) return;
                if (viewport == null || viewport.parent != rect)
                {
                    var go = new GameObject("StatusPanelScrollViewport");
                    viewport = go.AddComponent<RectTransform>();
                    viewport.SetParent(rect, false);
                    viewport.anchorMin = viewport.anchorMax = new Vector2(0, 1);
                    viewport.pivot = new Vector2(0, 1);
                    go.AddComponent<RectMask2D>();
                }
                RectTransform header = RowRect(renderedRows, 0), footer = RowRect(renderedRows, displayedCount - 1);
                if (header.parent != rect) header.SetParent(rect, false);
                if (footer.parent != rect) footer.SetParent(rect, false);
                header.anchoredPosition = new Vector2(10, -8);
                float bodyTop = 8 + header.rect.height + 6, contentHeight = 0;
                for (int i = 1; i < displayedCount - 1; ++i) contentHeight += RowRect(renderedRows, i).rect.height + 6;
                if (contentHeight > 0) contentHeight -= 6;
                float maxHeight = Math.Max(60, Screen.height * 0.78f - bodyTop - footer.rect.height - 16);
                float visibleHeight = Math.Min(contentHeight, maxHeight);
                offset = Mathf.Clamp(offset, 0, Math.Max(0, contentHeight - visibleHeight));
                viewport.anchoredPosition = new Vector2(10, -bodyTop);
                viewport.sizeDelta = new Vector2(rect.rect.width - 20, visibleHeight);
                float top = 0;
                for (int i = 1; i < displayedCount - 1; ++i)
                {
                    RectTransform body = RowRect(renderedRows, i);
                    if (body.parent != viewport) body.SetParent(viewport, false);
                    body.anchoredPosition = new Vector2(0, offset - top);
                    top += body.rect.height + 6;
                }
                footer.anchoredPosition = new Vector2(10, -(bodyTop + visibleHeight + 6));
                rect.sizeDelta = new Vector2(rect.rect.width, bodyTop + visibleHeight + 6 + footer.rect.height + 10);
                Vector2 old = rect.anchoredPosition;
                float x = Mathf.Clamp(old.x, 4, Math.Max(4, Screen.width - rect.rect.width - 4));
                float y = Mathf.Clamp(-old.y, 4, Math.Max(4, Screen.height - rect.rect.height - 4));
                if (Math.Abs(x - old.x) < 0.5f && Math.Abs(y + old.y) < 0.5f) return;
                rect.anchoredPosition = new Vector2(x, -y);
                if (xField == null)
                {
                    Type type = Type.GetType("StatusPanel.Plugin, StatusPanel");
                    if (type != null) { xField = type.GetField("PosX", BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic); yField = type.GetField("PosY", BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic); }
                }
                if (xField != null) ((ConfigEntry<float>)xField.GetValue(null)).Value = x;
                if (yField != null) ((ConfigEntry<float>)yField.GetValue(null)).Value = y;
            }
            catch (Exception ex) { Warn(ex); }
        }
        static string DefenseAndCaps(PlayerStats stats)
        {
            if (stats == null) return "护甲减伤 —\n升级软限数据暂不可用";
            StringBuilder text = new StringBuilder();
            try
            {
                PlayerHealthContainer health = null;
                var identity = ElementSummary.CurrentPlayer();
                if (identity != null && identity.playerHealthContainerLocator != null)
                    health = identity.playerHealthContainerLocator.GetForClientId(identity.OwnerClientId);
                if (health != null)
                {
                    // Large probe avoids the game's per-hit rounding obscuring the ratio.
                    double reduction = (1 - health.CalculateDamageAfterArmor(1000000f) / 1000000.0) * 100;
                    text.Append("护甲减伤 ").Append(ElementTotals.Number(reduction)).Append("%");
                }
                else text.Append("护甲减伤 —");
            }
            catch (Exception ex) { text.Append("护甲减伤 —"); Warn(ex); }
            text.Append("\n<size=85%><color=#ffd866>升级软限</color> ");
            try
            {
                if (Time.unscaledTime >= scanAt && limits.Count < 4)
                {
                    scanAt = Time.unscaledTime + 3;
                    var data = StoreItemDataRepository.Get();
                    if (data != null) for (int i = 0; i < data.Count; ++i)
                    {
                        var item = data[i] == null ? null : data[i].TryCast<CharacterImprovementData>();
                        if (item == null) continue;
                        StatType stat = item.Stat;
                        if (stat != StatType.Luck && stat != StatType.CriticalChance && stat != StatType.Dodge && stat != StatType.XPGain) continue;
                        float limit = item.statLimitForOffer;
                        if (limit > 0 && !float.IsNaN(limit) && !float.IsInfinity(limit)) limits[stat] = limit;
                    }
                }
                StatType[] types = { StatType.CriticalChance, StatType.Luck, StatType.Dodge, StatType.XPGain };
                string[] labels = { "暴", "运", "闪", "经验" };
                bool first = true;
                for (int i = 0; i < types.Length; ++i)
                {
                    float limit;
                    if (!limits.TryGetValue(types[i], out limit)) continue;
                    float current = stats.GetCharacterValue(types[i]);
                    if (!capLogged && log != null) log.LogInfo("Offer threshold " + types[i] + ": current=" + current + ", limit=" + limit);
                    string state = current >= limit ? "已达" : current >= limit * 0.9f ? "接近" : "";
                    if (!first) text.Append(" · ");
                    first = false;
                    if (state.Length > 0) text.Append("<color=#ffd866>");
                    text.Append(labels[i]).Append(ElementTotals.Number(current)).Append("/").Append(ElementTotals.Number(limit)).Append(state);
                    if (state.Length > 0) text.Append("</color>");
                }
                if (limits.Count == 0) text.Append("等待数据"); else capLogged = true;
            }
            catch (Exception ex) { text.Append("\n软限数据暂不可用"); Warn(ex); }
            return text.Append("</size>").ToString();
        }

        static void Warn(Exception ex)
        { if (warned) return; warned = true; if (log != null) log.LogWarning("Panel layout: " + ex); }
    }
}
