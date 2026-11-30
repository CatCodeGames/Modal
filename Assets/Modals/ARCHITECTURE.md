# Modals — Архитектура и инварианты

Документ для разработчиков и AI-агентов, которые **изменяют, отлаживают или расширяют сам модуль `Modals`**.

По использованию публичного API и добавлению новых окон смотрите [`README.md`](README.md).

---

## 1. Структура сборок и границы зависимостей

```text
CatCode.Modals.Addressables (опциональная сборка)
   └── Addressables/          ──► CatCode.Modals, Unity.Addressables, UniTask.Addressables

CatCode.Modals (основная сборка)
   ├── Runtime/Service/       ──► Pure C# + UniTask + EventPrimitives (без UnityEngine)
   ├── Runtime/Mvp/           ──► Pure C# + EventPrimitives (без UnityEngine)
   ├── Runtime/Factories/     ──► Pure C# + UniTask (без UnityEngine)
   ├── Runtime/Presentation/  ──► UnityEngine, UnityEngine.UI, StatefulEffects, EventPrimitives
   ├── Runtime/Stage/         ──► UnityEngine, StatefulEffects, UniTask
   └── Runtime/Effects/       ──► UnityEngine, LitMotion, StatefulEffects
```

### Карта файлов

| Папка | Типы | Ответственность |
|---|---|---|
| `Runtime/Service/` | `IModalService`, `ModalService`, `ModalWindow`, `ModalQueue`, `ModalHandle`, `ModalStatus`, `ModalEnums` | Очередь, последовательный цикл, жизненный цикл и статус каждого окна. |
| `Runtime/Mvp/` | `IModalView`, `IModalPresenter`, `ModalPresenter<TModel, TView>` | Контракт `Presenter`: фазы (`Init`/`Activate`/`Deactivate`/`Dispose`), `IsBusy`, `IsCloseRequested`, `TryHandleBack`. |
| `Runtime/Factories/` | `IModalRequest`, `IModalFactory<T>`, `IModalFactoryRegistry`, `ModalFactoryRegistry`, `IModalInstance`, `ModalInstance` | Поиск фабрики по типу запроса и аренда пары `(IModalShell, IModalPresenter)` с идемпотентным `Dispose`. |
| `Runtime/Presentation/` | `IModalContainer`, `ModalContainer<TView>`, `IModalShell`, `ModalShell`, `ModalShellContext`, `IModalShellContextReceiver` | Визуальная оболочка префаба: интерактивность, эффекты, передача `ModalShellContext`. |
| `Runtime/Stage/` | `IModalStage`, `ModalStage`, `ModalStageView`, `ModalStageLayout`, `StageLayer`, `SingleShellLayer`, `ShellStackLayer` | Слои (`Active`, `Transition`, `Passive`), нормализация `RectTransform`, переходы и затемнение фона. |
| `Runtime/Effects/` | `CanvasGroupFadeShowHide`, `StageDimCrossfade` | Базовые `MonoShowHide`-эффекты для сцены и окон. |
| `Addressables/` | `AddressablesContainerLoader`, `AddressablesModalFactory<...>`, `ModalContainerReference<T>` | Асинхронная загрузка и освобождение префабов через Addressables без утечек при отмене. |

---

## 2. Владение и источники истины (Single Source of Truth)

1. **Порядок окон** — только `ModalService` + `ModalQueue`.
2. **Статус и жизненный цикл одного окна** — только `ModalWindow`:
   - Единственный писатель `ModalStatus`.
   - `CloseReason` записывается один раз (побеждает первый запрос); повторные `RequestClose` игнорируются.
   - Исключение из `onStatusChanged` перехватывается в `Publish` и передаётся в `UniTask.FromException(ex).Forget()`, чтобы не сломать цикл сервиса.
3. **Готовность к закрытию и занятость** — `IModalPresenter` (`IsCloseRequested`, `IsBusy`).
4. **Слои, интерактивность и эффекты** — `ModalStage` + `ModalShell`.
5. **Ресурсы экземпляра окна** — `IModalFactory<T>` через `IModalInstance.Dispose()`.

---

## 3. Цикл `ModalService` и обработка ошибок

### Последовательный цикл (`RunLoopAsync` → `StepAsync`)

Параллельных переходов нет. Все операции выполняются строго по одной в `RunLoopAsync`:

