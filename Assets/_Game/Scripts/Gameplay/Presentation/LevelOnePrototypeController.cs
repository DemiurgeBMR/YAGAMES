using BaggageRush.Core;
using UnityEngine;

namespace BaggageRush.Gameplay
{
    /// <summary>
    /// Временное представление уровня на стандартном IMGUI.
    /// Доменные правила находятся в LevelSession; здесь только отрисовка и ввод.
    /// </summary>
    public sealed class LevelOnePrototypeController : MonoBehaviour
    {
        const float DesignWidth = 1080f;
        const float DesignHeight = 1920f;
        const float BagWidth = 116f;
        const float BagHeight = 116f;

        [SerializeField] Font font;

        LevelSession _session;
        GUIStyle _titleStyle;
        GUIStyle _sectionStyle;
        GUIStyle _bodyStyle;
        GUIStyle _smallStyle;
        GUIStyle _buttonStyle;
        GUIStyle _bagStyle;
        GUIStyle _cartCodeStyle;

        readonly float[] _departureTimers = new float[3];
        Vector2 _dragPointer;
        bool _pointerHeld;
        string _selectedBaggageId;
        string _message = "Перетащи чемодан прямо в нужную тележку или в буфер.";

        float Scale => Mathf.Min(Screen.height / DesignHeight, Screen.width / DesignWidth);
        float OffsetX => (Screen.width / Scale - DesignWidth) * 0.5f;

        void Start()
        {
            _session = new LevelSession(LevelOneDefinition.Create());
            _session.Start();
        }

        void Update()
        {
            if (_session == null) return;

            if (GamePause.IsPaused) _session.Pause();
            else _session.Resume();

            float delta = Time.unscaledDeltaTime;
            _session.Advance(delta);
            if (_session.Status == LevelStatus.Playing)
                AdvanceDepartureAnimations(delta);

            ProcessPointerInput();
        }

        void ProcessPointerInput()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            Vector2 pointer;
            if (TryGetPointerBegan(out pointer))
            {
                _dragPointer = pointer;
                _pointerHeld = true;

                string baggageId = HitTestBaggage(pointer);
                if (!string.IsNullOrEmpty(baggageId))
                {
                    LevelActionResult result = _session.TryBeginDrag(baggageId);
                    if (result.Succeeded)
                    {
                        _selectedBaggageId = baggageId;
                        _message = "Перемести чемодан в подходящую тележку или в буфер.";
                    }
                    else
                    {
                        _message = MessageFor(result.Code);
                    }
                }
            }

            if (_pointerHeld)
            {
                Vector2 current;
                if (TryGetPointerPosition(out current))
                    _dragPointer = current;

                if (TryGetPointerEnded(out pointer))
                {
                    _dragPointer = pointer;
                    if (_session.HasActiveDrag)
                    {
                        int cartSlot = HitTestCart(pointer);
                        if (cartSlot >= 0)
                        {
                            LevelActionResult result = _session.TryDropOnCart(cartSlot);
                            _message = result.Succeeded ? "Чемодан отправлен в рейс." : MessageFor(result.Code);
                            if (result.Succeeded) _selectedBaggageId = null;
                        }
                        else if (HitTestBuffer(pointer))
                        {
                            LevelActionResult result = _session.TryDropInBuffer();
                            _message = result.Succeeded ? "Чемодан помещён в буфер." : MessageFor(result.Code);
                            if (result.Succeeded) _selectedBaggageId = null;
                        }
                        else
                        {
                            _session.CancelDrag();
                            _message = "Перетаскивание отменено. Чемодан вернулся на исходное место.";
                        }
                    }
                    _pointerHeld = false;
                }
            }
#else
            // Для этого временного контроллера в Player Settings нужен Input Manager (Old) или Both.
#endif
        }

