"""Read-only Unreal editor inspection for the BI perk PAK project.
Run with UE4Editor-Cmd -run=pythonscript -script=<this file>.
No asset is modified or saved.
"""
import json
import os
import unreal

module_results = {}
for module_name in ("UnrealEd", "Blutility", "EditorScriptingUtilities", "UMGEditor"):
    try:
        unreal.load_module(module_name)
        module_results[module_name] = "loaded"
    except Exception as exc:
        module_results[module_name] = str(exc)

ROOT = r"D:\demo\deep rock mod\pak-project"
OUT = os.path.join(ROOT, "build", "editor-inspection.json")
os.makedirs(os.path.dirname(OUT), exist_ok=True)

report = {
    "engine_version": unreal.SystemLibrary.get_engine_version(),
    "module_results": module_results,
    "assets": [],
    "blueprint_editor_library": dir(unreal.BlueprintEditorLibrary) if hasattr(unreal, "BlueprintEditorLibrary") else [],
    "blueprint_types": [name for name in dir(unreal) if "Blueprint" in name],
    "k2node_types": [name for name in dir(unreal) if name.startswith("K2Node")],
    "widget_types": [name for name in dir(unreal) if "WidgetBlueprint" in name or name == "WidgetTree"],
}

paths = unreal.EditorAssetLibrary.list_assets(
    "/Game/_AssemblyStorm/BuildInspector", recursive=True, include_folder=False
)
for path in paths:
    item = {"path": path}
    try:
        asset = unreal.EditorAssetLibrary.load_asset(path)
        item["class"] = asset.get_class().get_name() if asset else None
        if isinstance(asset, unreal.Blueprint):
            for prop in ("parent_class", "blueprint_type", "ubergraph_pages", "function_graphs"):
                try:
                    value = asset.get_editor_property(prop)
                    item[prop] = str(value)
                except Exception as exc:
                    item[prop] = "unavailable: " + str(exc)
    except Exception as exc:
        item["error"] = str(exc)
    report["assets"].append(item)

with open(OUT, "w", encoding="utf-8") as handle:
    json.dump(report, handle, ensure_ascii=False, indent=2)
unreal.log("BI_PERK_INSPECTION_WRITTEN=" + OUT)
