// Lobby, ported from app/page.tsx lobby screen (Phase 7, first pass).
// All user-visible copy is in English (per user instruction Nov 2026; the source game was Korean). Buttons: quick / create / join-by-code are online
// actions â€” they call OnlineClient and show its status/error in the lobby;
// practice starts the local match immediately. Help lists all 11 weapons.
// Settings holds server URL + mute; values are kept in PlayerPrefs.
using UnityEngine;
using UnityEngine.UI;
using SmashKarts.Core;
using System.Text;

namespace SmashKarts.Runtime
{
    public sealed class LobbyUI : MonoBehaviour
    {
        private GameManager _manager;
        private OnlineClient _online;
        private InputField _nameField, _codeField, _serverField;
        private Toggle _botsToggle, _muteToggle;
        private Text _status;
        private GameObject _panel, _helpPanel, _settingsPanel;
        private int _color = 0;

        public void Build(GameManager manager, OnlineClient online)
        {
            _manager = manager; _online = online;
            var lobby = new GameObject("Lobby UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            lobby.transform.SetParent(transform, false);
            var canvas = lobby.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = lobby.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            _panel = new GameObject("Lobby");
            _panel.transform.SetParent(canvas.transform, false);
            var rt = _panel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var bg = _panel.AddComponent<Image>(); bg.color = new Color(0.04f, 0.07f, 0.13f, 0.89f);

            var title = MakeText(_panel.transform, "RIPHAH KARTS", new Vector2(0.5f, 0.89f), 52);
            title.fontStyle = FontStyle.Bold;
            title.alignment = TextAnchor.MiddleCenter;
            var intro = MakeText(_panel.transform, "Battle across Flight Deck, Skyline, and the campus road.\nPick up mystery boxes and score the most eliminations.", new Vector2(.5f, .79f), 24);
            intro.alignment = TextAnchor.MiddleCenter;

            _nameField = MakeInput(_panel.transform, "Driver name", new Vector2(0.5f, 0.67f));
            _nameField.text = PlayerPrefs.GetString("driver_name", "Driver");
            _nameField.characterLimit = 16;

            // Colour swatches: first 6 colours, as in the source lobby.
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var btn = MakeButton(_panel.transform, "", new Vector2(0.35f + i * 0.06f, 0.60f), () => _color = idx);
                ((RectTransform)btn.transform).sizeDelta = new Vector2(72, 34);
                var img = btn.GetComponent<Image>(); img.color = Coord.Hex(GameConstants.Colors[i]);
            }
            MakeButton(_panel.transform, "Quick Battle", new Vector2(0.5f, 0.52f), () => StartOnline("quick"));
            var campus = MakeButton(_panel.transform, "Play Riphah Campus", new Vector2(0.5f, 0.45f), () => StartPractice(true));
            ((RectTransform)campus.transform).sizeDelta = new Vector2(300, 51);
            campus.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            MakeButton(_panel.transform, "Create Room", new Vector2(0.35f, 0.37f), () => StartOnline("create"));
            MakeButton(_panel.transform, "Classic Practice", new Vector2(0.65f, 0.37f), () => StartPractice(false));
            _codeField = MakeInput(_panel.transform, "6-character room code", new Vector2(0.5f, 0.31f));
            _codeField.characterLimit = 6;
            MakeButton(_panel.transform, "Join by Code", new Vector2(0.5f, 0.25f), () => StartOnline("join"));
            _botsToggle = MakeToggle(_panel.transform, "Fill empty seats with bots", new Vector2(0.5f, 0.20f), true);
            MakeButton(_panel.transform, "How to Play", new Vector2(0.35f, 0.15f), () => _helpPanel.SetActive(true));
            MakeButton(_panel.transform, "Settings", new Vector2(0.65f, 0.15f), () => _settingsPanel.SetActive(true));
            _status = MakeText(_panel.transform, "", new Vector2(0.5f, 0.095f), 16);
            _status.alignment = TextAnchor.MiddleCenter;
            MakeText(_panel.transform, "WASD or arrows to drive  /  Space to use a pickup  /  Tab for the scoreboard", new Vector2(.5f, .043f), 17).alignment = TextAnchor.MiddleCenter;

            _helpPanel = MakePanel(canvas.transform, "Help");
            var helpText = new StringBuilder("HOW TO PLAY\nW / Up = forward Â· S / Down = reverse Â· A/D = steer Â· SPACE = fire Â· Tab = leaderboard Â· Esc = menu\n\n");
            foreach (var kv in Weapons.Defs) helpText.AppendLine($"{kv.Value.NameEn}: {kv.Value.Description}");
            var instructions = MakeText(_helpPanel.transform, helpText.ToString(), new Vector2(0.5f, 0.53f), 20);
            instructions.rectTransform.sizeDelta = new Vector2(1060, 670);
            instructions.alignment = TextAnchor.MiddleCenter;
            MakeButton(_helpPanel.transform, "Close", new Vector2(0.5f, 0.05f), () => _helpPanel.SetActive(false));
            _helpPanel.SetActive(false);

            _settingsPanel = MakePanel(canvas.transform, "Settings");
            _serverField = MakeInput(_settingsPanel.transform, "ws://localhost:3001/ws", new Vector2(0.5f, 0.6f));
            _serverField.text = PlayerPrefs.GetString("server_url", "ws://localhost:3001/ws");
            _muteToggle = MakeToggle(_settingsPanel.transform, "Mute", new Vector2(0.5f, 0.45f), PlayerPrefs.GetInt("muted", 0) == 1);
            MakeButton(_settingsPanel.transform, "Close", new Vector2(0.5f, 0.2f), () => { PlayerPrefs.SetString("server_url", _serverField.text); PlayerPrefs.SetInt("muted", _muteToggle.isOn ? 1 : 0); _manager.SetMuted(_muteToggle.isOn); _settingsPanel.SetActive(false); });
            _settingsPanel.SetActive(false);
        }

