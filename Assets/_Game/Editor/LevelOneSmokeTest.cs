#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using BaggageRush.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BaggageRush.EditorTools
{
    /// <summary>Smoke-тесты модели первого уровня, запускаемые из меню Unity Editor.</summary>
    public static class LevelOneSmokeTest
    {
        [MenuItem("YAGAMES/5. Проверить логику уровня 1", priority = 5)]
        public static void Run()
        {
            try
            {
                Require(LevelOneDefinition.Create().IsValid, "Конфигурация уровня 1 не прошла проверку.");
                RunTutorialScenario();
                RunInvalidDropScenario();
                RunHeavyBufferScenario();

                Debug.Log("Baggage Rush: все smoke-тесты прошли успешно.");
                EditorUtility.DisplayDialog("Проверка пройдена",
                    "16 чемоданов отправили 4 рейса.\n"
                    + "Неправильная тележка не забирает чемодан.\n"
                    + "Тяжёлый чемодан занимает две единицы буфера.",
                    "Отлично");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Ошибка проверки", exception.Message, "Закрыть");
            }
        }

        static void RunTutorialScenario()
        {
            LevelSession session = new LevelSession(LevelOneDefinition.Create());
            session.Start();

            for (int index = 0; index < 16; index++)
            {
                session.Advance(2.5f);
                string id = "L01-B" + (index + 1).ToString("00");
                BaggageItem baggage = session.FindBaggage(id);
                Require(baggage != null, "Не появился чемодан " + id + ".");

                if (index == 1)
                {
                    Require(session.TryBeginDrag(id).Succeeded, "Не удалось взять первый IST.");
                    Require(session.TryDropInBuffer().Succeeded, "Первый IST не попал в буфер.");
                    continue;
                }

                if (index == 14)
                {
                    BaggageItem buffered = session.Buffer.Items.Count > 0 ? session.Buffer.Items[0] : null;
                    Require(buffered != null && buffered.AirportCode == "IST", "В буфере должен находиться ранний IST.");
                    Require(session.TryBeginDrag(buffered.Id).Succeeded, "Не удалось взять IST из буфера.");
                    Require(session.TryDropOnCart(0).Succeeded, "Не удалось отправить IST из буфера.");
                }

                int slot = baggage.AirportCode == "AER" ? 0
                    : baggage.AirportCode == "KZN" ? 1
                    : baggage.AirportCode == "LED" ? 2 : 0;

                Require(session.TryBeginDrag(id).Succeeded, "Не удалось взять " + id + ".");
                LevelActionResult result = session.TryDropOnCart(slot);
                Require(result.Succeeded, "Не удалось отправить " + id + ": " + result.Code + ".");

                if (index == 10)
                    Require(session.CompleteDepartureAnimation(0), "Следующий рейс IST не появился.");
                if (index == 12)
                    Require(session.CompleteDepartureAnimation(1), "Не завершилось отправление KZN.");
                if (index == 13)
                    Require(session.CompleteDepartureAnimation(2), "Не завершилось отправление LED.");
            }

            Require(session.Status == LevelStatus.Won, "Уровень не завершился победой.");
            Require(session.CompletedFlights == 4, "Должно быть отправлено ровно четыре рейса.");
            Require(session.Buffer.UsedUnits == 0, "После победы буфер должен быть очищен.");
        }

        static void RunInvalidDropScenario()
        {
            LevelSession session = new LevelSession(LevelOneDefinition.Create());
            session.Start();
            session.Advance(2.5f);
            BaggageItem first = session.ConveyorBaggage[0];

            Require(session.TryBeginDrag(first.Id).Succeeded, "Не удалось начать тест неправильного перетаскивания.");
            LevelActionResult result = session.TryDropOnCart(1);
            Require(result.Code == LevelActionCode.WrongDestination, "Неправильная тележка должна отклонить чемодан.");
            Require(session.Status == LevelStatus.Playing, "Неправильная попытка не должна проигрывать уровень.");
            Require(session.FindBaggage(first.Id) != null, "Чемодан не должен теряться после отказа.");
            Require(!session.HasActiveDrag, "После отказа перетаскивание должно завершиться.");
        }

        static void RunHeavyBufferScenario()
        {
            var airports = new List<AirportDefinition> { new AirportDefinition("AER", "Сочи", "#E66D62") };
            var flights = new List<FlightDefinition> { new FlightDefinition("F-AER", "AER") };
            var baggage = new List<BaggageDefinition>
            {
                new BaggageDefinition("HEAVY-01", "AER", BaggageKind.Heavy),
                new BaggageDefinition("AER-02", "AER"),
                new BaggageDefinition("AER-03", "AER"),
                new BaggageDefinition("AER-04", "AER")
            };
            var definition = new LevelDefinition("heavy-test", "Сочи", 1, 4, 6, 5,
                2.5f, 14f, airports, flights, new List<FlightDefinition>(), baggage);

            Require(definition.IsValid, "Тестовая конфигурация тяжёлого багажа некорректна.");
            LevelSession session = new LevelSession(definition);
            session.Start();
            session.Advance(2.5f);
            BaggageItem heavy = session.ConveyorBaggage[0];

            Require(heavy.BufferUnits == 2, "Тяжёлый чемодан должен занимать две единицы.");
            Require(session.TryBeginDrag(heavy.Id).Succeeded, "Не удалось взять тяжёлый чемодан.");
            Require(session.TryDropInBuffer().Succeeded, "Тяжёлый чемодан не попал в буфер.");
            Require(session.Buffer.UsedUnits == 2 && session.Buffer.FreeUnits == 4,
                "Неверно посчитана занятость буфера после тяжёлого багажа.");
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif