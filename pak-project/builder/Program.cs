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

    BuildPerkTooltip(baselineBiDir, outBiDir);
    BuildPerkIcon(baselineBiDir, outBiDir);
    BuildPerkStrip(baselineBiDir, outBiDir);
    BuildLoadoutPlayers(baselineBiDir, outBiDir);
    BuildLoadoutPage(baselineBiDir, outBiDir);
    BuildBuildInspector(baselineBiDir, outBiDir);

    Console.WriteLine("\n=== RUNNING FULL RELOAD + BYTECODE + EDL AUDIT ===");
    foreach (var name in new[] { "PerkTooltip", "PerkIcon", "PerkStrip", "LoadoutPlayers", "LoadoutPage", "BuildInspector" })
    {
        BytecodeAuditor.AuditAsset(Path.Combine(outBiDir, name + ".uasset"));
    }
    Console.WriteLine("ALL 6 ASSETS GENERATED AND AUDITED SUCCESSFULLY!");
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
        MakeBoolProp(asset, "Temp_bIsZh"),
        MakeBoolProp(asset, "Temp_bCond"),
        MakeGenericProp(asset, "IntProperty", "Temp_Open", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "Temp_Close", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "Temp_CloseNext", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "Temp_Guard", 4, intLocalFlags),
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

    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bActive"),
        CallOn(asset, Inst(asset, clsIdx, "Perk"), fnIsUsageType, ByteConst(1))));

    // Tint tooltip 64x64 icon (Passive magenta / Active cyan, matching DRG Figure 3)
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

    // ZH header: "被动 | N 级\n" or "主动 | N 级\n"
    asm.Emit(Let(Local(asset, uberIdx, "Temp_PrefixStr"), UniStrConst("被动 | ")));
    asm.JumpIfNot("zhBuildHeader", Local(asset, uberIdx, "Temp_bActive"));
    asm.Emit(Let(Local(asset, uberIdx, "Temp_PrefixStr"), UniStrConst("主动 | ")));
    asm.Label("zhBuildHeader");
    asm.Emit(Let(Local(asset, uberIdx, "Temp_HeaderStr"),
        CallOn(asset, ObjConst(cdoStrLib), fnBuildStrInt,
            Local(asset, uberIdx, "Temp_PrefixStr"), StrConst(""), Inst(asset, clsIdx, "Rank"), UniStrConst(" 级\n"))));
    asm.Jump("afterHeader");

    // EN header: "Passive | Rank N\n" or "Active | Rank N\n"
    asm.Label("enHeader");
    asm.Emit(Let(Local(asset, uberIdx, "Temp_PrefixStr"), StrConst("Passive | Rank ")));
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
    SyncFunctionDeps(uberFunc, clsPerkAsset, structLinearColor, cdoSysLib, fnIsValid, fnIsUsageType, fnGetRankDesc,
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
    var clsWidgetBpLib = EnsureClass(asset, "/Script/UMG", "WidgetBlueprintLibrary");
    var cdoWidgetBpLib = EnsureCdo(asset, "/Script/UMG", "WidgetBlueprintLibrary");
    var clsWidget = EnsureClass(asset, "/Script/UMG", "Widget");
    var clsUserWidget = EnsureClass(asset, "/Script/UMG", "UserWidget");
    var clsBorder = EnsureClass(asset, "/Script/UMG", "Border");
    var clsPerkTooltip = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/PerkTooltip", "PerkTooltip_C");

    var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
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

    var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
    uberFunc.LoadedProperties = new FProperty[]
    {
        entryPointProp,
        MakeBoolProp(asset, "Temp_bValid"),
        MakeBoolProp(asset, "Temp_bActive"),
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

    // Passive = Magenta (sRGB #D64974 -> Linear 0.67, 0.068, 0.17); Active = Cyan (sRGB #58C4C6 -> Linear 0.10, 0.55, 0.57)
    asm.Emit(LetBool(Local(asset, uberIdx, "Temp_bActive"),
        CallOn(asset, Inst(asset, clsIdx, "Perk"), fnIsUsageType, ByteConst(1))));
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

    SyncFunctionDeps(uberFunc, clsPerkAsset, structLinearColor, cdoSysLib, fnIsValid, fnIsUsageType,
        fnSetObjProp, fnSetIntProp, cdoWidgetBpLib, fnCreateWidget, clsPerkTooltip, fnSetToolTip, fnSetVisibility, fnSetBrushColor);
    SyncExportDeps(clsExp, clsPerkAsset, clsPerkTooltip);

    foreach (var n in new[] { "BoolProperty", "IntProperty", "FloatProperty", "StructProperty", "ObjectProperty", "Vector2D", "LinearColor", "Margin" })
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
        CallOn(asset, ObjConst(cdoMathLib), fnGreaterInt, Local(asset, uberIdx, "L_Len"), IntConst(24))));
    asm.JumpIfNot("syncCapOk", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_Len"), IntConst(24)));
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
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Pass"), IntConst(2))));
    asm.JumpIfNot("branchNative", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_WantUsage"), ByteConst(1)));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "L_Pass"), new EX_IntZero())));
    asm.JumpIfNot("syncWantSet", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_WantUsage"), ByteConst(0)));
    asm.Label("syncWantSet");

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
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, Local(asset, uberIdx, "L_Perk"), fnIsUsageType, Local(asset, uberIdx, "L_WantUsage"))));
    asm.JumpIfNot("syncAvailNext", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_ObjName"),
        CallOn(asset, ObjConst(cdoSysLib), fnGetObjName, Local(asset, uberIdx, "L_Perk"))));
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

    // Branch 2 (fallback): Native SaveGameStateComponent.EquippedPerks (Passive first: Pass 0 = 0, Active second: Pass 1 = 1)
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
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Pass"), IntConst(2))));
    asm.JumpIfNot("branchLocal", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_WantUsage"), ByteConst(1)));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "L_Pass"), new EX_IntZero())));
    asm.JumpIfNot("natWantSet", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_WantUsage"), ByteConst(0)));
    asm.Label("natWantSet");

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
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, Local(asset, uberIdx, "L_Perk"), fnIsUsageType, Local(asset, uberIdx, "L_WantUsage"))));
    asm.JumpIfNot("natItemNext", Local(asset, uberIdx, "L_Cond"));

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

    // Branch 3: Local fallback via UPerkFunctionLibrary::GetCharacterEquippedPerks (Passive first, Active second)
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
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Pass"), IntConst(2))));
    asm.JumpIfNot("locAfterLoop", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_WantUsage"), ByteConst(1)));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "L_Pass"), new EX_IntZero())));
    asm.JumpIfNot("locWantSet", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_WantUsage"), ByteConst(0)));
    asm.Label("locWantSet");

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
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, Local(asset, uberIdx, "L_Perk"), fnIsUsageType, Local(asset, uberIdx, "L_WantUsage"))));
    asm.JumpIfNot("locItemNext", Local(asset, uberIdx, "L_Cond"));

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

