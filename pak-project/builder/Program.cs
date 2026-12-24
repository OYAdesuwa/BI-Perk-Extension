using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UAssetAPI;
using UAssetAPI.ExportTypes;
using UAssetAPI.FieldTypes;
using UAssetAPI.Kismet.Bytecode;
using UAssetAPI.Kismet.Bytecode.Expressions;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;
using BiBuilder;
using static BiBuilder.AssetHelpers;

if (args.Length >= 2 && args[0] == "inspect")
{
    var a = new UAsset(args[1], EngineVersion.VER_UE4_27);
    Console.WriteLine($"=== INSPECT {args[1]} (Exports={a.Exports.Count}, Imports={a.Imports.Count}) ===");
    for (int i = 0; i < a.Exports.Count; i++)
    {
        var e = a.Exports[i];
        Console.WriteLine($"  Export[{i}] (idx {i + 1}): {e.GetType().Name} '{e.ObjectName}' Outer={e.OuterIndex.Index} Class={e.ClassIndex.Index} Super={e.SuperIndex.Index} Tpl={e.TemplateIndex.Index}");
        if (args.Contains("--props") && e is NormalExport ne && !(e is FunctionExport) && !(e is ClassExport) && ne.Data != null)
        {
            static string FmtProp(PropertyData p) => p switch
            {
                ObjectPropertyData op => $"obj({op.Value.Index})",
                ArrayPropertyData ap => $"[{string.Join(",", ap.Value.Select(v => v is ObjectPropertyData ov ? $"obj({ov.Value.Index})" : v.ToString()))}]",
                BoolPropertyData bp => bp.Value.ToString(),
                FloatPropertyData fp => fp.Value.ToString(),
                IntPropertyData ip => ip.Value.ToString(),
                Vector2DPropertyData vp => $"({vp.Value.X},{vp.Value.Y})",
                StructPropertyData sp => $"{{{string.Join(", ", sp.Value.Select(c => $"{c.Name}={FmtProp(c)}"))}}}",
                _ => p.GetType().Name
            };
            foreach (var p in ne.Data)
            {
                Console.WriteLine($"    Prop '{p.Name}': {FmtProp(p)}");
            }
        }
        if (e is ClassExport ce)
        {
            Console.WriteLine($"    Children=[{string.Join(",", (ce.Children ?? Array.Empty<FPackageIndex>()).Select(c => c.Index))}]");
            Console.WriteLine($"    FuncMap=[{string.Join(", ", ce.FuncMap.Select(kv => kv.Key + ":" + kv.Value.Index))}]");
        }
        if (e is FunctionExport fe)
        {
            Console.WriteLine($"    Flags={fe.FunctionFlags} SuperStruct={fe.SuperStruct.Index} ExtrasLen={fe.Extras?.Length ?? 0} LoadedProps={fe.LoadedProperties?.Length ?? 0}");
            if (fe.LoadedProperties != null)
            {
                foreach (var lp in fe.LoadedProperties)
                    Console.WriteLine($"      Prop: {lp.GetType().Name}({lp.SerializedType}) '{lp.Name}' flags={lp.PropertyFlags}");
            }
            if (fe.ScriptBytecode != null)
            {
                uint o = 0;
                for (int k = 0; k < fe.ScriptBytecode.Length; k++)
                {
                    var ins = fe.ScriptBytecode[k];
                    uint sz = ins.GetSize(a);
                    string extra = ins switch
                    {
                        EX_LocalFinalFunction lff => $" fn={lff.StackNode.Index} params=[{string.Join(",", lff.Parameters.Select(p => p is EX_IntConst ic ? ic.Value.ToString() : p.GetType().Name))}]",
                        EX_Jump j => $" -> {j.CodeOffset}",
                        EX_JumpIfNot jn => $" -> {jn.CodeOffset}",
                        EX_PushExecutionFlow pf => $" -> {pf.PushingAddress}",
                        EX_Context c => $" off={c.Offset} ctx={c.ContextExpression?.GetType().Name}",
                        _ => ""
                    };
                    Console.WriteLine($"      @{o} (+{sz}): {ins.GetType().Name}{extra}");
                    o += sz;
                }
            }
        }
    }
    return;
}

if (args.Length >= 3 && args[0] == "build")
{
    string baselineBiDir = args[1];
    string outBiDir = args[2];
    Directory.CreateDirectory(outBiDir);

    SettingsBuilder.BuildSettingsSave(baselineBiDir, outBiDir);
    LoadoutDataBuilder.BuildLoadoutData(baselineBiDir, outBiDir);
    LoadoutUiBuilder.BuildCodeLabel(baselineBiDir, outBiDir);
    LoadoutUiBuilder.BuildLoadoutPlayerHeader(baselineBiDir, outBiDir);
    SettingsBuilder.BuildSettingsHeaderRow(baselineBiDir, outBiDir);
    SettingsBuilder.BuildSettingsKeyRow(baselineBiDir, outBiDir);
    ColorPickerBuilder.BuildSettingsSwatchBtn(baselineBiDir, outBiDir);
    ColorPickerBuilder.BuildSettingsPresetRow(baselineBiDir, outBiDir);
    ColorPickerBuilder.BuildSettingsColorRow(baselineBiDir, outBiDir);
    SettingsBuilder.BuildSettingsSliderRow(baselineBiDir, outBiDir);
    SettingsBuilder.BuildSettingsModeRow(baselineBiDir, outBiDir);
    SettingsBuilder.BuildSettingsCheckRow(baselineBiDir, outBiDir);
    SettingsBuilder.BuildSettingsRowButton(baselineBiDir, outBiDir);
    BuildPerkTooltip(baselineBiDir, outBiDir);
    BuildPerkIcon(baselineBiDir, outBiDir);
    BuildPerkStrip(baselineBiDir, outBiDir);
    LoadoutUiBuilder.BuildLoadoutUpgrade(baselineBiDir, outBiDir);
    LoadoutUiBuilder.BuildLoadoutUpgradeTier(baselineBiDir, outBiDir);
    LoadoutUiBuilder.BuildLoadoutWeapon(baselineBiDir, outBiDir);
    LoadoutUiBuilder.BuildLoadoutPlayers(baselineBiDir, outBiDir);
    LoadoutUiBuilder.BuildCharacterSelectWidget(baselineBiDir, outBiDir);
    OverlayBuilder.BuildOverlayWidget(baselineBiDir, outBiDir);
    SettingsPageBuilder.BuildSettingsPage(baselineBiDir, outBiDir);
    OverlayBuilder.BuildBuildInspector(baselineBiDir, outBiDir);

    Console.WriteLine("\n=== RUNNING FULL RELOAD + BYTECODE + EDL AUDIT ===");
    var allBuilt = new[]
    {
        "BI_SettingsSave", "LoadoutData", "BuildCodeLabel", "LoadoutPlayerHeader",
        "SettingsHeaderRow", "SettingsKeyRow", "SettingsSwatchBtn", "SettingsPresetRow", "SettingsColorRow", "SettingsSliderRow", "SettingsModeRow", "SettingsCheckRow", "SettingsRowButton",
        "PerkTooltip", "PerkIcon", "PerkStrip",
        "LoadoutUpgrade", "LoadoutUpgradeTier", "LoadoutWeapon", "LoadoutPlayers",
        "OverlayWidget", "LoadoutPage", "BuildInspector"
    };
    foreach (var name in allBuilt)
    {
        BytecodeAuditor.AuditAsset(Path.Combine(outBiDir, name + ".uasset"));
    }
    Console.WriteLine($"ALL {allBuilt.Length} ASSETS GENERATED AND AUDITED SUCCESSFULLY!");
    return;
}

Console.WriteLine("Usage: BiBuilder build <baseline_BuildInspector_dir> <out_BuildInspector_dir>");

