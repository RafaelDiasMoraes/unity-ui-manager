# Changelog

## 0.2.1

- Restore the original minimal UIManager/BaseView/UIDatabase/BaseViewController structure; remove the added lifecycle framework and samples.
- Add tag/manual GitHub Release workflow and downloadable `.unitypackage` with checksums.
- Document Assets-based imports for builds without private Git package authentication.

## 0.2.0

- Rename package ID to `com.rafosdev.ui-manager` and namespaces/assemblies to `RafosDev.UI`.
- Update sample references and installation instructions. The previous tag remains unchanged.

## 0.1.0

- Extract typed view lookup, pooling and view/controller lifecycle into a standalone UPM package.
- Inject UI root, database, optional camera and EventSystem through an ordinary C# UIManager constructor.
- Add caller-owned disposal and a code-only menu/child-dialog bootstrap sample.