// ============================================================================
// 4. LoadoutPlayers.uasset (minimal zero-offset trampoline at @1710)
// ============================================================================
static void BuildLoadoutPlayers(string baseDir, string outDir)
{
    var asset = new UAsset(Path.Combine(baseDir, "LoadoutPlayers.uasset"), EngineVersion.VER_UE4_27);
    var uberFunc = (FunctionExport)asset.Exports[0];
    var uberIdx = FPackageIndex.FromExport(0);
    var clsIdx = FPackageIndex.FromExport(3);

    var clsPerkStrip = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/PerkStrip", "PerkStrip_C");
    var cdoWidgetBpLib = EnsureCdo(asset, "/Script/UMG", "WidgetBlueprintLibrary");
    var fnCreate = EnsureFunction(asset, EnsureClass(asset, "/Script/UMG", "WidgetBlueprintLibrary"), "Create");
    var cdoSysLib = EnsureCdo(asset, "/Script/Engine", "KismetSystemLibrary");
    var fnSetStrProp = EnsureFunction(asset, EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary"), "SetStringPropertyByName");
    var fnSetObjProp = EnsureFunction(asset, EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary"), "SetObjectPropertyByName");
    var fnAddChildToGrid = EnsureFunction(asset, EnsureClass(asset, "/Script/UMG", "GridPanel"), "AddChildToGrid");
    var fnSetColSpan = EnsureFunction(asset, EnsureClass(asset, "/Script/UMG", "GridSlot"), "SetColumnSpan");
    var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
    var fnAddInt = EnsureFunction(asset, clsMathLib, "Add_IntInt");
    var fnMulInt = EnsureFunction(asset, clsMathLib, "Multiply_IntInt");
    var fnDivInt = EnsureFunction(asset, clsMathLib, "Divide_IntInt");
    var structBiBuild = EnsureImport(asset, "/Script/Engine", "UserDefinedStruct", "BI_Build",
        EnsurePackage(asset, "/Game/_AssemblyStorm/BuildInspector/Build/BI_Build"));

    AddLocalProps(uberFunc, MakeObjectProp(asset, uberIdx, "Temp_PerkStrip", clsPerkStrip,
        EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash));

    var code = uberFunc.ScriptBytecode.ToList();
    int idx1710 = -1;
    uint off = 0;
    uint trampOff = 0;
    int endIdx = -1;
    for (int i = 0; i < code.Count; i++)
    {
        if (off == 1710) idx1710 = i;
        if (code[i] is EX_EndOfScript)
        {
            endIdx = i;
            trampOff = off;
            break;
        }
        off += code[i].GetSize(asset);
    }
    if (idx1710 < 0 || endIdx < 0)
        throw new Exception($"Expected @1710 and EX_EndOfScript in LoadoutPlayers (idx1710={idx1710}, endIdx={endIdx})");

    var orig1710 = code[idx1710];
    uint origSize = orig1710.GetSize(asset);
    if (origSize < 5) throw new Exception($"Unexpected @1710 size: {origSize}");

    var patch = new List<KismetExpression> { new EX_Jump { CodeOffset = trampOff } };
    for (uint k = 0; k < origSize - 5; k++) patch.Add(new EX_Nothing());
    code.RemoveAt(idx1710);
    code.InsertRange(idx1710, patch);
    endIdx += patch.Count - 1;

    var tramp = new List<KismetExpression>
    {
        LetObj(Local(asset, uberIdx, "Temp_PerkStrip"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreate,
                new EX_Self(), ObjConst(clsPerkStrip), new EX_NoObject())),

        CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
            Local(asset, uberIdx, "Temp_PerkStrip"),
            NameConst(asset, "PlayerName"),
            StructMember(asset, structBiBuild, "Name_9_3EC4DF35C3F3455F8038B36923A8C3FD", Local(asset, uberIdx, "CallFunc_Array_Get_Item"))),

        CallOn(asset, ObjConst(cdoSysLib), fnSetObjProp,
            Local(asset, uberIdx, "Temp_PerkStrip"),
            NameConst(asset, "CharacterID"),
            StructMember(asset, structBiBuild, "Character_2_FAF67D9942B348FF8EB3FF98C2994FE8", Local(asset, uberIdx, "CallFunc_Array_Get_Item"))),

        Let(Local(asset, uberIdx, "CallFunc_Multiply_IntInt_ReturnValue"),
            CallStatic(fnMulInt, Local(asset, uberIdx, "Temp_int_Array_Index_Variable_1"), IntConst(3))),

        Let(Local(asset, uberIdx, "CallFunc_Add_IntInt_ReturnValue_2"),
            CallStatic(fnAddInt, Local(asset, uberIdx, "CallFunc_Array_Length_ReturnValue_1"), new EX_IntOne())),
        Let(Local(asset, uberIdx, "CallFunc_Divide_IntInt_ReturnValue"),
            CallStatic(fnDivInt, Local(asset, uberIdx, "CallFunc_Add_IntInt_ReturnValue_2"), IntConst(2))),
        Let(Local(asset, uberIdx, "CallFunc_Add_IntInt_ReturnValue_3"),
            CallStatic(fnAddInt, Local(asset, uberIdx, "CallFunc_Divide_IntInt_ReturnValue"), new EX_IntOne())),

        LetObj(Local(asset, uberIdx, "CallFunc_AddChildToGrid_ReturnValue_1"),
            CallOn(asset, Inst(asset, clsIdx, "Grid"), fnAddChildToGrid,
                Local(asset, uberIdx, "Temp_PerkStrip"),
                Local(asset, uberIdx, "CallFunc_Add_IntInt_ReturnValue_3"),
                Local(asset, uberIdx, "CallFunc_Multiply_IntInt_ReturnValue"))),

        CallOn(asset, Local(asset, uberIdx, "CallFunc_AddChildToGrid_ReturnValue_1"), fnSetColSpan, IntConst(2)),

        orig1710,
        new EX_Jump { CodeOffset = 1752 }
    };

    code.InsertRange(endIdx, tramp);
    uberFunc.ScriptBytecode = code.ToArray();
    SyncFunctionDeps(uberFunc, clsPerkStrip);

    string outPath = Path.Combine(outDir, "LoadoutPlayers.uasset");
    asset.Write(outPath);
    Console.WriteLine($"Wrote {outPath} (trampOff={trampOff})");
}

// ============================================================================
// 5. LoadoutPage.uasset (zero-offset HubPageClosed cleanup -> VerticalBox_2.ClearChildren)
//    Fixes stuck Slate tooltip following cursor when closing Mod Hub via H!
// ============================================================================
static void BuildLoadoutPage(string baseDir, string outDir)
{
    var asset = new UAsset(Path.Combine(baseDir, "LoadoutPage.uasset"), EngineVersion.VER_UE4_27);
    var uberFunc = (FunctionExport)asset.Exports[0];
    var hubClosedFunc = (FunctionExport)asset.Exports[3];
    var clsIdx = FPackageIndex.FromExport(6);

    if (hubClosedFunc.ObjectName.ToString() != "HubPageClosed")
        throw new Exception($"Expected Export 4 to be HubPageClosed, got {hubClosedFunc.ObjectName}");

    var code = uberFunc.ScriptBytecode.ToList();
    uint off = 0;
    uint trampOff = 0;
    int endIdx = -1;
    for (int i = 0; i < code.Count; i++)
    {
        if (code[i] is EX_EndOfScript)
        {
            endIdx = i;
            trampOff = off;
            break;
        }
        off += code[i].GetSize(asset);
    }
    if (endIdx < 0)
        throw new Exception("Expected EX_EndOfScript in ExecuteUbergraph_LoadoutPage");

    // Append VerticalBox_2.ClearChildren() + EX_PopExecutionFlow right before EX_EndOfScript
    var tramp = new List<KismetExpression>
    {
        CallVirtOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), "ClearChildren"),
        new EX_PopExecutionFlow()
    };
    code.InsertRange(endIdx, tramp);
    uberFunc.ScriptBytecode = code.ToArray();

    // Redirect HubPageClosed EntryPoint (1734 -> trampOff) with zero offset shifts in 0..1865
    if (hubClosedFunc.ScriptBytecode[0] is EX_LocalFinalFunction lf && lf.Parameters.Length == 1 && lf.Parameters[0] is EX_IntConst ep)
    {
        ep.Value = (int)trampOff;
    }
    else
    {
        throw new Exception("Unexpected bytecode in HubPageClosed");
    }

    string outPath = Path.Combine(outDir, "LoadoutPage.uasset");
    asset.Write(outPath);
    Console.WriteLine($"Wrote {outPath} (HubPageClosed -> @{trampOff})");
}

