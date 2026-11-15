#!/usr/bin/env python3
"""Export the adjacent UPM package as a reproducible, dependency-free unitypackage.

Usage: python3 tools/build_unitypackage.py --expected-version v0.2.1 --output-dir dist
Runtime, Samples~ (as Samples), Documentation~ (as Documentation), and root docs
are included. package.json, tooling, workflows, and build output are not assets.
Existing Unity metadata is preserved; otherwise metadata exists only in the tar.
This exports source assets, not dependencies: install the manifest's dependencies
in the destination project separately. Requires Python 3.8+; no Unity installation.
"""

import argparse
import gzip
import hashlib
import io
import json
from pathlib import Path
import re
import tarfile
import uuid


# Never change this namespace: GUIDs must survive versions and repository moves.
# Destination paths also give both packages the SAME Assets/RafosDev folder GUID.
GUID_NAMESPACE = uuid.uuid5(uuid.NAMESPACE_URL, "https://rafos.dev/unity-assets")
ROOT_DOCS = ("README.md", "CHANGELOG.md", "LICENSE", "LICENSE.md", "LICENSE.txt",
             "NOTICE", "NOTICE.md")
TREES = (("Runtime", "Runtime"), ("Samples~", "Samples"),
         ("Documentation~", "Documentation"))
VERSION = re.compile(r"(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)"
                     r"(?:-[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?"
                     r"(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?")


def collect_assets(root, destination):
    """Use an allowlist; never walk repository tooling or generated output."""
    assets = {"Assets/RafosDev": None, destination: None}
    for source_name, target_name in TREES:
        source = root / source_name
        if not source.exists():
            if source_name == "Runtime":
                raise ValueError("Runtime directory is required")
            continue
        if source.is_symlink() or not source.is_dir():
            raise ValueError("Expected a real directory: " + str(source))
        for path in [source] + sorted(source.rglob("*")):
            if path.is_symlink():
                raise ValueError("Symlinks are not supported: " + str(path))
            if path.suffix == ".meta":
                if not path.with_suffix("").exists():
                    raise ValueError("Orphan metadata: " + str(path))
                continue
            relative = path.relative_to(source).as_posix()
            target = destination + "/" + target_name
            if relative != ".":
                target += "/" + relative
            if any(part.startswith(".") or part.endswith("~") for part in path.relative_to(source).parts):
                raise ValueError("Hidden/ignored Unity asset in export tree: " + str(path))
            if "\n" in target or "\r" in target or "\\" in target:
                raise ValueError("Unsafe asset path: " + str(path))
            assets[target] = path
    for filename in ROOT_DOCS:
        path = root / filename
        if path.is_symlink():
            raise ValueError("Symlinks are not supported: " + str(path))
        if path.is_file():
            assets[destination + "/" + filename] = path
    folded = [path.casefold() for path in assets]
    if len(folded) != len(set(folded)):
        raise ValueError("Case-insensitive asset path collision")
    return assets


def metadata(source, destination):
    """Return GUID, .meta bytes; never write metadata into the source tree."""
    folder = source is None or source.is_dir()
    suffix = source.suffix.lower() if source is not None else ""
    importer = "DefaultImporter" if folder else {
        ".cs": "MonoImporter", ".asmdef": "AssemblyDefinitionImporter",
        ".md": "TextScriptImporter", ".txt": "TextScriptImporter",
        ".json": "TextScriptImporter",
    }.get(suffix, "DefaultImporter")
    existing = Path(str(source) + ".meta") if source is not None else None
    if existing is not None and existing.exists():
        if existing.is_symlink() or not existing.is_file():
            raise ValueError("Expected a real metadata file: " + str(existing))
        data = existing.read_bytes()
        text = data.decode("utf-8-sig").replace("\r\n", "\n")
        guids = re.findall(r"^guid:[ \t]*([0-9a-fA-F]{32})[ \t]*$", text, re.MULTILINE)
        if len(guids) != 1 or not int(guids[0], 16):
            raise ValueError("Invalid GUID in " + str(existing))
        if len(re.findall(r"^guid:", text, re.MULTILINE)) != 1:
            raise ValueError("Duplicate GUID field in " + str(existing))
        if not re.search(r"^fileFormatVersion:[ \t]*2[ \t]*$", text, re.MULTILINE):
            raise ValueError("Invalid metadata version in " + str(existing))
        is_folder_meta = bool(re.search(r"^folderAsset:[ \t]*yes[ \t]*$", text, re.MULTILINE))
        if folder != is_folder_meta:
            raise ValueError("Folder metadata mismatch in " + str(existing))
        if not re.search(r"^" + importer + r":[ \t]*$", text, re.MULTILINE):
            raise ValueError("Expected " + importer + " in " + str(existing))
        return guids[0].lower(), data
    # Only source types with known safe generated importers are supported.
    if not folder and suffix not in (".cs", ".asmdef", ".md", ".txt", ".json") and source.name not in ("LICENSE", "NOTICE"):
        raise ValueError("Supply Unity-generated .meta for unsupported asset: " + str(source))
    guid = uuid.uuid5(GUID_NAMESPACE, destination).hex
    lines = ["fileFormatVersion: 2", "guid: " + guid]
    if folder:
        lines.append("folderAsset: yes")
    lines.extend([importer + ":", "  externalObjects: {}"])
    if importer == "MonoImporter":
        lines.extend(["  serializedVersion: 2", "  defaultReferences: []",
                      "  executionOrder: 0", "  icon: {instanceID: 0}"])
    lines.extend(["  userData: ", "  assetBundleName: ", "  assetBundleVariant: "])
    return guid, ("\n".join(lines) + "\n").encode("utf-8")