// ============================================================================
// 1. PerkTooltip.uasset (cloned from ItemTooltip.uasset)
//    - Normal mode (IsValid(Perk)): 64x64 tinted icon + Title + ZH/EN subtitle
//      + rich-text stripped description (<br> -> \n, strip all <...>)
//    - Unknown mode (!IsValid(Perk)): collapses icon/spacer, shows UnknownTitle & UnknownDesc
// ============================================================================
static void BuildPerkTooltip(string baseDir, string outDir)
{
    var asset = new UAsset(Path.Combine(baseDir, "ItemTooltip.uasset"), EngineVersion.VER_UE4_27);
    asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/PerkTooltip");
    asset.PackageGuid = Guid.NewGuid();

    var uberFunc = (FunctionExport)asset.Exports[0];
    var clsExp = (ClassExport)asset.Exports[2];
    var cdoExp = (NormalExport)asset.Exports[3];
    uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_PerkTooltip");
    clsExp.ObjectName = FName.FromString(asset, "PerkTooltip_C");
    cdoExp.ObjectName = FName.FromString(asset, "Default__PerkTooltip_C");
    FixFuncMap(asset, clsExp, "ExecuteUbergraph_ItemTooltip", "ExecuteUbergraph_PerkTooltip");

    var sizeBox0 = (NormalExport)asset.Exports[15];
    SetPropertyValue(sizeBox0, "WidthOverride", p => { ((FloatPropertyData)p).Value = 380f; return true; },
        () => new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 380f });
    SetPropertyValue(sizeBox0, "MinDesiredHeight", p => { ((FloatPropertyData)p).Value = 48f; return true; },
        () => new FloatPropertyData(FName.FromString(asset, "MinDesiredHeight")) { Value = 48f });
    sizeBox0.Data.RemoveAll(p => p.Name.ToString() == "MaxDesiredWidth");

    var sizeBox3 = (NormalExport)asset.Exports[16];
    SetPropertyValue(sizeBox3, "WidthOverride", p => { ((FloatPropertyData)p).Value = 64f; return true; },
        () => new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 64f });
    SetPropertyValue(sizeBox3, "HeightOverride", p => { ((FloatPropertyData)p).Value = 64f; return true; },
        () => new FloatPropertyData(FName.FromString(asset, "HeightOverride")) { Value = 64f });

    // Expose Spacer_100 (idx 19) so Unknown mode can collapse it cleanly
    var spacer100 = (NormalExport)asset.Exports[19];
    SetPropertyValue(spacer100, "bIsVariable", p => { ((BoolPropertyData)p).Value = true; return true; },
        () => new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

    var clsPerkAsset = EnsureClass(asset, "/Script/FSD", "PerkAsset");
    var clsSysLib = EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary");
    var cdoSysLib = EnsureCdo(asset, "/Script/Engine", "KismetSystemLibrary");
    var clsTextLib = EnsureClass(asset, "/Script/Engine", "KismetTextLibrary");
    var cdoTextLib = EnsureCdo(asset, "/Script/Engine", "KismetTextLibrary");
    var clsStrLib = EnsureClass(asset, "/Script/Engine", "KismetStringLibrary");
    var cdoStrLib = EnsureCdo(asset, "/Script/Engine", "KismetStringLibrary");
    var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
    var cdoMathLib = EnsureCdo(asset, "/Script/Engine", "KismetMathLibrary");
    var clsIntlLib = EnsureClass(asset, "/Script/Engine", "KismetInternationalizationLibrary");
    var cdoIntlLib = EnsureCdo(asset, "/Script/Engine", "KismetInternationalizationLibrary");
    var clsWidget = EnsureClass(asset, "/Script/UMG", "Widget");
    var clsImage = EnsureClass(asset, "/Script/UMG", "Image");
    var clsSpacer = EnsureClass(asset, "/Script/UMG", "Spacer");
    var structLinearColor = EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");

    var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
    var fnGetObjName = EnsureFunction(asset, clsSysLib, "GetObjectName");
    var fnIsUsageType = EnsureFunction(asset, clsPerkAsset, "IsUsageType");
    var fnGetRankDesc = EnsureFunction(asset, clsPerkAsset, "GetRankDescription");
    var fnConvTextToStr = EnsureFunction(asset, clsTextLib, "Conv_TextToString");
    var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");
    var fnBuildStrInt = EnsureFunction(asset, clsStrLib, "BuildString_Int");
    var fnConcatStr = EnsureFunction(asset, clsStrLib, "Concat_StrStr");
    var fnReplace = EnsureFunction(asset, clsStrLib, "Replace");
    var fnFindSubstr = EnsureFunction(asset, clsStrLib, "FindSubstring");
    var fnLeft = EnsureFunction(asset, clsStrLib, "Left");
    var fnRightChop = EnsureFunction(asset, clsStrLib, "RightChop");
    var fnStartsWith = EnsureFunction(asset, clsStrLib, "StartsWith");
    var fnGetCurrLang = EnsureFunction(asset, clsIntlLib, "GetCurrentLanguage");
    var fnAddInt = EnsureFunction(asset, clsMathLib, "Add_IntInt");
    var fnLessInt = EnsureFunction(asset, clsMathLib, "Less_IntInt");
    var fnGreaterEqualInt = EnsureFunction(asset, clsMathLib, "GreaterEqual_IntInt");
    var fnGreaterInt = EnsureFunction(asset, clsMathLib, "Greater_IntInt");
    var fnSetVisibility = EnsureFunction(asset, clsWidget, "SetVisibility");
    var fnSetColorOpacity = EnsureFunction(asset, clsImage, "SetColorAndOpacity");

    var clsIdx = FPackageIndex.FromExport(2);
    var uberIdx = FPackageIndex.FromExport(0);
    var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
    var editStrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

    var clsProps = clsExp.LoadedProperties.Where(p => p.Name.ToString() != "Item").ToList();
    if (!clsProps.Any(p => p.Name.ToString() == "Spacer_100"))
        clsProps.Add(MakeObjectProp(asset, clsIdx, "Spacer_100", clsSpacer, instWidgetFlags));
    clsProps.Add(MakeObjectProp(asset, clsIdx, "Perk", clsPerkAsset));
    clsProps.Add(MakeGenericProp(asset, "IntProperty", "Rank", 4));
    clsProps.Add(MakeGenericProp(asset, "StrProperty", "UnknownTitle", 16, editStrFlags));
    clsProps.Add(MakeGenericProp(asset, "StrProperty", "UnknownDesc", 16, editStrFlags));
    clsExp.LoadedProperties = clsProps.ToArray();

    var intLocalFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
    var strLocalFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;
    var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
    uberFunc.LoadedProperties = new FProperty[]
    {
        entryPointProp,
        MakeBoolProp(asset, "Temp_bValid"),
        MakeBoolProp(asset, "Temp_bActive"),
        MakeBoolProp(asset, "Temp_bPassive"),
        MakeBoolProp(asset, "Temp_bProf"),
        MakeBoolProp(asset, "Temp_bIsZh"),
        MakeBoolProp(asset, "Temp_bCond"),
        MakeGenericProp(asset, "IntProperty", "Temp_Open", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "Temp_Close", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "Temp_CloseNext", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "Temp_Guard", 4, intLocalFlags),
        MakeGenericProp(asset, "StrProperty", "Temp_ObjName", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "Temp_Lang", 16, strLocalFlags),
        MakeGenericProp(asset, "TextProperty", "Temp_DescText", 24, EPropertyFlags.CPF_None),
        MakeGenericProp(asset, "StrProperty", "Temp_DescStr", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "Temp_LeftStr", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "Temp_RightStr", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "Temp_PrefixStr", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "Temp_HeaderStr", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "Temp_FullStr", 16, strLocalFlags),
        MakeGenericProp(asset, "TextProperty", "Temp_FullText", 24, EPropertyFlags.CPF_None),
    };
    uberFunc.FunctionFlags |= EFunctionFlags.FUNC_HasDefaults;

    var asm = new KismetAssembler(asset);
    asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));
    asm.Label("entry10");

    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bValid"),
        CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "Perk"))));
    asm.JumpIfNot("unknownMode", Local(asset, uberIdx, "Temp_bValid"));

    // --- Normal Perk Mode ---
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "SizeBox_3"), fnSetVisibility, ByteConst(0)));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Spacer_100"), fnSetVisibility, ByteConst(0)));

    asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "Image_141"), "SetBrushFromTexture",
        Ctx(asset, Inst(asset, clsIdx, "Perk"), Inst(asset, clsPerkAsset, "Icon")),
        new EX_False()));

    asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockName"), "SetText",
        Ctx(asset, Inst(asset, clsIdx, "Perk"), Inst(asset, clsPerkAsset, "Title"))));

    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bPassive"),
        CallOn(asset, Inst(asset, clsIdx, "Perk"), fnIsUsageType, ByteConst(0))));
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bActive"),
        CallOn(asset, Inst(asset, clsIdx, "Perk"), fnIsUsageType, ByteConst(1))));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_ObjName"),
        CallOn(asset, ObjConst(cdoSysLib), fnGetObjName, Inst(asset, clsIdx, "Perk"))));
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bProf"),
        CallOn(asset, ObjConst(cdoStrLib), fnStartsWith,
            Local(asset, uberIdx, "Temp_ObjName"), StrConst("Proficiency_"), ByteConst(1))));
    asm.JumpIfNot("chkProfUsage", Local(asset, uberIdx, "Temp_bProf"));
    asm.Jump("doIconTint");
    asm.Label("chkProfUsage");
    asm.JumpIfNot("chkProfNotAct", Local(asset, uberIdx, "Temp_bPassive"));
    asm.Jump("doIconTint");
    asm.Label("chkProfNotAct");
    asm.JumpIfNot("markProf", Local(asset, uberIdx, "Temp_bActive"));
    asm.Jump("doIconTint");
    asm.Label("markProf");
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bProf"), new EX_True()));

    // Tint tooltip 64x64 icon: Passive magenta / Active cyan / Season 7 Proficiency official 4-category colors
    asm.Label("doIconTint");
    asm.JumpIfNot("tintNormal", Local(asset, uberIdx, "Temp_bProf"));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Image_141"), fnSetColorOpacity,
        LinearColorConst(structLinearColor, 0.82f, 0.56f, 0.04f, 1.0f)));
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bCond"),
        CallOn(asset, ObjConst(cdoStrLib), fnStartsWith, Local(asset, uberIdx, "Temp_ObjName"), StrConst("Proficiency_Combat"), ByteConst(1))));
    asm.JumpIfNot("chkSurvColor", Local(asset, uberIdx, "Temp_bCond"));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Image_141"), fnSetColorOpacity,
        LinearColorConst(structLinearColor, 0.72f, 0.10f, 0.10f, 1.0f)));
    asm.Jump("afterIconTint");
    asm.Label("chkSurvColor");
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bCond"),
        CallOn(asset, ObjConst(cdoStrLib), fnStartsWith, Local(asset, uberIdx, "Temp_ObjName"), StrConst("Proficiency_Survival"), ByteConst(1))));
    asm.JumpIfNot("chkMobColor", Local(asset, uberIdx, "Temp_bCond"));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Image_141"), fnSetColorOpacity,
        LinearColorConst(structLinearColor, 0.12f, 0.62f, 0.24f, 1.0f)));
    asm.Jump("afterIconTint");
    asm.Label("chkMobColor");
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bCond"),
        CallOn(asset, ObjConst(cdoStrLib), fnStartsWith, Local(asset, uberIdx, "Temp_ObjName"), StrConst("Proficiency_Mobility"), ByteConst(1))));
    asm.JumpIfNot("afterIconTint", Local(asset, uberIdx, "Temp_bCond"));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Image_141"), fnSetColorOpacity,
        LinearColorConst(structLinearColor, 0.10f, 0.48f, 0.78f, 1.0f)));
    asm.Jump("afterIconTint");

    asm.Label("tintNormal");
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Image_141"), fnSetColorOpacity,
        LinearColorConst(structLinearColor, 0.78f, 0.14f, 0.28f, 1.0f)));
    asm.JumpIfNot("afterIconTint", Local(asset, uberIdx, "Temp_bActive"));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Image_141"), fnSetColorOpacity,
        LinearColorConst(structLinearColor, 0.18f, 0.72f, 0.74f, 1.0f)));
    asm.Label("afterIconTint");

    // Detect game language: StartsWith(GetCurrentLanguage(), "zh", IgnoreCase=1)
    asm.Emit(Let(Local(asset, uberIdx, "Temp_Lang"),
        CallOn(asset, ObjConst(cdoIntlLib), fnGetCurrLang)));
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bIsZh"),
        CallOn(asset, ObjConst(cdoStrLib), fnStartsWith,
            Local(asset, uberIdx, "Temp_Lang"), StrConst("zh"), ByteConst(1))));

    asm.JumpIfNot("enHeader", Local(asset, uberIdx, "Temp_bIsZh"));

    // ZH header: "被动 | N 级\n" / "主动 | N 级\n" / "专精 | N 级\n"
    asm.Emit(Let(Local(asset, uberIdx, "Temp_PrefixStr"), UniStrConst("被动 | ")));
    asm.JumpIfNot("zhChkAct", Local(asset, uberIdx, "Temp_bProf"));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_PrefixStr"), UniStrConst("专精 | ")));
    asm.Jump("zhBuildHeader");
    asm.Label("zhChkAct");
    asm.JumpIfNot("zhBuildHeader", Local(asset, uberIdx, "Temp_bActive"));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_PrefixStr"), UniStrConst("主动 | ")));
    asm.Label("zhBuildHeader");
    asm.Emit(Let(Local(asset, uberIdx, "Temp_HeaderStr"),
        CallOn(asset, ObjConst(cdoStrLib), fnBuildStrInt,
            Local(asset, uberIdx, "Temp_PrefixStr"), StrConst(""), Inst(asset, clsIdx, "Rank"), UniStrConst(" 级\n"))));
    asm.Jump("afterHeader");

    // EN header: "Passive | Rank N\n" / "Active | Rank N\n" / "Proficiency | Rank N\n"
    asm.Label("enHeader");
    asm.Emit(Let(Local(asset, uberIdx, "Temp_PrefixStr"), StrConst("Passive | Rank ")));
    asm.JumpIfNot("enChkAct", Local(asset, uberIdx, "Temp_bProf"));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_PrefixStr"), StrConst("Proficiency | Rank ")));
    asm.Jump("enBuildHeader");
    asm.Label("enChkAct");
    asm.JumpIfNot("enBuildHeader", Local(asset, uberIdx, "Temp_bActive"));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_PrefixStr"), StrConst("Active | Rank ")));
    asm.Label("enBuildHeader");
    asm.Emit(Let(Local(asset, uberIdx, "Temp_HeaderStr"),
        CallOn(asset, ObjConst(cdoStrLib), fnBuildStrInt,
            Local(asset, uberIdx, "Temp_PrefixStr"), StrConst(""), Inst(asset, clsIdx, "Rank"), StrConst("\n"))));

    asm.Label("afterHeader");

    // Fetch rank description & strip rich-text tags (<br>, <br/>, <h>, </>, and any <...>)
    asm.Emit(Let(Local(asset, uberIdx, "Temp_DescText"),
        CallOn(asset, Inst(asset, clsIdx, "Perk"), fnGetRankDesc, Inst(asset, clsIdx, "Rank"))));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_DescStr"),
        CallOn(asset, ObjConst(cdoTextLib), fnConvTextToStr, Local(asset, uberIdx, "Temp_DescText"))));

    asm.Emit(Let(Local(asset, uberIdx, "Temp_DescStr"),
        CallOn(asset, ObjConst(cdoStrLib), fnReplace,
            Local(asset, uberIdx, "Temp_DescStr"), StrConst("<br/>"), StrConst("\n"), ByteConst(1))));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_DescStr"),
        CallOn(asset, ObjConst(cdoStrLib), fnReplace,
            Local(asset, uberIdx, "Temp_DescStr"), StrConst("<br>"), StrConst("\n"), ByteConst(1))));

    asm.Emit(Let(Local(asset, uberIdx, "Temp_Guard"), new EX_IntZero()));
    asm.Label("stripLoop");
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bCond"),
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "Temp_Guard"), IntConst(32))));
    asm.JumpIfNot("afterStrip", Local(asset, uberIdx, "Temp_bCond"));

    asm.Emit(Let(Local(asset, uberIdx, "Temp_Open"),
        CallOn(asset, ObjConst(cdoStrLib), fnFindSubstr,
            Local(asset, uberIdx, "Temp_DescStr"), StrConst("<"), new EX_False(), new EX_False(), new EX_IntZero())));
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bCond"),
        CallOn(asset, ObjConst(cdoMathLib), fnGreaterEqualInt, Local(asset, uberIdx, "Temp_Open"), new EX_IntZero())));
    asm.JumpIfNot("afterStrip", Local(asset, uberIdx, "Temp_bCond"));

    asm.Emit(Let(Local(asset, uberIdx, "Temp_Close"),
        CallOn(asset, ObjConst(cdoStrLib), fnFindSubstr,
            Local(asset, uberIdx, "Temp_DescStr"), StrConst(">"), new EX_False(), new EX_False(), Local(asset, uberIdx, "Temp_Open"))));
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bCond"),
        CallOn(asset, ObjConst(cdoMathLib), fnGreaterInt, Local(asset, uberIdx, "Temp_Close"), Local(asset, uberIdx, "Temp_Open"))));
    asm.JumpIfNot("afterStrip", Local(asset, uberIdx, "Temp_bCond"));

    asm.Emit(Let(Local(asset, uberIdx, "Temp_LeftStr"),
        CallOn(asset, ObjConst(cdoStrLib), fnLeft,
            Local(asset, uberIdx, "Temp_DescStr"), Local(asset, uberIdx, "Temp_Open"))));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_CloseNext"),
        CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "Temp_Close"), new EX_IntOne())));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_RightStr"),
        CallOn(asset, ObjConst(cdoStrLib), fnRightChop,
            Local(asset, uberIdx, "Temp_DescStr"), Local(asset, uberIdx, "Temp_CloseNext"))));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_DescStr"),
        CallOn(asset, ObjConst(cdoStrLib), fnConcatStr,
            Local(asset, uberIdx, "Temp_LeftStr"), Local(asset, uberIdx, "Temp_RightStr"))));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_Guard"),
        CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "Temp_Guard"), new EX_IntOne())));
    asm.Jump("stripLoop");

    asm.Label("afterStrip");
    asm.Emit(Let(Local(asset, uberIdx, "Temp_FullStr"),
        CallOn(asset, ObjConst(cdoStrLib), fnConcatStr,
            Local(asset, uberIdx, "Temp_HeaderStr"), Local(asset, uberIdx, "Temp_DescStr"))));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_FullText"),
        CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Local(asset, uberIdx, "Temp_FullStr"))));
    asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockDescription"), "SetText",
        Local(asset, uberIdx, "Temp_FullText")));
    asm.Jump("done");

    // --- Unknown Placeholder Tooltip Mode ---
    asm.Label("unknownMode");
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "SizeBox_3"), fnSetVisibility, ByteConst(1)));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Spacer_100"), fnSetVisibility, ByteConst(1)));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_FullText"),
        CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Inst(asset, clsIdx, "UnknownTitle"))));
    asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockName"), "SetText",
        Local(asset, uberIdx, "Temp_FullText")));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_FullText"),
        CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Inst(asset, clsIdx, "UnknownDesc"))));
    asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockDescription"), "SetText",
        Local(asset, uberIdx, "Temp_FullText")));

    asm.Label("done");
    asm.Emit(Ret(new EX_Nothing()));
    asm.Emit(new EX_EndOfScript());

    uberFunc.ScriptBytecode = asm.Build();
    SyncFunctionDeps(uberFunc, clsPerkAsset, structLinearColor, cdoSysLib, fnIsValid, fnGetObjName, fnIsUsageType, fnGetRankDesc,
        cdoTextLib, fnConvTextToStr, fnConvStrToText, cdoStrLib, fnBuildStrInt, fnConcatStr,
        fnReplace, fnFindSubstr, fnLeft, fnRightChop, fnStartsWith,
        cdoIntlLib, fnGetCurrLang, cdoMathLib, fnAddInt, fnLessInt, fnGreaterEqualInt, fnGreaterInt,
        fnSetVisibility, fnSetColorOpacity);
    SyncExportDeps(clsExp, clsPerkAsset, clsSpacer);

    foreach (var n in new[] { "BoolProperty", "IntProperty", "StrProperty", "TextProperty", "ObjectProperty" })
        asset.AddNameReference(FString.FromString(n));

    string outPath = Path.Combine(outDir, "PerkTooltip.uasset");
    asset.Write(outPath);
    Console.WriteLine($"Wrote {outPath}");
}