        private void StartPractice(bool campus)
        {
            PlayerPrefs.SetString("driver_name", _nameField.text);
            _panel.SetActive(false);
            _manager.StartPractice(_nameField.text, _color, campus);
        }

        public void Hide() => _panel.SetActive(false);
        public void ShowStatus(string msg) { if (_status != null) _status.text = msg; }

        private void StartOnline(string action)
        {
            PlayerPrefs.SetString("driver_name", _nameField.text);
            _status.text = "Connecting to serverâ€¦";
            _manager.StartOnline(action, _nameField.text, _color, _codeField.text, _botsToggle.isOn, _serverField != null ? _serverField.text : "ws://localhost:3001/ws");
        }

        private GameObject MakePanel(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>(); img.color = new Color(0, 0, 0, 0.9f);
            return go;
        }

        private Text MakeText(Transform parent, string text, Vector2 anchor, int size)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>(); rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(700, 200);
            var t = go.AddComponent<Text>(); t.text = text; t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontSize = size; t.color = Color.white; t.alignment = TextAnchor.UpperCenter;
            return t;
        }

        private InputField MakeInput(Transform parent, string placeholder, Vector2 anchor)
        {
            var go = new GameObject("Input");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>(); rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(300, 40);
            var img = go.AddComponent<Image>(); img.color = Color.white;
            var field = go.AddComponent<InputField>();
            var textGo = new GameObject("Text"); textGo.transform.SetParent(go.transform, false);
            var tt = textGo.AddComponent<Text>(); tt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); tt.fontSize = 18; tt.color = Color.black;
            tt.alignment = TextAnchor.MiddleLeft; tt.supportRichText = false;
            Stretch(tt.rectTransform, 8);
            field.textComponent = tt;
            var phGo = new GameObject("Placeholder"); phGo.transform.SetParent(go.transform, false);
            var ph = phGo.AddComponent<Text>(); ph.text = placeholder; ph.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); ph.fontSize = 18; ph.color = Color.gray;
            ph.alignment = TextAnchor.MiddleLeft;
            Stretch(ph.rectTransform, 8);
            field.placeholder = ph;
            return field;
        }

        private Button MakeButton(Transform parent, string label, Vector2 anchor, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Button");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>(); rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(200, 40);
            var img = go.AddComponent<Image>(); img.color = new Color(0.85f, 0.98f, 0.32f);
            var btn = go.AddComponent<Button>(); btn.onClick.AddListener(onClick);
            var tGo = new GameObject("Label"); tGo.transform.SetParent(go.transform, false);
            var t = tGo.AddComponent<Text>(); t.text = label; t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontSize = 18; t.color = Color.black; t.alignment = TextAnchor.MiddleCenter;
            var trt = tGo.GetComponent<RectTransform>(); trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            return btn;
        }

        private Toggle MakeToggle(Transform parent, string label, Vector2 anchor, bool value)
        {
            var go = new GameObject("Toggle");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>(); rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(200, 30);
            rt.sizeDelta = new Vector2(320, 30);
            var tog = go.AddComponent<Toggle>();
            // A Toggle with no graphics is invisible; add a box and a tick.
            var boxGo = new GameObject("Background");
            boxGo.transform.SetParent(go.transform, false);
            var boxRt = boxGo.AddComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0, 0.5f); boxRt.anchorMax = new Vector2(0, 0.5f);
            boxRt.anchoredPosition = new Vector2(14, 0); boxRt.sizeDelta = new Vector2(24, 24);
            var boxImg = boxGo.AddComponent<Image>(); boxImg.color = Color.white;
            var tickGo = new GameObject("Checkmark");
            tickGo.transform.SetParent(boxGo.transform, false);
            var tickImg = tickGo.AddComponent<Image>(); tickImg.color = new Color(0.1f, 0.1f, 0.1f);
            Stretch(tickImg.rectTransform, 5);
            tog.targetGraphic = boxImg;
            tog.graphic = tickImg;
            tog.isOn = value;
            var text = MakeText(go.transform, label, new Vector2(0.5f, 0.5f), 16);
            text.alignment = TextAnchor.MiddleLeft;
            text.rectTransform.sizeDelta = new Vector2(270, 30);
            text.rectTransform.anchoredPosition = new Vector2(20, 0);
            text.raycastTarget = false;
            return tog;
        }

        private static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, 2); rt.offsetMax = new Vector2(-inset, -2);
        }
    }
}