// ============================================================================
// 6. BuildInspector.uasset (v3 cross-player perk sync sender via native LevelGenerationState)
//    - Hooks ReceiveBeginPlay (zero-offset) to register K2_SetTimer("SyncLocalPerks", 3.0s, loop, delay=2.0s)
//    - Hooks ModHubOpened (zero-offset) to trigger immediate SyncLocalPerks on pressing H
//    - Guards loading screen (only sends when IsOnSpaceRig || HasGeneratedLevel)
//    - Diff-guarded (0 RPCs when LevelGenerationState already matches encoded payload)
//    - Sends "BIP1|NONE" when player explicitly has 0 active/passive perks equipped
// ============================================================================
static void BuildBuildInspector(string baseDir, string outDir)
{
    var asset = new UAsset(Path.Combine(baseDir, "BuildInspector.uasset"), EngineVersion.VER_UE4_27);
    var uberFunc = (FunctionExport)asset.Exports[0];
    var beginPlayFunc = (FunctionExport)asset.Exports[1];
    var modHubOpenedFunc = (FunctionExport)asset.Exports[2];
    var clsExp = (ClassExport)asset.Exports[7];
    var uberIdx = FPackageIndex.FromExport(0);
    var clsIdx = FPackageIndex.FromExport(7);

    if (uberFunc.ObjectName.ToString() != "ExecuteUbergraph_BuildInspector")
        throw new Exception($"Expected Export 0 to be ExecuteUbergraph_BuildInspector, got {uberFunc.ObjectName}");
    if (beginPlayFunc.ObjectName.ToString() != "ReceiveBeginPlay")
        throw new Exception($"Expected Export 1 to be ReceiveBeginPlay, got {beginPlayFunc.ObjectName}");
    if (modHubOpenedFunc.ObjectName.ToString() != "ModHubOpened")
        throw new Exception($"Expected Export 2 to be ModHubOpened, got {modHubOpenedFunc.ObjectName}");

    var clsGameplayStatics = EnsureClass(asset, "/Script/Engine", "GameplayStatics");
    var cdoGameplayStatics = EnsureCdo(asset, "/Script/Engine", "GameplayStatics");
    var clsPlayerController = EnsureClass(asset, "/Script/Engine", "PlayerController");
    var clsController = EnsureClass(asset, "/Script/Engine", "Controller");
    var clsSysLib = EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary");
    var cdoSysLib = EnsureCdo(asset, "/Script/Engine", "KismetSystemLibrary");
    var clsArrLib = EnsureClass(asset, "/Script/Engine", "KismetArrayLibrary");
    var cdoArrLib = EnsureCdo(asset, "/Script/Engine", "KismetArrayLibrary");
    var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
    var cdoMathLib = EnsureCdo(asset, "/Script/Engine", "KismetMathLibrary");
    var clsStrLib = EnsureClass(asset, "/Script/Engine", "KismetStringLibrary");
    var cdoStrLib = EnsureCdo(asset, "/Script/Engine", "KismetStringLibrary");
    var structTimerHandle = EnsureScriptStruct(asset, "/Script/Engine", "TimerHandle");

    var clsFsdPC = EnsureClass(asset, "/Script/FSD", "FSDPlayerController");
    var clsFsdPS = EnsureClass(asset, "/Script/FSD", "FSDPlayerState");
    var clsPlayerChar = EnsureClass(asset, "/Script/FSD", "PlayerCharacter");
    var clsPlayerCharId = EnsureClass(asset, "/Script/FSD", "PlayerCharacterID");
    var clsPerkFuncLib = EnsureClass(asset, "/Script/FSD", "PerkFunctionLibrary");
    var cdoPerkFuncLib = EnsureCdo(asset, "/Script/FSD", "PerkFunctionLibrary");
    var clsPerkAsset = EnsureClass(asset, "/Script/FSD", "PerkAsset");
    var enumUsageType = EnsureEnum(asset, "/Script/FSD", "EPerkUsageType");

    var fnSetTimer = EnsureFunction(asset, clsSysLib, "K2_SetTimer");
    var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
    var fnGetObjName = EnsureFunction(asset, clsSysLib, "GetObjectName");
    var fnGetPlayerController = EnsureFunction(asset, clsGameplayStatics, "GetPlayerController");
    var fnSetGenStatus = EnsureFunction(asset, clsFsdPC, "Server_SetGenerationStatus");
    var fnGetSelectedCharId = EnsureFunction(asset, clsFsdPS, "GetSelectedCharacterID");
    var fnGetCharEquippedPerks = EnsureFunction(asset, clsPerkFuncLib, "GetCharacterEquippedPerks");
    var fnIsUsageType = EnsureFunction(asset, clsPerkAsset, "IsUsageType");
    var fnGetCurrentRank = EnsureFunction(asset, clsPerkAsset, "GetCurrentRank");
    var fnArrLen = EnsureFunction(asset, clsArrLib, "Array_Length");
    var fnArrGet = EnsureFunction(asset, clsArrLib, "Array_Get");
    var fnAddInt = EnsureFunction(asset, clsMathLib, "Add_IntInt");
    var fnLessInt = EnsureFunction(asset, clsMathLib, "Less_IntInt");
    var fnEqInt = EnsureFunction(asset, clsMathLib, "EqualEqual_IntInt");
    var fnConcatStr = EnsureFunction(asset, clsStrLib, "Concat_StrStr");
    var fnBuildStrInt = EnsureFunction(asset, clsStrLib, "BuildString_Int");
    var fnEqStr = EnsureFunction(asset, clsStrLib, "EqualEqual_StrStr");

    var objLocalFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
    var intLocalFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
    var strLocalFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

    AddLocalProps(uberFunc,
        MakeStructProp(asset, "L_TimerHandle", structTimerHandle, 8),
        MakeObjectProp(asset, uberIdx, "L_LocalPC", clsPlayerController, objLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_FsdPC", clsFsdPC, objLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_LocalPS", clsFsdPS, objLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_PlayerChar", clsPlayerChar, objLocalFlags),
        MakeObjectProp(asset, uberIdx, "L_CharID", clsPlayerCharId, objLocalFlags),
        MakeArrayProp(asset, "L_Perks", MakeObjectProp(asset, uberIdx, "L_Perks", clsPerkAsset, objLocalFlags)),
        MakeObjectProp(asset, uberIdx, "L_Perk", clsPerkAsset, objLocalFlags),
        MakeGenericProp(asset, "IntProperty", "L_Len", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "L_Idx", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "L_Pass", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "L_Count", 4, intLocalFlags),
        MakeGenericProp(asset, "IntProperty", "L_Rank", 4, intLocalFlags),
        MakeByteProp(asset, "L_WantUsage", enumUsageType, intLocalFlags),
        MakeBoolProp(asset, "L_Cond"),
        MakeGenericProp(asset, "StrProperty", "L_ObjName", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "L_Payload", 16, strLocalFlags),
        MakeGenericProp(asset, "StrProperty", "L_CurState", 16, strLocalFlags));
    uberFunc.FunctionFlags |= EFunctionFlags.FUNC_HasDefaults;

    var code = uberFunc.ScriptBytecode.ToList();
    uint off = 0;
    uint trampOff = 0;
    uint retOff = 0;
    int endIdx = -1;
    for (int i = 0; i < code.Count; i++)
    {
        if (code[i] is EX_Return) retOff = off;
        if (code[i] is EX_EndOfScript)
        {
            endIdx = i;
            trampOff = off;
            break;
        }
        off += code[i].GetSize(asset);
    }
    if (endIdx < 0 || retOff == 0)
        throw new Exception($"Unexpected ExecuteUbergraph_BuildInspector layout (endIdx={endIdx}, retOff={retOff})");

    int origBeginPlayEntry;
    if (beginPlayFunc.ScriptBytecode[0] is EX_LocalFinalFunction bpLf && bpLf.Parameters.Length == 1 && bpLf.Parameters[0] is EX_IntConst bpEp)
        origBeginPlayEntry = bpEp.Value;
    else
        throw new Exception("Unexpected bytecode in ReceiveBeginPlay");

    var asm = new KismetAssembler(asset);

    // 1) ReceiveBeginPlay hook: arm looping 3.0s timer (initial delay 2.0s) then jump to original ReceiveBeginPlay
    asm.Label("beginPlayHook");
    asm.Emit(Let(Local(asset, uberIdx, "L_TimerHandle"),
        CallOn(asset, ObjConst(cdoSysLib), fnSetTimer,
            new EX_Self(),
            StrConst("SyncLocalPerks"),
            FloatConst(3.0f),
            new EX_True(),
            FloatConst(2.0f),
            FloatConst(0.0f))));
    asm.Emit(new EX_Jump { CodeOffset = (uint)origBeginPlayEntry });

    // 2) SyncLocalPerks custom event & ModHubOpened immediate diff check
    asm.Label("syncEntry");
    asm.Emit(LetObj(Local(asset, uberIdx, "L_LocalPC"),
        CallOn(asset, ObjConst(cdoGameplayStatics), fnGetPlayerController, new EX_Self(), new EX_IntZero())));
    asm.Emit(LetObj(Local(asset, uberIdx, "L_FsdPC"), DynCast(clsFsdPC, Local(asset, uberIdx, "L_LocalPC"))));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_FsdPC"))));
    asm.JumpIfNot("syncDone", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(LetObj(Local(asset, uberIdx, "L_LocalPS"),
        DynCast(clsFsdPS, Ctx(asset, Local(asset, uberIdx, "L_LocalPC"), Inst(asset, clsController, "PlayerState")))));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_LocalPS"))));
    asm.JumpIfNot("syncDone", Local(asset, uberIdx, "L_Cond"));

    // Guard: never write during cave generation / late-join loading screen
    // Allow when IsOnSpaceRig || HasGeneratedLevel (Host) || IsValid(PlayerCharacter) (Replicated to all clients once spawned)
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        Ctx(asset, Local(asset, uberIdx, "L_LocalPS"), Inst(asset, clsFsdPS, "IsOnSpaceRig"))));
    asm.JumpIfNot("checkHasGen", Local(asset, uberIdx, "L_Cond"));
    asm.Jump("syncReady");
    asm.Label("checkHasGen");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        Ctx(asset, Local(asset, uberIdx, "L_LocalPS"), Inst(asset, clsFsdPS, "HasGeneratedLevel"))));
    asm.JumpIfNot("checkPlayerChar", Local(asset, uberIdx, "L_Cond"));
    asm.Jump("syncReady");
    asm.Label("checkPlayerChar");
    asm.Emit(LetObj(Local(asset, uberIdx, "L_PlayerChar"),
        Ctx(asset, Local(asset, uberIdx, "L_LocalPS"), Inst(asset, clsFsdPS, "PlayerCharacter"))));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_PlayerChar"))));
    asm.JumpIfNot("syncDone", Local(asset, uberIdx, "L_Cond"));

    asm.Label("syncReady");
    asm.Emit(LetObj(Local(asset, uberIdx, "L_CharID"), CallOn(asset, Local(asset, uberIdx, "L_LocalPS"), fnGetSelectedCharId)));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_CharID"))));
    asm.JumpIfNot("syncDone", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(Let(Local(asset, uberIdx, "L_Perks"),
        CallOn(asset, ObjConst(cdoPerkFuncLib), fnGetCharEquippedPerks, new EX_Self(), Local(asset, uberIdx, "L_CharID"))));
    asm.Emit(Let(Local(asset, uberIdx, "L_Len"),
        CallOn(asset, ObjConst(cdoArrLib), fnArrLen, Local(asset, uberIdx, "L_Perks"))));
    asm.Emit(Let(Local(asset, uberIdx, "L_Count"), new EX_IntZero()));
    asm.Emit(Let(Local(asset, uberIdx, "L_Payload"), StrConst("")));

    // Canonical order: Pass 0 = Passive (0), Pass 1 = Active (1)
    asm.Emit(Let(Local(asset, uberIdx, "L_Pass"), new EX_IntZero()));
    asm.Label("encPassLoop");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Pass"), IntConst(2))));
    asm.JumpIfNot("encFinish", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_WantUsage"), ByteConst(1)));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "L_Pass"), new EX_IntZero())));
    asm.JumpIfNot("encWantSet", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_WantUsage"), ByteConst(0)));
    asm.Label("encWantSet");

    asm.Emit(Let(Local(asset, uberIdx, "L_Idx"), new EX_IntZero()));
    asm.Label("encItemLoop");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_Len"))));
    asm.JumpIfNot("encPassNext", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Count"), IntConst(24))));
    asm.JumpIfNot("encFinish", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
        Local(asset, uberIdx, "L_Perks"), Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_Perk")));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_Perk"))));
    asm.JumpIfNot("encItemNext", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        Ctx(asset, Local(asset, uberIdx, "L_Perk"), Inst(asset, clsPerkAsset, "bIsEquippable"))));
    asm.JumpIfNot("encItemNext", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, Local(asset, uberIdx, "L_Perk"), fnIsUsageType, Local(asset, uberIdx, "L_WantUsage"))));
    asm.JumpIfNot("encItemNext", Local(asset, uberIdx, "L_Cond"));

    asm.Emit(Let(Local(asset, uberIdx, "L_ObjName"),
        CallOn(asset, ObjConst(cdoSysLib), fnGetObjName, Local(asset, uberIdx, "L_Perk"))));
    asm.Emit(Let(Local(asset, uberIdx, "L_Rank"),
        CallOn(asset, Local(asset, uberIdx, "L_Perk"), fnGetCurrentRank, new EX_Self())));

    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "L_Count"), new EX_IntZero())));
    asm.JumpIfNot("encAppendComma", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_Payload"),
        CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, StrConst("BIP1|"), Local(asset, uberIdx, "L_ObjName"))));
    asm.Jump("encAppendRank");

    asm.Label("encAppendComma");
    asm.Emit(Let(Local(asset, uberIdx, "L_Payload"),
        CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "L_Payload"), StrConst(","))));
    asm.Emit(Let(Local(asset, uberIdx, "L_Payload"),
        CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "L_Payload"), Local(asset, uberIdx, "L_ObjName"))));

    asm.Label("encAppendRank");
    asm.Emit(Let(Local(asset, uberIdx, "L_Payload"),
        CallOn(asset, ObjConst(cdoStrLib), fnBuildStrInt,
            Local(asset, uberIdx, "L_Payload"), StrConst(":"), Local(asset, uberIdx, "L_Rank"), StrConst(""))));
    asm.Emit(Let(Local(asset, uberIdx, "L_Count"),
        CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "L_Count"), new EX_IntOne())));

    asm.Label("encItemNext");
    asm.Emit(Let(Local(asset, uberIdx, "L_Idx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "L_Idx"), new EX_IntOne())));
    asm.Jump("encItemLoop");
    asm.Label("encPassNext");
    asm.Emit(Let(Local(asset, uberIdx, "L_Pass"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "L_Pass"), new EX_IntOne())));
    asm.Jump("encPassLoop");

    asm.Label("encFinish");
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "L_Count"), new EX_IntZero())));
    asm.JumpIfNot("encDiffCheck", Local(asset, uberIdx, "L_Cond"));
    asm.Emit(Let(Local(asset, uberIdx, "L_Payload"), StrConst("BIP1|NONE")));

    asm.Label("encDiffCheck");
    asm.Emit(Let(Local(asset, uberIdx, "L_CurState"),
        Ctx(asset, Local(asset, uberIdx, "L_LocalPS"), Inst(asset, clsFsdPS, "LevelGenerationState"))));
    asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
        CallOn(asset, ObjConst(cdoStrLib), fnEqStr, Local(asset, uberIdx, "L_CurState"), Local(asset, uberIdx, "L_Payload"))));
    asm.JumpIfNot("encSendRpc", Local(asset, uberIdx, "L_Cond"));
    asm.Jump("syncDone");

    asm.Label("encSendRpc");
    asm.Emit(CallOn(asset, Local(asset, uberIdx, "L_FsdPC"), fnSetGenStatus,
        Local(asset, uberIdx, "L_Payload"), FloatConst(1.0f)));

    asm.Label("syncDone");
    asm.Emit(new EX_Jump { CodeOffset = retOff });
    asm.Emit(new EX_EndOfScript());

    var appended = asm.Build(trampOff);
    uint beginPlayHookOff = asm.GetLabelOffset("beginPlayHook");
    uint syncEntryOff = asm.GetLabelOffset("syncEntry");

    // Replace old EX_EndOfScript with appended instructions (already terminated by EX_EndOfScript)
    code.RemoveAt(endIdx);
    code.InsertRange(endIdx, appended);
    uberFunc.ScriptBytecode = code.ToArray();

    // Redirect ReceiveBeginPlay -> beginPlayHook, ModHubOpened -> syncEntry
    ((EX_IntConst)((EX_LocalFinalFunction)beginPlayFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)beginPlayHookOff;
    if (modHubOpenedFunc.ScriptBytecode[0] is EX_LocalFinalFunction mhoLf && mhoLf.Parameters.Length == 1 && mhoLf.Parameters[0] is EX_IntConst mhoEp)
        mhoEp.Value = (int)syncEntryOff;
    else
        throw new Exception("Unexpected bytecode in ModHubOpened");

    AddCustomEvent(asset, clsExp, modHubOpenedFunc, clsIdx, uberIdx, "SyncLocalPerks", syncEntryOff);

    if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == structTimerHandle.Index))
        uberFunc.SerializationBeforeSerializationDependencies.Add(structTimerHandle);
    SyncFunctionDeps(uberFunc,
        clsGameplayStatics, cdoGameplayStatics, clsPlayerController, clsController,
        clsSysLib, cdoSysLib, clsArrLib, cdoArrLib, clsMathLib, cdoMathLib, clsStrLib, cdoStrLib, structTimerHandle,
        clsFsdPC, clsFsdPS, clsPlayerChar, clsPlayerCharId, clsPerkFuncLib, cdoPerkFuncLib, clsPerkAsset, enumUsageType,
        fnSetTimer, fnIsValid, fnGetObjName, fnGetPlayerController, fnSetGenStatus, fnGetSelectedCharId,
        fnGetCharEquippedPerks, fnIsUsageType, fnGetCurrentRank, fnArrLen, fnArrGet, fnAddInt, fnLessInt, fnEqInt,
        fnConcatStr, fnBuildStrInt, fnEqStr);

    foreach (var n in new[] { "StructProperty", "ArrayProperty", "ByteProperty", "StrProperty", "IntProperty", "BoolProperty", "ObjectProperty", "TimerHandle" })
        asset.AddNameReference(FString.FromString(n));

    string outPath = Path.Combine(outDir, "BuildInspector.uasset");
    asset.Write(outPath);
    Console.WriteLine($"Wrote {outPath} (beginPlayHook=@{beginPlayHookOff}, SyncLocalPerks=@{syncEntryOff})");
}