1. Если активное окно (`_stage.GetLayer(shell) == StageLayer.Active`) имеет `IsCloseRequested`:
   - `active.HideAsync(ct)`: ждёт `WaitIdleAsync(ct)` (пока `IsBusy == true`), переводит статус в `Closing`, вызывает `_stage.HideAsync(shell)`.
   - Удаляет окно из `_windows`, вызывает `active.CloseNow()` (отписка, `instance.Dispose()`, статус `Closed`).
2. Иначе проверяет `_queue.HasNext(hasOpen)`:
   - `Push` (LIFO) доступен всегда, даже при открытых окнах.
   - `Enqueue` (FIFO) доступен только при `_windows.Count == 0`.
3. Если кандидат есть, но активное окно сейчас `IsBusy`:
   - Ждёт `active.WaitIdleAsync(ct)` и начинает итерацию заново (за время ожидания очередь или запрос закрытия могли измениться).
4. Забирает `next` из `_queue`, добавляет в `_windows`, вызывает `next.LoadAsync(ct)`:
   - Если `ct` отменён на границе возврата из `_loader(ct)`, `LoadAsync` сразу вызывает `instance.Dispose()`.
   - Подписывается на `Presenter.IsCloseRequested` с `invokeImmediately: true` (окно могло запросить закрытие прямо в `OnInit`).
5. Если во время загрузки пришёл `RequestClose` — без показа удаляет из `_windows` и вызывает `next.CloseNow()`.
6. Иначе `next.ShowAsync(ct)`: `Showing` → `_stage.ShowAsync(shell)` → если закрытие не запрошено, `Presenter.Activate()` → `Open`.

### Обработка исключений и `CloseAllNow`

- `OperationCanceledException` при `ct.IsCancellationRequested` — штатная отмена текущего шага из `CloseAllNow` (`ForceCloseAll` / `Dispose`). Цикл продолжает работу (если сервис не освобождён).
- Любое другое исключение в `StepAsync`:
  - Если есть окно в `IsLoading` — удаляется и закрывается с `ModalCloseReason.Failed` только оно; остальные окна и очередь продолжают работу.
  - Иначе (исключение в `ShowAsync` / `HideAsync` / `ModalStage`) — вызывается `CloseAllNow(ModalCloseReason.Failed)`, чтобы сцена не осталась в битом состоянии.
  - Исключение отправляется в `UniTaskScheduler` через `UniTask.FromException(ex).Forget()`.
- **Порядок в `CloseAllNow`** (защита от реэнтерабельности из колбэков статуса):
  1. Заменить `_forceCts` на новый `CancellationTokenSource`.
  2. Снять снапшот `_queue.DrainAll()` + `_windows` и очистить `_windows`.
  3. Отменить и освободить `oldCts`.
  4. Вызвать `_stage.Clear()`.
  5. Пройтись по снапшоту и вызвать `CloseNow(reason)`.
  6. Обновить `_isActive`.

---

## 4. Слои и инварианты `ModalStage`

Сцена держит 3 контейнера:
- `Active` (`SingleShellLayer`) — текущее верхнее окно.
- `Transition` (`SingleShellLayer`) — окно в процессе ухода в `Passive` или возврата из `Passive` (поверх `Passive`, под `Active`, с `LayerCrossfadeEffect` между ними).
- `Passive` (`ShellStackLayer`, LIFO) — стек перекрытых окон.

### Строгий порядок в `PrepareActive(IModalShell shell)`

```csharp
_active.PlaceNormalized(shell);
shell.GameObject.SetActive(true);
shell.SetInteractable(false);
shell.SetContext(new ModalShellContext(_layout.Viewport));
shell.FocusEffect.SetShown();
shell.DisplayEffect.SetHidden();
```

Почему порядок нельзя менять:
1. **`PlaceNormalized` (нормализация до и после `SetParent`)** сбрасывает `localScale = Vector3.one`, `localRotation = identity`, stretch-якоря `0..1`, `anchoredPosition3D = 0`, `sizeDelta = 0`. Защищает от нулевого `localScale` и битых размеров, когда префаб создаётся под неактивным не-Canvas `_inactiveRoot`.
2. **`SetContext` до `SetShown()` / `SetHidden()`**: позиционные эффекты (`SlideShowHide` и аналоги) вычисляют скрытую позицию от размеров `Viewport`. Если вызвать `SetHidden()` раньше `SetContext`, расчёт пойдёт по нулевому размеру.
3. **`PlaceNormalized` vs `Place`**: `PlaceNormalized` используется **только** при первом входе окна в `PrepareActive`. При перемещении уже открытого `IModalShell` между `Active ↔ Transition ↔ Passive` вызывается `Place`, чтобы не сбросить состояние эффектов.