def build_archive(assets):
    """GUID/{pathname,asset.meta,asset}; folder records have no asset payload."""
    output = io.BytesIO()
    seen = {}
    with gzip.GzipFile(fileobj=output, mode="wb", filename="", mtime=0) as compressed:
        with tarfile.open(fileobj=compressed, mode="w", format=tarfile.USTAR_FORMAT) as archive:
            for destination, source in sorted(assets.items()):
                guid, meta = metadata(source, destination)
                if guid in seen:
                    raise ValueError("GUID collision: " + destination + " and " + seen[guid])
                seen[guid] = destination
                contents = {"pathname": (destination + "\n").encode("utf-8"), "asset.meta": meta}
                if source is not None and source.is_file():
                    contents["asset"] = source.read_bytes()
                directory = tarfile.TarInfo(guid + "/")
                directory.type = tarfile.DIRTYPE
                directory.mode = 0o755
                archive.addfile(directory)
                for name, data in sorted(contents.items()):
                    entry = tarfile.TarInfo(guid + "/" + name)
                    entry.size = len(data)
                    entry.mode = 0o644
                    # TarInfo defaults fix uid/gid/mtime to 0 and owner names to empty.
                    archive.addfile(entry, io.BytesIO(data))
    return output.getvalue()


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--output-dir", type=Path, default=Path("dist"),
                        help="Output directory, relative to the working directory (default: dist)")
    parser.add_argument("--expected-version", help="Require manifest version to match this version or v-prefixed tag")
    args = parser.parse_args()
    try:
        root = Path(__file__).resolve().parents[1]
        manifest = json.loads((root / "package.json").read_text(encoding="utf-8-sig"))
        name = manifest.get("name", "")
        version = manifest.get("version", "")
        if not isinstance(name, str) or not re.fullmatch(r"com\.rafosdev\.[a-z0-9]+(?:-[a-z0-9]+)*", name):
            raise ValueError("Expected a com.rafosdev.<hyphenated-name> manifest name")
        if not isinstance(version, str) or not VERSION.fullmatch(version):
            raise ValueError("Invalid manifest version")
        if args.expected_version is not None:
            expected = args.expected_version[1:] if args.expected_version.startswith("v") else args.expected_version
            if expected != version:
                raise ValueError("Manifest version " + version + " does not match expected version " + args.expected_version)
        leaf = name.rsplit(".", 1)[1]
        destination = "Assets/RafosDev/" + {"audio-manager": "AudioManager", "ui-manager": "UIManager"}[leaf]
        output_dir = args.output_dir.resolve()
        # Prevent recursively packing generated output on the next invocation.
        for source_name, _ in TREES:
            source_dir = root / source_name
            if output_dir == source_dir or source_dir in output_dir.parents:
                raise ValueError("Output directory cannot be inside an exported source tree")
        assets = collect_assets(root, destination)
        payload = build_archive(assets)
        filename = "rafosdev-" + leaf + "-" + version + ".unitypackage"
        digest = hashlib.sha256(payload).hexdigest()
        output_dir.mkdir(parents=True, exist_ok=True)
        (output_dir / filename).write_bytes(payload)
        (output_dir / "SHA256SUMS").write_bytes((digest + "  " + filename + "\n").encode("utf-8"))
        print("Created " + str(output_dir / filename) + " (" + str(len(assets)) + " assets/folders)")
        print(digest + "  " + filename)
        print("Created " + str(output_dir / "SHA256SUMS"))
    except (OSError, ValueError, KeyError, TypeError) as error:
        parser.exit(1, "error: " + str(error) + "\n")


if __name__ == "__main__":
    main()
