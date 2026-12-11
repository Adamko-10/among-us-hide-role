using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using MelonLoader;
using UnityEngine;
using Il2CppTMPro;
using Il2Cpp;

[assembly: MelonInfo(typeof(HideRole.HideRoleMod), "HideRole", "1.0.0", "you")]
[assembly: MelonGame("Innersloth", "Among Us")]

namespace HideRole
{
    // Client-only, purely visual: nothing here sends anything to the server or other players.
    public class HideRoleMod : MelonMod
    {
        private MelonPreferences_Entry<KeyCode> revealKey;
        private MelonPreferences_Entry<float> revealSeconds;
        private MelonPreferences_Entry<KeyCode> abilityKey;
        private MelonPreferences_Entry<bool> showHint;
        private float revealUntil;
        private float abilityUntil;
        private GUIStyle hintStyle;
        private GUIStyle style;
        private readonly Dictionary<Transform, Vector3> savedScales = new Dictionary<Transform, Vector3>();

        private static readonly Dictionary<string, string> PolishNames = new Dictionary<string, string>
        {
            { "Crewmate", "Członek załogi" },
            { "Impostor", "Impostor" },
            { "Scientist", "Naukowiec" },
            { "Engineer", "Inżynier" },
            { "GuardianAngel", "Anioł Stróż" },
            { "Shapeshifter", "Zmiennokształtny" },
            { "CrewmateGhost", "Duch (załoga)" },
            { "ImpostorGhost", "Duch (impostor)" },
            { "Noisemaker", "Hałaśnik" },
            { "Phantom", "Fantom" },
            { "Tracker", "Tropiciel" },
            { "Detective", "Detektyw" },
            { "Viper", "Żmija" },
        };

        public override void OnInitializeMelon()
        {
            var cat = MelonPreferences.CreateCategory("HideRole");
            revealKey = cat.CreateEntry("RevealKey", KeyCode.H, "Klawisz pokazania roli");
            revealSeconds = cat.CreateEntry("RevealSeconds", 1f, "Na ile sekund pokazać rolę");
            abilityKey = cat.CreateEntry("AbilityKey", KeyCode.J, "Klawisz pokazania przycisków umiejętności");
            showHint = cat.CreateEntry("ShowHint", true, "Pokaż podpowiedź w prawym dolnym rogu");
        }

        public override void OnUpdate()
        {
            if (Input.GetKeyDown(revealKey.Value))
                revealUntil = Time.unscaledTime + revealSeconds.Value;
            if (Input.GetKeyDown(abilityKey.Value))
                abilityUntil = Time.unscaledTime + revealSeconds.Value;
        }

        public override void OnLateUpdate()
        {
            try { HideEverything(); } catch { /* never crash the game over a cosmetic */ }
        }

        private void HideEverything()
        {
            // 1) Role reveal cutscene at game start: hide everything on it (texts, teammates, colored bar).
            var intro = UnityEngine.Object.FindObjectOfType<IntroCutscene>();
            if (intro != null)
            {
                foreach (var r in intro.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }

            var me = PlayerControl.LocalPlayer;
            if (me == null || me.Data == null) return;

            // 2) Red names (your own + fellow impostors) -> white.
            foreach (var p in PlayerControl.AllPlayerControls)
            {
                if (p == null || p.cosmetics == null || p.cosmetics.nameText == null) continue;
                var t = p.cosmetics.nameText;
                if (IsReddish(t.color)) t.color = Color.white;
            }
            if (MeetingHud.Instance != null)
            {
                foreach (var pva in MeetingHud.Instance.playerStates)
                    if (pva != null && pva.NameText != null && IsReddish(pva.NameText.color))
                        pva.NameText.color = Color.white;
            }

            var hud = HudManager.Instance;
            if (hud == null) return;

            // 3) Role-specific buttons (kill / sabotage / vent / role ability): shrunk to zero size,
            //    still active so their hotkeys keep working.
            Shrink(hud.KillButton ? hud.KillButton.transform : null);
            Shrink(hud.SabotageButton ? hud.SabotageButton.transform : null);
            Shrink(hud.ImpostorVentButton ? hud.ImpostorVentButton.transform : null);
            Shrink(hud.AbilityButton ? hud.AbilityButton.transform : null);

            // 4) Role description lines in the task list (they're wrapped in the role's color).
            if (hud.TaskPanel != null && hud.TaskPanel.taskText != null && me.Data.Role != null)
            {
                var txt = hud.TaskPanel.taskText;
                string cleaned = StripRoleText(txt.text, me.Data.Role);
                if (cleaned != txt.text) txt.text = cleaned;
            }
        }

        private void Shrink(Transform t)
        {
            if (t == null) return;
            if (Time.unscaledTime <= abilityUntil)
            {
                // temporarily show the real buttons
                if (t.localScale == Vector3.zero && savedScales.TryGetValue(t, out var orig)) t.localScale = orig;
                return;
            }
            if (t.localScale != Vector3.zero)
            {
                savedScales[t] = t.localScale;
                t.localScale = Vector3.zero;
            }
        }

        private static bool IsReddish(Color c) => c.r > 0.8f && c.g < 0.3f && c.b < 0.3f;

        private static string StripRoleText(string text, RoleBehaviour role)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string hex = ColorUtility.ToHtmlStringRGB(role.NameColor);
            // remove <color=#RRGGBB..>...</color> blocks in the role color, plus the red impostor block
            string pattern = "<color=#(" + hex + "|FF1919)[0-9A-Fa-f]{0,2}>.*?</color>\\s*";
            string result = Regex.Replace(text, pattern, "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            // drop the "Fake Tasks:" header if any is left over
            result = Regex.Replace(result, "^.*(Fake Tasks|Fałszywe zadania).*\\r?\\n?", "", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            return result;
        }

        public override void OnGUI()
        {
            if (showHint.Value && PlayerControl.LocalPlayer != null)
            {
                if (hintStyle == null)
                {
                    hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.LowerRight };
                    hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
                }
                string hint = "[" + revealKey.Value + "] pokaż rolę   [" + abilityKey.Value + "] pokaż umiejętności";
                GUI.Label(new Rect(Screen.width - 410, Screen.height - 28, 400, 22), hint, hintStyle);
            }
            if (Time.unscaledTime > revealUntil) return;
            var me = PlayerControl.LocalPlayer;
            if (me == null || me.Data == null || me.Data.Role == null) return;

            string key = me.Data.Role.Role.ToString();
            string name = PolishNames.TryGetValue(key, out var pl) ? pl : key;
            string label = "Twoja rola: " + name;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold };
                style.normal.textColor = Color.white;
            }
            Vector2 m = Input.mousePosition;
            var rect = new Rect(m.x + 14, Screen.height - m.y + 6, 300, 20);
            // tiny shadow so it's readable on any background
            var shadow = new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height);
            var old = style.normal.textColor;
            style.normal.textColor = Color.black;
            GUI.Label(shadow, label, style);
            style.normal.textColor = old;
            GUI.Label(rect, label, style);
        }
    }
}
