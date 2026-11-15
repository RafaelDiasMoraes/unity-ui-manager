# UI Manager

`com.rafosdev.ui-manager` · `0.2.1` · namespace `RafosDev.UI`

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
https://github.com/RafaelDiasMoraes/unity-ui-manager.git#v0.2.1
```

You can also select `package.json` with Package Manager's install-from-disk option.

## Usage

Create a UIDatabase asset and register one prefab component per concrete BaseView
type. Assign the Canvas and CanvasGroup references on your own prefabs. Construct
the manager with your root/database and scene camera/EventSystem references.
Pass that manager to your controllers instead of using UIManager.Instance.

The original responsibilities remain:

- `UIManager.GetView<T>()` obtains a typed instance from the pool.
- `BaseView.OpenView()` presents it and assigns the next sorting order.
- `BaseView.CloseView()` hides it and returns it through the injected manager.
- `ResetView()` resets the pooled active flag; derived views own their transient cleanup.
- `BaseViewController<T>` keeps the original protected View/CreateView pattern.
  Concrete controllers still subscribe, open, unsubscribe, and close themselves.

No ScoreSquare configuration, application singleton, child-navigation framework,
added disposal system, scenes, prefabs, or UI layouts are included. The application
owns scene lifetime and UI interactions. The original dobra-dobra project remains
unchanged; package classes use a separate namespace and require explicit adoption.

## Releases

Update `package.json`, commit/push, and push a matching `vMAJOR.MINOR.PATCH` tag.
The **Release Unity Package** workflow builds the archive, verifies its checksum,
and publishes a GitHub Release with a direct download link and `SHA256SUMS`.
Manual workflow dispatch accepts an existing matching version tag. No Unity license
or additional repository secret is required by the release workflow.

Local export:

```text
python tools/build_unitypackage.py --expected-version v0.2.1 --output-dir dist
```

The exporter generates stable GUID metadata inside the archive only. It does not
modify source files or bundle project assets, third-party dependencies, or UPM manifests.