// ============================================================================
// 2. PerkIcon.uasset (cloned from LoadoutUpgrade.uasset -> 34x34 colored tile!)
//    WidgetTree:
//      Border_0 (1px dark frame) -> BorderBackground (3px padding, Magenta/Cyan fill)
//        -> Image_126 (26x26 black silhouette, SetToolTip attached here)
//    + Event Destruct clears Image_126.SetToolTip(None) and collapses/removes TooltipRef
// ============================================================================
static void BuildPerkIcon(string baseDir, string outDir)
{
    var asset = new UAsset(Path.Combine(baseDir, "LoadoutUpgrade.uasset"), EngineVersion.VER_UE4_27);
    asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/PerkIcon");
    asset.PackageGuid = Guid.NewGuid();

    var uberFunc = (FunctionExport)asset.Exports[0];
    var constructFunc = (FunctionExport)asset.Exports[1];
    var clsExp = (ClassExport)asset.Exports[2];
    var cdoExp = (NormalExport)asset.Exports[3];
    uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_PerkIcon");
    clsExp.ObjectName = FName.FromString(asset, "PerkIcon_C");
    cdoExp.ObjectName = FName.FromString(asset, "Default__PerkIcon_C");
    FixFuncMap(asset, clsExp, "ExecuteUbergraph_LoadoutUpgrade", "ExecuteUbergraph_PerkIcon");

    // Re-point Construct EntryPoint from 566 -> 10
    if (constructFunc.ScriptBytecode[0] is EX_LocalFinalFunction lf && lf.Parameters.Length == 1 && lf.Parameters[0] is EX_IntConst ep)
        ep.Value = 10;

    // Ensure Vector2D & LinearColor structs exist for properties
    var structLinearColor = EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
    EnsureScriptStruct(asset, "/Script/CoreUObject", "Vector2D");

    // Border_0 (idx 4) & BorderSlot_0 (idx 6): 1px dark outer frame
    var borderOuter = (NormalExport)asset.Exports[4];
    SetPropertyValue(borderOuter, "Padding", _ => { borderOuter.Data.RemoveAll(x => x.Name.ToString() == "Padding"); borderOuter.Data.Add(MakeMarginProp(asset, "Padding", 1f, 1f, 1f, 1f)); return true; },
        () => MakeMarginProp(asset, "Padding", 1f, 1f, 1f, 1f));
    SetPropertyValue(borderOuter, "BrushColor", _ => { borderOuter.Data.RemoveAll(x => x.Name.ToString() == "BrushColor"); borderOuter.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.015f, 0.015f, 0.015f, 0.90f)); return true; },
        () => MakeLinearColorProp(asset, "BrushColor", 0.015f, 0.015f, 0.015f, 0.90f));

    var borderSlotOuter = (NormalExport)asset.Exports[6];
    borderSlotOuter.Data.RemoveAll(x => x.Name.ToString() == "Padding");
    borderSlotOuter.Data.Add(MakeMarginProp(asset, "Padding", 1f, 1f, 1f, 1f));

    // BorderBackground (idx 5) & BorderSlot_0 (idx 7): 3px inner padding around icon
    var borderBg = (NormalExport)asset.Exports[5];
    borderBg.Data.RemoveAll(x => x.Name.ToString() == "Padding");
    borderBg.Data.Add(MakeMarginProp(asset, "Padding", 3f, 3f, 3f, 3f));

    var borderSlotInner = (NormalExport)asset.Exports[7];
    borderSlotInner.Data.RemoveAll(x => x.Name.ToString() == "Padding");
    borderSlotInner.Data.Add(MakeMarginProp(asset, "Padding", 3f, 3f, 3f, 3f));

    // Image_126 (idx 8): preserve black TintColor=(0,0,0,1), lock Brush.ImageSize=(26,26) -> 34x34 total tile
    var img126 = (NormalExport)asset.Exports[8];
    var brushProp = (StructPropertyData)img126.Data.First(p => p.Name.ToString() == "Brush");
    brushProp.Value.RemoveAll(p => p.Name.ToString() == "ImageSize");
    var imgSizeStruct = new StructPropertyData(FName.FromString(asset, "ImageSize"), FName.FromString(asset, "Vector2D"));
    imgSizeStruct.Value.Add(new Vector2DPropertyData(FName.FromString(asset, "ImageSize")) { Value = new FVector2D(26f, 26f) });
    brushProp.Value.Add(imgSizeStruct);

    var clsPerkAsset = EnsureClass(asset, "/Script/FSD", "PerkAsset");
    var clsSysLib = EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary");
    var cdoSysLib = EnsureCdo(asset, "/Script/Engine", "KismetSystemLibrary");
    var clsStrLib = EnsureClass(asset, "/Script/Engine", "KismetStringLibrary");
    var cdoStrLib = EnsureCdo(asset, "/Script/Engine", "KismetStringLibrary");
    var clsWidgetBpLib = EnsureClass(asset, "/Script/UMG", "WidgetBlueprintLibrary");
    var cdoWidgetBpLib = EnsureCdo(asset, "/Script/UMG", "WidgetBlueprintLibrary");
    var clsWidget = EnsureClass(asset, "/Script/UMG", "Widget");
    var clsUserWidget = EnsureClass(asset, "/Script/UMG", "UserWidget");
    var clsBorder = EnsureClass(asset, "/Script/UMG", "Border");
    var clsPerkTooltip = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/PerkTooltip", "PerkTooltip_C");

    var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
    var fnGetObjName = EnsureFunction(asset, clsSysLib, "GetObjectName");
    var fnStartsWith = EnsureFunction(asset, clsStrLib, "StartsWith");
    var fnIsUsageType = EnsureFunction(asset, clsPerkAsset, "IsUsageType");
    var fnSetObjProp = EnsureFunction(asset, clsSysLib, "SetObjectPropertyByName");
    var fnSetIntProp = EnsureFunction(asset, clsSysLib, "SetIntPropertyByName");
    var fnCreateWidget = EnsureFunction(asset, clsWidgetBpLib, "Create");
    var fnSetToolTip = EnsureFunction(asset, clsWidget, "SetToolTip");
    var fnSetVisibility = EnsureFunction(asset, clsWidget, "SetVisibility");
    var fnSetBrushColor = EnsureFunction(asset, clsBorder, "SetBrushColor");

    var clsIdx = FPackageIndex.FromExport(2);
    var uberIdx = FPackageIndex.FromExport(0);
    var widgetPropFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;

    var clsProps = clsExp.LoadedProperties
        .Where(p => p.Name.ToString() is not ("LoadoutData" or "ItemUpgrade" or "Equipped"))
        .ToList();
    clsProps.Add(MakeObjectProp(asset, clsIdx, "Perk", clsPerkAsset));
    clsProps.Add(MakeGenericProp(asset, "IntProperty", "Rank", 4));
    clsProps.Add(MakeObjectProp(asset, clsIdx, "TooltipRef", clsPerkTooltip, widgetPropFlags));
    clsExp.LoadedProperties = clsProps.ToArray();

    var strLocalFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;
    var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
    uberFunc.LoadedProperties = new FProperty[]
    {
        entryPointProp,
        MakeBoolProp(asset, "Temp_bValid"),
        MakeBoolProp(asset, "Temp_bPassive"),
        MakeBoolProp(asset, "Temp_bActive"),
        MakeBoolProp(asset, "Temp_bProf"),
        MakeBoolProp(asset, "Temp_bCond"),
        MakeGenericProp(asset, "StrProperty", "Temp_ObjName", 16, strLocalFlags),
        MakeObjectProp(asset, uberIdx, "Temp_Tip", clsPerkTooltip, widgetPropFlags),
    };

    var asm = new KismetAssembler(asset);
    asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));

    // --- Event Construct (@10) ---
    asm.Label("entry10");
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bValid"),
        CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "Perk"))));
    asm.JumpIfNot("done", Local(asset, uberIdx, "Temp_bValid"));

    asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "Image_126"), "SetBrushFromTexture",
        Ctx(asset, Inst(asset, clsIdx, "Perk"), Inst(asset, clsPerkAsset, "Icon")),
        new EX_False()));

    // Passive = Magenta; Active = Cyan; Season 7 Proficiency = Official 4-category colors
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bPassive"),
        CallOn(asset, Inst(asset, clsIdx, "Perk"), fnIsUsageType, ByteConst(0))));
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bActive"),
        CallOn(asset, Inst(asset, clsIdx, "Perk"), fnIsUsageType, ByteConst(1))));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_ObjName"),
        CallOn(asset, ObjConst(cdoSysLib), fnGetObjName, Inst(asset, clsIdx, "Perk"))));
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bProf"),
        CallOn(asset, ObjConst(cdoStrLib), fnStartsWith,
            Local(asset, uberIdx, "Temp_ObjName"), StrConst("Proficiency_"), ByteConst(1))));
    asm.JumpIfNot("piChkUsage", Local(asset, uberIdx, "Temp_bProf"));
    asm.Jump("piDoColor");
    asm.Label("piChkUsage");
    asm.JumpIfNot("piChkNotAct", Local(asset, uberIdx, "Temp_bPassive"));
    asm.Jump("piDoColor");
    asm.Label("piChkNotAct");
    asm.JumpIfNot("piMarkProf", Local(asset, uberIdx, "Temp_bActive"));
    asm.Jump("piDoColor");
    asm.Label("piMarkProf");
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bProf"), new EX_True()));

    asm.Label("piDoColor");
    asm.JumpIfNot("piNormalColor", Local(asset, uberIdx, "Temp_bProf"));
    // Unified Season 7 Proficiency badge: Gold/Amber fill + bright Gold border (clearly distinct from Red Passive & Blue Active)
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_0"), fnSetBrushColor,
        LinearColorConst(structLinearColor, 1.00f, 0.86f, 0.24f, 1.0f)));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "BorderBackground"), fnSetBrushColor,
        LinearColorConst(structLinearColor, 0.82f, 0.56f, 0.06f, 1.0f)));
    asm.Jump("afterBgColor");

    asm.Label("piNormalColor");
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_0"), fnSetBrushColor,
        LinearColorConst(structLinearColor, 0.85f, 0.85f, 0.88f, 0.85f)));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "BorderBackground"), fnSetBrushColor,
        LinearColorConst(structLinearColor, 0.67f, 0.068f, 0.17f, 1.0f)));
    asm.JumpIfNot("afterBgColor", Local(asset, uberIdx, "Temp_bActive"));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "BorderBackground"), fnSetBrushColor,
        LinearColorConst(structLinearColor, 0.10f, 0.55f, 0.57f, 1.0f)));
    asm.Label("afterBgColor");

    asm.Emit(LetObj(Local(asset, uberIdx, "Temp_Tip"),
        CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget,
            new EX_Self(), ObjConst(clsPerkTooltip), new EX_NoObject())));
    asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetObjProp,
        Local(asset, uberIdx, "Temp_Tip"), NameConst(asset, "Perk"), Inst(asset, clsIdx, "Perk")));
    asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp,
        Local(asset, uberIdx, "Temp_Tip"), NameConst(asset, "Rank"), Inst(asset, clsIdx, "Rank")));
    asm.Emit(LetObj(Inst(asset, clsIdx, "TooltipRef"), Local(asset, uberIdx, "Temp_Tip")));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Image_126"), fnSetToolTip, Local(asset, uberIdx, "Temp_Tip")));
    asm.Jump("done");

    // --- Event Destruct (clears Slate tooltip immediately on H close / removal) ---
    asm.Label("onDestruct");
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Image_126"), fnSetToolTip, new EX_NoObject()));
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bValid"),
        CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "TooltipRef"))));
    asm.JumpIfNot("done", Local(asset, uberIdx, "Temp_bValid"));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "TooltipRef"), fnSetVisibility, ByteConst(1)));
    asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TooltipRef"), "RemoveFromParent"));
    asm.Emit(LetObj(Inst(asset, clsIdx, "TooltipRef"), new EX_NoObject()));

    asm.Label("done");
    asm.Emit(Ret(new EX_Nothing()));
    asm.Emit(new EX_EndOfScript());

    uberFunc.ScriptBytecode = asm.Build();
    uint destructOff = asm.GetLabelOffset("onDestruct");

    AddEventDestruct(asset, clsExp, constructFunc, clsIdx, uberIdx, clsUserWidget, destructOff);

    SyncFunctionDeps(uberFunc, clsPerkAsset, structLinearColor, cdoSysLib, fnIsValid, fnGetObjName, cdoStrLib, fnStartsWith, fnIsUsageType,
        fnSetObjProp, fnSetIntProp, cdoWidgetBpLib, fnCreateWidget, clsPerkTooltip, fnSetToolTip, fnSetVisibility, fnSetBrushColor);
    SyncExportDeps(clsExp, clsPerkAsset, clsPerkTooltip);

    foreach (var n in new[] { "BoolProperty", "IntProperty", "FloatProperty", "StrProperty", "StructProperty", "ObjectProperty", "Vector2D", "LinearColor", "Margin" })
        asset.AddNameReference(FString.FromString(n));

    string outPath = Path.Combine(outDir, "PerkIcon.uasset");
    asset.Write(outPath);
    Console.WriteLine($"Wrote {outPath} (destructOff={destructOff})");
}

