# UI Manager

`com.rafosdev.ui-manager` · `0.3.0` · namespace `RafosDev.UI`

The original UIManager, UIDatabase, BaseView, and BaseViewController extracted into
a package. UIManager is a plain C# class with constructor-injected scene references,
not a MonoBehaviour or singleton. No additional controller lifecycle framework.

## Requirements

- Unity 6 (`6000.0` or later).
- Unity UI (`com.unity.ugui`), installed in the consuming project before importing.
- Your own view prefabs, Canvas/CanvasGroup references, camera, root, and EventSystem.

## Download and import

Download the `.unitypackage` from:

https://github.com/RafaelDiasMoraes/unity-ui-manager/releases/latest

Use **Assets > Import Package > Custom Package**. Files import under
`Assets/RafosDev/UIManager`. Commit those assets and Unity metadata into your
consuming project; its builds then need no access to this private repository.
The initial download still requires an authorized GitHub account. The archive does
not automatically install uGUI. Do not install both the Assets and UPM copies.

UPM alternative (requires Git access to the private repository):

```text
https://github.com/RafaelDiasMoraes/unity-ui-manager.git#v0.3.0
```

You can also select `package.json` with Package Manager's install-from-disk option.

## Usage

Create a **UIDatabase** asset and add one entry per concrete `BaseView` type.
Each entry's **View Type** is the full C# class name, for example
`MyGame.UI.InventoryView`. Add that component to the prefab root and assign its
Canvas and CanvasGroup. Construct the manager with your root, database, camera,
and EventSystem.

### Prefab loading

- **Resources.** Without a compatible Addressables package, entries show
  **Resources Path**. For `Assets/Resources/UI/Inventory.prefab`, enter `UI/Inventory`.
- **Addressables.** Unity defines `UI_MANAGER_ADDRESSABLES` when Addressables 1.22
  or newer is installed. Entries show **Address**. Mark the prefab as Addressable
  and copy its address into the entry.

When changing loading modes, fill in the field shown by the current mode.
`GetView<T>()` loads a prefab when the pool has no available instance. In
Addressables mode, use locally available content and call `GetView<T>()` from
`Start` or later. The synchronous Addressables loader requires a non-WebGL target. [Unity Addressables synchronous loading guide](https://docs.unity3d.com/Packages/com.unity.addressables@2.7/manual/SynchronousAddressables.html)

When upgrading an existing database, keep the asset assigned to your manager and
recreate its old prefab list as **Entries** using the steps above. Move prefabs
into a Resources folder for Resources mode, or assign them addresses for
Addressables mode. Callers that used `UIDatabase.TryGetView<T>()` should request
instances through `UIManager.GetView<T>()`.

### View lifecycle

Pass that manager to your controllers instead of using UIManager.Instance.

The original responsibilities remain:

- `UIManager.GetView<T>()` obtains a typed instance from the pool.
- `BaseView.OpenView()` presents it and assigns the next sorting order.
- `BaseView.CloseView()` hides it and returns it through the injected manager.
- `ResetView()` resets the pooled active flag; derived views own their transient cleanup.
- `BaseViewController<T>` keeps the original protected View/CreateView pattern.
  Concrete controllers still subscribe, open, unsubscribe, and close themselves.

The application owns the manager. Call `Dispose()` when the UI is torn down,
for example from the owning MonoBehaviour's `OnDestroy`. Disposal destroys pooled
Resources instances and releases pooled Addressables instances. Closing a view
keeps it available for reuse until the manager is disposed.

## Releases

Update `package.json`, commit/push, and push a matching `vMAJOR.MINOR.PATCH` tag.
The **Release Unity Package** workflow builds the archive, verifies its checksum,
and publishes a GitHub Release with a direct download link and `SHA256SUMS`.
Manual workflow dispatch accepts an existing matching version tag. No Unity license
or additional repository secret is required by the release workflow.

Local export:

```text
python tools/build_unitypackage.py --expected-version v0.3.0 --output-dir dist
```

The exporter generates stable GUID metadata inside the archive only. It does not
modify source files or bundle project assets, third-party dependencies, or UPM manifests.
