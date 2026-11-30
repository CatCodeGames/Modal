# ModalDemo
[English](README.md) | Русский

Техническое демо переиспользуемого модуля модальных окон для Unity. Модуль управляет показом и жизненным циклом окон.

Модуль находится в `Assets/Modals`, демо-сцена и примеры — в `Assets/Demo`.

- **Простой и универсальный API.** Вызов и управление окном построены на базовых средствах C# и не требуют `async`/`await` в вызывающем коде.
- **Архитектура MVP.** Рабочая логика отделена от визуального представления и связана через тонкий `Presenter`.
- **Ядро на чистом C#.** Логика сервиса, жизненного цикла и фабрик не зависит от `UnityEngine`.
- **Загрузка через Addressables.** Префабы окон загружаются по требованию через `Addressables` в отдельной опциональной сборке.
- **Подмена визуала.** Одна логика и фабрика могут открывать разные префабы в зависимости от запроса.
- **Контракты на интерфейсах.** Сцена, фабрики и экземпляры окон описаны интерфейсами — их легко заменять и подменять в тестах.

## Использование

```csharp
// Показать окно, которое закроет себя само (например, по кнопке OK / Cancel).
modals.Show(
    new MessageWindowRequest(model, MessageWindowStyle.Alert),
    mode: ModalShowMode.Push);

// Дождаться конкретной стадии (Open, Closed и т.д.).
// При выходе из блока или отмене ct сработает Dispose и окно мягко закроется.
var status = new EventValue<ModalStatus>(default, NotificationMode.OnChange);
using var modal = modals.Show(request, s => status.Value = s);

await status.WaitAsync(static s => s.Lifecycle == ModalLifecycleState.Open, ct);
await status.WaitAsync(static s => s.Lifecycle == ModalLifecycleState.Closed, ct);
```

## Публичный API (`IModalService`)

| Метод / тип | Описание |
|---|---|
| `Show(request, onStatusChanged, mode)` | Ставит окно в очередь и возвращает `ModalHandle`. Колбэк статуса необязателен. |
| `ModalHandle` | `struct : IDisposable`. `Dispose()` отправляет мягкий запрос закрытия (`CloseReason.Handle`). |
| `ModalStatus` | Текущая стадия (`Queued`, `Loading`, `Showing`, `Open`, `Closing`, `Closed`) и причина (`Self`, `Handle`, `QueueCleared`, `Force`, `Failed`). |
| `ModalShowMode` | `Enqueue` (FIFO, ждёт пустую сцену) / `Push` (LIFO, поверх открытых окон). |
| `IsActive` | `IReadOnlyEventValue<bool>` — `true`, пока есть хотя бы одно окно в очереди или на сцене. |
| `TryHandleBack()` | Обработка Esc / клика вне окна: `Handled`, `Blocked` или `NotHandled`. |
| `ClearQueue()` / `CloseAll()` | Очистить очередь / мягко закрыть все окна. |
| `ForceCloseAll()` | Мгновенно закрыть все окна, игнорируя `IsBusy` и анимации. |

## Устройство

```text
Caller          modals.Show(request, onStatus)
   │
ModalService    очередь + последовательный цикл: load → show → wait → hide
   │
ModalWindow     жизненный цикл и статус одного окна
   │
 ┌─┴────────────────┐
Factories          Stage
request → prefab    слои, затемнение и анимации переходов
   │                │
   └──── ModalInstance (ModalShell + Presenter) ────┘
               │
        MVP: Model → Presenter → View
```

- **ModalService** — хранит очередь (`Enqueue` / `Push`) и выполняет все переходы последовательно в одном цикле.
- **ModalWindow** — ведёт жизненный цикл и `ModalStatus` одного окна; принимает закрытие от `ModalHandle`, `Presenter` или сервиса (побеждает первый запрос).
- **MVP** — `Model` (данные, не знает про `Modals`), `Presenter` (поведение, `IsBusy`, запросы на закрытие), `View` (только UI).
- **ModalStage / ModalShell** — слои `Active`, `Transition`, `Passive`, интерактивность и эффекты на [StatefulEffects](https://github.com/CatCodeGames/StatefulEffects).
- **Factories** — `ModalFactoryRegistry` находит фабрику по типу запроса. Фабрика загружает префаб, создаёт `Presenter` и освобождает ресурсы в `IModalInstance.Dispose()`.

## Требования

Unity 6 (6000.6), Addressables, URP.  
Зависимости: [UniTask](https://github.com/Cysharp/UniTask), [LitMotion](https://github.com/annulusgames/LitMotion), [EventPrimitives](https://github.com/CatCodeGames/EventPrimitives), [StatefulEffects](https://github.com/CatCodeGames/StatefulEffects).

## Документация модуля

- API и подключение: [`Assets/Modals/README.md`](Assets/Modals/README.md)
- Внутреннее устройство и инварианты: [`Assets/Modals/ARCHITECTURE.md`](Assets/Modals/ARCHITECTURE.md)

## Лицензия

MIT
