# Modals — API и руководство по использованию

Документ для разработчиков и AI-агентов, которые **используют** модуль `Modals` из фичевого кода (показ окон, ожидание стадий, добавление новых окон и эффектов).

Если нужно менять сам модуль (`ModalService`, `ModalStage`, загрузчики, инварианты), смотрите [`ARCHITECTURE.md`](ARCHITECTURE.md).

---

## 1. Сборки и инициализация

Модуль состоит из двух сборок:
- `CatCode.Modals` (`Runtime/CatCode.Modals.asmdef`) — сервис, MVP-база, реестр фабрик, сцена (`ModalStage`), `ModalShell` и базовые эффекты.
- `CatCode.Modals.Addressables` (`Addressables/CatCode.Modals.Addressables.asmdef`) — опциональная загрузка префабов через Addressables (`AddressablesContainerLoader`, `AddressablesModalFactory`, `ModalContainerReference<T>`).

Минимальная инициализация в точке входа (Composition Root):

```csharp
var loader = new AddressablesContainerLoader(_inactiveRoot);
var factories = new ModalFactoryRegistry();
factories.Register(MessageWindowFactory.Create(prefabsByStyle, loader));
factories.Register(BusyWindowFactory.Create(_busyWindowPrefabRef, loader));

var stage = new ModalStage(_stageView);
var modalService = new ModalService(factories, stage);
```

При уничтожении владельца (сцены или DI-скоупа) обязательно вызовите `modalService.Dispose()` — это освободит активные окна, очередь и ресурсы Addressables.

---

## 2. Публичный API (`IModalService`)

| Элемент | Назначение |
|---|---|
| `Show<TRequest>(request, onStatusChanged = null, mode = ModalShowMode.Enqueue)` | Синхронно ставит запрос в очередь и возвращает `ModalHandle`. `TRequest : IModalRequest`. |
| `ModalHandle` | `readonly struct : IDisposable`. `Dispose()` отправляет идемпотентный мягкий запрос закрытия (`ModalCloseReason.Handle`). |
| `ModalStatus` | `readonly struct`: `ModalLifecycleState Lifecycle` + `ModalCloseReason CloseReason`. |
| `ModalLifecycleState` | `None` → `Queued` → `Loading` → `Showing` → `Open` → `Closing` → `Closed`. |
| `ModalCloseReason` | `None`, `Self` (`Presenter`), `Handle` (`ModalHandle` / `CloseAll`), `QueueCleared` (`ClearQueue`), `Force` (`ForceCloseAll` / `Dispose`), `Failed` (ошибка). |
| `ModalShowMode` | `Enqueue` — FIFO, ждёт пока на сцене нет открытых окон. `Push` — LIFO поверх открытых окон. |
| `IsActive` | `IReadOnlyEventValue<bool>` — `true`, пока есть хотя бы одно окно в очереди или на сцене. |
| `TryHandleBack()` | Передаёт «Назад» (Esc / клик по фону) в активное окно. Возвращает `NotHandled`, `Handled` или `Blocked`. |
| `ClearQueue()` | Немедленно закрывает ожидающие окна в очереди (`QueueCleared`), открытые окна не трогает. |
| `CloseAll()` | Очищает очередь и мягко закрывает все открытые окна (`Handle`, с учётом `IsBusy` и анимаций). |
| `ForceCloseAll()` | Мгновенно закрывает всё (`Force`), игнорирует `IsBusy`, пропускает анимации. |

### Паттерны вызова

```csharp
// 1. Fire-and-forget: окно закрывает себя само (кнопка OK/Cancel внутри Presenter).
// НЕ используйте `using var`, иначе Dispose сразу запросит закрытие в конце метода.
modals.Show(new MessageWindowRequest(model), mode: ModalShowMode.Enqueue);

// 2. Владение жизненным циклом: закрытие привязано к владельцу.
_modalHandle = modals.Show(request, onStatusChanged: OnStatusChanged);
// В OnDestroy / Dispose владельца:
_modalHandle.Dispose();

// 3. Ожидание конкретной стадии (Open / Closed) с отменой через using.
var status = new EventValue<ModalStatus>(default, NotificationMode.OnChange);
using var modal = modals.Show(request, s => status.Value = s);

await status.WaitAsync(static s => s.Lifecycle == ModalLifecycleState.Open, ct);
await status.WaitAsync(static s => s.Lifecycle == ModalLifecycleState.Closed, ct);
// Если `ct` отменён или метод вышел раньше — using вызовет modal.Dispose() (мягкое закрытие).
```

> В колбэке `onStatusChanged` окно не обязано пройти все промежуточные стадии: если его закрыли в очереди или во время загрузки, после `Queued`/`Loading` сразу придёт `Closed`.

---

## 3. Как добавить новое модальное окно

Примеры в репозитории: `Assets/Demo/MessageWindow/` (выбор префаба по стилю) и `Assets/Demo/BusyWindow/` (асинхронная задача с `IsBusy`).