static void SyncFunctionDeps(FunctionExport func, params FPackageIndex[] deps)
{
    foreach (var d in deps)
    {
        if (!func.CreateBeforeSerializationDependencies.Any(x => x.Index == d.Index))
            func.CreateBeforeSerializationDependencies.Add(d);
    }
}

static void SyncExportDeps(Export exp, params FPackageIndex[] deps)
{
    foreach (var d in deps)
    {
        if (!exp.CreateBeforeSerializationDependencies.Any(x => x.Index == d.Index))
            exp.CreateBeforeSerializationDependencies.Add(d);
    }
}

static void FixFuncMap(UAsset asset, ClassExport clsExp, string oldName, string newName)
{
    if (clsExp.FuncMap == null) return;
    for (int i = 0; i < clsExp.FuncMap.Count; i++)
    {
        if (clsExp.FuncMap.Keys.ElementAt(i).ToString() == oldName)
        {
            var val = clsExp.FuncMap[i];
            clsExp.FuncMap.RemoveAt(i);
            clsExp.FuncMap.Insert(i, FName.FromString(asset, newName), val);
            return;
        }
    }
}

static void SyncCreateDeps(Export exp, FPackageIndex clsIdx, FPackageIndex templateIdx)
{
    if (!exp.SerializationBeforeCreateDependencies.Any(x => x.Index == clsIdx.Index))
        exp.SerializationBeforeCreateDependencies.Add(clsIdx);
    if (!exp.SerializationBeforeCreateDependencies.Any(x => x.Index == templateIdx.Index))
        exp.SerializationBeforeCreateDependencies.Add(templateIdx);
}
