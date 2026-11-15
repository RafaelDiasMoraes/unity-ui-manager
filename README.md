# Unity UI Manager

`com.rafaeldiasmoraes.ui-manager` · `0.1.0` · namespace `RafaelDiasMoraes.UI`

A small, code-only Unity UI package extracted from dobra-dobra's typed view/database/controller pattern. **UIManager is an ordinary C# class**, not a MonoBehaviour or singleton. Your application constructs it, owns its lifetime and passes it to controllers.

## Requirements and installation

In Package Manager, choose **Install package from git URL** and enter:

```text
https://github.com/RafaelDiasMoraes/unity-ui-manager.git#v0.1.0
```

This repository is private. Your local Git client must have repository access;
do not embed access tokens in Unity manifests or commit credentials.

- Unity 6 (`6000.0` or later); uGUI `com.unity.ugui` `2.0.0` or later.
- No UniTask, DOTween, TextMeshPro, custom button, configuration or application-service dependency in the runtime assembly. uGUI supplies `EventSystem`; the sample also uses standard `Button` components.
- In Package Manager, choose **Install package from disk** and select this folder's `package.json`. Alternatively, add a local dependency to your own project's `Packages/manifest.json` (merge with its existing dependencies):

```json
{
  "dependencies": {
    "com.rafaeldiasmoraes.ui-manager": "file:C:/Users/rafo/Documents/GitHub/unity-ui-manager"
  }
}
```

The path is machine-specific. This package does not modify or install itself into the original dobra-dobra project.

## Initialization

Construct the manager from your application's bootstrap, composition root or state owner:

```csharp
using RafaelDiasMoraes.UI;

// root: caller-owned Transform; database: Inspector-assigned UIDatabase asset.
var uiManager = new UIManager(root, database);

// Optional scene references (never discovered globally or created by the package):
var cameraUIManager = new UIManager(otherRoot, otherDatabase, uiCamera, eventSystem);
```

Use **one manager per independently owned root**. No `Instance`, `Awake`, `Update`, `DontDestroyOnLoad`, service locator or automatic scene lifetime exists in the core. All calls, including disposal, must run on Unity's main thread while the owning scene/root still exists.

A supplied camera changes each instantiated view's Canvas to Screen Space Camera and assigns `worldCamera`. With no camera, the prefab's Canvas configuration is preserved (typically Screen Space Overlay). An optional injected EventSystem is available to derived views through the protected `EventSystem` property and to callers through `uiManager.EventSystem`. Configure the actual scene input module yourself.

## Typed database and view prefabs

1. Create one prefab for each concrete class deriving from `BaseView`.
2. Put that component, a `Canvas` and a `CanvasGroup` on its root. BaseView can resolve these root components automatically; its serialized references can also be assigned explicitly.
3. Prefer **inactive prefab roots** so their first `OnEnable` does not run before injection and reset. Bind per-open UI work in `OpenView`, not `Start`/`OnEnable`.
4. Create an asset via **Create > UI Manager > UI Database**. Add those prefab components to its View List.
5. Assign a scene Transform as the common parent for instantiated views. View prefabs should be siblings under that parent, not nested under another screen's CanvasGroup.

Lookup uses the **exact concrete C# type**, not a prefab name, hierarchy search or base-type match. Null list entries are ignored; the first duplicate type wins. The lookup rebuilds on asset enable/validation; call `database.Rebuild()` if you change its serialized contents programmatically.

```csharp
public sealed class SettingsView : BaseView
{
    // Inspector references, presentation state and C# interaction events belong here.
    // Keep navigation, persistence and application services in the controller.
}

SettingsView? view = uiManager.GetView<SettingsView>();
if (view != null)
{
    // Configure content and subscribe before opening.
    view.OpenView();

    // Unsubscribe your callbacks before returning the lease.
    uiManager.Release(view);
}
```

`GetView<T>()` returns `null` when no live matching prefab exists. It reserves a hidden instance; `OpenView()` makes it visible and interactive and assigns the next Canvas sorting order. Multiple concurrent leases of the same type produce separate instances. Closed/released instances are reused. The source prefab is never changed.

## Controllers

Prefer controller-owned leases. The base class calls `CreateView()`, binds through `OnViewCreated`, and opens the view. Closing clears its reference, closes children, unbinds through `OnViewClosing`, and releases it. `Closed` runs **after** cleanup, so a callback can safely reopen the same controller.

```csharp
public sealed class SettingsController : BaseViewController<SettingsView>
{
    public SettingsController(UIManager uiManager) : base(uiManager)
    {
    }

    protected override void OnViewCreated(SettingsView view)
    {
        // Configure current data and subscribe to the view's C# events.
    }

    protected override void OnViewClosing(SettingsView view)
    {
        // Unsubscribe those same handlers; release controller-owned resources.
    }
}

var settings = new SettingsController(uiManager);
bool opened = settings.OpenView(); // false if already open or the prefab is missing.
settings.CloseView();              // Reusable controller; safe to call repeatedly.
settings.Dispose();                // Final lifetime boundary; cannot reopen afterward.
uiManager.Dispose();               // Dispose all controllers BEFORE the manager.
```