1. **Model** — обычный C#-класс или структура без ссылок на `Modals` и `UnityEngine`.
2. **View** — интерфейс `I*View : IModalView` и реализация `*View : MonoBehaviour, I*View`. Только отображение данных и UI-события (`event Action`), без бизнес-логики.
3. **Container** — компонент на корне префаба, связывающий конкретные `ModalShell` и `*View`:
   ```csharp
   public sealed class MyWindowContainer : ModalContainer<IMyWindowView>
   {
       [SerializeField] private MyWindowView _view = null!;
       [SerializeField] private ModalShell _shell = null!;

       public override IMyWindowView View => _view;
       public override IModalShell Shell => _shell;
   }
   ```
4. **Presenter** — наследник `ModalPresenter<MyModel, IMyWindowView>`:
   - `OnInit()` — привязка модели к `View`, подписка на события модели. Вызывается фабрикой сразу после создания.
   - `OnActivate()` — подписка на пользовательский ввод `View`. Вызывается после окончания анимации появления (`Open`).
   - `OnDeactivate()` — отписка от пользовательского ввода. Вызывается сразу при мягком запросе закрытия или перед `OnDispose`.
   - `OnBack()` — реакция на `TryHandleBack()` (`true` — обработано, обычно с `RequestClose()`; `false` — заблокировано). Не вызывается, если `Presenter` не активен, занят (`IsBusy`) или уже закрывается.
   - `OnDispose()` — отписка от модели, отмена внутренних `CancellationTokenSource` и очистка ресурсов. Вызывается и при мягком, и при принудительном закрытии.
   - `SetBusy(bool)` — пока `true`, мягкое закрытие и показ следующего окна ждут `IsBusy == false`; `TryHandleBack()` возвращает `Blocked`.
   - `RequestClose()` — мягкое закрытие со стороны `Presenter` (`CloseReason.Self`).
5. **Request** — тип запроса, реализующий `IModalRequest`:
   ```csharp
   public readonly struct MyWindowRequest : IModalRequest
   {
       public MyModel Model { get; }
       public MyWindowRequest(MyModel model) => Model = model;
   }
   ```
6. **Фабрика и регистрация**:
   - Один префаб:
     ```csharp
     var factory = new AddressablesModalFactory<MyWindowRequest, MyWindowContainer, IMyWindowView>(
         prefabRef,
         loader,
         (request, view) => new MyWindowPresenter(request.Model, view));
     factories.Register(factory);
     ```
   - Несколько префабов на один код (разный визуал по полю запроса):
     ```csharp
     var factory = new AddressablesModalFactory<MyWindowRequest, MyWindowContainer, IMyWindowView>(
         request => prefabsByStyle[request.Style],
         loader,
         (request, view) => new MyWindowPresenter(request.Model, view));
     factories.Register(factory);
     ```
7. **Префаб окна**:
   - На корне: `Canvas`, `CanvasGroup`, `GraphicRaycaster`, `ModalShell`, `MyWindowContainer`.
   - В `ModalShell` назначены `DisplayEffect` (появление/скрытие) и `FocusEffect` (уход на задний план при `Push`). Оба — компоненты `MonoShowHide`.
   - Префаб помечен как Addressable и назначен в `ModalContainerReference<MyWindowContainer>`.

---

## 4. Кастомные эффекты окна

Эффекты наследуют `MonoShowHide` из `CatCode.StatefulEffects`.

Если эффекту нужны размеры сцены (например, для выезда окна за край экрана), реализуйте `IModalShellContextReceiver`:

```csharp
public sealed class MySlideEffect : MonoShowHide, IModalShellContextReceiver
{
    private RectTransform? _viewport;

    public void SetContext(in ModalShellContext context)
        => _viewport = context.Viewport;
}
```

`ModalStage` передаёт `ModalShellContext` через `IModalShell.SetContext` до вызова `SetHidden()` и `ShowAsync()`.

---

## 5. Правила и частые ошибки

- **Не пишите `using var handle = modals.Show(...)` без ожидания.** В конце блока `Dispose()` сразу запросит закрытие окна.
- **Всегда отменяйте фоновые задачи `Presenter` в `OnDispose()`.** При `ForceCloseAll()` или `ModalService.Dispose()` окно закроется, не дожидаясь `IsBusy == false`.
- **Не меняйте `CanvasGroup`, `GraphicRaycaster` и `SetActive` корня окна из `View` или `Presenter`.** Ими управляют только `ModalStage` и `ModalShell`.
- **Не вызывайте `Presenter.Dispose()` и `Object.Destroy()` на префабе вручную.** Ресурсы освобождает `IModalInstance.Dispose()`.
- **Не совмещайте разные окна в одном префабе через переключение панелей.** Заведите отдельный `IModalRequest` или выбирайте префаб через `prefabSelector` в `AddressablesModalFactory`.
- **Не регистрируйте один тип запроса дважды.** `ModalFactoryRegistry.Register<TRequest>` бросает `InvalidOperationException` при дубликате.
