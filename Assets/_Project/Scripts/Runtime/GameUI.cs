using System;
using System.Collections.Generic;
using SmashKarts.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SmashKarts.Runtime
{
    public sealed class GameUI : MonoBehaviour
    {
        private static readonly Color CardColor = new(0.065f, 0.10f, 0.17f, 0.93f);
        private static readonly Color Accent = new(0.82f, 0.96f, 0.38f);
        private readonly List<Player> _ranked = new(GameConstants.MaxPlayers);
        private readonly List<(string line, float expires)> _eliminations = new(4);
        private readonly Text[] _drivers = new Text[GameConstants.MaxPlayers];
        private readonly Text[] _kills = new Text[GameConstants.MaxPlayers];
        private readonly Text[] _deaths = new Text[GameConstants.MaxPlayers];
        private readonly Image[] _rows = new Image[GameConstants.MaxPlayers];
        private Canvas _canvas;
        private GameObject _scoreboard, _menu;
        private Text _clock, _arena, _weapon, _personal, _title, _center, _feed;
        private Snapshot _lastSnapshot;
        public bool MenuOpen { get; private set; }

        public void Build()
        {
            var eventSystem = FindAnyObjectByType<EventSystem>();
            if (eventSystem == null) eventSystem = new GameObject("EventSystem").AddComponent<EventSystem>();
            if (eventSystem.GetComponent<BaseInputModule>() == null) eventSystem.gameObject.AddComponent<StandaloneInputModule>();

            var canvas = new GameObject("Match HUD");
            canvas.transform.SetParent(transform, false);
            _canvas = canvas.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvas.AddComponent<GraphicRaycaster>();
            var root = canvas.transform;

            var timer = Panel(root, "Timer", new Vector2(.5f, 1), new Vector2(0, -55), new Vector2(192, 74), CardColor);
            _clock = Label(timer.transform, "Clock", Vector2.zero, new Vector2(180, 65), 22);
            _clock.fontStyle = FontStyle.Bold;

            var arena = Panel(root, "Arena", new Vector2(0, 1), new Vector2(165, -60), new Vector2(286, 84), CardColor);
            _arena = Label(arena.transform, "Round", Vector2.zero, new Vector2(258, 66), 21, TextAnchor.MiddleLeft);
            var personal = Panel(root, "Personal score", Vector2.one, new Vector2(-179, -55), new Vector2(315, 74), CardColor);
            _personal = Label(personal.transform, "Your score", Vector2.zero, new Vector2(292, 58), 21, TextAnchor.MiddleRight);
            _personal.color = Accent;

            var pickup = Panel(root, "Pickup information", Vector2.zero, new Vector2(219, 65), new Vector2(398, 94), CardColor);
            _weapon = Label(pickup.transform, "Pickup", Vector2.zero, new Vector2(366, 78), 20, TextAnchor.MiddleLeft);
            _center = Label(root, "Center message", new Vector2(0, 125), new Vector2(620, 95), 49);
            _center.fontStyle = FontStyle.Bold;
            _feed = Label(root, "Elimination feed", new Vector2(-250, -151), new Vector2(442, 106), 19, TextAnchor.UpperRight, Vector2.one);
            var outline = _feed.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1.4f, -1.4f);

            var board = Panel(root, "Scoreboard", new Vector2(.5f, .5f), Vector2.zero, new Vector2(695, 500), CardColor);
            _scoreboard = board.gameObject;
            _title = Label(board.transform, "Scoreboard title", new Vector2(0, 198), new Vector2(640, 60), 32, TextAnchor.MiddleLeft);
            _title.fontStyle = FontStyle.Bold;
            _title.color = Accent;
            Label(board.transform, "Driver column", new Vector2(-123, 146), new Vector2(395, 34), 18, TextAnchor.MiddleLeft).text = "DRIVER";
            Label(board.transform, "Kills column", new Vector2(171, 146), new Vector2(90, 34), 18).text = "KILLS";
            Label(board.transform, "Deaths column", new Vector2(266, 146), new Vector2(90, 34), 18).text = "DEATHS";
            for (int i = 0; i < _rows.Length; i++)
            {
                var row = Panel(board.transform, "Driver row " + (i + 1), new Vector2(.5f, .5f),
                    new Vector2(0, 107 - i * 40), new Vector2(647, 36), new Color(.13f, .19f, .26f, .8f));
                _rows[i] = row;
                _drivers[i] = Label(row.transform, "Driver", new Vector2(-111, 0), new Vector2(406, 34), 22, TextAnchor.MiddleLeft);
                _kills[i] = Label(row.transform, "Kills", new Vector2(171, 0), new Vector2(90, 34), 22);
                _deaths[i] = Label(row.transform, "Deaths", new Vector2(266, 0), new Vector2(90, 34), 22);
            }
            Label(board.transform, "Shortcut", new Vector2(0, -224), new Vector2(650, 30), 17, TextAnchor.MiddleLeft)
                .text = "Hold Tab to view standings during the match";

            _menu = Panel(root, "Menu", new Vector2(.5f, .5f), Vector2.zero, new Vector2(422, 299), CardColor).gameObject;
            Label(_menu.transform, "Menu heading", new Vector2(0, 77), new Vector2(388, 72), 25).text = "MATCH MENU\nEsc to continue";
            MenuButton(_menu.transform, "Leave Match", -18, LeaveMatch);
#if !UNITY_WEBGL
            MenuButton(_menu.transform, "Quit Game", -80, QuitGame);
#endif
            ResetMatch();
        }

        private static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            var image = panel.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(Transform parent, string name, Vector2 offset, Vector2 size, int fontSize,
            TextAnchor alignment = TextAnchor.MiddleCenter, Vector2? anchor = null)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(Text));
            item.transform.SetParent(parent, false);
            var rect = (RectTransform)item.transform;
            rect.anchorMin = rect.anchorMax = anchor ?? new Vector2(.5f, .5f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            var text = item.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }

        private static void MenuButton(Transform parent, string label, float y, UnityEngine.Events.UnityAction action)
        {
            var item = Panel(parent, label, new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(230, 45), Accent);
            item.raycastTarget = true;
            var button = item.gameObject.AddComponent<Button>();
            button.targetGraphic = item;
            button.onClick.AddListener(action);
            var text = Label(item.transform, "Label", Vector2.zero, new Vector2(210, 40), 19);
            text.text = label;
            text.color = Color.black;
        }

        private static void LeaveMatch()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(scene.path)) UnityEngine.SceneManagement.SceneManager.LoadScene(scene.path);
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void RecordElimination(GameEvent elimination)
        {
            if (_eliminations.Count == 4) _eliminations.RemoveAt(0);
            _eliminations.Add(($"{elimination.Name}  >  {elimination.Victim}", Time.unscaledTime + 4.5f));
            RefreshFeed();
        }

        public void ResetMatch()
        {
            _lastSnapshot = null;
            _eliminations.Clear();
            _feed.text = "";
            MenuOpen = false;
            _menu.SetActive(false);
            _scoreboard.SetActive(false);
            _canvas.enabled = false;
        }

        public void UpdateUI(Snapshot snapshot, Player me, string arenaName)
        {
            if (snapshot == null) return;
            _canvas.enabled = true;
            bool results = snapshot.Phase == "results";
            if (!ReferenceEquals(snapshot, _lastSnapshot))
            {
                _lastSnapshot = snapshot;
                DrawScore(snapshot, me, arenaName, results);
            }
            if (_eliminations.RemoveAll(entry => entry.expires <= Time.unscaledTime) > 0) RefreshFeed();
            if (InputProvider.MenuPressed)
            {
                MenuOpen = !MenuOpen;
                _menu.SetActive(MenuOpen);
            }
            _scoreboard.SetActive(!MenuOpen && (results || InputProvider.ScoreboardHeld));
        }

        private void DrawScore(Snapshot snapshot, Player me, string arenaName, bool results)
        {
            _ranked.Clear();
            _ranked.AddRange(snapshot.Players);
            _ranked.Sort(CompareScore);

            bool countdown = snapshot.Phase == "countdown";
            int seconds = Mathf.Max(0, Mathf.CeilToInt((float)snapshot.Remaining));
            string timer = results ? "NEXT ROUND" : countdown ? "STARTS IN" : "TIME LEFT";
            _clock.text = $"{timer}\n{seconds / 60:D2}:{seconds % 60:D2}";
            _arena.text = $"{arenaName.ToUpperInvariant()}\nROUND {snapshot.Round}  /  {(snapshot.Code == "PRACTICE" ? "PRACTICE" : "ROOM " + snapshot.Code)}";
            _center.text = countdown ? "GET READY" : me != null && me.Respawn > 0 && !results
                ? $"RESPAWNING IN {Mathf.CeilToInt((float)me.Respawn)}" : "";
            int place = me == null ? 0 : _ranked.FindIndex(p => p.Id == me.Id) + 1;
            _personal.text = me == null ? "HOLD TAB" :
                $"#{place}   {me.Kills} KILLS   {me.Deaths} DEATHS\nHOLD TAB";
            _title.text = results ? $"ROUND {snapshot.Round} RESULTS" : "SCOREBOARD";

            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i].gameObject.SetActive(i < _ranked.Count);
                if (i >= _ranked.Count) continue;
                var p = _ranked[i];
                bool local = p.Id == me?.Id;
                _rows[i].color = local ? new Color(.26f, .34f, .18f, .92f) : new Color(.13f, .19f, .26f, .80f);
                _drivers[i].color = local ? Accent : Color.white;
                _drivers[i].text = $"{i + 1}.  {p.Name}{(local ? " (You)" : "")}";
                _kills[i].text = p.Kills.ToString();
                _deaths[i].text = p.Deaths.ToString();
            }

            _weapon.text = me != null && me.Weapon is WeaponKind kind
                ? $"{Weapons.Defs[kind].NameEn}\n{(me.Active > 0 ? $"Active for {Math.Ceiling(me.Active)} s" : $"Ammo {me.Ammo}  /  Space to use")}"
                : "FIND A MYSTERY BOX\nDrive through a ? box to pick up a weapon";
        }

        private static int CompareScore(Player a, Player b)
        {
            int kills = b.Kills.CompareTo(a.Kills);
            if (kills != 0) return kills;
            int deaths = a.Deaths.CompareTo(b.Deaths);
            return deaths != 0 ? deaths : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        }

        private void RefreshFeed()
        {
            var lines = new string[_eliminations.Count];
            for (int i = 0; i < lines.Length; i++) lines[i] = _eliminations[i].line;
            _feed.text = string.Join("\n", lines);
        }
    }
}
