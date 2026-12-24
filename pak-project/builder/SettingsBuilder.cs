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
using static BiBuilder.AssetHelpers;

namespace BiBuilder;

public static class SettingsBuilder
{
    public const string SaveSlotName = "BetterBuildInspectorSettingsV2";

    // 1:1 true RGB defaults: Aurora Teal (Tone A) -> Aurora Deep Indigo-Violet (Tone B) + Independent Warm Ice-White Text + 35% opacity + 100% scale
    public const float DefBgAlpha = 0.35f;
    public const float DefOverlayScale = 1.00f;
    public const float DefBgR = 0.06f;
    public const float DefBgG = 0.56f;
    public const float DefBgB = 0.58f;
    public const float DefBg2R = 0.26f;
    public const float DefBg2G = 0.12f;
    public const float DefBg2B = 0.44f;
    public const float DefAccentR = 0.95f;
    public const float DefAccentG = 0.94f;
    public const float DefAccentB = 0.90f;

    // =========================================================================
    // 1. BI_SettingsSave.uasset (USaveGame subclass cloned from BI_Noop.uasset)
    // =========================================================================
    public static void BuildSettingsSave(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "BI_Noop.uasset"), EngineVersion.VER_UE4_27);
        asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/BI_SettingsSave");
        asset.PackageGuid = Guid.NewGuid();

        var clsSaveGame = EnsureClass(asset, "/Script/Engine", "SaveGame");
        var cdoSaveGame = EnsureCdo(asset, "/Script/Engine", "SaveGame");
        var structKey = EnsureScriptStruct(asset, "/Script/InputCore", "Key");

        var clsExp = (ClassExport)asset.Exports[0];
        var cdoExp = (NormalExport)asset.Exports[1];

        clsExp.ObjectName = FName.FromString(asset, "BI_SettingsSave_C");
        clsExp.SuperIndex = clsSaveGame;
        clsExp.SuperStruct = clsSaveGame;
        clsExp.SerializationBeforeCreateDependencies.RemoveAll(d => d.Index == -2);
        if (!clsExp.SerializationBeforeCreateDependencies.Any(d => d.Index == clsSaveGame.Index))
            clsExp.SerializationBeforeCreateDependencies.Add(clsSaveGame);
        if (!clsExp.SerializationBeforeSerializationDependencies.Any(d => d.Index == structKey.Index))
            clsExp.SerializationBeforeSerializationDependencies.Add(structKey);
        SyncExportDeps(clsExp, structKey);

        cdoExp.ObjectName = FName.FromString(asset, "Default__BI_SettingsSave_C");
        cdoExp.TemplateIndex = cdoSaveGame;
        cdoExp.SerializationBeforeCreateDependencies.RemoveAll(d => d.Index == -4);
        if (!cdoExp.SerializationBeforeCreateDependencies.Any(d => d.Index == cdoSaveGame.Index))
            cdoExp.SerializationBeforeCreateDependencies.Add(cdoSaveGame);
        SyncExportDeps(cdoExp, structKey);

        var saveFloatFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_SaveGame
            | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var saveBoolFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_SaveGame
            | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor;
        var saveKeyFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_SaveGame
            | EPropertyFlags.CPF_HasGetValueTypeHash;

        var saveIntFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_SaveGame
            | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var saveArrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_SaveGame;
        var arrInnerFloatFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        FArrayProperty MakeSaveFloatArr(string name) => MakeArrayProp(asset, name, MakeGenericProp(asset, "FloatProperty", name, 4, arrInnerFloatFlags), saveArrFlags);

        clsExp.LoadedProperties = new FProperty[]
        {
            MakeStructProp(asset, "Hotkey", structKey, 24, saveKeyFlags),
            MakeStructProp(asset, "CursorKey", structKey, 24, saveKeyFlags),
            MakeGenericProp(asset, "IntProperty", "VisualStyle", 4, saveIntFlags),
            MakeGenericProp(asset, "FloatProperty", "BgR", 4, saveFloatFlags),
            MakeGenericProp(asset, "FloatProperty", "BgG", 4, saveFloatFlags),
            MakeGenericProp(asset, "FloatProperty", "BgB", 4, saveFloatFlags),
            MakeGenericProp(asset, "FloatProperty", "Bg2R", 4, saveFloatFlags),
            MakeGenericProp(asset, "FloatProperty", "Bg2G", 4, saveFloatFlags),
            MakeGenericProp(asset, "FloatProperty", "Bg2B", 4, saveFloatFlags),
            MakeGenericProp(asset, "FloatProperty", "AccentR", 4, saveFloatFlags),
            MakeGenericProp(asset, "FloatProperty", "AccentG", 4, saveFloatFlags),
            MakeGenericProp(asset, "FloatProperty", "AccentB", 4, saveFloatFlags),
            MakeGenericProp(asset, "FloatProperty", "BgAlpha", 4, saveFloatFlags),
            MakeGenericProp(asset, "FloatProperty", "OverlayScale", 4, saveFloatFlags),
            MakeBoolProp(asset, "bAuroraBreathing", saveBoolFlags),
            MakeBoolProp(asset, "bCompactMode", saveBoolFlags),
            MakeBoolProp(asset, "bShowWeapons", saveBoolFlags),
            MakeBoolProp(asset, "bShowTools", saveBoolFlags),
            MakeBoolProp(asset, "bShowGrenade", saveBoolFlags),
            MakeBoolProp(asset, "bShowArmor", saveBoolFlags),
            MakeBoolProp(asset, "bShowPickaxe", saveBoolFlags),
            MakeBoolProp(asset, "bShowPerks", saveBoolFlags),
            MakeBoolProp(asset, "bOverlayMode", saveBoolFlags),
            MakeBoolProp(asset, "bToggleMode", saveBoolFlags),
            MakeGenericProp(asset, "IntProperty", "HiddenSysMask0", 4, saveIntFlags),
            MakeGenericProp(asset, "IntProperty", "HiddenSysMask1", 4, saveIntFlags),
            MakeGenericProp(asset, "IntProperty", "HiddenSysMask2", 4, saveIntFlags),
            MakeGenericProp(asset, "IntProperty", "HiddenSysMask3", 4, saveIntFlags),
            MakeGenericProp(asset, "IntProperty", "HiddenSysMask4", 4, saveIntFlags),
            MakeSaveFloatArr("CustBgR"),
            MakeSaveFloatArr("CustBgG"),
            MakeSaveFloatArr("CustBgB"),
            MakeSaveFloatArr("CustBg2R"),
            MakeSaveFloatArr("CustBg2G"),
            MakeSaveFloatArr("CustBg2B"),
            MakeSaveFloatArr("CustAccR"),
            MakeSaveFloatArr("CustAccG"),
            MakeSaveFloatArr("CustAccB"),
        };

        var defKeyStruct = new StructPropertyData(FName.FromString(asset, "Hotkey"), FName.FromString(asset, "Key"));
        defKeyStruct.Value.Add(new NamePropertyData(FName.FromString(asset, "KeyName")) { Value = FName.FromString(asset, "CapsLock") });
        var defCursorKeyStruct = new StructPropertyData(FName.FromString(asset, "CursorKey"), FName.FromString(asset, "Key"));
        defCursorKeyStruct.Value.Add(new NamePropertyData(FName.FromString(asset, "KeyName")) { Value = FName.FromString(asset, "MiddleMouseButton") });

        cdoExp.Data.Clear();
        cdoExp.Data.Add(defKeyStruct);
        cdoExp.Data.Add(defCursorKeyStruct);
        cdoExp.Data.Add(new IntPropertyData(FName.FromString(asset, "VisualStyle")) { Value = 0 });
        cdoExp.Data.Add(new FloatPropertyData(FName.FromString(asset, "BgR")) { Value = DefBgR });
        cdoExp.Data.Add(new FloatPropertyData(FName.FromString(asset, "BgG")) { Value = DefBgG });
        cdoExp.Data.Add(new FloatPropertyData(FName.FromString(asset, "BgB")) { Value = DefBgB });
        cdoExp.Data.Add(new FloatPropertyData(FName.FromString(asset, "Bg2R")) { Value = DefBg2R });
        cdoExp.Data.Add(new FloatPropertyData(FName.FromString(asset, "Bg2G")) { Value = DefBg2G });
        cdoExp.Data.Add(new FloatPropertyData(FName.FromString(asset, "Bg2B")) { Value = DefBg2B });
        cdoExp.Data.Add(new FloatPropertyData(FName.FromString(asset, "AccentR")) { Value = DefAccentR });
        cdoExp.Data.Add(new FloatPropertyData(FName.FromString(asset, "AccentG")) { Value = DefAccentG });
        cdoExp.Data.Add(new FloatPropertyData(FName.FromString(asset, "AccentB")) { Value = DefAccentB });
        cdoExp.Data.Add(new FloatPropertyData(FName.FromString(asset, "BgAlpha")) { Value = DefBgAlpha });
        cdoExp.Data.Add(new FloatPropertyData(FName.FromString(asset, "OverlayScale")) { Value = DefOverlayScale });
        cdoExp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bAuroraBreathing")) { Value = false });
        cdoExp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bCompactMode")) { Value = true });
        cdoExp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bShowWeapons")) { Value = true });
        cdoExp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bShowTools")) { Value = true });
        cdoExp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bShowGrenade")) { Value = true });
        cdoExp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bShowArmor")) { Value = true });
        cdoExp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bShowPickaxe")) { Value = true });
        cdoExp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bShowPerks")) { Value = true });
        cdoExp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverlayMode")) { Value = false });
        cdoExp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bToggleMode")) { Value = false });
        for (int mi = 0; mi < 5; mi++)
            cdoExp.Data.Add(new IntPropertyData(FName.FromString(asset, $"HiddenSysMask{mi}")) { Value = 0 });
        foreach (var arrName in new[] { "CustBgR", "CustBgG", "CustBgB", "CustBg2R", "CustBg2G", "CustBg2B", "CustAccR", "CustAccG", "CustAccB" })
            cdoExp.Data.Add(new ArrayPropertyData(FName.FromString(asset, arrName)) { ArrayType = FName.FromString(asset, "FloatProperty"), Value = Array.Empty<PropertyData>() });

        foreach (var n in new[] { "IntProperty", "FloatProperty", "BoolProperty", "StructProperty", "ArrayProperty", "NameProperty", "Key", "KeyName", "CapsLock", "MiddleMouseButton" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "BI_SettingsSave.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath}");
    }

    // Shared helper: get BI_SettingsSave_C from StateManager, or load from USaveGame slot / create default & cache
    public static void EmitEnsureSettings(
        UAsset asset, KismetAssembler asm, FPackageIndex uberIdx,
        FPackageIndex cdoStateMgr, FPackageIndex fnGetState, FPackageIndex fnRegState,
        FPackageIndex cdoGameplayStatics, FPackageIndex fnLoadGame, FPackageIndex fnCreateSave,
        FPackageIndex cdoSysLib, FPackageIndex fnIsValid,
        FPackageIndex clsSettingsSave,
        string localBaseObj, string localSettings, string localCond, string labelPrefix)
    {
        asm.Emit(CallOn(asset, ObjConst(cdoStateMgr), fnGetState,
            ObjConst(clsSettingsSave), new EX_Self(), Local(asset, uberIdx, localBaseObj)));
        asm.Emit(LetObj(Local(asset, uberIdx, localSettings),
            DynCast(clsSettingsSave, Local(asset, uberIdx, localBaseObj))));
        asm.Emit(LetBool(Local(asset, uberIdx, localCond),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, localSettings))));
        asm.JumpIfNot(labelPrefix + "_loadDisk", Local(asset, uberIdx, localCond));
        asm.Jump(labelPrefix + "_ready");

        asm.Label(labelPrefix + "_loadDisk");
        asm.Emit(LetObj(Local(asset, uberIdx, localBaseObj),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnLoadGame, StrConst(SaveSlotName), new EX_IntZero())));
        asm.Emit(LetObj(Local(asset, uberIdx, localSettings),
            DynCast(clsSettingsSave, Local(asset, uberIdx, localBaseObj))));
        asm.Emit(LetBool(Local(asset, uberIdx, localCond),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, localSettings))));
        asm.JumpIfNot(labelPrefix + "_createDef", Local(asset, uberIdx, localCond));
        asm.Jump(labelPrefix + "_regCache");

        asm.Label(labelPrefix + "_createDef");
        asm.Emit(LetObj(Local(asset, uberIdx, localBaseObj),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnCreateSave, ObjConst(clsSettingsSave))));
        asm.Emit(LetObj(Local(asset, uberIdx, localSettings),
            DynCast(clsSettingsSave, Local(asset, uberIdx, localBaseObj))));

        asm.Label(labelPrefix + "_regCache");
        asm.Emit(LetBool(Local(asset, uberIdx, localCond),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, localSettings))));
        asm.JumpIfNot(labelPrefix + "_ready", Local(asset, uberIdx, localCond));
        asm.Emit(CallOn(asset, ObjConst(cdoStateMgr), fnRegState,
            Local(asset, uberIdx, localSettings), new EX_Self()));

        asm.Label(labelPrefix + "_ready");
    }

    // Shared helper: map slider R/G/B [0..1] -> FLinearColor (min + v * scale)
    public static void EmitComputeMappedColor(
        UAsset asset, KismetAssembler asm, FPackageIndex uberIdx,
        FPackageIndex cdoMathLib, FPackageIndex fnMulF, FPackageIndex fnAddF, FPackageIndex fnMakeColor,
        KismetExpression rExpr, KismetExpression gExpr, KismetExpression bExpr,
        float minVal, float scaleVal, float alphaVal,
        string tmpR, string tmpG, string tmpB, string outColor)
    {
        asm.Emit(Let(Local(asset, uberIdx, tmpR),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF,
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, rExpr, FloatConst(scaleVal)), FloatConst(minVal))));
        asm.Emit(Let(Local(asset, uberIdx, tmpG),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF,
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, gExpr, FloatConst(scaleVal)), FloatConst(minVal))));
        asm.Emit(Let(Local(asset, uberIdx, tmpB),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF,
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, bExpr, FloatConst(scaleVal)), FloatConst(minVal))));
        asm.Emit(Let(Local(asset, uberIdx, outColor),
            CallOn(asset, ObjConst(cdoMathLib), fnMakeColor,
                Local(asset, uberIdx, tmpR), Local(asset, uberIdx, tmpG), Local(asset, uberIdx, tmpB), FloatConst(alphaVal))));
    }

    // =========================================================================
    // 2. SettingsHeaderRow.uasset (UI2 title / subtitle / yellow section header)
    // =========================================================================
    public static void BuildSettingsHeaderRow(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "ItemTooltip.uasset"), EngineVersion.VER_UE4_27);
        asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/SettingsHeaderRow");
        asset.PackageGuid = Guid.NewGuid();

        var uberFunc = (FunctionExport)asset.Exports[0];
        var clsExp = (ClassExport)asset.Exports[2];
        var cdoExp = (NormalExport)asset.Exports[3];
        var clsIdx = FPackageIndex.FromExport(2);
        var uberIdx = FPackageIndex.FromExport(0);

        uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_SettingsHeaderRow");
        clsExp.ObjectName = FName.FromString(asset, "SettingsHeaderRow_C");
        cdoExp.ObjectName = FName.FromString(asset, "Default__SettingsHeaderRow_C");
        FixFuncMap(asset, clsExp, "ExecuteUbergraph_ItemTooltip", "ExecuteUbergraph_SettingsHeaderRow");

        EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
        EnsureEnum(asset, "/Script/SlateCore", "EHorizontalAlignment");

        var widgetTree = (NormalExport)asset.Exports[25];
        SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(6); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(6) });

        var border = (NormalExport)asset.Exports[6];
        border.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "Background" or "BrushColor" or "Padding");
        border.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.0f, 0.0f, 0.0f, 0.0f));
        border.Data.Add(MakeMarginProp(asset, "Padding", 0f, 10f, 0f, 4f));
        SetPropertyValue(border, "bIsVariable", p => { ((BoolPropertyData)p).Value = true; return true; },
            () => new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var borderSlot = (NormalExport)asset.Exports[7];
        SetPropertyValue(borderSlot, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(21); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(21) });
        borderSlot.Data.RemoveAll(p => p.Name.ToString() == "HorizontalAlignment");
        borderSlot.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Left"));

        var textLbl = (NormalExport)asset.Exports[21];
        textLbl.Data.RemoveAll(p => p.Name.ToString() is "Visibility" or "ColorAndOpacity" or "Slot");
        textLbl.Data.Add(MakeSlateColorProp(asset, "ColorAndOpacity", 1.0f, 1.0f, 1.0f, 1.0f));
        textLbl.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(7) });
        SetTextFontSize(asset, textLbl, 16);

        var clsBorder = EnsureClass(asset, "/Script/UMG", "Border");
        var structLinearColor = EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        var fnSetContentColor = EnsureFunction(asset, clsBorder, "SetContentColorAndOpacity");
        var clsTextLib = EnsureClass(asset, "/Script/Engine", "KismetTextLibrary");
        var cdoTextLib = EnsureCdo(asset, "/Script/Engine", "KismetTextLibrary");
        var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");
        var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
        var cdoMathLib = EnsureCdo(asset, "/Script/Engine", "KismetMathLibrary");
        var fnEqInt = EnsureFunction(asset, clsMathLib, "EqualEqual_IntInt");

        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
        var editStrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var editIntFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        var clsProps = clsExp.LoadedProperties.Where(p => p.Name.ToString() is not ("Item" or "TextBlockDescription")).ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "Border_3"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "Border_3", clsBorder, instWidgetFlags));
        clsProps.Add(MakeGenericProp(asset, "StrProperty", "LabelText", 16, editStrFlags));
        clsProps.Add(MakeGenericProp(asset, "IntProperty", "HeaderStyle", 4, editIntFlags)); // 0=White Title, 1=UI2 Gold Section, 2=Muted Gray Subtitle
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeBoolProp(asset, "H_Cond"),
            MakeGenericProp(asset, "TextProperty", "H_Text", 24, EPropertyFlags.CPF_None),
        };
        uberFunc.FunctionFlags |= EFunctionFlags.FUNC_HasDefaults;

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));

        asm.Label("entry10");
        asm.Emit(Let(Local(asset, uberIdx, "H_Text"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Inst(asset, clsIdx, "LabelText"))));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockName"), "SetText", Local(asset, uberIdx, "H_Text")));

        // Style 1 = UI2 Gold/Yellow section header
        asm.Emit(LetBool(Local(asset, uberIdx, "H_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "HeaderStyle"), IntConst(1))));
        asm.JumpIfNot("hChk2", Local(asset, uberIdx, "H_Cond"));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_3"), fnSetContentColor,
            LinearColorConst(structLinearColor, 0.96f, 0.78f, 0.14f, 1.0f)));
        asm.Jump("hDone");

        // Style 2 = Muted gray subtitle
        asm.Label("hChk2");
        asm.Emit(LetBool(Local(asset, uberIdx, "H_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "HeaderStyle"), IntConst(2))));
        asm.JumpIfNot("hWhite", Local(asset, uberIdx, "H_Cond"));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_3"), fnSetContentColor,
            LinearColorConst(structLinearColor, 0.62f, 0.66f, 0.72f, 1.0f)));
        asm.Jump("hDone");

        asm.Label("hWhite");
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_3"), fnSetContentColor,
            LinearColorConst(structLinearColor, 0.98f, 0.98f, 1.0f, 1.0f)));

        asm.Label("hDone");
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        SyncFunctionDeps(uberFunc, clsBorder, structLinearColor, fnSetContentColor, cdoTextLib, fnConvStrToText, cdoMathLib, fnEqInt);
        SyncExportDeps(clsExp, clsBorder);

        foreach (var n in new[] { "BoolProperty", "IntProperty", "StrProperty", "TextProperty", "LinearColor", "SlateColor", "Margin", "ByteProperty", "EHorizontalAlignment", "HAlign_Left" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "SettingsHeaderRow.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath}");
    }

    // =========================================================================
    // 3. SettingsKeyRow.uasset (Label + native UInputKeySelector 鈥?works in ModHub UIOnly, ESC cancels cleanly!)
    // =========================================================================
    public static void BuildSettingsKeyRow(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "ItemTooltip.uasset"), EngineVersion.VER_UE4_27);
        asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/SettingsKeyRow");
        asset.PackageGuid = Guid.NewGuid();

        var uberFunc = (FunctionExport)asset.Exports[0];
        var clsExp = (ClassExport)asset.Exports[2];
        var cdoExp = (NormalExport)asset.Exports[3];
        var clsIdx = FPackageIndex.FromExport(2);
        var uberIdx = FPackageIndex.FromExport(0);

        uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_SettingsKeyRow");
        clsExp.ObjectName = FName.FromString(asset, "SettingsKeyRow_C");
        cdoExp.ObjectName = FName.FromString(asset, "Default__SettingsKeyRow_C");
        FixFuncMap(asset, clsExp, "ExecuteUbergraph_ItemTooltip", "ExecuteUbergraph_SettingsKeyRow");

        var clsInputKeySel = EnsureClass(asset, "/Script/UMG", "InputKeySelector");
        var cdoInputKeySel = EnsureCdo(asset, "/Script/UMG", "InputKeySelector");
        EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
        EnsureEnum(asset, "/Script/SlateCore", "EHorizontalAlignment");
        EnsureEnum(asset, "/Script/SlateCore", "EVerticalAlignment");

        // Root = Border_3 (6) -> BorderSlot_0 (7) -> HorizontalBox_0 (8) ->
        //   Slot 0 (9): SizeBox_0 (15, Width=240) -> SizeBoxSlot_0 (17) -> TextBlockName (21)
        //   Slot 1 (10): SizeBox_3 (16, Width=240, Height=36) -> SizeBoxSlot_0 (18) -> InputKeySelector_0 (20)
        var widgetTree = (NormalExport)asset.Exports[25];
        SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(6); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(6) });

        var border = (NormalExport)asset.Exports[6];
        border.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "Background" or "BrushColor" or "Padding");
        border.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.0f, 0.0f, 0.0f, 0.0f));
        border.Data.Add(MakeMarginProp(asset, "Padding", 0f, 4f, 0f, 4f));

        var borderSlot = (NormalExport)asset.Exports[7];
        SetPropertyValue(borderSlot, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(8); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(8) });

        var hbox = (NormalExport)asset.Exports[8];
        SetPropertyValue(hbox, "Slot", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(7); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(7) });
        SetPropertyValue(hbox, "Slots",
            p =>
            {
                ((ArrayPropertyData)p).Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(9) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(10) }
                };
                return true;
            },
            () => new ArrayPropertyData(FName.FromString(asset, "Slots"))
            {
                ArrayType = FName.FromString(asset, "ObjectProperty"),
                Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(9) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(10) }
                }
            });

        var hSlot0 = (NormalExport)asset.Exports[9];
        SetPropertyValue(hSlot0, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(15); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(15) });
        hSlot0.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding");
        hSlot0.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));

        var hSlot1 = (NormalExport)asset.Exports[10];
        SetPropertyValue(hSlot1, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(16); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(16) });
        hSlot1.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding" or "Size");
        hSlot1.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));
        hSlot1.Data.Add(MakeMarginProp(asset, "Padding", 12f, 0f, 0f, 0f));

        var sbLbl = (NormalExport)asset.Exports[15];
        sbLbl.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "WidthOverride" or "bOverride_WidthOverride" or "HeightOverride" or "bOverride_HeightOverride");
        sbLbl.Data.Add(new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 200f });
        sbLbl.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_WidthOverride")) { Value = true });
        sbLbl.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(9) });
        SetPropertyValue((NormalExport)asset.Exports[17], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(21); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(21) });

        var textLbl = (NormalExport)asset.Exports[21];
        textLbl.Data.RemoveAll(p => p.Name.ToString() is "Visibility" or "ColorAndOpacity" or "Slot");
        textLbl.Data.Add(MakeSlateColorProp(asset, "ColorAndOpacity", 0.95f, 0.96f, 0.98f, 1.0f));
        textLbl.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(17) });
        SetTextFontSize(asset, textLbl, 14);

        var sbKey = (NormalExport)asset.Exports[16];
        sbKey.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "WidthOverride" or "bOverride_WidthOverride" or "HeightOverride" or "bOverride_HeightOverride");
        sbKey.Data.Add(new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 240f });
        sbKey.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_WidthOverride")) { Value = true });
        sbKey.Data.Add(new FloatPropertyData(FName.FromString(asset, "HeightOverride")) { Value = 36f });
        sbKey.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_HeightOverride")) { Value = true });
        sbKey.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(10) });
        SetPropertyValue((NormalExport)asset.Exports[18], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(20); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(20) });

        // Convert Export 20 (TextBlockDescription) in-place to InputKeySelector_0
        var keySel = (NormalExport)asset.Exports[20];
        keySel.ClassIndex = clsInputKeySel;
        keySel.TemplateIndex = cdoInputKeySel;
        keySel.ObjectName = FName.FromString(asset, "InputKeySelector_0");
        SyncCreateDeps(keySel, clsInputKeySel, cdoInputKeySel);
        keySel.Data.Clear();
        keySel.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(18) });
        keySel.Data.Add(new BoolPropertyData(FName.FromString(asset, "bAllowModifierKeys")) { Value = false });
        keySel.Data.Add(new BoolPropertyData(FName.FromString(asset, "bAllowGamepadKeys")) { Value = false });
        keySel.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var clsTextLib = EnsureClass(asset, "/Script/Engine", "KismetTextLibrary");
        var cdoTextLib = EnsureCdo(asset, "/Script/Engine", "KismetTextLibrary");
        var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");

        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
        var editStrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        var clsProps = clsExp.LoadedProperties.Where(p => p.Name.ToString() is not ("Item" or "TextBlockDescription")).ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "InputKeySelector_0"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "InputKeySelector_0", clsInputKeySel, instWidgetFlags));
        clsProps.Add(MakeGenericProp(asset, "StrProperty", "LabelText", 16, editStrFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeGenericProp(asset, "TextProperty", "K_Text", 24, EPropertyFlags.CPF_None),
        };

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));
        asm.Label("entry10");
        asm.Emit(Let(Local(asset, uberIdx, "K_Text"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Inst(asset, clsIdx, "LabelText"))));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockName"), "SetText", Local(asset, uberIdx, "K_Text")));
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        SyncFunctionDeps(uberFunc, cdoTextLib, fnConvStrToText);
        SyncExportDeps(clsExp, clsInputKeySel);

        foreach (var n in new[] { "BoolProperty", "FloatProperty", "StrProperty", "TextProperty", "ObjectProperty", "LinearColor", "SlateColor", "Margin", "ByteProperty", "EVerticalAlignment", "VAlign_Center" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "SettingsKeyRow.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath}");
    }

    // =========================================================================
    // 4. SettingsColorRow.uasset (鍥句簩椋庢牸: Label + 3 RGB USliders + Live Preview Color Swatch)
    // =========================================================================
    public static void BuildSettingsColorRow(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "ItemTooltip.uasset"), EngineVersion.VER_UE4_27);
        asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/SettingsColorRow");
        asset.PackageGuid = Guid.NewGuid();

        var uberFunc = (FunctionExport)asset.Exports[0];
        var clsExp = (ClassExport)asset.Exports[2];
        var cdoExp = (NormalExport)asset.Exports[3];
        var clsIdx = FPackageIndex.FromExport(2);
        var uberIdx = FPackageIndex.FromExport(0);

        uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_SettingsColorRow");
        clsExp.ObjectName = FName.FromString(asset, "SettingsColorRow_C");
        cdoExp.ObjectName = FName.FromString(asset, "Default__SettingsColorRow_C");
        FixFuncMap(asset, clsExp, "ExecuteUbergraph_ItemTooltip", "ExecuteUbergraph_SettingsColorRow");

        var clsSlider = EnsureClass(asset, "/Script/UMG", "Slider");
        var cdoSlider = EnsureCdo(asset, "/Script/UMG", "Slider");
        var clsBorder = EnsureClass(asset, "/Script/UMG", "Border");
        var cdoBorder = EnsureCdo(asset, "/Script/UMG", "Border");
        var structLinearColor = EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
        EnsureEnum(asset, "/Script/SlateCore", "EVerticalAlignment");
        EnsureEnum(asset, "/Script/UMG", "ESlateSizeRule");

        // Add 3rd VerticalBoxSlot (Export 26, Outer = VerticalBox_91 idx 22) for Slider_B
        var templateVSlot = (NormalExport)asset.Exports[24];
        var vSlot2 = new NormalExport(asset, Array.Empty<byte>())
        {
            ObjectName = FName.FromString(asset, "VerticalBoxSlot_2"),
            OuterIndex = FPackageIndex.FromExport(22),
            ClassIndex = templateVSlot.ClassIndex,
            SuperIndex = new FPackageIndex(0),
            TemplateIndex = templateVSlot.TemplateIndex,
            ObjectFlags = templateVSlot.ObjectFlags,
            bForcedExport = templateVSlot.bForcedExport,
            bNotForClient = templateVSlot.bNotForClient,
            bNotForServer = templateVSlot.bNotForServer,
            PackageGuid = Guid.Empty,
            PackageFlags = templateVSlot.PackageFlags,
            bNotAlwaysLoadedForEditorGame = templateVSlot.bNotAlwaysLoadedForEditorGame,
            bIsAsset = false,
            Data = new List<PropertyData>
            {
                new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(22) },
                new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(19) },
                MakeMarginProp(asset, "Padding", 0f, 2f, 0f, 2f),
            },
            CreateBeforeCreateDependencies = new List<FPackageIndex> { FPackageIndex.FromExport(22) },
            SerializationBeforeCreateDependencies = new List<FPackageIndex>(templateVSlot.SerializationBeforeCreateDependencies),
            CreateBeforeSerializationDependencies = new List<FPackageIndex> { FPackageIndex.FromExport(22), FPackageIndex.FromExport(19) },
            SerializationBeforeSerializationDependencies = new List<FPackageIndex>(),
            Extras = Array.Empty<byte>(),
        };
        asset.Exports.Add(vSlot2);
        int vSlot2Idx = asset.Exports.Count - 1; // 26

        // Root = Border_3 (6) -> BorderSlot_0 (7) -> HorizontalBox_0 (8):
        //   Col 0 (Slot 9):  SizeBox_0 (15, W=220) -> Slot 17 -> TextBlockName (21)
        //   Col 1 (Slot 10): VerticalBox_91 (22) -> [Slot 23 -> Slider_R (4), Slot 24 -> Slider_G (12), Slot 26 -> Slider_B (19)]
        //   Col 2 (Slot 11): SizeBox_3 (16, W=110, H=52) -> Slot 18 -> Border_Preview (20)
        var widgetTree = (NormalExport)asset.Exports[25];
        SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(6); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(6) });

        var border = (NormalExport)asset.Exports[6];
        border.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "Background" or "BrushColor" or "Padding");
        border.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.0f, 0.0f, 0.0f, 0.0f));
        border.Data.Add(MakeMarginProp(asset, "Padding", 0f, 6f, 0f, 6f));

        SetPropertyValue((NormalExport)asset.Exports[7], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(8); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(8) });

        var hbox = (NormalExport)asset.Exports[8];
        SetPropertyValue(hbox, "Slot", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(7); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(7) });
        SetPropertyValue(hbox, "Slots",
            p =>
            {
                ((ArrayPropertyData)p).Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(9) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(10) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(11) }
                };
                return true;
            },
            () => new ArrayPropertyData(FName.FromString(asset, "Slots"))
            {
                ArrayType = FName.FromString(asset, "ObjectProperty"),
                Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(9) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(10) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(11) }
                }
            });

        // Col 0: Label
        var hSlot0 = (NormalExport)asset.Exports[9];
        SetPropertyValue(hSlot0, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(15); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(15) });
        hSlot0.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding");
        hSlot0.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));

        var sbLbl = (NormalExport)asset.Exports[15];
        sbLbl.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "WidthOverride" or "bOverride_WidthOverride");
        sbLbl.Data.Add(new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 220f });
        sbLbl.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_WidthOverride")) { Value = true });
        sbLbl.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(9) });
        SetPropertyValue((NormalExport)asset.Exports[17], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(21); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(21) });

        var textLbl = (NormalExport)asset.Exports[21];
        textLbl.Data.RemoveAll(p => p.Name.ToString() is "Visibility" or "ColorAndOpacity" or "Slot");
        textLbl.Data.Add(MakeSlateColorProp(asset, "ColorAndOpacity", 0.95f, 0.96f, 0.98f, 1.0f));
        textLbl.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(17) });

        // Col 1: VerticalBox of 3 RGB Sliders (Fill width)
        var hSlot1 = (NormalExport)asset.Exports[10];
        SetPropertyValue(hSlot1, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(22); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(22) });
        hSlot1.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding");
        hSlot1.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));
        hSlot1.Data.Add(MakeMarginProp(asset, "Padding", 10f, 0f, 14f, 0f));
        // Note: HorizontalBoxSlot_7 already has Size = Fill in ItemTooltip.uasset!

        var vbox = (NormalExport)asset.Exports[22];
        SetPropertyValue(vbox, "Slot", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(10); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(10) });
        SetPropertyValue(vbox, "Slots",
            p =>
            {
                ((ArrayPropertyData)p).Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(23) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(24) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(vSlot2Idx) }
                };
                return true;
            },
            () => new ArrayPropertyData(FName.FromString(asset, "Slots"))
            {
                ArrayType = FName.FromString(asset, "ObjectProperty"),
                Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(23) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(24) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(vSlot2Idx) }
                }
            });
        SyncExportDeps(vbox, FPackageIndex.FromExport(vSlot2Idx));

        void SetupSlider(int expIdx, int slotIdx, string name, float r, float g, float b)
        {
            var slot = (NormalExport)asset.Exports[slotIdx];
            SetPropertyValue(slot, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(expIdx); return true; },
                () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(expIdx) });
            slot.Data.RemoveAll(p => p.Name.ToString() is "Padding" or "HorizontalAlignment");
            slot.Data.Add(MakeMarginProp(asset, "Padding", 0f, 2f, 0f, 2f));

            var sl = (NormalExport)asset.Exports[expIdx];
            sl.ClassIndex = clsSlider;
            sl.TemplateIndex = cdoSlider;
            sl.ObjectName = FName.FromString(asset, name);
            SyncCreateDeps(sl, clsSlider, cdoSlider);
            sl.Data.Clear();
            sl.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(slotIdx) });
            sl.Data.Add(MakeLinearColorProp(asset, "SliderBarColor", r, g, b, 1.0f));
            sl.Data.Add(MakeLinearColorProp(asset, "SliderHandleColor", 0.90f, 0.92f, 0.96f, 1.0f));
            sl.Data.Add(new FloatPropertyData(FName.FromString(asset, "MinValue")) { Value = 0.0f });
            sl.Data.Add(new FloatPropertyData(FName.FromString(asset, "MaxValue")) { Value = 1.0f });
            sl.Data.Add(new FloatPropertyData(FName.FromString(asset, "StepSize")) { Value = 0.01f });
            sl.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });
        }

        SetupSlider(4, 23, "Slider_R", 0.95f, 0.14f, 0.14f);
        SetupSlider(12, 24, "Slider_G", 0.14f, 0.88f, 0.20f);
        SetupSlider(19, vSlot2Idx, "Slider_B", 0.18f, 0.42f, 1.00f);

        // Col 2: Live color preview swatch (110x52)
        var hSlot2 = (NormalExport)asset.Exports[11];
        SetPropertyValue(hSlot2, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(16); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(16) });
        hSlot2.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding");
        hSlot2.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));

        var sbPrev = (NormalExport)asset.Exports[16];
        sbPrev.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "WidthOverride" or "bOverride_WidthOverride" or "HeightOverride" or "bOverride_HeightOverride");
        sbPrev.Data.Add(new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 110f });
        sbPrev.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_WidthOverride")) { Value = true });
        sbPrev.Data.Add(new FloatPropertyData(FName.FromString(asset, "HeightOverride")) { Value = 52f });
        sbPrev.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_HeightOverride")) { Value = true });
        sbPrev.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(11) });
        SetPropertyValue((NormalExport)asset.Exports[18], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(20); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(20) });

        var prevBorder = (NormalExport)asset.Exports[20];
        prevBorder.ClassIndex = clsBorder;
        prevBorder.TemplateIndex = cdoBorder;
        prevBorder.ObjectName = FName.FromString(asset, "Border_Preview");
        SyncCreateDeps(prevBorder, clsBorder, cdoBorder);
        prevBorder.Data.Clear();
        prevBorder.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(18) });
        prevBorder.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.02f, 0.03f, 0.05f, 1.0f));
        prevBorder.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var clsTextLib = EnsureClass(asset, "/Script/Engine", "KismetTextLibrary");
        var cdoTextLib = EnsureCdo(asset, "/Script/Engine", "KismetTextLibrary");
        var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");

        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
        var editStrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        var clsProps = clsExp.LoadedProperties.Where(p => p.Name.ToString() is not ("Item" or "TextBlockDescription")).ToList();
        foreach (var (pName, pCls) in new[] { ("Slider_R", clsSlider), ("Slider_G", clsSlider), ("Slider_B", clsSlider), ("Border_Preview", clsBorder) })
        {
            if (!clsProps.Any(p => p.Name.ToString() == pName))
                clsProps.Add(MakeObjectProp(asset, clsIdx, pName, pCls, instWidgetFlags));
        }
        clsProps.Add(MakeGenericProp(asset, "StrProperty", "LabelText", 16, editStrFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeGenericProp(asset, "TextProperty", "C_Text", 24, EPropertyFlags.CPF_None),
        };

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));
        asm.Label("entry10");
        asm.Emit(Let(Local(asset, uberIdx, "C_Text"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Inst(asset, clsIdx, "LabelText"))));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockName"), "SetText", Local(asset, uberIdx, "C_Text")));
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        SyncFunctionDeps(uberFunc, cdoTextLib, fnConvStrToText);
        SyncExportDeps(clsExp, clsSlider, clsBorder);

        foreach (var n in new[] { "BoolProperty", "FloatProperty", "StrProperty", "TextProperty", "ObjectProperty", "LinearColor", "SlateColor", "Margin", "ByteProperty", "EVerticalAlignment", "VAlign_Center", "SliderBarColor", "SliderHandleColor", "MinValue", "MaxValue", "StepSize" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "SettingsColorRow.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath}");
    }

    // =========================================================================
    // 4b. SettingsSliderRow.uasset (Label + single USlider [0.15..0.95] + Live Opacity Swatch)
    // =========================================================================
    public static void BuildSettingsSliderRow(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "ItemTooltip.uasset"), EngineVersion.VER_UE4_27);
        asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/SettingsSliderRow");
        asset.PackageGuid = Guid.NewGuid();

        var uberFunc = (FunctionExport)asset.Exports[0];
        var clsExp = (ClassExport)asset.Exports[2];
        var cdoExp = (NormalExport)asset.Exports[3];
        var clsIdx = FPackageIndex.FromExport(2);
        var uberIdx = FPackageIndex.FromExport(0);

        uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_SettingsSliderRow");
        clsExp.ObjectName = FName.FromString(asset, "SettingsSliderRow_C");
        cdoExp.ObjectName = FName.FromString(asset, "Default__SettingsSliderRow_C");
        FixFuncMap(asset, clsExp, "ExecuteUbergraph_ItemTooltip", "ExecuteUbergraph_SettingsSliderRow");

        var clsSlider = EnsureClass(asset, "/Script/UMG", "Slider");
        var cdoSlider = EnsureCdo(asset, "/Script/UMG", "Slider");
        var clsSpinBox = EnsureClass(asset, "/Script/UMG", "SpinBox");
        var cdoSpinBox = EnsureCdo(asset, "/Script/UMG", "SpinBox");
        EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
        EnsureEnum(asset, "/Script/SlateCore", "EVerticalAlignment");

        var widgetTree = (NormalExport)asset.Exports[25];
        SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(6); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(6) });

        var border = (NormalExport)asset.Exports[6];
        border.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "Background" or "BrushColor" or "Padding");
        border.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.0f, 0.0f, 0.0f, 0.0f));
        border.Data.Add(MakeMarginProp(asset, "Padding", 0f, 5f, 0f, 5f));

        SetPropertyValue((NormalExport)asset.Exports[7], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(8); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(8) });

        var hbox = (NormalExport)asset.Exports[8];
        SetPropertyValue(hbox, "Slot", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(7); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(7) });
        SetPropertyValue(hbox, "Slots",
            p =>
            {
                ((ArrayPropertyData)p).Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(9) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(10) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(11) }
                };
                return true;
            },
            () => new ArrayPropertyData(FName.FromString(asset, "Slots"))
            {
                ArrayType = FName.FromString(asset, "ObjectProperty"),
                Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(9) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(10) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(11) }
                }
            });

        // Col 0: Label (200px aligned, 14pt crisp font)
        var hSlot0 = (NormalExport)asset.Exports[9];
        SetPropertyValue(hSlot0, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(15); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(15) });
        hSlot0.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding");
        hSlot0.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));

        var sbLbl = (NormalExport)asset.Exports[15];
        sbLbl.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "WidthOverride" or "bOverride_WidthOverride");
        sbLbl.Data.Add(new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 200f });
        sbLbl.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_WidthOverride")) { Value = true });
        sbLbl.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(9) });
        SetPropertyValue((NormalExport)asset.Exports[17], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(21); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(21) });

        var textLbl = (NormalExport)asset.Exports[21];
        textLbl.Data.RemoveAll(p => p.Name.ToString() is "Visibility" or "ColorAndOpacity" or "Slot");
        textLbl.Data.Add(MakeSlateColorProp(asset, "ColorAndOpacity", 0.95f, 0.96f, 0.98f, 1.0f));
        textLbl.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(17) });
        SetTextFontSize(asset, textLbl, 14);

        // Col 1: Normalized USlider (0..1, mapped in LoadoutPage for Opacity or Scale!)
        var hSlot1 = (NormalExport)asset.Exports[10];
        SetPropertyValue(hSlot1, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(4); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(4) });
        hSlot1.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding");
        hSlot1.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));
        hSlot1.Data.Add(MakeMarginProp(asset, "Padding", 10f, 0f, 10f, 0f));

        var sl = (NormalExport)asset.Exports[4];
        sl.ClassIndex = clsSlider;
        sl.TemplateIndex = cdoSlider;
        sl.ObjectName = FName.FromString(asset, "Slider_Val");
        SyncCreateDeps(sl, clsSlider, cdoSlider);
        sl.Data.Clear();
        sl.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(10) });
        sl.Data.Add(MakeLinearColorProp(asset, "SliderBarColor", 0.30f, 0.78f, 0.94f, 1.0f));
        sl.Data.Add(MakeLinearColorProp(asset, "SliderHandleColor", 0.94f, 0.96f, 1.0f, 1.0f));
        sl.Data.Add(new FloatPropertyData(FName.FromString(asset, "MinValue")) { Value = 0.0f });
        sl.Data.Add(new FloatPropertyData(FName.FromString(asset, "MaxValue")) { Value = 1.0f });
        sl.Data.Add(new FloatPropertyData(FName.FromString(asset, "StepSize")) { Value = 0.01f });
        sl.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        // Col 2: Integer percentage USpinBox (68px wide, aligned with color RGB SpinBoxes!)
        var hSlot2 = (NormalExport)asset.Exports[11];
        SetPropertyValue(hSlot2, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(16); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(16) });
        hSlot2.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding");
        hSlot2.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));

        var sbPrev = (NormalExport)asset.Exports[16];
        sbPrev.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "WidthOverride" or "bOverride_WidthOverride" or "HeightOverride" or "bOverride_HeightOverride");
        sbPrev.Data.Add(new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 76f });
        sbPrev.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_WidthOverride")) { Value = true });
        sbPrev.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(11) });
        SetPropertyValue((NormalExport)asset.Exports[18], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(20); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(20) });

        var spinPct = (NormalExport)asset.Exports[20];
        spinPct.ClassIndex = clsSpinBox;
        spinPct.TemplateIndex = cdoSpinBox;
        spinPct.ObjectName = FName.FromString(asset, "Spin_Pct");
        SyncCreateDeps(spinPct, clsSpinBox, cdoSpinBox);
        spinPct.Data.Clear();
        spinPct.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(18) });
        spinPct.Data.Add(new FloatPropertyData(FName.FromString(asset, "MinValue")) { Value = 15f });
        spinPct.Data.Add(new FloatPropertyData(FName.FromString(asset, "MaxValue")) { Value = 150f });
        spinPct.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_MinValue")) { Value = true });
        spinPct.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_MaxValue")) { Value = true });
        spinPct.Data.Add(new FloatPropertyData(FName.FromString(asset, "MinSliderValue")) { Value = 15f });
        spinPct.Data.Add(new FloatPropertyData(FName.FromString(asset, "MaxSliderValue")) { Value = 150f });
        spinPct.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_MinSliderValue")) { Value = true });
        spinPct.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_MaxSliderValue")) { Value = true });
        spinPct.Data.Add(new IntPropertyData(FName.FromString(asset, "MinFractionalDigits")) { Value = 0 });
        spinPct.Data.Add(new IntPropertyData(FName.FromString(asset, "MaxFractionalDigits")) { Value = 0 });
        spinPct.Data.Add(new FloatPropertyData(FName.FromString(asset, "Delta")) { Value = 1f });
        spinPct.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var clsTextLib = EnsureClass(asset, "/Script/Engine", "KismetTextLibrary");
        var cdoTextLib = EnsureCdo(asset, "/Script/Engine", "KismetTextLibrary");
        var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");

        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
        var editStrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        var clsProps = clsExp.LoadedProperties.Where(p => p.Name.ToString() is not ("Item" or "TextBlockDescription")).ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "Slider_Val"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "Slider_Val", clsSlider, instWidgetFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "Spin_Pct"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "Spin_Pct", clsSpinBox, instWidgetFlags));
        clsProps.Add(MakeGenericProp(asset, "StrProperty", "LabelText", 16, editStrFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeGenericProp(asset, "TextProperty", "SL_Text", 24, EPropertyFlags.CPF_None),
        };

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));
        asm.Label("entry10");
        asm.Emit(Let(Local(asset, uberIdx, "SL_Text"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Inst(asset, clsIdx, "LabelText"))));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockName"), "SetText", Local(asset, uberIdx, "SL_Text")));
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        SyncFunctionDeps(uberFunc, cdoTextLib, fnConvStrToText);
        SyncExportDeps(clsExp, clsSlider, clsSpinBox);

        foreach (var n in new[] { "BoolProperty", "IntProperty", "FloatProperty", "StrProperty", "TextProperty", "ObjectProperty", "LinearColor", "SlateColor", "Margin", "ByteProperty", "EVerticalAlignment", "VAlign_Center", "SliderBarColor", "SliderHandleColor", "MinValue", "MaxValue", "StepSize", "MinSliderValue", "MaxSliderValue", "bOverride_MinValue", "bOverride_MaxValue", "bOverride_MinSliderValue", "bOverride_MaxSliderValue", "MinFractionalDigits", "MaxFractionalDigits", "Delta" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "SettingsSliderRow.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath}");
    }

    // =========================================================================
    // 5. SettingsModeRow.uasset (鍥惧洓椋庢牸: Label + native UComboBoxString)
    // =========================================================================
    public static void BuildSettingsModeRow(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "ItemTooltip.uasset"), EngineVersion.VER_UE4_27);
        asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/SettingsModeRow");
        asset.PackageGuid = Guid.NewGuid();

        var uberFunc = (FunctionExport)asset.Exports[0];
        var clsExp = (ClassExport)asset.Exports[2];
        var cdoExp = (NormalExport)asset.Exports[3];
        var clsIdx = FPackageIndex.FromExport(2);
        var uberIdx = FPackageIndex.FromExport(0);

        uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_SettingsModeRow");
        clsExp.ObjectName = FName.FromString(asset, "SettingsModeRow_C");
        cdoExp.ObjectName = FName.FromString(asset, "Default__SettingsModeRow_C");
        FixFuncMap(asset, clsExp, "ExecuteUbergraph_ItemTooltip", "ExecuteUbergraph_SettingsModeRow");

        var clsCombo = EnsureClass(asset, "/Script/UMG", "ComboBoxString");
        var cdoCombo = EnsureCdo(asset, "/Script/UMG", "ComboBoxString");
        EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
        EnsureEnum(asset, "/Script/SlateCore", "EVerticalAlignment");

        var widgetTree = (NormalExport)asset.Exports[25];
        SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(6); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(6) });

        var border = (NormalExport)asset.Exports[6];
        border.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "Background" or "BrushColor" or "Padding");
        border.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.0f, 0.0f, 0.0f, 0.0f));
        border.Data.Add(MakeMarginProp(asset, "Padding", 0f, 4f, 0f, 4f));
        SetPropertyValue((NormalExport)asset.Exports[7], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(8); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(8) });

        var hbox = (NormalExport)asset.Exports[8];
        SetPropertyValue(hbox, "Slot", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(7); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(7) });
        SetPropertyValue(hbox, "Slots",
            p =>
            {
                ((ArrayPropertyData)p).Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(9) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(10) }
                };
                return true;
            },
            () => new ArrayPropertyData(FName.FromString(asset, "Slots"))
            {
                ArrayType = FName.FromString(asset, "ObjectProperty"),
                Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(9) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(10) }
                }
            });

        var hSlot0 = (NormalExport)asset.Exports[9];
        SetPropertyValue(hSlot0, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(15); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(15) });
        hSlot0.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding");
        hSlot0.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));

        var hSlot1 = (NormalExport)asset.Exports[10];
        SetPropertyValue(hSlot1, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(16); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(16) });
        hSlot1.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding" or "Size");
        hSlot1.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));
        hSlot1.Data.Add(MakeMarginProp(asset, "Padding", 12f, 0f, 0f, 0f));

        var sbLbl = (NormalExport)asset.Exports[15];
        sbLbl.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "WidthOverride" or "bOverride_WidthOverride");
        sbLbl.Data.Add(new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 200f });
        sbLbl.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_WidthOverride")) { Value = true });
        sbLbl.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(9) });
        SetPropertyValue((NormalExport)asset.Exports[17], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(21); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(21) });

        var textLbl = (NormalExport)asset.Exports[21];
        textLbl.Data.RemoveAll(p => p.Name.ToString() is "Visibility" or "ColorAndOpacity" or "Slot");
        textLbl.Data.Add(MakeSlateColorProp(asset, "ColorAndOpacity", 0.95f, 0.96f, 0.98f, 1.0f));
        textLbl.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(17) });
        SetTextFontSize(asset, textLbl, 14);

        var sbCombo = (NormalExport)asset.Exports[16];
        sbCombo.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "WidthOverride" or "bOverride_WidthOverride" or "HeightOverride" or "bOverride_HeightOverride");
        sbCombo.Data.Add(new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 360f });
        sbCombo.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_WidthOverride")) { Value = true });
        sbCombo.Data.Add(new FloatPropertyData(FName.FromString(asset, "HeightOverride")) { Value = 36f });
        sbCombo.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_HeightOverride")) { Value = true });
        sbCombo.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(10) });
        SetPropertyValue((NormalExport)asset.Exports[18], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(20); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(20) });

        var combo = (NormalExport)asset.Exports[20];
        combo.ClassIndex = clsCombo;
        combo.TemplateIndex = cdoCombo;
        combo.ObjectName = FName.FromString(asset, "ComboBox_Mode");
        SyncCreateDeps(combo, clsCombo, cdoCombo);
        combo.Data.Clear();
        combo.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(18) });
        combo.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var clsTextLib = EnsureClass(asset, "/Script/Engine", "KismetTextLibrary");
        var cdoTextLib = EnsureCdo(asset, "/Script/Engine", "KismetTextLibrary");
        var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");

        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
        var editStrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        var clsProps = clsExp.LoadedProperties.Where(p => p.Name.ToString() is not ("Item" or "TextBlockDescription")).ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "ComboBox_Mode"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "ComboBox_Mode", clsCombo, instWidgetFlags));
        clsProps.Add(MakeGenericProp(asset, "StrProperty", "LabelText", 16, editStrFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeGenericProp(asset, "TextProperty", "M_Text", 24, EPropertyFlags.CPF_None),
        };

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));
        asm.Label("entry10");
        asm.Emit(Let(Local(asset, uberIdx, "M_Text"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Inst(asset, clsIdx, "LabelText"))));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockName"), "SetText", Local(asset, uberIdx, "M_Text")));
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        SyncFunctionDeps(uberFunc, cdoTextLib, fnConvStrToText);
        SyncExportDeps(clsExp, clsCombo);

        foreach (var n in new[] { "BoolProperty", "FloatProperty", "StrProperty", "TextProperty", "ObjectProperty", "LinearColor", "SlateColor", "Margin", "ByteProperty", "EVerticalAlignment", "VAlign_Center" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "SettingsModeRow.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath}");
    }

    // =========================================================================
    // 6. SettingsCheckRow.uasset (鍥句笁椋庢牸: native UCheckBox + crisp white label)
    // =========================================================================
    public static void BuildSettingsCheckRow(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "ItemTooltip.uasset"), EngineVersion.VER_UE4_27);
        asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/SettingsCheckRow");
        asset.PackageGuid = Guid.NewGuid();

        var uberFunc = (FunctionExport)asset.Exports[0];
        var clsExp = (ClassExport)asset.Exports[2];
        var cdoExp = (NormalExport)asset.Exports[3];
        var clsIdx = FPackageIndex.FromExport(2);
        var uberIdx = FPackageIndex.FromExport(0);

        uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_SettingsCheckRow");
        clsExp.ObjectName = FName.FromString(asset, "SettingsCheckRow_C");
        cdoExp.ObjectName = FName.FromString(asset, "Default__SettingsCheckRow_C");
        FixFuncMap(asset, clsExp, "ExecuteUbergraph_ItemTooltip", "ExecuteUbergraph_SettingsCheckRow");

        var clsCheckBox = EnsureClass(asset, "/Script/UMG", "CheckBox");
        var cdoCheckBox = EnsureCdo(asset, "/Script/UMG", "CheckBox");
        EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
        EnsureEnum(asset, "/Script/SlateCore", "EVerticalAlignment");

        var widgetTree = (NormalExport)asset.Exports[25];
        SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(6); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(6) });

        var border = (NormalExport)asset.Exports[6];
        border.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "Background" or "BrushColor" or "Padding");
        border.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.0f, 0.0f, 0.0f, 0.0f));
        border.Data.Add(MakeMarginProp(asset, "Padding", 0f, 3f, 0f, 3f));
        SetPropertyValue((NormalExport)asset.Exports[7], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(8); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(8) });

        var hbox = (NormalExport)asset.Exports[8];
        SetPropertyValue(hbox, "Slot", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(7); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(7) });
        SetPropertyValue(hbox, "Slots",
            p =>
            {
                ((ArrayPropertyData)p).Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(9) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(10) }
                };
                return true;
            },
            () => new ArrayPropertyData(FName.FromString(asset, "Slots"))
            {
                ArrayType = FName.FromString(asset, "ObjectProperty"),
                Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(9) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(10) }
                }
            });

        var hSlot0 = (NormalExport)asset.Exports[9];
        SetPropertyValue(hSlot0, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(20); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(20) });
        hSlot0.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding");
        hSlot0.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));

        var hSlot1 = (NormalExport)asset.Exports[10];
        SetPropertyValue(hSlot1, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(21); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(21) });
        hSlot1.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding" or "Size");
        hSlot1.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));
        hSlot1.Data.Add(MakeMarginProp(asset, "Padding", 8f, 0f, 0f, 0f));

        var chk = (NormalExport)asset.Exports[20];
        chk.ClassIndex = clsCheckBox;
        chk.TemplateIndex = cdoCheckBox;
        chk.ObjectName = FName.FromString(asset, "CheckBox_0");
        SyncCreateDeps(chk, clsCheckBox, cdoCheckBox);
        chk.Data.Clear();
        chk.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(9) });
        chk.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var textLbl = (NormalExport)asset.Exports[21];
        textLbl.Data.RemoveAll(p => p.Name.ToString() is "Visibility" or "ColorAndOpacity" or "Slot");
        textLbl.Data.Add(MakeSlateColorProp(asset, "ColorAndOpacity", 0.96f, 0.97f, 0.99f, 1.0f));
        textLbl.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(10) });
        SetTextFontSize(asset, textLbl, 14);

        var clsTextLib = EnsureClass(asset, "/Script/Engine", "KismetTextLibrary");
        var cdoTextLib = EnsureCdo(asset, "/Script/Engine", "KismetTextLibrary");
        var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");

        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
        var editStrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        var clsProps = clsExp.LoadedProperties.Where(p => p.Name.ToString() is not ("Item" or "TextBlockDescription")).ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "CheckBox_0"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "CheckBox_0", clsCheckBox, instWidgetFlags));
        clsProps.Add(MakeGenericProp(asset, "StrProperty", "LabelText", 16, editStrFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeGenericProp(asset, "TextProperty", "K_Text", 24, EPropertyFlags.CPF_None),
        };

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));
        asm.Label("entry10");
        asm.Emit(Let(Local(asset, uberIdx, "K_Text"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Inst(asset, clsIdx, "LabelText"))));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockName"), "SetText", Local(asset, uberIdx, "K_Text")));
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        SyncFunctionDeps(uberFunc, cdoTextLib, fnConvStrToText);
        SyncExportDeps(clsExp, clsCheckBox);

        foreach (var n in new[] { "BoolProperty", "StrProperty", "TextProperty", "ObjectProperty", "LinearColor", "SlateColor", "Margin", "ByteProperty", "EVerticalAlignment", "VAlign_Center" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "SettingsCheckRow.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath}");
    }

    // =========================================================================
    // 7. SettingsRowButton.uasset (UI2 orange Reset Defaults button, reuses engine Button_0)
    // =========================================================================
    public static void BuildSettingsRowButton(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "CharacterSelectWidget.uasset"), EngineVersion.VER_UE4_27);
        asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/SettingsRowButton");
        asset.PackageGuid = Guid.NewGuid();

        var uberFunc = (FunctionExport)asset.Exports[0];
        var clickFunc = (FunctionExport)asset.Exports[1];
        var onInitFunc = (FunctionExport)asset.Exports[9];
        var clsExp = (ClassExport)asset.Exports[15];
        var cdoExp = (NormalExport)asset.Exports[16];
        var clsIdx = FPackageIndex.FromExport(15);
        var uberIdx = FPackageIndex.FromExport(0);

        uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_SettingsRowButton");
        clsExp.ObjectName = FName.FromString(asset, "SettingsRowButton_C");
        cdoExp.ObjectName = FName.FromString(asset, "Default__SettingsRowButton_C");
        FixFuncMap(asset, clsExp, "ExecuteUbergraph_CharacterSelectWidget", "ExecuteUbergraph_SettingsRowButton");

        EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
        EnsureEnum(asset, "/Script/SlateCore", "EHorizontalAlignment");
        EnsureEnum(asset, "/Script/SlateCore", "EVerticalAlignment");

        var widgetTree = (NormalExport)asset.Exports[33];
        SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(30); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(30) });

        var sizeBox0 = (NormalExport)asset.Exports[30];
        sizeBox0.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "WidthOverride" or "HeightOverride" or "MinDesiredWidth" or "MinDesiredHeight" or "MaxDesiredWidth" or "bOverride_MaxDesiredWidth" or "bOverride_MinDesiredWidth" or "bOverride_HeightOverride" or "RenderTransform" or "bIsVariable");
        sizeBox0.Data.Add(new FloatPropertyData(FName.FromString(asset, "MinDesiredWidth")) { Value = 240f });
        sizeBox0.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_MinDesiredWidth")) { Value = true });
        sizeBox0.Data.Add(new FloatPropertyData(FName.FromString(asset, "HeightOverride")) { Value = 52f });
        sizeBox0.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_HeightOverride")) { Value = true });
        sizeBox0.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });
        SetPropertyValue(cdoExp, "bHasScriptImplementedTick", p => { ((BoolPropertyData)p).Value = false; return true; },
            () => new BoolPropertyData(FName.FromString(asset, "bHasScriptImplementedTick")) { Value = false });

        var sbSlot0 = (NormalExport)asset.Exports[31];
        SetPropertyValue(sbSlot0, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(17); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(17) });
        sbSlot0.Data.RemoveAll(p => p.Name.ToString() == "Padding");
        sbSlot0.Data.Add(MakeMarginProp(asset, "Padding", 0f, 0f, 0f, 0f));

        var btn0 = (NormalExport)asset.Exports[17];
        btn0.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "BackgroundColor" or "Visibility" or "bIsVariable");
        btn0.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(31) });
        // UI2 signature orange action button (overridden to Aurora teal when ActionType == 1)
        btn0.Data.Add(MakeLinearColorProp(asset, "BackgroundColor", 0.78f, 0.34f, 0.06f, 0.96f));
        btn0.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var btnSlot0 = (NormalExport)asset.Exports[18];
        SetPropertyValue(btnSlot0, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(32); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(32) });
        btnSlot0.Data.RemoveAll(p => p.Name.ToString() is "HorizontalAlignment" or "VerticalAlignment" or "Padding");
        btnSlot0.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Center"));
        btnSlot0.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));
        btnSlot0.Data.Add(MakeMarginProp(asset, "Padding", 4f, 0f, 4f, 0f));

        var text0 = (NormalExport)asset.Exports[32];
        text0.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "ColorAndOpacity" or "Visibility");
        text0.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(18) });
        text0.Data.Add(MakeSlateColorProp(asset, "ColorAndOpacity", 0.98f, 0.98f, 1.0f, 1.0f));
        SetPropertyValue(text0, "bIsVariable", p => { ((BoolPropertyData)p).Value = true; return true; },
            () => new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var clsObject = EnsureClass(asset, "/Script/CoreUObject", "Object");
        var clsWidget = EnsureClass(asset, "/Script/UMG", "Widget");
        var clsTextBlock = EnsureClass(asset, "/Script/UMG", "TextBlock");
        var clsSizeBox = EnsureClass(asset, "/Script/UMG", "SizeBox");
        var clsButton = EnsureClass(asset, "/Script/UMG", "Button");
        var structVec2 = EnsureScriptStruct(asset, "/Script/CoreUObject", "Vector2D");
        var structLinearColor = EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        var fnSetRenderScale = EnsureFunction(asset, clsWidget, "SetRenderScale");
        var fnSetWidthOverride = EnsureFunction(asset, clsSizeBox, "SetWidthOverride");
        var fnSetHeightOverride = EnsureFunction(asset, clsSizeBox, "SetHeightOverride");
        var fnSetMinDesiredWidth = EnsureFunction(asset, clsSizeBox, "SetMinDesiredWidth");
        var fnSetBgColor = EnsureFunction(asset, clsButton, "SetBackgroundColor");
        var clsSysLib = EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary");
        var cdoSysLib = EnsureCdo(asset, "/Script/Engine", "KismetSystemLibrary");
        var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
        var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
        var cdoMathLib = EnsureCdo(asset, "/Script/Engine", "KismetMathLibrary");
        var fnEqInt = EnsureFunction(asset, clsMathLib, "EqualEqual_IntInt");
        var clsTextLib = EnsureClass(asset, "/Script/Engine", "KismetTextLibrary");
        var cdoTextLib = EnsureCdo(asset, "/Script/Engine", "KismetTextLibrary");
        var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");

        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
        var objFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var widgetEditFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | objFlags | EPropertyFlags.CPF_InstancedReference;
        var editStrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var editIntFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | objFlags;

        var clsProps = clsExp.LoadedProperties.ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "TextBlock_0"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "TextBlock_0", clsTextBlock, instWidgetFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "SizeBox_0"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "SizeBox_0", clsSizeBox, instWidgetFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "Button_0"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "Button_0", clsButton, instWidgetFlags));
        clsProps.Add(MakeGenericProp(asset, "StrProperty", "LabelText", 16, editStrFlags));
        clsProps.Add(MakeGenericProp(asset, "IntProperty", "ActionType", 4, editIntFlags)); // 0=ResetDefaults, 1=ToggleViewMode
        clsProps.Add(MakeObjectProp(asset, clsIdx, "ParentPage", clsObject, widgetEditFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeBoolProp(asset, "R_Cond"),
            MakeGenericProp(asset, "TextProperty", "R_Text", 24, EPropertyFlags.CPF_None),
        };
        uberFunc.FunctionFlags |= EFunctionFlags.FUNC_HasDefaults;

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));

        asm.Label("initEntry");
        asm.Emit(Let(Local(asset, uberIdx, "R_Text"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Inst(asset, clsIdx, "LabelText"))));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlock_0"), "SetText", Local(asset, uberIdx, "R_Text")));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "TextBlock_0"), fnSetRenderScale,
            new EX_StructConst
            {
                Struct = structVec2,
                StructSize = 8,
                Value = new KismetExpression[] { FloatConst(0.62f), FloatConst(0.62f) }
            }));
        // ActionType == 1 -> compact top-right floating pill (120x32px with 0px vertical padding = crisp vertical centering, matching SwatchBtn presets!)
        asm.Emit(LetBool(Local(asset, uberIdx, "R_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "ActionType"), IntConst(1))));
        asm.JumpIfNot("initDone", Local(asset, uberIdx, "R_Cond"));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "SizeBox_0"), fnSetWidthOverride, FloatConst(120f)));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "SizeBox_0"), fnSetHeightOverride, FloatConst(32f)));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "SizeBox_0"), fnSetMinDesiredWidth, FloatConst(120f)));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "TextBlock_0"), fnSetRenderScale,
            new EX_StructConst
            {
                Struct = structVec2,
                StructSize = 8,
                Value = new KismetExpression[] { FloatConst(0.50f), FloatConst(0.50f) }
            }));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Button_0"), fnSetBgColor,
            LinearColorConst(structLinearColor, 0.08f, 0.44f, 0.56f, 0.90f)));
        asm.Label("initDone");
        asm.Emit(Ret(new EX_Nothing()));

        asm.Label("clickEntry");
        asm.Emit(LetBool(Local(asset, uberIdx, "R_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "ParentPage"))));
        asm.JumpIfNot("clickDone", Local(asset, uberIdx, "R_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "R_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "ActionType"), IntConst(1))));
        asm.JumpIfNot("clickReset", Local(asset, uberIdx, "R_Cond"));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "ParentPage"), "ToggleViewMode"));
        asm.Jump("clickDone");
        asm.Label("clickReset");
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "ParentPage"), "ResetDefaults"));
        asm.Label("clickDone");
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        uint initOff = asm.GetLabelOffset("initEntry");
        uint clickOff = asm.GetLabelOffset("clickEntry");

        ((EX_IntConst)((EX_LocalFinalFunction)clickFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)clickOff;
        ((EX_IntConst)((EX_LocalFinalFunction)onInitFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)initOff;
        foreach (int idx in new[] { 2, 3, 4, 5, 6, 7, 8, 10 })
        {
            var f = (FunctionExport)asset.Exports[idx];
            f.ScriptBytecode = new KismetExpression[]
            {
                new EX_Return { ReturnExpression = new EX_Nothing() },
                new EX_EndOfScript()
            };
        }
        AddCustomEvent(asset, clsExp, onInitFunc, clsIdx, uberIdx, "ApplyLabel", initOff);

        if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == structVec2.Index))
            uberFunc.SerializationBeforeSerializationDependencies.Add(structVec2);
        if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == structLinearColor.Index))
            uberFunc.SerializationBeforeSerializationDependencies.Add(structLinearColor);
        SyncFunctionDeps(uberFunc, clsObject, clsWidget, clsSizeBox, clsButton, fnSetRenderScale, fnSetWidthOverride, fnSetHeightOverride, fnSetMinDesiredWidth, fnSetBgColor,
            structVec2, structLinearColor, cdoSysLib, fnIsValid, cdoMathLib, fnEqInt, cdoTextLib, fnConvStrToText);
        SyncExportDeps(clsExp, clsTextBlock, clsSizeBox, clsButton, clsObject);

        foreach (var n in new[] { "BoolProperty", "IntProperty", "FloatProperty", "StrProperty", "TextProperty", "ObjectProperty", "ByteProperty", "LinearColor", "SlateColor", "Margin", "Vector2D", "EHorizontalAlignment", "EVerticalAlignment", "HAlign_Center", "VAlign_Center" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "SettingsRowButton.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath} (init=@{initOff}, click=@{clickOff})");
    }

}