Derived controllers may use the protected `CreateView()` method for explicit acquisition, but must not take another lease while already holding one. Keep `OpenView`/`CloseView`/`Dispose` on the base lifecycle path rather than hiding them. A failed bind/open releases the partially initialized view before propagating the exception.

For a child screen, let its parent controller own a child controller, close it in `CloseChildren()`, and dispose it in `OnDisposed()`. Disable the parent's interaction while the child is open; restore it on the child's `Closed` event and on failed opens. Unsubscribe child events during disposal. The included sample demonstrates this without adding a stack, navigation framework or application game state.

## View lifecycle and ownership

- **Acquisition:** a new instance is initialized, reset and hidden before being leased. A pooled instance was reset when it was released. `IsActive` means *leased*, not visible; `IsOpen` means presentation is open.
- **Open:** subscribe/configure in the controller first. View overrides call `base.OpenView()`, then bind their button listeners or start their presentation. Guard repeated calls with `IsOpen` if the override adds listeners.
- **Close/release:** `BaseView.CloseView()` only hides presentation. It does **not** return its own lease or invoke global services. Use `controller.CloseView()` or `manager.Release(view)` to return it. Manager release calls `CloseView()`, `ResetView()`, hides and deactivates the object, then makes it available again.
- **Reset:** override `ResetView()` to clear callbacks, transient text/content, popup state, animations, cancellation resources and any resources the view owns. Call the base implementation. Close/reset must tolerate repeated calls and partial initialization. Only remove listeners your code added; don't erase Inspector callbacks with `RemoveAllListeners()`.
- **Interaction:** `SetInteractable(false)` disables CanvasGroup interaction and raycasts without returning the lease. Navigation selection/restoration is application-owned; the sample demonstrates it for a child.
- **Errors:** releasing a foreign, null, destroyed or already released view returns `false` without adopting or resetting it. Destroyed pooled instances are discarded on the next lookup. A view that throws during release is removed and destroyed rather than returned to the pool.
- **Disposal:** manager disposal is idempotent, closes/resets and schedules destruction of all instances it created (active and pooled), and rejects further acquisition. Cleanup continues if one view throws, then reports aggregated exceptions. The manager never destroys the root, database, camera, EventSystem or prefab assets. Unity object destruction is deferred until the end of the frame.

Release does not invent controller ownership: don't release a view directly while its controller still holds it. Don't call Release recursively from a view's Close/Reset/OnDisable hooks. Don't use the manager after disposal or destroy its root while it is still in use. For persistent UI, the application must deliberately persist its own root/camera/EventSystem. Canvas sorting uses an increasing per-manager order within Unity's Canvas sorting range; this is intended for ordinary screen lifetimes, not an unbounded layering system.

## Basic Bootstrap sample

Import **Basic Bootstrap** from this package's Samples section in Package Manager. It is **code only**: no prefabs, scenes, generated layouts or metadata are supplied.

1. Create your own menu prefab with `SampleMenuView`, Canvas, CanvasGroup, a GraphicRaycaster and a standard uGUI Button. Assign **Dialog Button**. Create your own dialog prefab with `SampleDialogView`, equivalent UI components, and assign **Close Button**. Supply your own visual hierarchy/background.
2. Make both prefab roots inactive. Add both prefab view components to a UIDatabase asset.
3. Put `SampleUIBootstrap` on an active scene GameObject. Assign **Root** to a common UI parent and **Database** to that asset. Assign **Camera** only for camera-rendered UI and **Event System** for button navigation; add/configure the scene's EventSystem and input module yourself.
4. On enable, the bootstrap constructs the service and opens the menu. The menu opens its child dialog, blocks the parent, then restores interaction and prior selection after the child closes. On disable, it disposes controllers first, then the service. A later enable constructs a fresh lifetime.

All Inspector assignments and prefab layout remain yours. The sample controllers communicate through events; they do not reach into application singletons.

## Verification scope

Runtime and sample compile as separate .NET Standard 2.1 assemblies, C# 9, using .NET SDK **11.0.100**, actual installed **Unity 6000.5.7f1** engine DLLs, and the existing project's actual **uGUI 2.5.0** assembly. Nullable analysis and warnings-as-errors are enabled; only CS0649 (Unity's Inspector-assigned fields) is suppressed. The temporary verification projects/output live outside this package in the Hermes scratch directory.

Compilation verifies the code/API references, not an in-Editor import or Play Mode interaction. No Unity process was opened or closed, no tests were added, and no scene/prefab/metadata was authored. Verify your assigned references and visual interaction in your own project after importing the sample.
