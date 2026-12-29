using System.Collections.Generic;
using UnityEngine;

namespace BaggageRush.Gameplay
{
    /// <summary>
    /// Временное визуальное представление первого уровня на стандартном Unity IMGUI.
    /// Не требует TextMeshPro, UI Toolkit или сторонних пакетов.
    /// </summary>
    public sealed class LevelOnePrototypeController : MonoBehaviour
    {
        private const float DesignWidth = 1080f;
        private const float DesignHeight = 1920f;
        private const float SpawnInterval = 2.8f;
        private const float ConveyorTravelTime = 13f;

        private readonly Dictionary<string, float> _baggageProgress = new Dictionary<string, float>();
        private LevelSession _session;
        private string _selectedBaggageId;
        private float _spawnTimer;
        private string _message = "Нажми на чемодан, затем выбери подходящую тележку.";

        private void Start()
        {
            _session = new LevelSession(LevelOneDefinition.Create());
            _session.Start();
            _spawnTimer = 0.5f;
        }

        private void Update()
        {
            if (_session == null || _session.Status != LevelStatus.Playing)
                return;

            _spawnTimer += Time.deltaTime;
            if (_spawnTimer >= SpawnInterval)
            {
                _spawnTimer = 0f;
                BaggageItem spawned;
                LevelActionResult spawnResult = _session.TrySpawnNextBaggage(out spawned);
                if (spawnResult.Succeeded)
                    _baggageProgress[spawned.Id] = 0f;
            }

            List<string> reachedEnd = new List<string>();
            foreach (BaggageItem baggage in _session.ConveyorBaggage)
            {
                float progress;
                if (!_baggageProgress.TryGetValue(baggage.Id, out progress))
                    progress = 0f;

                progress += Time.deltaTime / ConveyorTravelTime;
                _baggageProgress[baggage.Id] = progress;
                if (progress >= 1f)
                    reachedEnd.Add(baggage.Id);
            }

            for (int i = 0; i < reachedEnd.Count; i++)
            {
                string id = reachedEnd[i];
                LevelActionResult result = _session.TryMoveToBufferAtConveyorEnd(id);
                _baggageProgress.Remove(id);
                if (result.Code == LevelActionCode.BufferFull)
                    _message = "Буфер переполнен! Уровень проигран.";
            }
        }

        private void OnGUI()
        {
            if (_session == null)
                return;

            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            Color oldBackground = GUI.backgroundColor;
            float scaleX = Screen.width / DesignWidth;
            float scaleY = Screen.height / DesignHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scaleX, scaleY, 1f));

            GUI.color = new Color(0.08f, 0.10f, 0.15f);
            GUI.DrawTexture(new Rect(0, 0, DesignWidth, DesignHeight), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(55, 45, 970, 90), "БАГАЖ-МАСТЕР", HeaderStyle());
            GUI.Label(new Rect(55, 145, 970, 55),
                "Отправлено рейсов: " + _session.CompletedFlights + " / " + _session.TargetCompletedFlights,
                InfoStyle());

            DrawCart(0, 300);
            DrawCart(1, 520);
            DrawCart(2, 740);

            GUI.Label(new Rect(55, 1000, 970, 60), "ЛЕНТА БАГАЖА", SectionStyle());
            GUI.Box(new Rect(55, 1070, 970, 250), GUIContent.none, PanelStyle());

            for (int i = 0; i < _session.ConveyorBaggage.Count; i++)
            {
                BaggageItem baggage = _session.ConveyorBaggage[i];
                float progress;
                if (!_baggageProgress.TryGetValue(baggage.Id, out progress))
                    progress = 0f;
                float x = 85f + progress * 820f;
                DrawBaggageButton(baggage, new Rect(x, 1140, 150, 100));
            }

            if (!string.IsNullOrEmpty(_selectedBaggageId) &&
                !_session.Buffer.Contains(_selectedBaggageId) &&
                GUI.Button(new Rect(700, 1245, 280, 60), "Убрать в буфер", ButtonStyle()))
            {
                StoreSelectedInBuffer();
            }

            GUI.Label(new Rect(55, 1380, 970, 60), "БУФЕР — " + _session.Buffer.Count + " / " + _session.Buffer.Capacity,
                SectionStyle());
            GUI.Box(new Rect(55, 1450, 970, 210), GUIContent.none, PanelStyle());

            for (int i = 0; i < _session.Buffer.Items.Count; i++)
            {
                BaggageItem baggage = _session.Buffer.Items[i];
                DrawBaggageButton(baggage, new Rect(75 + i * 160, 1500, 145, 100));
            }

            GUI.Label(new Rect(55, 1690, 970, 90), _message, InfoStyle());

            if (_session.Status == LevelStatus.Won || _session.Status == LevelStatus.Lost)
            {
                GUI.Box(new Rect(150, 760, 780, 300), GUIContent.none, PanelStyle());
                string result = _session.Status == LevelStatus.Won ? "УРОВЕНЬ ПРОЙДЕН!" : "ПОПРОБУЙ ЕЩЁ РАЗ";
                GUI.Label(new Rect(190, 820, 700, 100), result, HeaderStyle());
                if (GUI.Button(new Rect(350, 940, 380, 75), "Перезапустить уровень", ButtonStyle()))
                    RestartLevel();
            }

            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
            GUI.backgroundColor = oldBackground;
        }

        private void DrawCart(int slot, float y)
        {
            FlightCart cart = _session.CartSlots[slot];
            GUI.Box(new Rect(55, y, 970, 175), GUIContent.none, PanelStyle());
            if (cart == null)
            {
                GUI.Label(new Rect(85, y + 45, 900, 80), "Слот свободен", InfoStyle());
                return;
            }

            GUI.backgroundColor = ColorFor(cart.Color);
            GUI.Box(new Rect(85, y + 35, 190, 100), ColorName(cart.Color), CartStyle());
            GUI.backgroundColor = Color.white;
            GUI.Label(new Rect(310, y + 45, 300, 75),
                "Багаж: " + cart.BaggageCount + " / " + cart.Capacity, InfoStyle());

            if (!string.IsNullOrEmpty(_selectedBaggageId) &&
                GUI.Button(new Rect(690, y + 45, 285, 75), "Отправить сюда", ButtonStyle()))
            {
                SendSelectedToCart(slot);
            }
        }

        private void DrawBaggageButton(BaggageItem baggage, Rect rect)
        {
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = ColorFor(baggage.Color);
            string marker = baggage.Id == _selectedBaggageId ? "✓ " : "";
            if (GUI.Button(rect, marker + ColorName(baggage.Color), CartStyle()))
            {
                _selectedBaggageId = baggage.Id;
                _message = "Выбран " + ColorName(baggage.Color) + " чемодан. Теперь выбери тележку или буфер.";
            }
            GUI.backgroundColor = previous;
        }

        private void StoreSelectedInBuffer()
        {
            if (string.IsNullOrEmpty(_selectedBaggageId))
                return;

            LevelActionResult result = _session.TryStoreInBuffer(_selectedBaggageId);
            if (result.Succeeded)
            {
                _baggageProgress.Remove(_selectedBaggageId);
                _selectedBaggageId = null;
                _message = "Чемодан помещён в буфер.";
            }
            else
            {
                _message = result.Code == LevelActionCode.BufferFull
                    ? "Буфер переполнен! Уровень проигран."
                    : "Не удалось переместить чемодан: " + result.Code;
            }
        }

        private void SendSelectedToCart(int slot)
        {
            if (string.IsNullOrEmpty(_selectedBaggageId))
                return;

            bool fromBuffer = _session.Buffer.Contains(_selectedBaggageId);
            LevelActionResult result = fromBuffer
                ? _session.TrySendFromBuffer(_selectedBaggageId, slot)
                : _session.TrySendFromConveyor(_selectedBaggageId, slot);

            if (result.Succeeded)
            {
                _baggageProgress.Remove(_selectedBaggageId);
                _selectedBaggageId = null;
                _message = "Чемодан отправлен!";
            }
            else
            {
                _message = result.Code == LevelActionCode.WrongDestination
                    ? "Не тот цвет. Выбери подходящий рейс."
                    : "Не удалось отправить чемодан: " + result.Code;
            }

            if (_session.Status == LevelStatus.Won)
                _message = "Отличная работа! Все три рейса отправлены.";
        }

        private void RestartLevel()
        {
            _session = new LevelSession(LevelOneDefinition.Create());
            _session.Start();
            _baggageProgress.Clear();
            _selectedBaggageId = null;
            _spawnTimer = 0.5f;
            _message = "Нажми на чемодан, затем выбери подходящую тележку.";
        }

        private static Color ColorFor(BaggageColor color)
        {
            switch (color)
            {
                case BaggageColor.Red: return new Color(0.78f, 0.20f, 0.22f);
                case BaggageColor.Blue: return new Color(0.18f, 0.42f, 0.78f);
                case BaggageColor.Green: return new Color(0.18f, 0.58f, 0.36f);
                default: return new Color(0.82f, 0.62f, 0.12f);
            }
        }

        private static string ColorName(BaggageColor color)
        {
            switch (color)
            {
                case BaggageColor.Red: return "КРАСНЫЙ";
                case BaggageColor.Blue: return "СИНИЙ";
                case BaggageColor.Green: return "ЗЕЛЁНЫЙ";
                default: return "ЖЁЛТЫЙ";
            }
        }

        private static GUIStyle HeaderStyle()
        {
            return new GUIStyle(GUI.skin.label) { fontSize = 54, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
        }

        private static GUIStyle SectionStyle()
        {
            return new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
        }

        private static GUIStyle InfoStyle()
        {
            return new GUIStyle(GUI.skin.label) { fontSize = 29, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = Color.white } };
        }

        private static GUIStyle ButtonStyle()
        {
            return new GUIStyle(GUI.skin.button) { fontSize = 25, fontStyle = FontStyle.Bold, wordWrap = true };
        }

        private static GUIStyle CartStyle()
        {
            return new GUIStyle(GUI.skin.button) { fontSize = 23, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = Color.white } };
        }

        private static GUIStyle PanelStyle()
        {
            return new GUIStyle(GUI.skin.box);
        }
    }
}