### Прочие инварианты `ModalStage` и `ModalShell`

- **Передача контекста эффектам (Push, без обратных ссылок)**: `ModalShell.SetContext` проверяет `_displayEffect is IModalShellContextReceiver` и `_focusEffect is IModalShellContextReceiver`. Эффекты из `CatCode.StatefulEffects` не зависят от `ModalShell` и не создают циклических ссылок.
- **Защита при завершении (`IsAlive`)**: при выходе из Play Mode Unity может уничтожить `MonoBehaviour` раньше `ModalService.Dispose()`. `ModalStage.ResetStage`, `ModalStage.ResetShell` и `ModalShell.ResetState` проверяют Unity-объекты через `unityObj != null`, чтобы избежать `MissingReferenceException`.
- **Интерактивность**: `ModalShell.SetInteractable(bool)` синхронно переключает `CanvasGroup.interactable`, `CanvasGroup.blocksRaycasts`, `GraphicRaycaster.enabled` и `IsInteractable`. Включается только после завершения `ShowAsync` или возврата окна из `Passive` в `Active`.

---

## 5. Инварианты `CatCode.Modals.Addressables`

- `AddressablesContainerLoader.LoadAsync` инстанцирует префаб под `_inactiveRoot` с `trackHandle: false`.
- При отмене `ct` или ошибке:
  - Если `AsyncOperationHandle` уже завершён — сразу вызывает `ReleaseInstance` (при `Succeeded && Result != null`) или `Release`.
  - Если загрузка ещё идёт — подписывается на `handle.Completed` и освобождает по завершении. Утечек `GameObject` и хэндлов нет.
- `AddressablesModalFactory.RentAsync`:
  - `presenter.Initialize()` выполняется внутри `try/catch`; при исключении или отмене `ct` освобождаются и `Presenter`, и контейнер.
  - `Release()` идемпотентен и вызывает `releaseContainer()` в `finally`, даже если `presenter.Dispose()` бросит исключение.

---

## 6. Точки расширения

- **Пулинг окон**: реализуется заменой фабрики (`IModalFactory<TRequest>`) или загрузчика. `IModalInstance.Dispose()` возвращает контейнер в пул вместо `Addressables.ReleaseInstance`; `ModalShell.ResetState()` уже сбрасывает визуальное состояние и интерактивность. `ModalService` менять не нужно.
- **Без Addressables** (`Resources`, встроенные префабы, DI-фабрики): реализуйте `IModalFactory<TRequest>` и не подключайте `CatCode.Modals.Addressables`.
- **Новые данные для эффектов**: добавляйте поля в `readonly struct ModalShellContext` — сигнатуры `IModalShell.SetContext` и `IModalShellContextReceiver.SetContext` не меняются.
- **Альтернативная сцена или тесты**: реализуйте `IModalStage` (для EditMode-тестов достаточно заглушки, отслеживающей `StageLayer`).

---

## 7. Ограничения при изменениях (Guardrails)

- **Не добавляйте `using UnityEngine` в `Runtime/Service/`, `Runtime/Mvp/`, `Runtime/Factories/`.** Ядро должно оставаться чистым C#.
- **Не добавляйте зависимость на `Unity.Addressables` в `CatCode.Modals.asmdef`.** Она живёт только в `CatCode.Modals.Addressables.asmdef`.
- **Не возвращайте `UniTask` / `Task` из публичного `IModalService`.** Публичный API на стандартных примитивах C# — сознательное ограничение.
- **Не меняйте `ModalStatus` мимо `ModalWindow.Publish`.**
- **Не нарушайте порядок в `ModalStage.PrepareActive`** (`PlaceNormalized` → `SetActive` → `SetInteractable(false)` → `SetContext` → `FocusEffect.SetShown` → `DisplayEffect.SetHidden`) и не вызывайте `PlaceNormalized` при перемещении уже показанных окон.
- **Не добавляйте ссылок из эффектов обратно на `ModalShell` или `ModalStage`** — контекст идёт только сверху вниз (`ModalStage` → `ModalShell` → `IModalShellContextReceiver`).
- **Сохраняйте `IsAlive`-проверки** во всех путях очистки (`Clear`, `ResetState`, `Dispose`).