// ============================================================================
// 3. PerkStrip.uasset (cloned from ItemTooltip.uasset -> ZERO OuterIndex changes!)
//    - Passive first (Pass 0: UsageType=0), Active second (Pass 1: UsageType=1)
//    - Unlimited WrapBox_Perks (34x34 tiles, 4px gap)
//    - Unknown "?" badge: 34x34 dark-gray Border_3 + centered bright "?" + dark glass PerkTooltip
//      distinguishing Host Space Rig / Host Mission not ready / Client wild room, auto ZH/EN
//    - Event Destruct clears UnknownTipRef cleanly on H close
// ============================================================================
static void BuildPerkStrip(string baseDir, string outDir)
{
    var asset = new UAsset(Path.Combine(baseDir, "ItemTooltip.uasset"), EngineVersion.VER_UE4_27);
    asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/PerkStrip");
    asset.PackageGuid = Guid.NewGuid();

    var uberFunc = (FunctionExport)asset.Exports[0];
    var constructFunc = (FunctionExport)asset.Exports[1];
    var clsExp = (ClassExport)asset.Exports[2];
    var cdoExp = (NormalExport)asset.Exports[3];
    uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_PerkStrip");
    clsExp.ObjectName = FName.FromString(asset, "PerkStrip_C");
    cdoExp.ObjectName = FName.FromString(asset, "Default__PerkStrip_C");
    FixFuncMap(asset, clsExp, "ExecuteUbergraph_ItemTooltip", "ExecuteUbergraph_PerkStrip");

    var clsWrapBox = EnsureClass(asset, "/Script/UMG", "WrapBox");
    var cdoWrapBox = EnsureCdo(asset, "/Script/UMG", "WrapBox");
    var clsWrapBoxSlot = EnsureClass(asset, "/Script/UMG", "WrapBoxSlot");
    var clsBorder = EnsureClass(asset, "/Script/UMG", "Border");
    EnsureScriptStruct(asset, "/Script/CoreUObject", "Vector2D");
    EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
    EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
    EnsureEnum(asset, "/Script/UMG", "ESlateVisibility");
    EnsureEnum(asset, "/Script/SlateCore", "EHorizontalAlignment");
    EnsureEnum(asset, "/Script/SlateCore", "EVerticalAlignment");

    // WidgetTree (export 26, idx 25) -> RootWidget = VerticalBox_91 (export 23, idx 22)
    var widgetTree = (NormalExport)asset.Exports[25];
    SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(22); return true; },
        () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(22) });

    var rootVBox = (NormalExport)asset.Exports[22];
    rootVBox.Data.RemoveAll(p => p.Name.ToString() == "Slot");
    SetPropertyValue(rootVBox, "Slots",
        p =>
        {
            ((ArrayPropertyData)p).Value = new PropertyData[]
            {
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(24) },
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(23) }
            };
            return true;
        },
        () => new ArrayPropertyData(FName.FromString(asset, "Slots"))
        {
            ArrayType = FName.FromString(asset, "ObjectProperty"),
            Value = new PropertyData[]
            {
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(24) },
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(23) }
            }
        });

    // Convert Export 21 (idx 20, TextBlockDescription, Outer=WidgetTree, Slot=VerticalBoxSlot_1 idx 24) in-place to WrapBox_Perks
    var wrapBox = (NormalExport)asset.Exports[20];
    wrapBox.ClassIndex = clsWrapBox;
    wrapBox.TemplateIndex = cdoWrapBox;
    wrapBox.ObjectName = FName.FromString(asset, "WrapBox_Perks");
    SyncCreateDeps(wrapBox, clsWrapBox, cdoWrapBox);
    wrapBox.Data.Clear();
    wrapBox.Data.Add(new FloatPropertyData(FName.FromString(asset, "WrapSize")) { Value = 260f });
    wrapBox.Data.Add(new BoolPropertyData(FName.FromString(asset, "bExplicitWrapSize")) { Value = true });
    var innerPad = new StructPropertyData(FName.FromString(asset, "InnerSlotPadding"), FName.FromString(asset, "Vector2D"));
    innerPad.Value.Add(new Vector2DPropertyData(FName.FromString(asset, "InnerSlotPadding")) { Value = new FVector2D(4f, 4f) });
    wrapBox.Data.Add(innerPad);
    wrapBox.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(24) });
    wrapBox.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

    // Rewire Unknown "?" badge: VerticalBoxSlot_0 (idx 23) -> SizeBox_3 (idx 16) -> SizeBoxSlot_0 (idx 18) -> Border_3 (idx 6) -> BorderSlot_0 (idx 7) -> TextBlockName (idx 21)
    // ZERO OuterIndex modifications (SizeBox_3, Border_3, TextBlockName all already have Outer=WidgetTree)!
    var vSlot0 = (NormalExport)asset.Exports[23];
    SetPropertyValue(vSlot0, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(16); return true; },
        () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(16) });
    vSlot0.Data.RemoveAll(p => p.Name.ToString() == "HorizontalAlignment");
    vSlot0.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Left"));

    var sizeBoxUnk = (NormalExport)asset.Exports[16];
    SetPropertyValue(sizeBoxUnk, "WidthOverride", p => { ((FloatPropertyData)p).Value = 34f; return true; },
        () => new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 34f });
    SetPropertyValue(sizeBoxUnk, "HeightOverride", p => { ((FloatPropertyData)p).Value = 34f; return true; },
        () => new FloatPropertyData(FName.FromString(asset, "HeightOverride")) { Value = 34f });
    SetPropertyValue(sizeBoxUnk, "Slot", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(23); return true; },
        () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(23) });
    SetPropertyValue(sizeBoxUnk, "Visibility",
        p => { ((EnumPropertyData)p).Value = FName.FromString(asset, "ESlateVisibility::Collapsed"); return true; },
        () => new EnumPropertyData(FName.FromString(asset, "Visibility"))
        {
            EnumType = FName.FromString(asset, "ESlateVisibility"),
            Value = FName.FromString(asset, "ESlateVisibility::Collapsed")
        });

    var sbSlot0 = (NormalExport)asset.Exports[18];
    SetPropertyValue(sbSlot0, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(6); return true; },
        () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(6) });

    var borderUnk = (NormalExport)asset.Exports[6];
    borderUnk.Data.RemoveAll(p => p.Name.ToString() is "Background" or "BrushColor" or "HorizontalAlignment" or "VerticalAlignment");
    borderUnk.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.045f, 0.052f, 0.062f, 0.95f));
    borderUnk.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Center"));
    borderUnk.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));
    SetPropertyValue(borderUnk, "Slot", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(18); return true; },
        () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(18) });
    SetPropertyValue(borderUnk, "bIsVariable", p => { ((BoolPropertyData)p).Value = true; return true; },
        () => new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

    var borderUnkSlot = (NormalExport)asset.Exports[7];
    SetPropertyValue(borderUnkSlot, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(21); return true; },
        () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(21) });
    borderUnkSlot.Data.RemoveAll(p => p.Name.ToString() is "HorizontalAlignment" or "VerticalAlignment");
    borderUnkSlot.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Center"));
    borderUnkSlot.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));

    var textUnknown = (NormalExport)asset.Exports[21];
    textUnknown.Data.RemoveAll(p => p.Name.ToString() is "Visibility" or "ColorAndOpacity");
    textUnknown.Data.Add(MakeSlateColorProp(asset, "ColorAndOpacity", 0.90f, 0.90f, 0.90f, 1.0f));
    SetPropertyValue(textUnknown, "Slot", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(7); return true; },
        () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(7) });

    var clsPerkAsset = EnsureClass(asset, "/Script/FSD", "PerkAsset");
    var clsPlayerCharId = EnsureClass(asset, "/Script/FSD", "PlayerCharacterID");
    var clsFsdPlayerState = EnsureClass(asset, "/Script/FSD", "FSDPlayerState");
    var clsFsdGameState = EnsureClass(asset, "/Script/FSD", "FSDGameState");
    var clsGameFuncLib = EnsureClass(asset, "/Script/FSD", "GameFunctionLibrary");
    var cdoGameFuncLib = EnsureCdo(asset, "/Script/FSD", "GameFunctionLibrary");
    var clsPerkFuncLib = EnsureClass(asset, "/Script/FSD", "PerkFunctionLibrary");
    var cdoPerkFuncLib = EnsureCdo(asset, "/Script/FSD", "PerkFunctionLibrary");
    var clsSaveGameStateComp = EnsureClass(asset, "/Script/FSD", "SaveGameStateComponent");
    var structPerkItem = EnsureScriptStruct(asset, "/Script/FSD", "SaveGameStatePerkItem");

    var clsPlayerState = EnsureClass(asset, "/Script/Engine", "PlayerState");
    var clsPlayerController = EnsureClass(asset, "/Script/Engine", "PlayerController");
    var clsController = EnsureClass(asset, "/Script/Engine", "Controller");
    var clsGameStateBase = EnsureClass(asset, "/Script/Engine", "GameStateBase");
    var clsSysLib = EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary");
    var cdoSysLib = EnsureCdo(asset, "/Script/Engine", "KismetSystemLibrary");
    var clsArrLib = EnsureClass(asset, "/Script/Engine", "KismetArrayLibrary");
    var cdoArrLib = EnsureCdo(asset, "/Script/Engine", "KismetArrayLibrary");
    var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
    var cdoMathLib = EnsureCdo(asset, "/Script/Engine", "KismetMathLibrary");
    var clsStrLib = EnsureClass(asset, "/Script/Engine", "KismetStringLibrary");
    var cdoStrLib = EnsureCdo(asset, "/Script/Engine", "KismetStringLibrary");
    var clsTextLib = EnsureClass(asset, "/Script/Engine", "KismetTextLibrary");
    var cdoTextLib = EnsureCdo(asset, "/Script/Engine", "KismetTextLibrary");
    var clsIntlLib = EnsureClass(asset, "/Script/Engine", "KismetInternationalizationLibrary");
    var cdoIntlLib = EnsureCdo(asset, "/Script/Engine", "KismetInternationalizationLibrary");

    var clsWidgetBpLib = EnsureClass(asset, "/Script/UMG", "WidgetBlueprintLibrary");
    var cdoWidgetBpLib = EnsureCdo(asset, "/Script/UMG", "WidgetBlueprintLibrary");
    var clsUserWidget = EnsureClass(asset, "/Script/UMG", "UserWidget");
    var clsWidget = EnsureClass(asset, "/Script/UMG", "Widget");
    var clsPerkIcon = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/PerkIcon", "PerkIcon_C");
    var clsPerkTooltip = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/PerkTooltip", "PerkTooltip_C");

    var clsGameplayStatics = EnsureClass(asset, "/Script/Engine", "GameplayStatics");
    var cdoGameplayStatics = EnsureCdo(asset, "/Script/Engine", "GameplayStatics");
    var fnGetPlayerController = EnsureFunction(asset, clsGameplayStatics, "GetPlayerController");
    var fnGetFsdGameState = EnsureFunction(asset, clsGameFuncLib, "GetFSDGameState");
    var fnGetPlayerName = EnsureFunction(asset, clsPlayerState, "GetPlayerName");
    var fnGetSelectedCharId = EnsureFunction(asset, clsFsdPlayerState, "GetSelectedCharacterID");
    var fnGetCharEquippedPerks = EnsureFunction(asset, clsPerkFuncLib, "GetCharacterEquippedPerks");
    var fnGetAvailPerks = EnsureFunction(asset, clsPerkFuncLib, "GetAvailablePerks");
    var fnIsUsageType = EnsureFunction(asset, clsPerkAsset, "IsUsageType");
    var fnGetCurrentRank = EnsureFunction(asset, clsPerkAsset, "GetCurrentRank");
    var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
    var fnGetObjName = EnsureFunction(asset, clsSysLib, "GetObjectName");
    var fnSetObjProp = EnsureFunction(asset, clsSysLib, "SetObjectPropertyByName");
    var fnSetIntProp = EnsureFunction(asset, clsSysLib, "SetIntPropertyByName");
    var fnSetStrProp = EnsureFunction(asset, clsSysLib, "SetStringPropertyByName");
    var fnArrLen = EnsureFunction(asset, clsArrLib, "Array_Length");
    var fnArrGet = EnsureFunction(asset, clsArrLib, "Array_Get");
    var fnAddInt = EnsureFunction(asset, clsMathLib, "Add_IntInt");
    var fnLessInt = EnsureFunction(asset, clsMathLib, "Less_IntInt");
    var fnGreaterInt = EnsureFunction(asset, clsMathLib, "Greater_IntInt");
    var fnEqInt = EnsureFunction(asset, clsMathLib, "EqualEqual_IntInt");
    var fnEqObj = EnsureFunction(asset, clsMathLib, "EqualEqual_ObjectObject");
    var fnByteToInt = EnsureFunction(asset, clsMathLib, "Conv_ByteToInt");
    var fnEqStr = EnsureFunction(asset, clsStrLib, "EqualEqual_StrStr");
    var fnStartsWith = EnsureFunction(asset, clsStrLib, "StartsWith");
    var fnRightChop = EnsureFunction(asset, clsStrLib, "RightChop");
    var fnParseIntoArray = EnsureFunction(asset, clsStrLib, "ParseIntoArray");
    var fnSplit = EnsureFunction(asset, clsStrLib, "Split");
    var fnStrToInt = EnsureFunction(asset, clsStrLib, "Conv_StringToInt");
    var fnGetCurrLang = EnsureFunction(asset, clsIntlLib, "GetCurrentLanguage");
    var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");
    var fnCreateWidget = EnsureFunction(asset, clsWidgetBpLib, "Create");
    var fnAddChildToWrapBox = EnsureFunction(asset, clsWrapBox, "AddChildToWrapBox");
    var fnSetVisibility = EnsureFunction(asset, clsWidget, "SetVisibility");
    var fnSetToolTip = EnsureFunction(asset, clsWidget, "SetToolTip");

    var clsIdx = FPackageIndex.FromExport(2);
    var uberIdx = FPackageIndex.FromExport(0);

    var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
    var objLocalFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
    var widgetLocalFlags = objLocalFlags | EPropertyFlags.CPF_InstancedReference;
    var intLocalFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
    var strLocalFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

    var clsProps = clsExp.LoadedProperties
        .Where(p => p.Name.ToString() is not ("TextBlockDescription" or "Item"))
        .ToList();
    clsProps.Add(MakeObjectProp(asset, clsIdx, "WrapBox_Perks", clsWrapBox, instWidgetFlags));
    if (!clsProps.Any(p => p.Name.ToString() == "Border_3"))
        clsProps.Add(MakeObjectProp(asset, clsIdx, "Border_3", clsBorder, instWidgetFlags));
    clsProps.Add(MakeObjectProp(asset, clsIdx, "UnknownTipRef", clsPerkTooltip, widgetLocalFlags));
    clsProps.Add(MakeGenericProp(asset, "StrProperty", "PlayerName", 16, EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash));
    clsProps.Add(MakeObjectProp(asset, clsIdx, "CharacterID", clsPlayerCharId));
    clsExp.LoadedProperties = clsProps.ToArray();

    var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
    uberFunc.LoadedProperties = new FProperty[]
    {
        entryPointProp,
        MakeObjectProp(asset, uberIdx, "L_LocalPC", clsPlayerController, objLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_LocalPS", clsFsdPlayerState, objLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_GameState", clsFsdGameState, objLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_CandBasePS", clsPlayerState, objLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_CandPS", clsFsdPlayerState, objLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_TargetPS", clsFsdPlayerState, objLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_SGSC", clsSaveGameStateComp, widgetLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_Perk", clsPerkAsset, objLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_CharID", clsPlayerCharId, objLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_CandCharID", clsPlayerCharId, objLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_IconWidget", clsPerkIcon, widgetLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_WrapSlot", clsWrapBoxSlot, widgetLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_UnkTip", clsPerkTooltip, widgetLocalFlags),
        MakeStructProp(asset, "L_PerkItem", structPerkItem, 16),
        MakeArrayProp(asset, "L_LocalPerks", MakeObjectProp(asset, uberIdx, "L_LocalPerks", clsPerkAsset, objLocalFlags)),
        MakeArrayProp(asset, "L_AllPerks", MakeObjectProp(asset, uberIdx, "L_AllPerks", clsPerkAsset, objLocalFlags)),
        MakeArrayProp(asset, "L_Tokens", MakeGenericProp(asset, "StrProperty", "L_Tokens", 16, strLocalFlags)),
        MakeGenericProp(asset, "IntProperty", "L_Len", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "L_Idx", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "L_AvailLen", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "L_AvailIdx", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "L_Pass", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "L_Added", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "L_Rank", 4, intLocalFlags),
        MakeByteProp(asset, "L_WantUsage", EnsureEnum(asset, "/Script/FSD", "EPerkUsageType"), intLocalFlags),
        MakeBoolProp(asset, "L_Cond"),
        MakeBoolProp(asset, "L_IsProf"),
        MakeBoolProp(asset, "L_IsLocal"),
        MakeBoolProp(asset, "L_IsZh"),
        MakeGenericProp(asset, "StrProperty", "L_PSName", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "L_Lang", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "L_UnkTitle", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "L_UnkDesc", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "L_GenState", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "L_Body", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "L_Token", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "L_TokName", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "L_TokRankStr", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "L_ObjName", 16, strLocalFlags),
        MakeGenericProp(asset, "TextProperty", "L_TipText", 24, EPropertyFlags.CPF_None),
    };
    uberFunc.FunctionFlags |= EFunctionFlags.FUNC_HasDefaults;

    var asm = new KismetAssembler(asset);
    asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));
    asm.Label("entry10");

    asm.Emit(Let(Local(asset, uberIdx, "L_Added"), new EX_IntZero()));
    asm.Emit(LetObj(Local(asset, uberIdx, "L_TargetPS"), new EX_NoObject()));

    asm.Emit(LetObj(Local(asset, uberIdx, "L_LocalPC"),
        CallOn(asset, ObjConst(cdoGameplayStatics), fnGetPlayerController, new EX_Self(), new EX_IntZero())));
    asm.Emit(LetObj(Local(asset, uberIdx, "L_LocalPS"),
        DynCast(clsFsdPlayerState, Ctx(asset, Local(asset, uberIdx, "L_LocalPC"), Inst(asset, clsController, "PlayerState")))));

    asm.Emit(LetObj(Local(asset, uberIdx, "L_GameState"),
        CallOn(asset, ObjConst(cdoGameFuncLib), fnGetFsdGameState, new EX_Self())));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_GameState"))));
    asm.JumpIfNot("afterFindPS", Local(asset, uberIdx, "L_Cond"));

    // Pass A: Match by PlayerName
    asm.Emit(Let(Local(asset, uberIdx, "L_Len"),
        CallOn(asset, ObjConst(cdoArrLib), fnArrLen,
            Ctx(asset, Local(asset, uberIdx, "L_GameState"), Inst(asset, clsGameStateBase, "PlayerArray")))));
    asm.Emit(Let(Local(asset, uberIdx, "L_Idx"), new EX_IntZero()));
    asm.Label("findNameLoop");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_Len"))));
    asm.JumpIfNot("findCharFallback", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
        Ctx(asset, Local(asset, uberIdx, "L_GameState"), Inst(asset, clsGameStateBase, "PlayerArray")),
        Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_CandBasePS")));
    asm.Emit(LetObj(Local(asset, uberIdx, "L_CandPS"), DynCast(clsFsdPlayerState, Local(asset, uberIdx, "L_CandBasePS"))));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_CandPS"))));
    asm.JumpIfNot("findNameNext", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_PSName"), CallOn(asset, Local(asset, uberIdx, "L_CandPS"), fnGetPlayerName)));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoStrLib), fnEqStr, Local(asset, uberIdx, "L_PSName"), Inst(asset, clsIdx, "PlayerName"))));
    asm.JumpIfNot("findNameNext", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(LetObj(Local(asset, uberIdx, "L_TargetPS"), Local(asset, uberIdx, "L_CandPS")));
    asm.Jump("afterFindPS");
    asm.Label("findNameNext");
    asm.Emit(Let(Local(asset, uberIdx, "L_Idx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "L_Idx"), new EX_IntOne())));
    asm.Jump("findNameLoop");

    // Pass B: Fallback match by CharacterID
    asm.Label("findCharFallback");
    asm.Emit(Let(Local(asset, uberIdx, "L_Idx"), new EX_IntZero()));
    asm.Label("findCharLoop");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_Len"))));
    asm.JumpIfNot("afterFindPS", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
        Ctx(asset, Local(asset, uberIdx, "L_GameState"), Inst(asset, clsGameStateBase, "PlayerArray")),
        Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_CandBasePS")));
    asm.Emit(LetObj(Local(asset, uberIdx, "L_CandPS"), DynCast(clsFsdPlayerState, Local(asset, uberIdx, "L_CandBasePS"))));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_CandPS"))));
    asm.JumpIfNot("findCharNext", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(LetObj(Local(asset, uberIdx, "L_CandCharID"), CallOn(asset, Local(asset, uberIdx, "L_CandPS"), fnGetSelectedCharId)));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnEqObj, Local(asset, uberIdx, "L_CandCharID"), Inst(asset, clsIdx, "CharacterID"))));
    asm.JumpIfNot("findCharNext", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(LetObj(Local(asset, uberIdx, "L_TargetPS"), Local(asset, uberIdx, "L_CandPS")));
    asm.Jump("afterFindPS");
    asm.Label("findCharNext");
    asm.Emit(Let(Local(asset, uberIdx, "L_Idx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "L_Idx"), new EX_IntOne())));
    asm.Jump("findCharLoop");

    asm.Label("afterFindPS");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_IsLocal"), new EX_False()));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_TargetPS"))));
    asm.JumpIfNot("branchUnknown", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_IsLocal"),
        CallOn(asset, ObjConst(cdoMathLib), fnEqObj, Local(asset, uberIdx, "L_TargetPS"), Local(asset, uberIdx, "L_LocalPS"))));
    // Local player always reads zero-latency local save directly (avoids client RPC round-trip lag on instant H press)
    asm.JumpIfNot("branchSynced", Local(asset, uberIdx, "L_IsLocal"));
    asm.Jump("branchLocal");

    // Branch 1 (v3.1 priority): Synced FSDPlayerState.LevelGenerationState ("BIP1|<ObjName>:<Rank>,..." or "BIP1|NONE")
    asm.Label("branchSynced");
    asm.Emit(Let(Local(asset, uberIdx, "L_GenState"),
        Ctx(asset, Local(asset, uberIdx, "L_TargetPS"), Inst(asset, clsFsdPlayerState, "LevelGenerationState"))));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoStrLib), fnStartsWith,
            Local(asset, uberIdx, "L_GenState"), StrConst("BIP1|"), ByteConst(0))));
    asm.JumpIfNot("branchNative", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoStrLib), fnEqStr,
            Local(asset, uberIdx, "L_GenState"), StrConst("BIP1|NONE"))));
    asm.JumpIfNot("syncParseTokens", Local(asset, uberIdx, "L_Cond"));
    asm.Jump("branchNoPerks");

    asm.Label("syncParseTokens");
    asm.Emit(Let(Local(asset, uberIdx, "L_Body"),
        CallOn(asset, ObjConst(cdoStrLib), fnRightChop, Local(asset, uberIdx, "L_GenState"), IntConst(5))));
    asm.Emit(Let(Local(asset, uberIdx, "L_Tokens"),
        CallOn(asset, ObjConst(cdoStrLib), fnParseIntoArray,
            Local(asset, uberIdx, "L_Body"), StrConst(","), new EX_True())));
    asm.Emit(Let(Local(asset, uberIdx, "L_Len"),
        CallOn(asset, ObjConst(cdoArrLib), fnArrLen, Local(asset, uberIdx, "L_Tokens"))));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnGreaterInt, Local(asset, uberIdx, "L_Len"), IntConst(32))));
    asm.JumpIfNot("syncCapOk", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_Len"), IntConst(32)));
    asm.Label("syncCapOk");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnGreaterInt, Local(asset, uberIdx, "L_Len"), new EX_IntZero())));
    asm.JumpIfNot("branchNative", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(Let(Local(asset, uberIdx, "L_AllPerks"),
        CallOn(asset, ObjConst(cdoPerkFuncLib), fnGetAvailPerks)));
    asm.Emit(Let(Local(asset, uberIdx, "L_AvailLen"),
        CallOn(asset, ObjConst(cdoArrLib), fnArrLen, Local(asset, uberIdx, "L_AllPerks"))));

    asm.Emit(Let(Local(asset, uberIdx, "L_Pass"), new EX_IntZero()));
    asm.Label("syncPassLoop");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Pass"), IntConst(3))));
    asm.JumpIfNot("branchNative", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(Let(Local(asset, uberIdx, "L_Idx"), new EX_IntZero()));
    asm.Label("syncTokLoop");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_Len"))));
    asm.JumpIfNot("syncPassNext", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
        Local(asset, uberIdx, "L_Tokens"), Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_Token")));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoStrLib), fnSplit,
            Local(asset, uberIdx, "L_Token"), StrConst(":"),
            Local(asset, uberIdx, "L_TokName"), Local(asset, uberIdx, "L_TokRankStr"),
            ByteConst(0), ByteConst(1))));
    asm.JumpIfNot("syncTokNext", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(Let(Local(asset, uberIdx, "L_AvailIdx"), new EX_IntZero()));
    asm.Label("syncAvailLoop");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_AvailIdx"), Local(asset, uberIdx, "L_AvailLen"))));
    asm.JumpIfNot("syncTokNext", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
        Local(asset, uberIdx, "L_AllPerks"), Local(asset, uberIdx, "L_AvailIdx"), Local(asset, uberIdx, "L_Perk")));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_Perk"))));
    asm.JumpIfNot("syncAvailNext", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        Ctx(asset, Local(asset, uberIdx, "L_Perk"), Inst(asset, clsPerkAsset, "bIsEquippable"))));
    asm.JumpIfNot("syncAvailNext", Local(asset, uberIdx, "L_Cond"));
    EmitPerkMatchesPass(asset, asm, uberIdx, cdoSysLib, fnGetObjName, cdoStrLib, fnStartsWith, cdoMathLib, fnEqInt, fnIsUsageType,
        "L_Perk", "L_Pass", "L_ObjName", "L_IsProf", "L_Cond", "sp", "syncAvailNext");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoStrLib), fnEqStr, Local(asset, uberIdx, "L_ObjName"), Local(asset, uberIdx, "L_TokName"))));
    asm.JumpIfNot("syncAvailNext", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(Let(Local(asset, uberIdx, "L_Rank"),
        CallOn(asset, ObjConst(cdoStrLib), fnStrToInt, Local(asset, uberIdx, "L_TokRankStr"))));
    EmitAddPerkIcon(asset, asm, uberIdx, clsIdx, cdoWidgetBpLib, fnCreateWidget, clsPerkIcon, cdoSysLib, fnSetObjProp, fnSetIntProp, fnAddChildToWrapBox, cdoMathLib, fnAddInt);
    asm.Jump("syncTokNext");

    asm.Label("syncAvailNext");
    asm.Emit(Let(Local(asset, uberIdx, "L_AvailIdx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "L_AvailIdx"), new EX_IntOne())));
    asm.Jump("syncAvailLoop");
    asm.Label("syncTokNext");
    asm.Emit(Let(Local(asset, uberIdx, "L_Idx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "L_Idx"), new EX_IntOne())));
    asm.Jump("syncTokLoop");
    asm.Label("syncPassNext");
    asm.Emit(Let(Local(asset, uberIdx, "L_Pass"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "L_Pass"), new EX_IntOne())));
    asm.Jump("syncPassLoop");

    // Branch 2 (fallback): Native SaveGameStateComponent.EquippedPerks (Pass 0=Passive, 1=Active, 2=Proficiency)
    asm.Label("branchNative");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "L_Added"), new EX_IntZero())));
    asm.JumpIfNot("done", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(LetObj(Local(asset, uberIdx, "L_SGSC"),
        Ctx(asset, Local(asset, uberIdx, "L_TargetPS"), Inst(asset, clsFsdPlayerState, "SaveGameStateComponent"))));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_SGSC"))));
    asm.JumpIfNot("branchLocal", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(Let(Local(asset, uberIdx, "L_Len"),
        CallOn(asset, ObjConst(cdoArrLib), fnArrLen,
            Ctx(asset, Local(asset, uberIdx, "L_SGSC"), Inst(asset, clsSaveGameStateComp, "EquippedPerks")))));
    asm.Emit(Let(Local(asset, uberIdx, "L_Pass"), new EX_IntZero()));
    asm.Label("natPassLoop");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Pass"), IntConst(3))));
    asm.JumpIfNot("branchLocal", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(Let(Local(asset, uberIdx, "L_Idx"), new EX_IntZero()));
    asm.Label("natItemLoop");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_Len"))));
    asm.JumpIfNot("natPassNext", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
        Ctx(asset, Local(asset, uberIdx, "L_SGSC"), Inst(asset, clsSaveGameStateComp, "EquippedPerks")),
        Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_PerkItem")));
    asm.Emit(LetObj(Local(asset, uberIdx, "L_Perk"),
        StructMember(asset, structPerkItem, "Perk", Local(asset, uberIdx, "L_PerkItem"))));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_Perk"))));
    asm.JumpIfNot("natItemNext", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        Ctx(asset, Local(asset, uberIdx, "L_Perk"), Inst(asset, clsPerkAsset, "bIsEquippable"))));
    asm.JumpIfNot("natItemNext", Local(asset, uberIdx, "L_Cond"));
    EmitPerkMatchesPass(asset, asm, uberIdx, cdoSysLib, fnGetObjName, cdoStrLib, fnStartsWith, cdoMathLib, fnEqInt, fnIsUsageType,
        "L_Perk", "L_Pass", "L_ObjName", "L_IsProf", "L_Cond", "np", "natItemNext");

    asm.Emit(Let(Local(asset, uberIdx, "L_Rank"),
        CallOn(asset, ObjConst(cdoMathLib), fnByteToInt,
            StructMember(asset, structPerkItem, "Rank", Local(asset, uberIdx, "L_PerkItem")))));
    EmitAddPerkIcon(asset, asm, uberIdx, clsIdx, cdoWidgetBpLib, fnCreateWidget, clsPerkIcon, cdoSysLib, fnSetObjProp, fnSetIntProp, fnAddChildToWrapBox, cdoMathLib, fnAddInt);

    asm.Label("natItemNext");
    asm.Emit(Let(Local(asset, uberIdx, "L_Idx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "L_Idx"), new EX_IntOne())));
    asm.Jump("natItemLoop");
    asm.Label("natPassNext");
    asm.Emit(Let(Local(asset, uberIdx, "L_Pass"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "L_Pass"), new EX_IntOne())));
    asm.Jump("natPassLoop");

    // Branch 3: Local fallback via UPerkFunctionLibrary::GetCharacterEquippedPerks (Pass 0=Passive, 1=Active, 2=Proficiency)
    asm.Label("branchLocal");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "L_Added"), new EX_IntZero())));
    asm.JumpIfNot("done", Local(asset, uberIdx, "L_Cond"));
    asm.JumpIfNot("branchUnknown", Local(asset, uberIdx, "L_IsLocal"));

    asm.Emit(LetObj(Local(asset, uberIdx, "L_CharID"), CallOn(asset, Local(asset, uberIdx, "L_TargetPS"), fnGetSelectedCharId)));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_CharID"))));
    asm.JumpIfNot("useParamChar", Local(asset, uberIdx, "L_Cond"));
    asm.Jump("gotCharId");
    asm.Label("useParamChar");
    asm.Emit(LetObj(Local(asset, uberIdx, "L_CharID"), Inst(asset, clsIdx, "CharacterID")));
    asm.Label("gotCharId");

    asm.Emit(Let(Local(asset, uberIdx, "L_LocalPerks"),
        CallOn(asset, ObjConst(cdoPerkFuncLib), fnGetCharEquippedPerks, new EX_Self(), Local(asset, uberIdx, "L_CharID"))));
    asm.Emit(Let(Local(asset, uberIdx, "L_Len"),
        CallOn(asset, ObjConst(cdoArrLib), fnArrLen, Local(asset, uberIdx, "L_LocalPerks"))));

    asm.Emit(Let(Local(asset, uberIdx, "L_Pass"), new EX_IntZero()));
    asm.Label("locPassLoop");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Pass"), IntConst(3))));
    asm.JumpIfNot("locAfterLoop", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(Let(Local(asset, uberIdx, "L_Idx"), new EX_IntZero()));
    asm.Label("locItemLoop");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_Len"))));
    asm.JumpIfNot("locPassNext", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
        Local(asset, uberIdx, "L_LocalPerks"), Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_Perk")));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_Perk"))));
    asm.JumpIfNot("locItemNext", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        Ctx(asset, Local(asset, uberIdx, "L_Perk"), Inst(asset, clsPerkAsset, "bIsEquippable"))));
    asm.JumpIfNot("locItemNext", Local(asset, uberIdx, "L_Cond"));
    EmitPerkMatchesPass(asset, asm, uberIdx, cdoSysLib, fnGetObjName, cdoStrLib, fnStartsWith, cdoMathLib, fnEqInt, fnIsUsageType,
        "L_Perk", "L_Pass", "L_ObjName", "L_IsProf", "L_Cond", "lp", "locItemNext");

    asm.Emit(Let(Local(asset, uberIdx, "L_Rank"),
        CallOn(asset, Local(asset, uberIdx, "L_Perk"), fnGetCurrentRank, new EX_Self())));
    EmitAddPerkIcon(asset, asm, uberIdx, clsIdx, cdoWidgetBpLib, fnCreateWidget, clsPerkIcon, cdoSysLib, fnSetObjProp, fnSetIntProp, fnAddChildToWrapBox, cdoMathLib, fnAddInt);

    asm.Label("locItemNext");
    asm.Emit(Let(Local(asset, uberIdx, "L_Idx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "L_Idx"), new EX_IntOne())));
    asm.Jump("locItemLoop");
    asm.Label("locPassNext");
    asm.Emit(Let(Local(asset, uberIdx, "L_Pass"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "L_Pass"), new EX_IntOne())));
    asm.Jump("locPassLoop");

    asm.Label("locAfterLoop");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "L_Added"), new EX_IntZero())));
    asm.JumpIfNot("done", Local(asset, uberIdx, "L_Cond"));

    // Branch 4a: Known 0 perks equipped (local 0 perks OR teammate reported "BIP1|NONE")
    asm.Label("branchNoPerks");
    asm.Emit(Let(Local(asset, uberIdx, "L_TipText"),
        CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, StrConst("-"))));
    asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockName"), "SetText", Local(asset, uberIdx, "L_TipText")));

    asm.Emit(Let(Local(asset, uberIdx, "L_Lang"),
        CallOn(asset, ObjConst(cdoIntlLib), fnGetCurrLang)));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_IsZh"),
        CallOn(asset, ObjConst(cdoStrLib), fnStartsWith,
            Local(asset, uberIdx, "L_Lang"), StrConst("zh"), ByteConst(1))));

    asm.Emit(Let(Local(asset, uberIdx, "L_UnkTitle"), StrConst("No Perks Equipped")));
    asm.Emit(Let(Local(asset, uberIdx, "L_UnkDesc"),
        StrConst("This player has no active or passive perks equipped for the current class.")));
    asm.JumpIfNot("applyUnknownTip", Local(asset, uberIdx, "L_IsZh"));
    asm.Emit(Let(Local(asset, uberIdx, "L_UnkTitle"), UniStrConst("未携带特长")));
    asm.Emit(Let(Local(asset, uberIdx, "L_UnkDesc"),
        UniStrConst("该玩家当前职业未装备任何主动或被动特长。")));
    asm.Jump("applyUnknownTip");

    // Branch 4b: Unknown 34x34 dark-gray "?" badge + dark glass PerkTooltip (3 states x ZH/EN)
    asm.Label("branchUnknown");
    asm.Emit(Let(Local(asset, uberIdx, "L_TipText"),
        CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, StrConst("?"))));
    asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockName"), "SetText", Local(asset, uberIdx, "L_TipText")));

    asm.Emit(Let(Local(asset, uberIdx, "L_Lang"),
        CallOn(asset, ObjConst(cdoIntlLib), fnGetCurrLang)));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_IsZh"),
        CallOn(asset, ObjConst(cdoStrLib), fnStartsWith,
            Local(asset, uberIdx, "L_Lang"), StrConst("zh"), ByteConst(1))));

    // Title
    asm.Emit(Let(Local(asset, uberIdx, "L_UnkTitle"), StrConst("Perks Unknown")));
    asm.JumpIfNot("unkDescSelect", Local(asset, uberIdx, "L_IsZh"));
    asm.Emit(Let(Local(asset, uberIdx, "L_UnkTitle"), UniStrConst("特长未知")));

    // Desc: default = Client wild room (teammate without mod)
    asm.Label("unkDescSelect");
    asm.Emit(Let(Local(asset, uberIdx, "L_UnkDesc"),
        StrConst("Teammate does not have Better Build Inspector, and base game does not replicate perks to clients (unknown, not empty).")));
    asm.JumpIfNot("checkServerState", Local(asset, uberIdx, "L_IsZh"));
    asm.Emit(Let(Local(asset, uberIdx, "L_UnkDesc"),
        UniStrConst("该队友未安装 Better Build Inspector，且原版游戏未向客机复制特长；未知，不是空配置。")));

    asm.Label("checkServerState");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_LocalPS"))));
    asm.JumpIfNot("applyUnknownTip", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        Ctx(asset, Local(asset, uberIdx, "L_LocalPS"), Inst(asset, clsFsdPlayerState, "bIsServer"))));
    asm.JumpIfNot("applyUnknownTip", Local(asset, uberIdx, "L_Cond"));

    // Host: distinguish Space Rig vs In-Mission not ready yet
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        Ctx(asset, Local(asset, uberIdx, "L_LocalPS"), Inst(asset, clsFsdPlayerState, "IsOnSpaceRig"))));
    asm.JumpIfNot("hostInMissionUnk", Local(asset, uberIdx, "L_Cond"));

    // Host in Space Rig
    asm.Emit(Let(Local(asset, uberIdx, "L_UnkDesc"),
        StrConst("Teammate does not have Better Build Inspector; vanilla perks are not sent in the Space Rig and appear once in a mission.")));
    asm.JumpIfNot("applyUnknownTip", Local(asset, uberIdx, "L_IsZh"));
    asm.Emit(Let(Local(asset, uberIdx, "L_UnkDesc"),
        UniStrConst("该队友未安装 Better Build Inspector，大厅阶段原版不下发特长数据；进入任务后可见。")));
    asm.Jump("applyUnknownTip");

    // Host in Mission, perk info unavailable
    asm.Label("hostInMissionUnk");
    asm.Emit(Let(Local(asset, uberIdx, "L_UnkDesc"),
        StrConst("Unable to capture perk information.")));
    asm.JumpIfNot("applyUnknownTip", Local(asset, uberIdx, "L_IsZh"));
    asm.Emit(Let(Local(asset, uberIdx, "L_UnkDesc"),
        UniStrConst("未能捕获特长信息")));

    asm.Label("applyUnknownTip");
    asm.Emit(LetObj(Local(asset, uberIdx, "L_UnkTip"),
        CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget,
            new EX_Self(), ObjConst(clsPerkTooltip), new EX_NoObject())));
    asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
        Local(asset, uberIdx, "L_UnkTip"), NameConst(asset, "UnknownTitle"), Local(asset, uberIdx, "L_UnkTitle")));
    asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
        Local(asset, uberIdx, "L_UnkTip"), NameConst(asset, "UnknownDesc"), Local(asset, uberIdx, "L_UnkDesc")));
    asm.Emit(LetObj(Inst(asset, clsIdx, "UnknownTipRef"), Local(asset, uberIdx, "L_UnkTip")));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_3"), fnSetToolTip, Local(asset, uberIdx, "L_UnkTip")));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "SizeBox_3"), fnSetVisibility, ByteConst(0)));
    asm.Jump("done");

    // --- Event Destruct (cleans up unknown glass tooltip on H close) ---
    asm.Label("onDestruct");
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_3"), fnSetToolTip, new EX_NoObject()));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "UnknownTipRef"))));
    asm.JumpIfNot("done", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(CallOn(asset, Inst(asset, clsIdx, "UnknownTipRef"), fnSetVisibility, ByteConst(1)));
    asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "UnknownTipRef"), "RemoveFromParent"));
    asm.Emit(LetObj(Inst(asset, clsIdx, "UnknownTipRef"), new EX_NoObject()));

    asm.Label("done");
    asm.Emit(Ret(new EX_Nothing()));
    asm.Emit(new EX_EndOfScript());

    uberFunc.ScriptBytecode = asm.Build();
    uint destructOff = asm.GetLabelOffset("onDestruct");

    AddEventDestruct(asset, clsExp, constructFunc, clsIdx, uberIdx, clsUserWidget, destructOff);

    if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == structPerkItem.Index))
        uberFunc.SerializationBeforeSerializationDependencies.Add(structPerkItem);
    SyncFunctionDeps(uberFunc, clsFsdPlayerState, clsFsdGameState, clsPerkAsset, clsPlayerCharId, clsSaveGameStateComp, structPerkItem,
        EnsureEnum(asset, "/Script/FSD", "EPerkUsageType"),
        clsPlayerState, clsPlayerController, clsController, clsGameStateBase, clsWrapBox, clsWrapBoxSlot, clsBorder,
        cdoGameFuncLib, fnGetFsdGameState, cdoPerkFuncLib, fnGetCharEquippedPerks, fnGetAvailPerks, cdoGameplayStatics, fnGetPlayerController, fnGetPlayerName, fnGetSelectedCharId,
        fnIsUsageType, fnGetCurrentRank, cdoSysLib, fnIsValid, fnGetObjName, fnSetObjProp, fnSetIntProp, fnSetStrProp, cdoArrLib, fnArrLen, fnArrGet,
        cdoMathLib, fnAddInt, fnLessInt, fnGreaterInt, fnEqInt, fnEqObj, fnByteToInt, cdoStrLib, fnEqStr, fnStartsWith, fnRightChop, fnParseIntoArray, fnSplit, fnStrToInt, cdoIntlLib, fnGetCurrLang,
        cdoTextLib, fnConvStrToText, cdoWidgetBpLib, fnCreateWidget, clsPerkIcon, clsPerkTooltip, fnAddChildToWrapBox, fnSetVisibility, fnSetToolTip);
    SyncExportDeps(clsExp, clsWrapBox, clsBorder, clsPlayerCharId, clsPerkAsset, clsPerkTooltip);

    foreach (var n in new[] { "EnumProperty", "ByteProperty", "FloatProperty", "BoolProperty", "StructProperty", "Vector2D", "LinearColor", "SlateColor", "ObjectProperty", "ArrayProperty", "StrProperty", "TextProperty", "EHorizontalAlignment", "EVerticalAlignment", "HAlign_Left", "HAlign_Center", "VAlign_Center" })
        asset.AddNameReference(FString.FromString(n));

    string outPath = Path.Combine(outDir, "PerkStrip.uasset");
    asset.Write(outPath);
    Console.WriteLine($"Wrote {outPath} (destructOff={destructOff})");
}

