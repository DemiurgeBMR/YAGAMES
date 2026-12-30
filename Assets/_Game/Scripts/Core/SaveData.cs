using System;
using System.Collections.Generic;

namespace BaggageRush.Core
{
    /// <summary>
    /// Всё, что сохраняется между сессиями. Сериализуется через JsonUtility,
    /// поэтому используются поля и списки (словари JsonUtility не поддерживает).
    /// При изменении формата увеличивать CurrentVersion и добавлять миграцию в SaveSystem.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        public int coins;
        public int level = 1;
        public long passengers;
        public bool noAds;

        public long lastSeenUtcTicks;
        public long lastDailyClaimUtcTicks;
        public int dailyStreak;

        public bool soundOn = true;
        public bool musicOn = true;

        public List<IntEntry> upgrades = new List<IntEntry>();
        public List<IntEntry> boosters = new List<IntEntry>();

        public int GetUpgrade(string id)
        {
            EnsureCollections();
            return Get(upgrades, id);
        }

        public void SetUpgrade(string id, int value)
        {
            EnsureCollections();
            Set(upgrades, id, value);
        }

        public int GetBooster(string id)
        {
            EnsureCollections();
            return Get(boosters, id);
        }

        public void AddBooster(string id, int amount)
        {
            EnsureCollections();
            Set(boosters, id, Get(boosters, id) + amount);
        }

        /// <summary>
        /// Восстанавливает коллекции, отсутствующие в старых/частичных JSON-сохранениях,
        /// и удаляет некорректные элементы, чтобы чтение и изменение данных были безопасны.
        /// </summary>
        internal void EnsureCollections()
        {
            if (upgrades == null)
                upgrades = new List<IntEntry>();
            if (boosters == null)
                boosters = new List<IntEntry>();

            upgrades.RemoveAll(entry => entry == null || string.IsNullOrWhiteSpace(entry.key));
            boosters.RemoveAll(entry => entry == null || string.IsNullOrWhiteSpace(entry.key));
        }

        static int Get(List<IntEntry> list, string key)
        {
            if (list == null || string.IsNullOrWhiteSpace(key))
                return 0;

            foreach (var entry in list)
            {
                if (entry != null && entry.key == key)
                    return entry.value;
            }

            return 0;
        }

        static void Set(List<IntEntry> list, string key, int value)
        {
            if (list == null || string.IsNullOrWhiteSpace(key))
                return;

            foreach (var entry in list)
            {
                if (entry == null || entry.key != key)
                    continue;

                entry.value = value;
                return;
            }

            list.Add(new IntEntry { key = key, value = value });
        }
    }

    [Serializable]
    public sealed class IntEntry
    {
        public string key;
        public int value;
    }
}
