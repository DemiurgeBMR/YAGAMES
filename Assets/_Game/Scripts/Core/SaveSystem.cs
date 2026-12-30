using System;
using BaggageRush.Platform;
using UnityEngine;

namespace BaggageRush.Core
{
    /// <summary>
    /// Держит SaveData в памяти и пишет её в хранилище не чаще FlushInterval.
    /// Не перезаписывает повреждённое или созданное более новой версией игры сохранение.
    /// </summary>
    public sealed class SaveSystem
    {
        const float FlushInterval = 3f;

        readonly ISaveStorage storage;
        bool dirty;
        bool writesBlocked;
        float lastFlushTime = float.NegativeInfinity;

        public SaveData Data { get; private set; } = new SaveData();
        public bool IsWriteBlocked => writesBlocked;
        public event Action Changed;

        public SaveSystem(ISaveStorage storage)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        public void Load(Action onLoaded)
        {
            storage.Load(json =>
            {
                dirty = false;
                SaveData loaded;
                bool migrated;
                string error;

                if (TryParseAndMigrate(json, out loaded, out migrated, out error))
                {
                    Data = loaded;
                    writesBlocked = false;
                    // Мигрированное сохранение будет записано в новом формате при ближайшем Flush.
                    dirty = migrated;
                }
                else
                {
                    // Не затираем неизвестные/повреждённые данные автоматически.
                    Data = new SaveData();
                    writesBlocked = true;
                    Debug.LogError("Сохранение не загружено и защищено от перезаписи: " + error
                        + " Чтобы начать заново, используй явную команду сброса прогресса.");
                }

                Changed?.Invoke();
                onLoaded?.Invoke();
            });
        }

        public void MarkDirty()
        {
            if (!writesBlocked)
                dirty = true;

            Changed?.Invoke();
        }

        public void Tick()
        {
            if (!writesBlocked && dirty && Time.unscaledTime - lastFlushTime >= FlushInterval)
                Flush();
        }

        public void Flush()
        {
            if (writesBlocked || !dirty)
                return;

            try
            {
                storage.Save(JsonUtility.ToJson(Data));
                dirty = false;
                lastFlushTime = Time.unscaledTime;
            }
            catch (Exception exception)
            {
                // Сохраняем dirty=true, чтобы следующая попытка могла повторить запись.
                Debug.LogError("Не удалось сохранить прогресс. Повторная попытка будет выполнена позже: "
                    + exception.Message);
            }
        }

        /// <summary>
        /// Явный сброс — единственное действие, которое разрешает заменить повреждённое
        /// или созданное более новой версией игры сохранение пустым прогрессом.
        /// </summary>
        public void ResetProgress()
        {
            Data = new SaveData();
            writesBlocked = false;
            dirty = true;
            Flush();
            Changed?.Invoke();
        }

        static bool TryParseAndMigrate(
            string json,
            out SaveData data,
            out bool migrated,
            out string error)
        {
            data = new SaveData();
            migrated = false;
            error = null;

            if (string.IsNullOrWhiteSpace(json))
                return true;

            try
            {
                SaveData parsed = JsonUtility.FromJson<SaveData>(json);
                if (parsed == null)
                {
                    error = "JSON не содержит данных сохранения.";
                    return false;
                }

                if (parsed.version < 0)
                {
                    error = "У сохранения некорректный номер версии: " + parsed.version + ".";
                    return false;
                }

                if (parsed.version > SaveData.CurrentVersion)
                {
                    error = "Версия сохранения " + parsed.version
                        + " новее поддерживаемой версией игры " + SaveData.CurrentVersion + ".";
                    return false;
                }

                while (parsed.version < SaveData.CurrentVersion)
                {
                    switch (parsed.version)
                    {
                        case 0:
                            MigrateVersion0To1(parsed);
                            migrated = true;
                            break;
                        default:
                            error = "Нет миграции из версии сохранения " + parsed.version + ".";
                            return false;
                    }
                }

                parsed.EnsureCollections();
                if (parsed.level < 1)
                    parsed.level = 1;

                data = parsed;
                return true;
            }
            catch (Exception exception)
            {
                error = "Не удалось разобрать JSON: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Версия 0 — сохранения без явного номера формата. Известные поля сохраняются,
        /// недостающие коллекции восстанавливаются, отсутствующий уровень становится первым.
        /// </summary>
        static void MigrateVersion0To1(SaveData data)
        {
            data.EnsureCollections();
            if (data.level < 1)
                data.level = 1;

            data.version = 1;
        }
    }
}