static void EmitAddPerkIcon(
    UAsset asset, KismetAssembler asm, FPackageIndex uberIdx, FPackageIndex clsIdx,
    FPackageIndex cdoWidgetBpLib, FPackageIndex fnCreateWidget, FPackageIndex clsPerkIcon,
    FPackageIndex cdoSysLib, FPackageIndex fnSetObjProp, FPackageIndex fnSetIntProp,
    FPackageIndex fnAddChildToWrapBox, FPackageIndex cdoMathLib, FPackageIndex fnAddInt)
{
    asm.Emit(LetObj(Local(asset, uberIdx, "L_IconWidget"),
        CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget,
            new EX_Self(), ObjConst(clsPerkIcon), new EX_NoObject())));
    asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetObjProp,
        Local(asset, uberIdx, "L_IconWidget"), NameConst(asset, "Perk"), Local(asset, uberIdx, "L_Perk")));
    asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp,
        Local(asset, uberIdx, "L_IconWidget"), NameConst(asset, "Rank"), Local(asset, uberIdx, "L_Rank")));
    asm.Emit(LetObj(Local(asset, uberIdx, "L_WrapSlot"),
        CallOn(asset, Inst(asset, clsIdx, "WrapBox_Perks"), fnAddChildToWrapBox, Local(asset, uberIdx, "L_IconWidget"))));
    asm.Emit(Let(Local(asset, uberIdx, "L_Added"),
        CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "L_Added"), new EX_IntOne())));
}