        bool TryGetPointerBegan(out Vector2 designPosition)
        {
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    designPosition = ToDesignPosition(touch.position);
                    return true;
                }
            }
            if (Input.GetMouseButtonDown(0))
            {
                designPosition = ToDesignPosition(Input.mousePosition);
                return true;
            }
            designPosition = Vector2.zero;
            return false;
        }

        bool TryGetPointerPosition(out Vector2 designPosition)
        {
            if (Input.touchCount > 0)
            {
                designPosition = ToDesignPosition(Input.GetTouch(0).position);
                return true;
            }
            if (Input.GetMouseButton(0))
            {
                designPosition = ToDesignPosition(Input.mousePosition);
                return true;
            }
            designPosition = _dragPointer;
            return false;
        }

        bool TryGetPointerEnded(out Vector2 designPosition)
        {
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    designPosition = ToDesignPosition(touch.position);
                    return true;
                }
            }
            if (Input.GetMouseButtonUp(0))
            {
                designPosition = ToDesignPosition(Input.mousePosition);
                return true;
            }
            designPosition = Vector2.zero;
            return false;
        }

        Vector2 ToDesignPosition(Vector2 screenPosition)
        {
            float scale = Scale;
            return new Vector2(screenPosition.x / scale - OffsetX,
                (Screen.height - screenPosition.y) / scale);
        }

        void AdvanceDepartureAnimations(float delta)
        {
            for (int slot = 0; slot < 3; slot++)
            {
                FlightCart cart = _session.CartSlots[slot];
                if (cart == null || cart.Status != FlightCartStatus.Departing)
                {
                    _departureTimers[slot] = 0f;
                    continue;
                }

                if (_departureTimers[slot] <= 0f)
                    _departureTimers[slot] = 0.65f;

                _departureTimers[slot] -= delta;
                if (_departureTimers[slot] <= 0f)
                {
                    _session.CompleteDepartureAnimation(slot);
                    _departureTimers[slot] = 0f;
                }
            }
        }

        string HitTestBaggage(Vector2 point)
        {
            foreach (BaggageItem baggage in _session.ConveyorBaggage)
                if (BagRect(baggage).Contains(point)) return baggage.Id;

            int unitIndex = 0;
            foreach (BaggageItem baggage in _session.Buffer.Items)
            {
                if (BufferItemRect(unitIndex, baggage.BufferUnits).Contains(point))
                    return baggage.Id;
                unitIndex += baggage.BufferUnits;
            }
            return null;
        }

        Rect BagRect(BaggageItem baggage)
        {
            float x = 70f + baggage.ConveyorProgress * 780f;
            return new Rect(x, 790f, BagWidth, BagHeight);
        }

        Rect BufferItemRect(int startUnit, int units)
        {
            return new Rect(72f + startUnit * 130f, 1195f, 122f * units + 8f * (units - 1), 108f);
        }

        Rect CartRect(int slot) => new Rect(42f + slot * 334f, 230f, 320f, 270f);

        int HitTestCart(Vector2 point)
        {
            for (int slot = 0; slot < 3; slot++)
                if (CartRect(slot).Contains(point)) return slot;
            return -1;
        }

        bool HitTestBuffer(Vector2 point) => new Rect(42f, 1120f, 996f, 220f).Contains(point);

        void OnGUI()
        {
            if (_session == null) return;

            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            Color oldBackground = GUI.backgroundColor;
            float scale = Scale;
            float virtualWidth = Screen.width / scale;
            float left = OffsetX;

            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUI.color = new Color32(0x0F, 0x18, 0x29, 0xFF);
            GUI.DrawTexture(new Rect(0f, 0f, virtualWidth, DesignHeight), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(left + 42, 42, 996, 85), "БАГАЖ-МАСТЕР", TitleStyle());
            GUI.Label(new Rect(left + 42, 132, 996, 55),
                "РЕЙСЫ ОТПРАВЛЕНЫ: " + _session.CompletedFlights + " / " + _session.TargetCompletedFlights,
                BodyStyle());

            DrawCart(left, 0);
            DrawCart(left, 1);
            DrawCart(left, 2);

            GUI.Label(new Rect(left + 42, 555, 996, 55), "ЛЕНТА БАГАЖА", SectionStyle());
            GUI.Box(new Rect(left + 42, 620, 996, 360), GUIContent.none, PanelStyle());
            GUI.Label(new Rect(left + 68, 650, 930, 45),
                "Перетаскивай чемодан прямо в рейс или временно сохраняй его в буфере.",
                SmallStyle());

            foreach (BaggageItem baggage in _session.ConveyorBaggage)
            {
                if (_session.HasActiveDrag && baggage.Id == _session.ActiveDragBaggageId) continue;
                Rect bagRect = BagRect(baggage);
                bagRect.x += left;
                DrawBaggage(baggage, bagRect);
            }
            DrawDraggedBaggage();

            GUI.Label(new Rect(left + 42, 1030, 996, 55),
                "БУФЕР — " + _session.Buffer.UsedUnits + " / " + _session.Buffer.Capacity,
                SectionStyle());
            GUI.Box(new Rect(left + 42, 1095, 996, 245), GUIContent.none, PanelStyle());

            int unitIndex = 0;
            foreach (BaggageItem baggage in _session.Buffer.Items)
            {
                if (_session.HasActiveDrag && baggage.Id == _session.ActiveDragBaggageId)
                {
                    unitIndex += baggage.BufferUnits;
                    continue;
                }
                Rect bufferRect = BufferItemRect(unitIndex, baggage.BufferUnits);
                bufferRect.x += left;
                DrawBaggage(baggage, bufferRect);
                unitIndex += baggage.BufferUnits;
            }

            GUI.Label(new Rect(left + 42, 1370, 996, 76), _message, BodyStyle());
            DrawActionButtons(left);

            if (_session.Status == LevelStatus.Won || _session.Status == LevelStatus.Lost)
                DrawResultOverlay(left);
            else if (_session.Status == LevelStatus.Paused)
                GUI.Label(new Rect(left + 100, 800, 880, 120), "ПАУЗА", TitleStyle());

            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
            GUI.backgroundColor = oldBackground;
        }

        void DrawCart(float left, int slot)
        {
            Rect rect = CartRect(slot);
            rect.x += left;
            FlightCart cart = _session.CartSlots[slot];
            GUI.Box(rect, GUIContent.none, PanelStyle());

            if (cart == null)
            {
                GUI.Label(new Rect(rect.x + 12, rect.y + 85, rect.width - 24, 80),
                    "СЛОТ СВОБОДЕН", SectionStyle());
                return;
            }

            AirportDefinition airport = _session.Definition.FindAirport(cart.AirportCode);
            Color routeColor = ColorFor(airport != null ? airport.ColorHex : "#61718A");
            GUI.backgroundColor = routeColor;
            GUI.Box(new Rect(rect.x + 15, rect.y + 18, rect.width - 30, 80),
                cart.AirportCode, CartCodeStyle());
            GUI.backgroundColor = Color.white;

            GUI.Label(new Rect(rect.x + 12, rect.y + 110, rect.width - 24, 38),
                airport != null ? airport.CityName : cart.AirportCode, BodyStyle());
            GUI.Label(new Rect(rect.x + 12, rect.y + 154, rect.width - 24, 42),
                cart.BaggageCount + " / " + cart.Capacity + " ЧЕМОДАНА", BodyStyle());

            for (int i = 0; i < cart.Capacity; i++)
            {
                Rect pip = new Rect(rect.x + 25 + i * 68, rect.y + 211, 52, 18);
                GUI.backgroundColor = i < cart.BaggageCount ? routeColor : new Color(0.25f, 0.30f, 0.38f);
                GUI.Box(pip, GUIContent.none);
            }
            GUI.backgroundColor = Color.white;

            if (cart.Status == FlightCartStatus.Departing)
                GUI.Label(new Rect(rect.x + 12, rect.y + 235, rect.width - 24, 30), "ОТПРАВЛЯЕТСЯ...", SmallStyle());
            if (_session.HasActiveDrag && _session.CanDropOnCart(_session.ActiveDragBaggageId, slot))
                GUI.Label(new Rect(rect.x + 12, rect.y + 2, rect.width - 24, 24), "ПОДХОДИТ", SmallStyle());
        }

        void DrawBaggage(BaggageItem baggage, Rect rect)
        {
            AirportDefinition airport = _session.Definition.FindAirport(baggage.AirportCode);
            Color old = GUI.backgroundColor;
            GUI.backgroundColor = ColorFor(airport != null ? airport.ColorHex : "#61718A");
            string label = baggage.VisibleAirportCode;
            switch (baggage.Kind)
            {
                case BaggageKind.Heavy: label += "\n25 KG"; break;
                case BaggageKind.Vip: label += "\nVIP ★"; break;
                case BaggageKind.Fragile: label += "\nХРУПКОЕ"; break;
                case BaggageKind.PetCarrier: label += "\nПИТОМЕЦ"; break;
                case BaggageKind.Suspicious:
                    if (!baggage.IsInspected) label += "\nРЕНТГЕН";
                    break;
                case BaggageKind.Mislabelled:
                    if (!baggage.IsTagCorrected) label += "\nБИРКА!";
                    break;
            }
            GUI.Box(rect, label, BagStyle());
            GUI.backgroundColor = old;
        }

        void DrawDraggedBaggage()
        {
            if (!_session.HasActiveDrag) return;
            BaggageItem baggage = _session.ActiveDragBaggage;
            if (baggage == null) return;
            DrawBaggage(baggage, new Rect(_dragPointer.x + OffsetX - BagWidth * 0.5f,
                _dragPointer.y - BagHeight * 0.5f, BagWidth, BagHeight));
        }

        void DrawActionButtons(float left)
        {
            float y = 1510f;
            if (!string.IsNullOrEmpty(_selectedBaggageId))
            {
                BaggageItem selected = _session.FindBaggage(_selectedBaggageId);
                if (selected != null && selected.Kind == BaggageKind.Suspicious && !selected.IsInspected)
                {
                    if (GUI.Button(new Rect(left + 42, y, 996, 90), "РЕНТГЕН", ButtonStyle()))
                    {
                        LevelActionResult result = _session.TryScanSuspicious(selected.Id);
                        _message = result.Succeeded ? "Проверка завершена. Код направления открыт." : MessageFor(result.Code);
                    }
                    return;
                }
                if (selected != null && selected.Kind == BaggageKind.Mislabelled && !selected.IsTagCorrected)
                {
                    if (GUI.Button(new Rect(left + 42, y, 996, 90), "ПЕРЕВЕСИТЬ БИРКУ", ButtonStyle()))
                    {
                        LevelActionResult result = _session.TryCorrectMislabelledTag(selected.Id);
                        _message = result.Succeeded ? "Бирка исправлена. Теперь виден правильный код." : MessageFor(result.Code);
                    }
                    return;
                }
            }

            string[] labels = { "МАГНИТ", "ЗАМОРОЗКА", "+1 СЛОТ", "МИКС" };
            float width = 228f;
            float gap = 18f;
            for (int i = 0; i < labels.Length; i++)
            {
                Rect rect = new Rect(left + 42 + i * (width + gap), y, width, 90);
                if (!GUI.Button(rect, labels[i], ButtonStyle())) continue;

                LevelActionResult result;
                switch (i)
                {
                    case 0:
                        result = _session.TryUseMagnet();
                        _message = result.Succeeded ? "Магнит отправил подходящий багаж." : "Сейчас нет багажа для сортировки магнитом.";
                        break;
                    case 1:
                        result = _session.TryActivateFreeze();
                        _message = result.Succeeded ? "Лента заморожена на 10 секунд." : MessageFor(result.Code);
                        break;
                    case 2:
                        result = _session.TryActivateExtraBufferSlot();
                        _message = result.Succeeded ? "Буфер увеличен до 7 единиц." : "Дополнительный слот уже использован.";
                        break;
                    default:
                        result = _session.TryMixCartPositions();
                        _message = result.Succeeded ? "Позиции тележек перемешаны." : MessageFor(result.Code);
                        break;
                }
            }
            GUI.Label(new Rect(left + 42, 1620, 996, 45), "В тестовой сцене бустеры не расходуют инвентарь.", SmallStyle());
        }

        void DrawResultOverlay(float left)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.82f);
            GUI.DrawTexture(new Rect(left, 0, DesignWidth, DesignHeight), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Box(new Rect(left + 110, 710, 860, 430), GUIContent.none, PanelStyle());
            string heading = _session.Status == LevelStatus.Won ? "УРОВЕНЬ ПРОЙДЕН!" : "БУФЕР ПЕРЕПОЛНЕН";
            GUI.Label(new Rect(left + 140, 770, 800, 100), heading, TitleStyle());
            GUI.Label(new Rect(left + 140, 890, 800, 70),
                "Отправлено рейсов: " + _session.CompletedFlights + " / " + _session.TargetCompletedFlights,
                BodyStyle());

            if (_session.Status == LevelStatus.Lost && !_session.SecondChanceUsed)
            {
                if (GUI.Button(new Rect(left + 160, 990, 360, 85), "ВТОРОЙ ШАНС", ButtonStyle()))
                {
                    LevelActionResult result = _session.TryUseSecondChance();
                    _message = result.Succeeded ? "Чемоданы возвращаются на ленту." : "Второй шанс недоступен.";
                }
                if (GUI.Button(new Rect(left + 560, 990, 360, 85), "НАЧАТЬ ЗАНОВО", ButtonStyle()))
                    RestartLevel();
            }
            else if (GUI.Button(new Rect(left + 330, 990, 420, 85), "ПОВТОРИТЬ УРОВЕНЬ", ButtonStyle()))
            {
                RestartLevel();
            }
        }

        void RestartLevel()
        {
            _session = new LevelSession(LevelOneDefinition.Create());
            _session.Start();
            _selectedBaggageId = null;
            _pointerHeld = false;
            _message = "Перетащи чемодан прямо в нужную тележку или в буфер.";
            for (int i = 0; i < _departureTimers.Length; i++) _departureTimers[i] = 0f;
        }

        GUIStyle TitleStyle()
        {
            if (_titleStyle == null) _titleStyle = MakeStyle(54, FontStyle.Bold, TextAnchor.MiddleCenter);
            return _titleStyle;
        }

        GUIStyle SectionStyle()
        {
            if (_sectionStyle == null) _sectionStyle = MakeStyle(31, FontStyle.Bold, TextAnchor.MiddleLeft);
            return _sectionStyle;
        }

        GUIStyle BodyStyle()
        {
            if (_bodyStyle == null) _bodyStyle = MakeStyle(25, FontStyle.Bold, TextAnchor.MiddleCenter);
            return _bodyStyle;
        }

        GUIStyle SmallStyle()
        {
            if (_smallStyle == null) _smallStyle = MakeStyle(17, FontStyle.Normal, TextAnchor.MiddleCenter);
            return _smallStyle;
        }

        GUIStyle ButtonStyle()
        {
            if (_buttonStyle == null) _buttonStyle = MakeStyle(22, FontStyle.Bold, TextAnchor.MiddleCenter);
            return _buttonStyle;
        }

        GUIStyle BagStyle()
        {
            if (_bagStyle == null) _bagStyle = MakeStyle(20, FontStyle.Bold, TextAnchor.MiddleCenter);
            return _bagStyle;
        }

        GUIStyle CartCodeStyle()
        {
            if (_cartCodeStyle == null) _cartCodeStyle = MakeStyle(34, FontStyle.Bold, TextAnchor.MiddleCenter);
            return _cartCodeStyle;
        }

        GUIStyle MakeStyle(int size, FontStyle weight, TextAnchor alignment)
        {
            return new GUIStyle(GUI.skin.box)
            {
                font = font,
                fontSize = size,
                fontStyle = weight,
                alignment = alignment,
                wordWrap = true,
                normal = { textColor = Color.white }
            };
        }

        static Color ColorFor(string hex)
        {
            Color color;
            return ColorUtility.TryParseHtmlString(hex, out color) ? color : new Color(0.35f, 0.42f, 0.52f);
        }

        static GUIStyle PanelStyle() => new GUIStyle(GUI.skin.box);

        static string MessageFor(LevelActionCode code)
        {
            switch (code)
            {
                case LevelActionCode.WrongDestination: return "Этот чемодан предназначен для другого аэропорта.";
                case LevelActionCode.CartUnavailable: return "Эта тележка сейчас не может принять чемодан.";
                case LevelActionCode.BufferFull: return "В буфере недостаточно свободного места. Чемодан возвращён.";
                case LevelActionCode.BaggageNotReady: return "Сначала нужно проверить этот чемодан.";
                case LevelActionCode.DragAlreadyActive: return "Сначала закончи текущее перетаскивание.";
                default: return "Действие сейчас недоступно: " + code;
            }
        }
    }
}