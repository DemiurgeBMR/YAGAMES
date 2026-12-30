# Багаж-мастер (Baggage Rush)

2D-головоломка про сортировку багажа в аэропорту. Unity 6, первая площадка — **Яндекс Игры** (WebGL), затем RuStore и Google Play.

![Макеты экранов](docs/mockups/0-overview.png)

- Дизайн, монетизация и план — [docs/PLAN.md](docs/PLAN.md)
- Полная спецификация механик — [docs/GAMEPLAY_SPEC.md](docs/GAMEPLAY_SPEC.md)
- Реализация игрового ядра — [docs/GAMEPLAY_IMPLEMENTATION.md](docs/GAMEPLAY_IMPLEMENTATION.md)
- Архитектура и правила работы ИИ — [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) и [AGENTS.md](AGENTS.md)
- Макеты экранов — [docs/mockups](docs/mockups)

## Структура

    Assets/_Game/
      Scripts/
        Core/          запуск игры, сервисы, сохранения, пауза
        Platform/      интерфейсы платформ и заглушки для редактора
        Monetization/  правила показа рекламы и выдачи покупок
        Debug/         временная панель отдельной диагностической сцены
        Gameplay/
          Domain/      игровая модель без зависимости от Unity
          Presentation/ временное представление и ввод
      Editor/          меню YAGAMES и генераторы тестовых сцен
      Fonts/           Rubik, лицензия OFL
    docs/              спецификация, архитектура, план и макеты
    tools/             compile-check и генерация Unity .meta

## Подготовка проекта Unity

Нужны Unity Hub, Unity 6 с шаблоном **Universal 2D** и Git.

1. В Unity Hub создай проект Universal 2D, например в E:\UnityProjects\YAGAMES. Дождись первого открытия редактора и закрой Unity.
2. Пока изменения находятся в Pull Request, для тестирования ветки игрового ядра выполни в PowerShell из папки проекта:

       git init
       git remote add origin https://github.com/DemiurgeBMR/YAGAMES.git
       git fetch origin feature/gameplay-core-v2
       git checkout -b feature/gameplay-core-v2 FETCH_HEAD

   Если Unity-шаблон создал собственный .gitignore, а Git сообщает, что он будет перезаписан, сначала переименуй его, например в .gitignore.unity-backup. Не удаляй папки Packages и ProjectSettings, созданные Unity.
3. Открой проект в Unity и дождись импорта скриптов. Проверь окно Console: в нём не должно быть ошибок компиляции.
4. В меню **YAGAMES**:
   - **1. Настроить проект под WebGL** — настройки WebGL и define YANDEX_GAMES;
   - **2. Собрать основную сцену Main** — создаёт основную стартовую сцену проекта;
   - **3. Создать диагностическую сцену сервисов** — отдельная проверка сохранений и платформенных заглушек;
   - **4. Создать сцену тестового уровня 1** — создаёт Assets/_Game/Scenes/Level01.unity;
   - **5. Проверить логику уровня 1** — запускает проверки игрового ядра без Play Mode.
5. Открой Assets/_Game/Scenes/Level01.unity и нажми Play. Для этого временного прототипа в Project Settings → Player → Active Input Handling должно быть выбрано Input Manager (Old) или Both. После изменения Unity может попросить перезапустить редактор.

## Проверка кода без Unity

Если установлен .NET SDK 8, запусти:

    tools/compile-check/check.sh

Скрипт проверяет Player- и Editor-наборы скриптов против эталонных сборок Unity из NuGet. Это вспомогательная проверка, не замена компиляции в Unity 6. Любая ошибка сборки завершает скрипт ненулевым кодом.

## Как работаем

1. Изменения готовятся в отдельной ветке и оформляются Pull Request.
2. После проверки PR вливается в main; локальная копия обновляется через git pull.
3. В Unity проверяются Console, Play Mode и необходимые платформенные сборки. Если что-то не так, сохраняются текст ошибки и скриншот.

Не добавляй в Git папки Library, Temp, Obj и другие генерируемые Unity-файлы. Сцены, настройки, исходники и .meta должны храниться в репозитории.
