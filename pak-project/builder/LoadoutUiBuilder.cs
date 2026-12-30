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

public static class LoadoutUiBuilder
{
    // =========================================================================
    // 1. BuildCodeLabel.uasset (cloned from ItemTooltip.uasset -> minimal clean label)
    //    Displays Overclock Name + Build Code (e.g. "转轮过载\n32221") directly under Overclock icon
    // =========================================================================
    public static void BuildCodeLabel(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "ItemTooltip.uasset"), EngineVersion.VER_UE4_27);
        asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/BuildCodeLabel");
        asset.PackageGuid = Guid.NewGuid();

        var uberFunc = (FunctionExport)asset.Exports[0];
        var clsExp = (ClassExport)asset.Exports[2];
        var cdoExp = (NormalExport)asset.Exports[3];
        uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_BuildCodeLabel");
        clsExp.ObjectName = FName.FromString(asset, "BuildCodeLabel_C");
        cdoExp.ObjectName = FName.FromString(asset, "Default__BuildCodeLabel_C");
        FixFuncMap(asset, clsExp, "ExecuteUbergraph_ItemTooltip", "ExecuteUbergraph_BuildCodeLabel");

        EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
        EnsureEnum(asset, "/Script/SlateCore", "EHorizontalAlignment");
        EnsureEnum(asset, "/Script/SlateCore", "EVerticalAlignment");
        EnsureEnum(asset, "/Script/Slate", "ETextJustify");

        // RootWidget = SizeBox_0 (idx 15, fixed 116x46) -> SizeBoxSlot_0 (idx 17) -> Border_3 (idx 6) -> BorderSlot_0 (idx 7) -> TextBlockName (idx 21)
        // Fixed 46px height guarantees left & right weapon upgrade grids stay 100% horizontally aligned even when one OC wraps to 2 lines!
        // Zero OuterIndex changes!
        var widgetTree = (NormalExport)asset.Exports[25];
        SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(15); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(15) });

        var sizeBox0 = (NormalExport)asset.Exports[15];
        sizeBox0.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "WidthOverride" or "bOverride_WidthOverride" or "HeightOverride" or "bOverride_HeightOverride" or "MinDesiredWidth" or "MinDesiredHeight" or "MaxDesiredWidth" or "bOverride_MaxDesiredWidth" or "MaxDesiredHeight" or "bOverride_MaxDesiredHeight");
        sizeBox0.Data.Add(new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 116f });
        sizeBox0.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_WidthOverride")) { Value = true });
        sizeBox0.Data.Add(new FloatPropertyData(FName.FromString(asset, "HeightOverride")) { Value = 46f });
        sizeBox0.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_HeightOverride")) { Value = true });

        var sbSlot0 = (NormalExport)asset.Exports[17];
        SetPropertyValue(sbSlot0, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(6); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(6) });
        sbSlot0.Data.RemoveAll(p => p.Name.ToString() is "HorizontalAlignment" or "VerticalAlignment" or "Padding");
        sbSlot0.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Fill"));
        sbSlot0.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Bottom"));

        var border = (NormalExport)asset.Exports[6];
        border.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "Background" or "BrushColor" or "Padding");
        border.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(17) });
        border.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.0f, 0.0f, 0.0f, 0.0f));
        border.Data.Add(MakeMarginProp(asset, "Padding", 2f, 0f, 2f, 2f));

        var borderSlot = (NormalExport)asset.Exports[7];
        SetPropertyValue(borderSlot, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(21); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(21) });
        borderSlot.Data.RemoveAll(p => p.Name.ToString() is "HorizontalAlignment" or "VerticalAlignment");
        borderSlot.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Fill"));
        borderSlot.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Bottom"));

        var textLbl = (NormalExport)asset.Exports[21];
        textLbl.Data.RemoveAll(p => p.Name.ToString() is "Visibility" or "ColorAndOpacity" or "AutoWrapText" or "WrapTextAt" or "Justification");
        textLbl.Data.Add(MakeSlateColorProp(asset, "ColorAndOpacity", 0.96f, 0.94f, 0.88f, 1.0f));
        textLbl.Data.Add(new BoolPropertyData(FName.FromString(asset, "AutoWrapText")) { Value = true });
        textLbl.Data.Add(new FloatPropertyData(FName.FromString(asset, "WrapTextAt")) { Value = 110.0f });
        textLbl.Data.Add(MakeByteEnumProp(asset, "Justification", "ETextJustify", "ETextJustify::Right"));
        SetPropertyValue(textLbl, "Slot", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(7); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(7) });
        SetTextFontSize(asset, textLbl, 11);

        var clsTextLib = EnsureClass(asset, "/Script/Engine", "KismetTextLibrary");
        var cdoTextLib = EnsureCdo(asset, "/Script/Engine", "KismetTextLibrary");
        var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");
        var clsSettingsSave = EnsureBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/BI_SettingsSave", "BI_SettingsSave_C");
        var clsStateMgr = EnsureBpClass(asset, "/Game/_Interop/StateManager/StateManager", "StateManager_C");
        var cdoStateMgr = EnsureBpCdo(asset, "/Game/_Interop/StateManager/StateManager", "StateManager_C");
        var fnGetState = EnsureFunction(asset, clsStateMgr, "GetGameInstanceState");
        var fnRegState = EnsureFunction(asset, clsStateMgr, "RegisterGameInstanceState");
        var clsGameplayStatics = EnsureClass(asset, "/Script/Engine", "GameplayStatics");
        var cdoGameplayStatics = EnsureCdo(asset, "/Script/Engine", "GameplayStatics");
        var fnLoadGame = EnsureFunction(asset, clsGameplayStatics, "LoadGameFromSlot");
        var fnCreateSave = EnsureFunction(asset, clsGameplayStatics, "CreateSaveGameObject");
        var clsSysLib = EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary");
        var cdoSysLib = EnsureCdo(asset, "/Script/Engine", "KismetSystemLibrary");
        var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
        var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
        var cdoMathLib = EnsureCdo(asset, "/Script/Engine", "KismetMathLibrary");
        var fnMulF = EnsureFunction(asset, clsMathLib, "Multiply_FloatFloat");
        var fnAddF = EnsureFunction(asset, clsMathLib, "Add_FloatFloat");
        var fnMakeColor = EnsureFunction(asset, clsMathLib, "MakeColor");
        var clsUserWidget = EnsureClass(asset, "/Script/UMG", "UserWidget");
        var fnSetColorAndOpacity = EnsureFunction(asset, clsUserWidget, "SetColorAndOpacity");
        var clsObject = EnsureClass(asset, "/Script/CoreUObject", "Object");
        var structLinearColor = EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");

        var clsIdx = FPackageIndex.FromExport(2);
        var uberIdx = FPackageIndex.FromExport(0);
        var objFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var editStrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        var clsProps = clsExp.LoadedProperties.Where(p => p.Name.ToString() is not ("Item" or "TextBlockDescription")).ToList();
        clsProps.Add(MakeGenericProp(asset, "StrProperty", "LabelText", 16, editStrFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeObjectProp(asset, uberIdx, "B_BaseObj", clsObject, objFlags),
            MakeObjectProp(asset, uberIdx, "B_Settings", clsSettingsSave, objFlags),
            MakeBoolProp(asset, "B_Cond"),
            MakeGenericProp(asset, "FloatProperty", "B_R", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "B_G", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "B_B", 4, objFlags),
            MakeStructProp(asset, "B_Col", structLinearColor, 16),
            MakeGenericProp(asset, "TextProperty", "Temp_Text", 24, EPropertyFlags.CPF_None),
        };
        uberFunc.FunctionFlags |= EFunctionFlags.FUNC_HasDefaults;

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));
        asm.Label("entry10");
        asm.Emit(Let(Local(asset, uberIdx, "Temp_Text"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Inst(asset, clsIdx, "LabelText"))));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockName"), "SetText", Local(asset, uberIdx, "Temp_Text")));
        SettingsBuilder.EmitEnsureSettings(asset, asm, uberIdx, cdoStateMgr, fnGetState, fnRegState,
            cdoGameplayStatics, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, clsSettingsSave,
            "B_BaseObj", "B_Settings", "B_Cond", "bcSet");
        asm.Emit(LetBool(Local(asset, uberIdx, "B_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "B_Settings"))));
        asm.JumpIfNot("bcDone", Local(asset, uberIdx, "B_Cond"));
        SettingsBuilder.EmitComputeMappedColor(asset, asm, uberIdx, cdoMathLib, fnMulF, fnAddF, fnMakeColor,
            Ctx(asset, Local(asset, uberIdx, "B_Settings"), Inst(asset, clsSettingsSave, "AccentR")),
            Ctx(asset, Local(asset, uberIdx, "B_Settings"), Inst(asset, clsSettingsSave, "AccentG")),
            Ctx(asset, Local(asset, uberIdx, "B_Settings"), Inst(asset, clsSettingsSave, "AccentB")),
            0.0f, 1.0f, 1.0f,
            "B_R", "B_G", "B_B", "B_Col");
        asm.Emit(CallOn(asset, new EX_Self(), fnSetColorAndOpacity, Local(asset, uberIdx, "B_Col")));
        asm.Label("bcDone");
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == structLinearColor.Index))
            uberFunc.SerializationBeforeSerializationDependencies.Add(structLinearColor);
        SyncFunctionDeps(uberFunc, cdoTextLib, fnConvStrToText, clsSettingsSave, clsStateMgr, cdoStateMgr, fnGetState, fnRegState,
            cdoGameplayStatics, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, cdoMathLib, fnMulF, fnAddF, fnMakeColor,
            clsUserWidget, fnSetColorAndOpacity, clsObject, structLinearColor);

        foreach (var n in new[] { "BoolProperty", "FloatProperty", "StrProperty", "TextProperty", "ObjectProperty", "StructProperty", "LinearColor", "SlateColor", "Margin", "ByteProperty", "EHorizontalAlignment", "HAlign_Fill", "EVerticalAlignment", "VAlign_Bottom", "ETextJustify", "ETextJustify::Right" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "BuildCodeLabel.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath}");
    }

    // =========================================================================
    // 1b. LoadoutPlayerHeader.uasset (refined 16pt player name typography)
    // =========================================================================
    public static void BuildLoadoutPlayerHeader(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "LoadoutPlayerHeader.uasset"), EngineVersion.VER_UE4_27);
        var nameText = (NormalExport)asset.Exports[16];
        SetTextFontSize(asset, nameText, 16);

        string outPath = Path.Combine(outDir, "LoadoutPlayerHeader.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath}");
    }

    // =========================================================================
    // 2. LoadoutUpgrade.uasset (high-contrast Equipped highlight + dimmed unequipped + Destruct tooltip cleanup)
    // =========================================================================
    public static void BuildLoadoutUpgrade(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "LoadoutUpgrade.uasset"), EngineVersion.VER_UE4_27);
        var uberFunc = (FunctionExport)asset.Exports[0];
        var constructFunc = (FunctionExport)asset.Exports[1];
        var clsExp = (ClassExport)asset.Exports[2];
        var uberIdx = FPackageIndex.FromExport(0);
        var clsIdx = FPackageIndex.FromExport(2);

        var clsWidget = EnsureClass(asset, "/Script/UMG", "Widget");
        var clsUserWidget = EnsureClass(asset, "/Script/UMG", "UserWidget");
        var clsBorder = EnsureClass(asset, "/Script/UMG", "Border");
        var structLinearColor = EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");

        var fnSetBrushColor = EnsureFunction(asset, clsBorder, "SetBrushColor");
        var fnSetRenderOpacity = EnsureFunction(asset, clsWidget, "SetRenderOpacity");
        var fnSetToolTip = EnsureFunction(asset, clsWidget, "SetToolTip");

        var editBoolFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor;
        var clsProps = clsExp.LoadedProperties.ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "bClassicStyle"))
            clsProps.Add(MakeBoolProp(asset, "bClassicStyle", editBoolFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        // Zero-offset patch: redirect @561 (EX_Jump -> 661) to our highlight hook right before EX_EndOfScript
        var code = uberFunc.ScriptBytecode.ToList();
        int idx561 = -1;
        int endIdx = -1;
        uint off = 0;
        uint trampOff = 0;
        uint retOff = 0;
        for (int i = 0; i < code.Count; i++)
        {
            if (off == 561) idx561 = i;
            if (code[i] is EX_Return) retOff = off;
            if (code[i] is EX_EndOfScript)
            {
                endIdx = i;
                trampOff = off;
                break;
            }
            off += code[i].GetSize(asset);
        }
        if (idx561 < 0 || endIdx < 0 || code[idx561] is not EX_Jump jmp561)
            throw new Exception($"Unexpected LoadoutUpgrade layout (idx561={idx561}, endIdx={endIdx})");

        var asm = new KismetAssembler(asset);
        asm.Label("highlightHook");
        // Mod Hub classic mode: preserve 100% vanilla Build Inspector white-frame yellow / amber-orange look!
        asm.JumpIfNot("hlCustom", Inst(asset, clsIdx, "bClassicStyle"));
        asm.Emit(new EX_Jump { CodeOffset = retOff });
        asm.Label("hlCustom");
        asm.JumpIfNot("dimUnequipped", Inst(asset, clsIdx, "Equipped"));
        // Equipped = bright gold frame + vivid amber-gold fill + full opacity
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_0"), fnSetBrushColor,
            LinearColorConst(structLinearColor, 0.98f, 0.90f, 0.42f, 1.0f)));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "BorderBackground"), fnSetBrushColor,
            LinearColorConst(structLinearColor, 0.92f, 0.68f, 0.06f, 1.0f)));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Image_126"), fnSetRenderOpacity, FloatConst(1.0f)));
        asm.Emit(new EX_Jump { CodeOffset = retOff });

        asm.Label("dimUnequipped");
        // Unequipped (full grid mode) = dark low-contrast recessed tile
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_0"), fnSetBrushColor,
            LinearColorConst(structLinearColor, 0.04f, 0.05f, 0.065f, 0.50f)));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "BorderBackground"), fnSetBrushColor,
            LinearColorConst(structLinearColor, 0.07f, 0.085f, 0.11f, 0.48f)));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Image_126"), fnSetRenderOpacity, FloatConst(0.36f)));
        asm.Emit(new EX_Jump { CodeOffset = retOff });

        // Event Destruct: clear tooltip so closing overlay never leaves a stuck Slate tooltip
        asm.Label("onDestruct");
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Image_126"), fnSetToolTip, new EX_NoObject()));
        asm.Emit(new EX_Jump { CodeOffset = retOff });
        asm.Emit(new EX_EndOfScript());

        var appended = asm.Build(trampOff);
        uint hookOff = asm.GetLabelOffset("highlightHook");
        uint destructOff = asm.GetLabelOffset("onDestruct");

        jmp561.CodeOffset = hookOff;
        code.RemoveAt(endIdx);
        code.InsertRange(endIdx, appended);
        uberFunc.ScriptBytecode = code.ToArray();

        AddEventDestruct(asset, clsExp, constructFunc, clsIdx, uberIdx, clsUserWidget, destructOff);
        SyncFunctionDeps(uberFunc, structLinearColor, fnSetBrushColor, fnSetRenderOpacity, fnSetToolTip);

        string outPath = Path.Combine(outDir, "LoadoutUpgrade.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath} (hook=@{hookOff}, destruct=@{destructOff})");
    }

    // =========================================================================
    // 3. LoadoutWeapon.uasset
    //    - Translucent CS2 glass inner cell border
    //    - Dynamic tier build code (e.g. "转轮过载\n32221") on Primary/Secondary (bShowBuildCode=true)
    //    - Compact mode (bCompactMode=true): renders only equipped upgrades in 1~2 neat rows
    // =========================================================================
    public static void BuildLoadoutWeapon(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "LoadoutWeapon.uasset"), EngineVersion.VER_UE4_27);
        var uberFunc = (FunctionExport)asset.Exports[0];
        var clsExp = (ClassExport)asset.Exports[2];
        var uberIdx = FPackageIndex.FromExport(0);
        var clsIdx = FPackageIndex.FromExport(2);

        // Keep vanilla Border_0 (Export 4) warm brown BrushColor for Mod Hub classic mode;
        // expose Border_0 as variable so Overlay mode (bClassicStyle==false) sets translucent 0.18 alpha at runtime!
        var border0 = (NormalExport)asset.Exports[4];
        SetPropertyValue(border0, "bIsVariable", p => { ((BoolPropertyData)p).Value = true; return true; },
            () => new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var clsBorder = EnsureClass(asset, "/Script/UMG", "Border");
        var structLinearColor = EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        var fnSetBrushColor = EnsureFunction(asset, clsBorder, "SetBrushColor");
        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;

        // Add bCompactMode, bShowBuildCode and bClassicStyle properties to LoadoutWeapon_C
        var editBoolFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor;
        var clsProps = clsExp.LoadedProperties.ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "Border_0"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "Border_0", clsBorder, instWidgetFlags));
        clsProps.Add(MakeBoolProp(asset, "bCompactMode", editBoolFlags));
        clsProps.Add(MakeBoolProp(asset, "bShowBuildCode", editBoolFlags));
        clsProps.Add(MakeBoolProp(asset, "bClassicStyle", editBoolFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        var clsItemUpgrade = EnsureClass(asset, "/Script/FSD", "ItemUpgrade");
        var cdoItemUpgrade = EnsureCdo(asset, "/Script/FSD", "ItemUpgrade");
        var clsUpgradableGear = EnsureClass(asset, "/Script/FSD", "UpgradableGearComponent");
        var structUpgradeTier = EnsureScriptStruct(asset, "/Script/FSD", "UpgradeTier");
        var structBiItem = EnsureImport(asset, "/Script/Engine", "UserDefinedStruct", "BI_Item",
            EnsurePackage(asset, "/Game/_AssemblyStorm/BuildInspector/Build/BI_Item"));
        var clsBuildCodeLabel = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/BuildCodeLabel", "BuildCodeLabel_C");
        var clsUpgradeTierWidget = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/LoadoutUpgradeTier", "LoadoutUpgradeTier_C");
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
        var clsWidgetBpLib = EnsureClass(asset, "/Script/UMG", "WidgetBlueprintLibrary");
        var cdoWidgetBpLib = EnsureCdo(asset, "/Script/UMG", "WidgetBlueprintLibrary");
        var clsVBox = EnsureClass(asset, "/Script/UMG", "VerticalBox");
        var clsVBoxSlot = EnsureClass(asset, "/Script/UMG", "VerticalBoxSlot");
        var clsActor = EnsureClass(asset, "/Script/Engine", "Actor");
        var clsItemId = EnsureClass(asset, "/Script/FSD", "ItemID");

        var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
        var fnSetStrProp = EnsureFunction(asset, clsSysLib, "SetStringPropertyByName");
        var fnSetBoolProp = EnsureFunction(asset, clsSysLib, "SetBoolPropertyByName");
        var fnSetStructProp = EnsureFunction(asset, clsSysLib, "SetStructurePropertyByName");
        var fnSetArrProp = EnsureFunction(asset, clsArrLib, "SetArrayPropertyByName");
        var fnGetUpgradeName = EnsureFunction(asset, clsItemUpgrade, "GetUpgradeName");
        var fnConvTextToStr = EnsureFunction(asset, clsTextLib, "Conv_TextToString");
        var fnArrLen = EnsureFunction(asset, clsArrLib, "Array_Length");
        var fnArrGet = EnsureFunction(asset, clsArrLib, "Array_Get");
        var fnArrAdd = EnsureFunction(asset, clsArrLib, "Array_Add");
        var fnArrClear = EnsureFunction(asset, clsArrLib, "Array_Clear");
        var fnArrContains = EnsureFunction(asset, clsArrLib, "Array_Contains");
        var fnAddInt = EnsureFunction(asset, clsMathLib, "Add_IntInt");
        var fnLessInt = EnsureFunction(asset, clsMathLib, "Less_IntInt");
        var fnGreaterInt = EnsureFunction(asset, clsMathLib, "Greater_IntInt");
        var fnGreaterEqInt = EnsureFunction(asset, clsMathLib, "GreaterEqual_IntInt");
        var fnConcatStr = EnsureFunction(asset, clsStrLib, "Concat_StrStr");
        var fnBuildStrInt = EnsureFunction(asset, clsStrLib, "BuildString_Int");
        var fnCreateWidget = EnsureFunction(asset, clsWidgetBpLib, "Create");
        var fnAddChildToVBox = EnsureFunction(asset, clsVBox, "AddChildToVerticalBox");
        var fnGetItem = EnsureFunction(asset, clsItemId, "GetItem");
        var fnGetCompByClass = EnsureFunction(asset, clsActor, "GetComponentByClass");

        var objFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var widgetFlags = objFlags | EPropertyFlags.CPF_InstancedReference;
        var intFlags = objFlags;
        var strFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        AddLocalProps(uberFunc,
            MakeObjectProp(asset, uberIdx, "W_ItemActor", clsActor, objFlags),
            MakeObjectProp(asset, uberIdx, "W_GearComp", clsUpgradableGear, widgetFlags),
            MakeStructProp(asset, "W_Tier", structUpgradeTier, 24),
            MakeObjectProp(asset, uberIdx, "W_Upg", clsItemUpgrade, objFlags),
            MakeObjectProp(asset, uberIdx, "W_OC", clsItemUpgrade, objFlags),
            MakeArrayProp(asset, "W_EqList", MakeObjectProp(asset, uberIdx, "W_EqList", clsItemUpgrade, objFlags)),
            MakeArrayProp(asset, "W_RowList", MakeObjectProp(asset, uberIdx, "W_RowList", clsItemUpgrade, objFlags)),
            MakeObjectProp(asset, uberIdx, "W_CodeLbl", clsBuildCodeLabel, widgetFlags),
            MakeObjectProp(asset, uberIdx, "W_TierWidget", clsUpgradeTierWidget, widgetFlags),
            MakeObjectProp(asset, uberIdx, "W_VSlot", clsVBoxSlot, widgetFlags),
            MakeGenericProp(asset, "IntProperty", "W_TierLen", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "W_TIdx", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "W_ULen", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "W_UIdx", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "W_Digit", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "W_DummyIdx", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "W_EqLen", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "W_RowCnt", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "W_TierCnt", 4, intFlags),
            MakeBoolProp(asset, "W_Cond"),
            MakeBoolProp(asset, "W_Found"),
            MakeGenericProp(asset, "StrProperty", "W_BuildCode", 16, strFlags),
            MakeGenericProp(asset, "StrProperty", "W_TierCode", 16, strFlags),
            MakeGenericProp(asset, "StrProperty", "W_OCName", 16, strFlags),
            MakeGenericProp(asset, "StrProperty", "W_FinalLbl", 16, strFlags),
            MakeGenericProp(asset, "TextProperty", "W_OCText", 24, EPropertyFlags.CPF_None));

        var code = uberFunc.ScriptBytecode.ToList();
        int idx1837 = -1;
        int endIdx = -1;
        uint off = 0;
        uint trampOff = 0;
        for (int i = 0; i < code.Count; i++)
        {
            if (off == 1837) idx1837 = i;
            if (code[i] is EX_EndOfScript)
            {
                endIdx = i;
                trampOff = off;
                break;
            }
            off += code[i].GetSize(asset);
        }
        if (idx1837 < 0 || endIdx < 0 || code[idx1837] is not EX_Jump jmp1837)
            throw new Exception($"Unexpected LoadoutWeapon layout (idx1837={idx1837}, endIdx={endIdx})");

        var asm = new KismetAssembler(asset);
        asm.Label("weaponHook");
        // Overlay mode (bClassicStyle==false): apply ultra-light 0.18 translucent inner backing; Classic mode keeps vanilla warm brown!
        asm.JumpIfNot("wOverlayTint", Inst(asset, clsIdx, "bClassicStyle"));
        asm.Jump("wStartScan");
        asm.Label("wOverlayTint");
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_0"), fnSetBrushColor,
            LinearColorConst(structLinearColor, 0.02f, 0.03f, 0.06f, 0.18f)));
        asm.Label("wStartScan");

        // Resolve UpgradableGearComponent for this Item
        asm.Emit(Let(Local(asset, uberIdx, "W_BuildCode"), StrConst("")));
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrClear, Local(asset, uberIdx, "W_EqList")));
        asm.Emit(LetObj(Local(asset, uberIdx, "W_ItemActor"),
            CallOn(asset, StructMember(asset, structBiItem, "Item_2_3795A17445394F7D9ED80BCBCA652CFC", Inst(asset, clsIdx, "Item")), fnGetItem)));
        asm.Emit(LetBool(Local(asset, uberIdx, "W_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "W_ItemActor"))));
        asm.JumpIfNot("wAfterScan", Local(asset, uberIdx, "W_Cond"));

        asm.Emit(LetObj(Local(asset, uberIdx, "W_GearComp"),
            DynCast(clsUpgradableGear, CallOn(asset, Local(asset, uberIdx, "W_ItemActor"), fnGetCompByClass, ObjConst(clsUpgradableGear)))));
        asm.Emit(LetBool(Local(asset, uberIdx, "W_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "W_GearComp"))));
        asm.JumpIfNot("wAfterScan", Local(asset, uberIdx, "W_Cond"));

        // Dynamic loop over UpgradeTiers (handles any number of tiers, including modded weapons)
        asm.Emit(Let(Local(asset, uberIdx, "W_TierLen"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen,
                Ctx(asset, Local(asset, uberIdx, "W_GearComp"), Inst(asset, clsUpgradableGear, "UpgradeTiers")))));
        asm.Emit(Let(Local(asset, uberIdx, "W_TIdx"), new EX_IntZero()));
        asm.Label("wTierLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "W_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "W_TIdx"), Local(asset, uberIdx, "W_TierLen"))));
        asm.JumpIfNot("wAfterScan", Local(asset, uberIdx, "W_Cond"));

        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            Ctx(asset, Local(asset, uberIdx, "W_GearComp"), Inst(asset, clsUpgradableGear, "UpgradeTiers")),
            Local(asset, uberIdx, "W_TIdx"), Local(asset, uberIdx, "W_Tier")));
        asm.Emit(Let(Local(asset, uberIdx, "W_ULen"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen,
                StructMember(asset, structUpgradeTier, "Upgrades", Local(asset, uberIdx, "W_Tier")))));
        asm.Emit(Let(Local(asset, uberIdx, "W_TierCnt"), new EX_IntZero()));
        asm.Emit(Let(Local(asset, uberIdx, "W_TierCode"), StrConst("")));
        asm.Emit(Let(Local(asset, uberIdx, "W_UIdx"), new EX_IntZero()));
        asm.Label("wUpgLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "W_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "W_UIdx"), Local(asset, uberIdx, "W_ULen"))));
        asm.JumpIfNot("wUpgDone", Local(asset, uberIdx, "W_Cond"));

        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            StructMember(asset, structUpgradeTier, "Upgrades", Local(asset, uberIdx, "W_Tier")),
            Local(asset, uberIdx, "W_UIdx"), Local(asset, uberIdx, "W_Upg")));
        asm.Emit(LetBool(Local(asset, uberIdx, "W_Cond"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrContains,
                StructMember(asset, structBiItem, "Upgrades_9_C99DB9E6C4FC46CCB4900769D067C410", Inst(asset, clsIdx, "Item")),
                Local(asset, uberIdx, "W_Upg"))));
        asm.JumpIfNot("wUpgNext", Local(asset, uberIdx, "W_Cond"));

        // Found equipped upgrade in this tier -> record 1-based digit & append to W_EqList (no break: supports multi-upgrade mods!)
        asm.Emit(Let(Local(asset, uberIdx, "W_TierCnt"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "W_TierCnt"), new EX_IntOne())));
        asm.Emit(Let(Local(asset, uberIdx, "W_Digit"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "W_UIdx"), new EX_IntOne())));
        asm.Emit(Let(Local(asset, uberIdx, "W_TierCode"),
            CallOn(asset, ObjConst(cdoStrLib), fnBuildStrInt,
                Local(asset, uberIdx, "W_TierCode"), StrConst(""), Local(asset, uberIdx, "W_Digit"), StrConst(""))));
        asm.Emit(Let(Local(asset, uberIdx, "W_DummyIdx"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrAdd, Local(asset, uberIdx, "W_EqList"), Local(asset, uberIdx, "W_Upg"))));

        asm.Label("wUpgNext");
        asm.Emit(Let(Local(asset, uberIdx, "W_UIdx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "W_UIdx"), new EX_IntOne())));
        asm.Jump("wUpgLoop");

        asm.Label("wUpgDone");
        asm.Emit(LetBool(Local(asset, uberIdx, "W_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterInt, Local(asset, uberIdx, "W_TierCnt"), new EX_IntOne())));
        asm.JumpIfNot("wChkSingle", Local(asset, uberIdx, "W_Cond"));
        // Multi-upgrade mod: wrap multiple selected digits in parentheses e.g. 3(13)221
        asm.Emit(Let(Local(asset, uberIdx, "W_BuildCode"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "W_BuildCode"), StrConst("("))));
        asm.Emit(Let(Local(asset, uberIdx, "W_BuildCode"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "W_BuildCode"), Local(asset, uberIdx, "W_TierCode"))));
        asm.Emit(Let(Local(asset, uberIdx, "W_BuildCode"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "W_BuildCode"), StrConst(")"))));
        asm.Jump("wTierNext");

        asm.Label("wChkSingle");
        asm.Emit(LetBool(Local(asset, uberIdx, "W_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterInt, Local(asset, uberIdx, "W_TierCnt"), new EX_IntZero())));
        asm.JumpIfNot("wAppendDash", Local(asset, uberIdx, "W_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "W_BuildCode"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "W_BuildCode"), Local(asset, uberIdx, "W_TierCode"))));
        asm.Jump("wTierNext");

        asm.Label("wAppendDash");
        asm.Emit(Let(Local(asset, uberIdx, "W_BuildCode"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "W_BuildCode"), StrConst("-"))));
        asm.Label("wTierNext");
        asm.Emit(Let(Local(asset, uberIdx, "W_TIdx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "W_TIdx"), new EX_IntOne())));
        asm.Jump("wTierLoop");

        // Show "OverclockName\n32221" directly under Overclock (Primary/Secondary only)
        asm.Label("wAfterScan");
        asm.JumpIfNot("wAfterLabel", Inst(asset, clsIdx, "bShowBuildCode"));
        asm.Emit(Let(Local(asset, uberIdx, "W_FinalLbl"), Local(asset, uberIdx, "W_BuildCode")));
        asm.Emit(LetObj(Local(asset, uberIdx, "W_OC"),
            StructMember(asset, structBiItem, "Overclock_8_49AF2AAECA4D4506BA77843CE2B4D2B2", Inst(asset, clsIdx, "Item"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "W_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "W_OC"))));
        asm.JumpIfNot("wCreateLbl", Local(asset, uberIdx, "W_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "W_OCText"),
            CallOn(asset, ObjConst(cdoItemUpgrade), fnGetUpgradeName, Local(asset, uberIdx, "W_OC"))));
        asm.Emit(Let(Local(asset, uberIdx, "W_OCName"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvTextToStr, Local(asset, uberIdx, "W_OCText"))));
        asm.Emit(Let(Local(asset, uberIdx, "W_FinalLbl"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "W_OCName"), StrConst("\n"))));
        asm.Emit(Let(Local(asset, uberIdx, "W_FinalLbl"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "W_FinalLbl"), Local(asset, uberIdx, "W_BuildCode"))));

        asm.Label("wCreateLbl");
        asm.Emit(LetObj(Local(asset, uberIdx, "W_CodeLbl"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsBuildCodeLabel), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
            Local(asset, uberIdx, "W_CodeLbl"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "W_FinalLbl")));
        asm.Emit(LetObj(Local(asset, uberIdx, "W_VSlot"),
            CallOn(asset, Inst(asset, clsIdx, "VerticalBoxUpgradeTiers"), fnAddChildToVBox, Local(asset, uberIdx, "W_CodeLbl"))));

        // Branch: Compact mode vs Original full grid
        asm.Label("wAfterLabel");
        asm.JumpIfNot("wFullGrid", Inst(asset, clsIdx, "bCompactMode"));

        // Compact mode: chunk W_EqList into rows of 3 (matches vanilla weapon column width so icons stay crisp squares!)
        asm.Emit(Let(Local(asset, uberIdx, "W_EqLen"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen, Local(asset, uberIdx, "W_EqList"))));
        asm.Emit(Let(Local(asset, uberIdx, "W_TIdx"), new EX_IntZero()));
        asm.Label("wCompactRowLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "W_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "W_TIdx"), Local(asset, uberIdx, "W_EqLen"))));
        asm.JumpIfNot("wSkipFullGrid", Local(asset, uberIdx, "W_Cond"));

        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrClear, Local(asset, uberIdx, "W_RowList")));
        asm.Emit(Let(Local(asset, uberIdx, "W_RowCnt"), new EX_IntZero()));
        asm.Label("wChunkFill");
        asm.Emit(LetBool(Local(asset, uberIdx, "W_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "W_RowCnt"), IntConst(3))));
        asm.JumpIfNot("wEmitRow", Local(asset, uberIdx, "W_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "W_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "W_TIdx"), Local(asset, uberIdx, "W_EqLen"))));
        asm.JumpIfNot("wEmitRow", Local(asset, uberIdx, "W_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            Local(asset, uberIdx, "W_EqList"), Local(asset, uberIdx, "W_TIdx"), Local(asset, uberIdx, "W_Upg")));
        asm.Emit(Let(Local(asset, uberIdx, "W_DummyIdx"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrAdd, Local(asset, uberIdx, "W_RowList"), Local(asset, uberIdx, "W_Upg"))));
        asm.Emit(Let(Local(asset, uberIdx, "W_TIdx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "W_TIdx"), new EX_IntOne())));
        asm.Emit(Let(Local(asset, uberIdx, "W_RowCnt"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "W_RowCnt"), new EX_IntOne())));
        asm.Jump("wChunkFill");

        asm.Label("wEmitRow");
        asm.Emit(LetObj(Local(asset, uberIdx, "W_TierWidget"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsUpgradeTierWidget), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnSetArrProp,
            Local(asset, uberIdx, "W_TierWidget"), NameConst(asset, "CompactUpgrades"), Local(asset, uberIdx, "W_RowList")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "W_TierWidget"), NameConst(asset, "bAllEquipped"), new EX_True()));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "W_TierWidget"), NameConst(asset, "bClassicStyle"), Inst(asset, clsIdx, "bClassicStyle")));
        asm.Emit(LetObj(Local(asset, uberIdx, "W_VSlot"),
            CallOn(asset, Inst(asset, clsIdx, "VerticalBoxUpgradeTiers"), fnAddChildToVBox, Local(asset, uberIdx, "W_TierWidget"))));
        asm.Jump("wCompactRowLoop");

        // Compact done -> jump to @1228 (original overclock badge + tooltip block)
        asm.Label("wSkipFullGrid");
        asm.Emit(new EX_Jump { CodeOffset = 1228 });

        // Full grid mode -> unified Array_Contains truth matching (compatible with multi-upgrade & modded tier count!)
        asm.Label("wFullGrid");
        asm.Emit(LetBool(Local(asset, uberIdx, "W_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "W_GearComp"))));
        asm.JumpIfNot("wSkipFullGrid", Local(asset, uberIdx, "W_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "W_TIdx"), new EX_IntZero()));
        asm.Label("wFullTierLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "W_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "W_TIdx"), Local(asset, uberIdx, "W_TierLen"))));
        asm.JumpIfNot("wSkipFullGrid", Local(asset, uberIdx, "W_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            Ctx(asset, Local(asset, uberIdx, "W_GearComp"), Inst(asset, clsUpgradableGear, "UpgradeTiers")),
            Local(asset, uberIdx, "W_TIdx"), Local(asset, uberIdx, "W_Tier")));
        asm.Emit(LetObj(Local(asset, uberIdx, "W_TierWidget"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsUpgradeTierWidget), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnSetArrProp,
            Local(asset, uberIdx, "W_TierWidget"), NameConst(asset, "UpgradeTier"),
            StructMember(asset, structUpgradeTier, "Upgrades", Local(asset, uberIdx, "W_Tier"))));
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnSetArrProp,
            Local(asset, uberIdx, "W_TierWidget"), NameConst(asset, "CompactUpgrades"), Local(asset, uberIdx, "W_EqList")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "W_TierWidget"), NameConst(asset, "bAllEquipped"), new EX_False()));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "W_TierWidget"), NameConst(asset, "bClassicStyle"), Inst(asset, clsIdx, "bClassicStyle")));
        asm.Emit(LetObj(Local(asset, uberIdx, "W_VSlot"),
            CallOn(asset, Inst(asset, clsIdx, "VerticalBoxUpgradeTiers"), fnAddChildToVBox, Local(asset, uberIdx, "W_TierWidget"))));
        asm.Emit(Let(Local(asset, uberIdx, "W_TIdx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "W_TIdx"), new EX_IntOne())));
        asm.Jump("wFullTierLoop");
        asm.Emit(new EX_EndOfScript());

        var appended = asm.Build(trampOff);
        uint hookOff = asm.GetLabelOffset("weaponHook");
        jmp1837.CodeOffset = hookOff;
        code.RemoveAt(endIdx);
        code.InsertRange(endIdx, appended);
        uberFunc.ScriptBytecode = code.ToArray();

        if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == structUpgradeTier.Index))
            uberFunc.SerializationBeforeSerializationDependencies.Add(structUpgradeTier);
        if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == structLinearColor.Index))
            uberFunc.SerializationBeforeSerializationDependencies.Add(structLinearColor);
        SyncFunctionDeps(uberFunc, clsBorder, structLinearColor, fnSetBrushColor,
            clsItemUpgrade, cdoItemUpgrade, clsUpgradableGear, structUpgradeTier, structBiItem,
            clsBuildCodeLabel, clsUpgradeTierWidget, cdoSysLib, fnIsValid, fnSetStrProp, fnSetBoolProp, fnSetStructProp, fnSetArrProp, fnGetUpgradeName,
            cdoTextLib, fnConvTextToStr, cdoArrLib, fnArrLen, fnArrGet, fnArrAdd, fnArrClear, fnArrContains,
            cdoMathLib, fnAddInt, fnLessInt, fnGreaterInt, fnGreaterEqInt, cdoStrLib, fnConcatStr, fnBuildStrInt,
            cdoWidgetBpLib, fnCreateWidget, fnAddChildToVBox, fnGetItem, fnGetCompByClass);
        SyncExportDeps(clsExp, clsBorder);

        foreach (var n in new[] { "BoolProperty", "IntProperty", "StrProperty", "TextProperty", "ObjectProperty", "ArrayProperty", "StructProperty", "LinearColor" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "LoadoutWeapon.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath} (weaponHook=@{hookOff})");
    }

    // =========================================================================
    // 3b. LoadoutUpgradeTier.uasset (adds bAllEquipped flag for Compact Mode rows)
    // =========================================================================
    public static void BuildLoadoutUpgradeTier(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "LoadoutUpgradeTier.uasset"), EngineVersion.VER_UE4_27);
        var uberFunc = (FunctionExport)asset.Exports[0];
        var constructFunc = (FunctionExport)asset.Exports[1];
        var clsExp = (ClassExport)asset.Exports[2];
        var uberIdx = FPackageIndex.FromExport(0);
        var clsIdx = FPackageIndex.FromExport(2);

        var editBoolFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor;
        var clsItemUpgrade = EnsureClass(asset, "/Script/FSD", "ItemUpgrade");
        var structUpgradeTier = EnsureScriptStruct(asset, "/Script/FSD", "UpgradeTier");
        var objFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var editArrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor;

        var clsProps = clsExp.LoadedProperties.ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "bAllEquipped"))
            clsProps.Add(MakeBoolProp(asset, "bAllEquipped", editBoolFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "bClassicStyle"))
            clsProps.Add(MakeBoolProp(asset, "bClassicStyle", editBoolFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "CompactUpgrades"))
            clsProps.Add(MakeArrayProp(asset, "CompactUpgrades", MakeObjectProp(asset, clsIdx, "CompactUpgrades", clsItemUpgrade, objFlags), editArrFlags));
        clsExp.LoadedProperties = clsProps.ToArray();
        var clsLoadoutUpgrade = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/LoadoutUpgrade", "LoadoutUpgrade_C");
        var clsWidgetBpLib = EnsureClass(asset, "/Script/UMG", "WidgetBlueprintLibrary");
        var cdoWidgetBpLib = EnsureCdo(asset, "/Script/UMG", "WidgetBlueprintLibrary");
        var clsSysLib = EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary");
        var cdoSysLib = EnsureCdo(asset, "/Script/Engine", "KismetSystemLibrary");
        var clsArrLib = EnsureClass(asset, "/Script/Engine", "KismetArrayLibrary");
        var cdoArrLib = EnsureCdo(asset, "/Script/Engine", "KismetArrayLibrary");
        var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
        var cdoMathLib = EnsureCdo(asset, "/Script/Engine", "KismetMathLibrary");
        var clsGridPanel = EnsureClass(asset, "/Script/UMG", "GridPanel");
        var clsGridSlot = EnsureClass(asset, "/Script/UMG", "GridSlot");

        var fnCreate = EnsureFunction(asset, clsWidgetBpLib, "Create");
        var fnSetObjProp = EnsureFunction(asset, clsSysLib, "SetObjectPropertyByName");
        var fnSetBoolProp = EnsureFunction(asset, clsSysLib, "SetBoolPropertyByName");
        var fnArrLen = EnsureFunction(asset, clsArrLib, "Array_Length");
        var fnArrGet = EnsureFunction(asset, clsArrLib, "Array_Get");
        var fnArrContains = EnsureFunction(asset, clsArrLib, "Array_Contains");
        var fnAddInt = EnsureFunction(asset, clsMathLib, "Add_IntInt");
        var fnLessInt = EnsureFunction(asset, clsMathLib, "Less_IntInt");
        var fnGreaterInt = EnsureFunction(asset, clsMathLib, "Greater_IntInt");
        var fnEqObj = EnsureFunction(asset, clsMathLib, "EqualEqual_ObjectObject");
        var fnAddChildToGrid = EnsureFunction(asset, clsGridPanel, "AddChildToGrid");
        var fnSetHAlign = EnsureFunction(asset, clsGridSlot, "SetHorizontalAlignment");
        var fnSetVAlign = EnsureFunction(asset, clsGridSlot, "SetVerticalAlignment");

        var widgetFlags = objFlags | EPropertyFlags.CPF_InstancedReference;
        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeObjectProp(asset, uberIdx, "T_Upg", clsItemUpgrade, objFlags),
            MakeObjectProp(asset, uberIdx, "T_Widget", clsLoadoutUpgrade, widgetFlags),
            MakeObjectProp(asset, uberIdx, "T_Slot", clsGridSlot, widgetFlags),
            MakeGenericProp(asset, "IntProperty", "T_Len", 4, objFlags),
            MakeGenericProp(asset, "IntProperty", "T_Idx", 4, objFlags),
            MakeBoolProp(asset, "T_Cond"),
            MakeBoolProp(asset, "T_IsEq"),
        };

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));

        asm.Label("tierEntry");
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "GridPanel_0"), "ClearChildren"));
        asm.Emit(Let(Local(asset, uberIdx, "T_Idx"), new EX_IntZero()));
        asm.JumpIfNot("tierNormalLen", Inst(asset, clsIdx, "bAllEquipped"));
        asm.Emit(Let(Local(asset, uberIdx, "T_Len"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen, Inst(asset, clsIdx, "CompactUpgrades"))));
        asm.Jump("tierLoop");

        asm.Label("tierNormalLen");
        asm.Emit(Let(Local(asset, uberIdx, "T_Len"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen, Inst(asset, clsIdx, "UpgradeTier"))));

        asm.Label("tierLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "T_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "T_Idx"), Local(asset, uberIdx, "T_Len"))));
        asm.JumpIfNot("tierDone", Local(asset, uberIdx, "T_Cond"));

        asm.JumpIfNot("tierNormalGet", Inst(asset, clsIdx, "bAllEquipped"));
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            Inst(asset, clsIdx, "CompactUpgrades"), Local(asset, uberIdx, "T_Idx"), Local(asset, uberIdx, "T_Upg")));
        asm.Jump("tierEmitUpg");

        asm.Label("tierNormalGet");
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            Inst(asset, clsIdx, "UpgradeTier"),
            Local(asset, uberIdx, "T_Idx"), Local(asset, uberIdx, "T_Upg")));

        asm.Label("tierEmitUpg");
        asm.Emit(LetObj(Local(asset, uberIdx, "T_Widget"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreate, new EX_Self(), ObjConst(clsLoadoutUpgrade), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetObjProp,
            Local(asset, uberIdx, "T_Widget"), NameConst(asset, "ItemUpgrade"), Local(asset, uberIdx, "T_Upg")));

        asm.Emit(LetBool(Local(asset, uberIdx, "T_IsEq"), new EX_True()));
        asm.JumpIfNot("tierChkEq", Inst(asset, clsIdx, "bAllEquipped"));
        asm.Jump("tierApplyEq");
        asm.Label("tierChkEq");
        asm.Emit(LetBool(Local(asset, uberIdx, "T_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterInt,
                CallOn(asset, ObjConst(cdoArrLib), fnArrLen, Inst(asset, clsIdx, "CompactUpgrades")),
                new EX_IntZero())));
        asm.JumpIfNot("tierChkSingle", Local(asset, uberIdx, "T_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "T_IsEq"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrContains, Inst(asset, clsIdx, "CompactUpgrades"), Local(asset, uberIdx, "T_Upg"))));
        asm.Jump("tierApplyEq");
        asm.Label("tierChkSingle");
        asm.Emit(LetBool(Local(asset, uberIdx, "T_IsEq"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqObj, Local(asset, uberIdx, "T_Upg"), Inst(asset, clsIdx, "Upgrade"))));
        asm.Label("tierApplyEq");
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "T_Widget"), NameConst(asset, "Equipped"), Local(asset, uberIdx, "T_IsEq")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "T_Widget"), NameConst(asset, "bClassicStyle"), Inst(asset, clsIdx, "bClassicStyle")));

        asm.Emit(LetObj(Local(asset, uberIdx, "T_Slot"),
            CallOn(asset, Inst(asset, clsIdx, "GridPanel_0"), fnAddChildToGrid, Local(asset, uberIdx, "T_Widget"), new EX_IntZero(), Local(asset, uberIdx, "T_Idx"))));
        asm.Emit(CallOn(asset, Local(asset, uberIdx, "T_Slot"), fnSetHAlign, ByteConst(2)));
        asm.Emit(CallOn(asset, Local(asset, uberIdx, "T_Slot"), fnSetVAlign, ByteConst(2)));

        asm.Emit(Let(Local(asset, uberIdx, "T_Idx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "T_Idx"), new EX_IntOne())));
        asm.Jump("tierLoop");

        asm.Label("tierDone");
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        uint entryOff = asm.GetLabelOffset("tierEntry");
        ((EX_IntConst)((EX_LocalFinalFunction)constructFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)entryOff;

        SyncFunctionDeps(uberFunc, clsItemUpgrade, structUpgradeTier, clsLoadoutUpgrade,
            cdoWidgetBpLib, fnCreate, cdoSysLib, fnSetObjProp, fnSetBoolProp,
            cdoArrLib, fnArrLen, fnArrGet, fnArrContains, cdoMathLib, fnAddInt, fnLessInt, fnGreaterInt, fnEqObj,
            clsGridPanel, clsGridSlot, fnAddChildToGrid, fnSetHAlign, fnSetVAlign);
        SyncExportDeps(clsExp, clsItemUpgrade);

        foreach (var n in new[] { "BoolProperty", "IntProperty", "ObjectProperty", "ArrayProperty" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "LoadoutUpgradeTier.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath} (tierEntry=@{entryOff})");
    }

    // =========================================================================
    // 4. LoadoutPlayers.uasset (6 display toggles + bCompactMode + bShowBuildCode + PerkStrip)
    // =========================================================================
    public static void BuildLoadoutPlayers(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "LoadoutPlayers.uasset"), EngineVersion.VER_UE4_27);
        var uberFunc = (FunctionExport)asset.Exports[0];
        var initFunc = (FunctionExport)asset.Exports[1];
        var constructFunc = (FunctionExport)asset.Exports[2];
        var clsExp = (ClassExport)asset.Exports[3];
        var uberIdx = FPackageIndex.FromExport(0);
        var clsIdx = FPackageIndex.FromExport(3);

        // Keep vanilla Border_1 (Export 5) warm brown BrushColor & HAlign_Left for Mod Hub classic mode;
        // expose Border_1 as variable so Overlay mode sets transparent + HAlign_Center at runtime!
        EnsureEnum(asset, "/Script/SlateCore", "EHorizontalAlignment");
        var border1 = (NormalExport)asset.Exports[5];
        SetPropertyValue(border1, "bIsVariable", p => { ((BoolPropertyData)p).Value = true; return true; },
            () => new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });
        var borderSlot0 = (NormalExport)asset.Exports[6];
        borderSlot0.Data.RemoveAll(p => p.Name.ToString() == "HorizontalAlignment");
        borderSlot0.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Left"));

        var clsBorder = EnsureClass(asset, "/Script/UMG", "Border");
        var structLinearColor = EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        var fnSetBrushColor = EnsureFunction(asset, clsBorder, "SetBrushColor");
        var fnSetBorderHAlign = EnsureFunction(asset, clsBorder, "SetHorizontalAlignment");
        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;

        var clsSettingsSave = EnsureBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/BI_SettingsSave", "BI_SettingsSave_C");
        var clsStateMgr = EnsureBpClass(asset, "/Game/_Interop/StateManager/StateManager", "StateManager_C");
        var cdoStateMgr = EnsureBpCdo(asset, "/Game/_Interop/StateManager/StateManager", "StateManager_C");
        var fnGetState = EnsureFunction(asset, clsStateMgr, "GetGameInstanceState");
        var fnRegState = EnsureFunction(asset, clsStateMgr, "RegisterGameInstanceState");

        var clsGameplayStatics = EnsureClass(asset, "/Script/Engine", "GameplayStatics");
        var cdoGameplayStatics = EnsureCdo(asset, "/Script/Engine", "GameplayStatics");
        var fnLoadGame = EnsureFunction(asset, clsGameplayStatics, "LoadGameFromSlot");
        var fnCreateSave = EnsureFunction(asset, clsGameplayStatics, "CreateSaveGameObject");

        var clsPerkStrip = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/PerkStrip", "PerkStrip_C");
        var clsLoadoutWeapon = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/LoadoutWeapon", "LoadoutWeapon_C");
        var clsPlayerHeader = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/LoadoutPlayerHeader", "LoadoutPlayerHeader_C");
        var clsFiller = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/Filler", "Filler_C");
        var clsObject = EnsureClass(asset, "/Script/CoreUObject", "Object");

        var clsWidgetBpLib = EnsureClass(asset, "/Script/UMG", "WidgetBlueprintLibrary");
        var cdoWidgetBpLib = EnsureCdo(asset, "/Script/UMG", "WidgetBlueprintLibrary");
        var fnCreate = EnsureFunction(asset, clsWidgetBpLib, "Create");
        var clsSysLib = EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary");
        var cdoSysLib = EnsureCdo(asset, "/Script/Engine", "KismetSystemLibrary");
        var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
        var fnSetStrProp = EnsureFunction(asset, clsSysLib, "SetStringPropertyByName");
        var fnSetObjProp = EnsureFunction(asset, clsSysLib, "SetObjectPropertyByName");
        var fnSetBoolProp = EnsureFunction(asset, clsSysLib, "SetBoolPropertyByName");
        var fnSetStructProp = EnsureFunction(asset, clsSysLib, "SetStructurePropertyByName");
        var clsGridPanel = EnsureClass(asset, "/Script/UMG", "GridPanel");
        var clsGridSlot = EnsureClass(asset, "/Script/UMG", "GridSlot");
        var fnAddChildToGrid = EnsureFunction(asset, clsGridPanel, "AddChildToGrid");
        var fnSetColSpan = EnsureFunction(asset, clsGridSlot, "SetColumnSpan");
        var clsArrLib = EnsureClass(asset, "/Script/Engine", "KismetArrayLibrary");
        var cdoArrLib = EnsureCdo(asset, "/Script/Engine", "KismetArrayLibrary");
        var fnArrLen = EnsureFunction(asset, clsArrLib, "Array_Length");
        var fnArrGet = EnsureFunction(asset, clsArrLib, "Array_Get");
        var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
        var cdoMathLib = EnsureCdo(asset, "/Script/Engine", "KismetMathLibrary");
        var fnAddInt = EnsureFunction(asset, clsMathLib, "Add_IntInt");
        var fnSubInt = EnsureFunction(asset, clsMathLib, "Subtract_IntInt");
        var fnMulInt = EnsureFunction(asset, clsMathLib, "Multiply_IntInt");
        var fnDivInt = EnsureFunction(asset, clsMathLib, "Divide_IntInt");
        var fnModInt = EnsureFunction(asset, clsMathLib, "Percent_IntInt");
        var fnLessInt = EnsureFunction(asset, clsMathLib, "Less_IntInt");
        var fnEqInt = EnsureFunction(asset, clsMathLib, "EqualEqual_IntInt");
        var fnGreaterInt = EnsureFunction(asset, clsMathLib, "Greater_IntInt");

        var structBiBuild = EnsureImport(asset, "/Script/Engine", "UserDefinedStruct", "BI_Build",
            EnsurePackage(asset, "/Game/_AssemblyStorm/BuildInspector/Build/BI_Build"));
        var structBiItem = EnsureImport(asset, "/Script/Engine", "UserDefinedStruct", "BI_Item",
            EnsurePackage(asset, "/Game/_AssemblyStorm/BuildInspector/Build/BI_Item"));

        var objFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var widgetFlags = objFlags | EPropertyFlags.CPF_InstancedReference;
        var intFlags = objFlags;
        var editBoolFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor;

        var clsProps = clsExp.LoadedProperties.ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "Border_1"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "Border_1", clsBorder, instWidgetFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "bForceFullClassic"))
            clsProps.Add(MakeBoolProp(asset, "bForceFullClassic", editBoolFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "bCenterRow"))
            clsProps.Add(MakeBoolProp(asset, "bCenterRow", editBoolFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeObjectProp(asset, uberIdx, "P_BaseObj", clsObject, objFlags),
            MakeObjectProp(asset, uberIdx, "P_Settings", clsSettingsSave, objFlags),
            MakeBoolProp(asset, "P_Compact"),
            MakeBoolProp(asset, "P_ShowWeapons"),
            MakeBoolProp(asset, "P_ShowTools"),
            MakeBoolProp(asset, "P_ShowGrenade"),
            MakeBoolProp(asset, "P_ShowArmor"),
            MakeBoolProp(asset, "P_ShowPickaxe"),
            MakeBoolProp(asset, "P_ShowPerks"),
            MakeBoolProp(asset, "P_ShowCode"),
            MakeBoolProp(asset, "P_IsClassic"),
            MakeBoolProp(asset, "P_Cond"),
            MakeGenericProp(asset, "IntProperty", "P_BuildLen", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "P_BIdx", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "P_ItemLen", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "P_IIdx", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "P_VisIdx", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "P_ColBase", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "P_Row", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "P_Col", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "P_Tmp", 4, intFlags),
            MakeStructProp(asset, "P_Build", structBiBuild, 48),
            MakeStructProp(asset, "P_Item", structBiItem, 32),
            MakeObjectProp(asset, uberIdx, "P_Header", clsPlayerHeader, widgetFlags),
            MakeObjectProp(asset, uberIdx, "P_Filler", clsFiller, widgetFlags),
            MakeObjectProp(asset, uberIdx, "P_Weapon", clsLoadoutWeapon, widgetFlags),
            MakeObjectProp(asset, uberIdx, "P_PerkStrip", clsPerkStrip, widgetFlags),
            MakeObjectProp(asset, uberIdx, "P_GridSlot", clsGridSlot, widgetFlags),
        };
        uberFunc.FunctionFlags |= EFunctionFlags.FUNC_HasDefaults;

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));

        asm.Label("entryInit");
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "Grid"), "ClearChildren"));

        // Defaults in case settings cannot be loaded
        asm.Emit(LetBool(Local(asset, uberIdx, "P_IsClassic"), new EX_True()));
        asm.Emit(LetBool(Local(asset, uberIdx, "P_Compact"), new EX_False()));
        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowWeapons"), new EX_True()));
        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowTools"), new EX_True()));
        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowGrenade"), new EX_True()));
        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowArmor"), new EX_True()));
        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowPickaxe"), new EX_True()));
        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowPerks"), new EX_True()));

        // Mod Hub classic view mode: force full vanilla-style grid + all items visible + keep vanilla Border_1 warm brown!
        asm.JumpIfNot("lpLoadSettings", Inst(asset, clsIdx, "bForceFullClassic"));
        asm.Jump("lpLoopStart");

        asm.Label("lpLoadSettings");
        SettingsBuilder.EmitEnsureSettings(asset, asm, uberIdx, cdoStateMgr, fnGetState, fnRegState,
            cdoGameplayStatics, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, clsSettingsSave,
            "P_BaseObj", "P_Settings", "P_Cond", "lpSet");

        asm.Emit(LetBool(Local(asset, uberIdx, "P_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "P_Settings"))));
        asm.JumpIfNot("lpLoopStart", Local(asset, uberIdx, "P_Cond"));
        // Unified Classic Mode sync: when bOverlayMode == false (Old UI mode), CharacterSelectWidget also uses 100% vanilla Build Inspector UI!
        asm.JumpIfNot("lpLoopStart", Ctx(asset, Local(asset, uberIdx, "P_Settings"), Inst(asset, clsSettingsSave, "bOverlayMode")));

        // Overlay mode (and CharacterSelectWidget card sync when Overlay Mode is enabled):
        // Default Border_1 to HAlign_Left (1) so 5+ player row 2+ aligns left like classic Build Inspector;
        // when bCenterRow == true (solo 1-player overlay), set HAlign_Center (2) so card stays centered above wider hint bar.
        asm.Emit(LetBool(Local(asset, uberIdx, "P_IsClassic"), new EX_False()));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_1"), fnSetBrushColor,
            LinearColorConst(structLinearColor, 0.0f, 0.0f, 0.0f, 0.0f)));
        asm.JumpIfNot("lpAlignLeft", Inst(asset, clsIdx, "bCenterRow"));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_1"), fnSetBorderHAlign, ByteConst(2)));
        asm.Jump("lpAfterAlign");
        asm.Label("lpAlignLeft");
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_1"), fnSetBorderHAlign, ByteConst(1)));
        asm.Label("lpAfterAlign");
        asm.Emit(LetBool(Local(asset, uberIdx, "P_Compact"), Ctx(asset, Local(asset, uberIdx, "P_Settings"), Inst(asset, clsSettingsSave, "bCompactMode"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowWeapons"), Ctx(asset, Local(asset, uberIdx, "P_Settings"), Inst(asset, clsSettingsSave, "bShowWeapons"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowTools"), Ctx(asset, Local(asset, uberIdx, "P_Settings"), Inst(asset, clsSettingsSave, "bShowTools"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowGrenade"), Ctx(asset, Local(asset, uberIdx, "P_Settings"), Inst(asset, clsSettingsSave, "bShowGrenade"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowArmor"), Ctx(asset, Local(asset, uberIdx, "P_Settings"), Inst(asset, clsSettingsSave, "bShowArmor"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowPickaxe"), Ctx(asset, Local(asset, uberIdx, "P_Settings"), Inst(asset, clsSettingsSave, "bShowPickaxe"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowPerks"), Ctx(asset, Local(asset, uberIdx, "P_Settings"), Inst(asset, clsSettingsSave, "bShowPerks"))));

        asm.Label("lpLoopStart");
        asm.Emit(Let(Local(asset, uberIdx, "P_BuildLen"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen, Inst(asset, clsIdx, "Builds"))));
        asm.Emit(Let(Local(asset, uberIdx, "P_BIdx"), new EX_IntZero()));

        asm.Label("lpBuildLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "P_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "P_BIdx"), Local(asset, uberIdx, "P_BuildLen"))));
        asm.JumpIfNot("lpDone", Local(asset, uberIdx, "P_Cond"));

        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            Inst(asset, clsIdx, "Builds"), Local(asset, uberIdx, "P_BIdx"), Local(asset, uberIdx, "P_Build")));
        asm.Emit(Let(Local(asset, uberIdx, "P_ColBase"),
            CallOn(asset, ObjConst(cdoMathLib), fnMulInt, Local(asset, uberIdx, "P_BIdx"), IntConst(3))));

        // Column separator filler for player index > 0
        asm.Emit(LetBool(Local(asset, uberIdx, "P_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterInt, Local(asset, uberIdx, "P_BIdx"), new EX_IntZero())));
        asm.JumpIfNot("lpAddHeader", Local(asset, uberIdx, "P_Cond"));
        asm.Emit(LetObj(Local(asset, uberIdx, "P_Filler"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreate, new EX_Self(), ObjConst(clsFiller), new EX_NoObject())));
        asm.Emit(Let(Local(asset, uberIdx, "P_Tmp"),
            CallOn(asset, ObjConst(cdoMathLib), fnSubInt, Local(asset, uberIdx, "P_ColBase"), new EX_IntOne())));
        asm.Emit(LetObj(Local(asset, uberIdx, "P_GridSlot"),
            CallOn(asset, Inst(asset, clsIdx, "Grid"), fnAddChildToGrid, Local(asset, uberIdx, "P_Filler"), new EX_IntZero(), Local(asset, uberIdx, "P_Tmp"))));

        // Player header (Row 0, ColSpan 2)
        asm.Label("lpAddHeader");
        asm.Emit(LetObj(Local(asset, uberIdx, "P_Header"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreate, new EX_Self(), ObjConst(clsPlayerHeader), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetObjProp,
            Local(asset, uberIdx, "P_Header"), NameConst(asset, "CharacterID"),
            StructMember(asset, structBiBuild, "Character_2_FAF67D9942B348FF8EB3FF98C2994FE8", Local(asset, uberIdx, "P_Build"))));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
            Local(asset, uberIdx, "P_Header"), NameConst(asset, "Name"),
            StructMember(asset, structBiBuild, "Name_9_3EC4DF35C3F3455F8038B36923A8C3FD", Local(asset, uberIdx, "P_Build"))));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "P_Header"), NameConst(asset, "ShowName"), Inst(asset, clsIdx, "ShowNames")));
        asm.Emit(LetObj(Local(asset, uberIdx, "P_GridSlot"),
            CallOn(asset, Inst(asset, clsIdx, "Grid"), fnAddChildToGrid, Local(asset, uberIdx, "P_Header"), new EX_IntZero(), Local(asset, uberIdx, "P_ColBase"))));
        asm.Emit(CallOn(asset, Local(asset, uberIdx, "P_GridSlot"), fnSetColSpan, IntConst(2)));

        // Items loop (0..7) with 6-toggle filtering and compact P_VisIdx packing
        asm.Emit(Let(Local(asset, uberIdx, "P_ItemLen"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen,
                StructMember(asset, structBiBuild, "Items_6_10C8CF32292B41F0BBB912345163524B", Local(asset, uberIdx, "P_Build")))));
        asm.Emit(Let(Local(asset, uberIdx, "P_IIdx"), new EX_IntZero()));
        asm.Emit(Let(Local(asset, uberIdx, "P_VisIdx"), new EX_IntZero()));

        asm.Label("lpItemLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "P_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "P_IIdx"), Local(asset, uberIdx, "P_ItemLen"))));
        asm.JumpIfNot("lpAddPerks", Local(asset, uberIdx, "P_Cond"));

        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowCode"), new EX_False()));
        // Slot 0 or 1 -> Primary/Secondary Weapons
        asm.Emit(LetBool(Local(asset, uberIdx, "P_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "P_IIdx"), IntConst(2))));
        asm.JumpIfNot("lpChkSlot235", Local(asset, uberIdx, "P_Cond"));
        asm.JumpIfNot("lpItemNext", Local(asset, uberIdx, "P_ShowWeapons"));
        // Show BuildCodeLabel in Overlay mode only; Mod Hub & CharacterSelect classic mode omit it to match vanilla height & visuals!
        asm.JumpIfNot("lpSetShowCode", Local(asset, uberIdx, "P_IsClassic"));
        asm.Jump("lpEmitItem");
        asm.Label("lpSetShowCode");
        asm.Emit(LetBool(Local(asset, uberIdx, "P_ShowCode"), new EX_True()));
        asm.Jump("lpEmitItem");

        // Slot 2, 3, 5 -> Tools (Traversal / Class / Flare)
        asm.Label("lpChkSlot235");
        asm.Emit(LetBool(Local(asset, uberIdx, "P_Cond"), CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "P_IIdx"), IntConst(2))));
        asm.JumpIfNot("lpChk3", Local(asset, uberIdx, "P_Cond"));
        asm.JumpIfNot("lpItemNext", Local(asset, uberIdx, "P_ShowTools"));
        asm.Jump("lpEmitItem");
        asm.Label("lpChk3");
        asm.Emit(LetBool(Local(asset, uberIdx, "P_Cond"), CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "P_IIdx"), IntConst(3))));
        asm.JumpIfNot("lpChk5", Local(asset, uberIdx, "P_Cond"));
        asm.JumpIfNot("lpItemNext", Local(asset, uberIdx, "P_ShowTools"));
        asm.Jump("lpEmitItem");
        asm.Label("lpChk5");
        asm.Emit(LetBool(Local(asset, uberIdx, "P_Cond"), CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "P_IIdx"), IntConst(5))));
        asm.JumpIfNot("lpChk4", Local(asset, uberIdx, "P_Cond"));
        asm.JumpIfNot("lpItemNext", Local(asset, uberIdx, "P_ShowTools"));
        asm.Jump("lpEmitItem");

        // Slot 4 -> Grenade
        asm.Label("lpChk4");
        asm.Emit(LetBool(Local(asset, uberIdx, "P_Cond"), CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "P_IIdx"), IntConst(4))));
        asm.JumpIfNot("lpChk6", Local(asset, uberIdx, "P_Cond"));
        asm.JumpIfNot("lpItemNext", Local(asset, uberIdx, "P_ShowGrenade"));
        asm.Jump("lpEmitItem");

        // Slot 6 -> Pickaxe
        asm.Label("lpChk6");
        asm.Emit(LetBool(Local(asset, uberIdx, "P_Cond"), CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "P_IIdx"), IntConst(6))));
        asm.JumpIfNot("lpChk7", Local(asset, uberIdx, "P_Cond"));
        asm.JumpIfNot("lpItemNext", Local(asset, uberIdx, "P_ShowPickaxe"));
        asm.Jump("lpEmitItem");

        // Slot 7 -> Armor
        asm.Label("lpChk7");
        asm.Emit(LetBool(Local(asset, uberIdx, "P_Cond"), CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "P_IIdx"), IntConst(7))));
        asm.JumpIfNot("lpEmitItem", Local(asset, uberIdx, "P_Cond"));
        asm.JumpIfNot("lpItemNext", Local(asset, uberIdx, "P_ShowArmor"));

        asm.Label("lpEmitItem");
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            StructMember(asset, structBiBuild, "Items_6_10C8CF32292B41F0BBB912345163524B", Local(asset, uberIdx, "P_Build")),
            Local(asset, uberIdx, "P_IIdx"), Local(asset, uberIdx, "P_Item")));
        asm.Emit(LetObj(Local(asset, uberIdx, "P_Weapon"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreate, new EX_Self(), ObjConst(clsLoadoutWeapon), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStructProp,
            Local(asset, uberIdx, "P_Weapon"), NameConst(asset, "Item"), Local(asset, uberIdx, "P_Item")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "P_Weapon"), NameConst(asset, "bCompactMode"), Local(asset, uberIdx, "P_Compact")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "P_Weapon"), NameConst(asset, "bShowBuildCode"), Local(asset, uberIdx, "P_ShowCode")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "P_Weapon"), NameConst(asset, "bClassicStyle"), Local(asset, uberIdx, "P_IsClassic")));

        asm.Emit(Let(Local(asset, uberIdx, "P_Row"),
            CallOn(asset, ObjConst(cdoMathLib), fnDivInt, Local(asset, uberIdx, "P_VisIdx"), IntConst(2))));
        asm.Emit(Let(Local(asset, uberIdx, "P_Row"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "P_Row"), new EX_IntOne())));
        asm.Emit(Let(Local(asset, uberIdx, "P_Col"),
            CallOn(asset, ObjConst(cdoMathLib), fnModInt, Local(asset, uberIdx, "P_VisIdx"), IntConst(2))));
        asm.Emit(Let(Local(asset, uberIdx, "P_Col"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "P_ColBase"), Local(asset, uberIdx, "P_Col"))));
        asm.Emit(LetObj(Local(asset, uberIdx, "P_GridSlot"),
            CallOn(asset, Inst(asset, clsIdx, "Grid"), fnAddChildToGrid, Local(asset, uberIdx, "P_Weapon"), Local(asset, uberIdx, "P_Row"), Local(asset, uberIdx, "P_Col"))));
        asm.Emit(Let(Local(asset, uberIdx, "P_VisIdx"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "P_VisIdx"), new EX_IntOne())));

        asm.Label("lpItemNext");
        asm.Emit(Let(Local(asset, uberIdx, "P_IIdx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "P_IIdx"), new EX_IntOne())));
        asm.Jump("lpItemLoop");

        // Perks row (bottom of player column, ColSpan 2)
        asm.Label("lpAddPerks");
        asm.JumpIfNot("lpBuildNext", Local(asset, uberIdx, "P_ShowPerks"));
        asm.Emit(LetObj(Local(asset, uberIdx, "P_PerkStrip"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreate, new EX_Self(), ObjConst(clsPerkStrip), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
            Local(asset, uberIdx, "P_PerkStrip"), NameConst(asset, "PlayerName"),
            StructMember(asset, structBiBuild, "Name_9_3EC4DF35C3F3455F8038B36923A8C3FD", Local(asset, uberIdx, "P_Build"))));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetObjProp,
            Local(asset, uberIdx, "P_PerkStrip"), NameConst(asset, "CharacterID"),
            StructMember(asset, structBiBuild, "Character_2_FAF67D9942B348FF8EB3FF98C2994FE8", Local(asset, uberIdx, "P_Build"))));

        asm.Emit(Let(Local(asset, uberIdx, "P_Tmp"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "P_VisIdx"), new EX_IntOne())));
        asm.Emit(Let(Local(asset, uberIdx, "P_Row"),
            CallOn(asset, ObjConst(cdoMathLib), fnDivInt, Local(asset, uberIdx, "P_Tmp"), IntConst(2))));
        asm.Emit(Let(Local(asset, uberIdx, "P_Row"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "P_Row"), new EX_IntOne())));
        asm.Emit(LetObj(Local(asset, uberIdx, "P_GridSlot"),
            CallOn(asset, Inst(asset, clsIdx, "Grid"), fnAddChildToGrid, Local(asset, uberIdx, "P_PerkStrip"), Local(asset, uberIdx, "P_Row"), Local(asset, uberIdx, "P_ColBase"))));
        asm.Emit(CallOn(asset, Local(asset, uberIdx, "P_GridSlot"), fnSetColSpan, IntConst(2)));

        asm.Label("lpBuildNext");
        asm.Emit(Let(Local(asset, uberIdx, "P_BIdx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "P_BIdx"), new EX_IntOne())));
        asm.Jump("lpBuildLoop");

        asm.Label("lpDone");
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        uint initOff = asm.GetLabelOffset("entryInit");

        // Point both Init and Construct to entryInit
        ((EX_IntConst)((EX_LocalFinalFunction)initFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)initOff;
        ((EX_IntConst)((EX_LocalFinalFunction)constructFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)initOff;

        if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == structBiBuild.Index))
            uberFunc.SerializationBeforeSerializationDependencies.Add(structBiBuild);
        if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == structBiItem.Index))
            uberFunc.SerializationBeforeSerializationDependencies.Add(structBiItem);
        if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == structLinearColor.Index))
            uberFunc.SerializationBeforeSerializationDependencies.Add(structLinearColor);
        SyncFunctionDeps(uberFunc, clsBorder, structLinearColor, fnSetBrushColor, fnSetBorderHAlign,
            clsSettingsSave, clsStateMgr, cdoStateMgr, fnGetState, fnRegState,
            clsGameplayStatics, cdoGameplayStatics, fnLoadGame, fnCreateSave,
            clsPerkStrip, clsLoadoutWeapon, clsPlayerHeader, clsFiller, clsObject,
            cdoWidgetBpLib, fnCreate, cdoSysLib, fnIsValid, fnSetStrProp, fnSetObjProp, fnSetBoolProp, fnSetStructProp,
            clsGridPanel, clsGridSlot, fnAddChildToGrid, fnSetColSpan,
            cdoArrLib, fnArrLen, fnArrGet, cdoMathLib, fnAddInt, fnSubInt, fnMulInt, fnDivInt, fnModInt, fnLessInt, fnEqInt, fnGreaterInt,
            structBiBuild, structBiItem);
        SyncExportDeps(clsExp, clsBorder);

        foreach (var n in new[] { "BoolProperty", "IntProperty", "ObjectProperty", "StructProperty", "LinearColor", "ByteProperty", "EHorizontalAlignment", "HAlign_Left" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "LoadoutPlayers.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath} (initOff=@{initOff})");
    }

    // =========================================================================
    // 5. CharacterSelectWidget.uasset (MLSI compatibility: lift BuildLocal & BuildTeam
    //    vertical anchor 0.50 -> 0.41 and refine scale 0.75 -> 0.70 so bottom PerkStrip
    //    never overlaps More Loadout Slots and Icons top row buttons; ZERO bytecode changes!)
    // =========================================================================
    public static void BuildCharacterSelectWidget(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "CharacterSelectWidget.uasset"), EngineVersion.VER_UE4_27);

        void PatchAnchorY(int exportIdx, float newY)
        {
            var exp = (NormalExport)asset.Exports[exportIdx];
            var layoutData = exp.Data.OfType<StructPropertyData>().First(p => p.Name.ToString() == "LayoutData");
            var anchors = layoutData.Value.OfType<StructPropertyData>().First(p => p.Name.ToString() == "Anchors");
            foreach (var endName in new[] { "Minimum", "Maximum" })
            {
                var endStruct = anchors.Value.OfType<StructPropertyData>().First(p => p.Name.ToString() == endName);
                var vec = endStruct.Value.OfType<Vector2DPropertyData>().First();
                vec.Value = new FVector2D(vec.Value.X, newY);
            }
        }

        void PatchRenderScale(int exportIdx, float newScale)
        {
            var exp = (NormalExport)asset.Exports[exportIdx];
            var rt = exp.Data.OfType<StructPropertyData>().First(p => p.Name.ToString() == "RenderTransform");
            var scaleStruct = rt.Value.OfType<StructPropertyData>().First(p => p.Name.ToString() == "Scale");
            var vec = scaleStruct.Value.OfType<Vector2DPropertyData>().First();
            vec.Value = new FVector2D(newScale, newScale);
        }

        // Export 20 = CanvasPanelSlot_17 (BuildTeam SizeBox): restore Y=0.50 so top-left class portrait & name are never overlapped
        PatchAnchorY(20, 0.50f);
        // Export 22 = CanvasPanelSlot_25 (BuildLocal): mild Y=0.46 lift keeps clear of both top HUD and bottom MLSI loadout row
        PatchAnchorY(22, 0.46f);
        // Export 26 = BuildLocal, Export 30 = SizeBox_0 (BuildTeam)
        PatchRenderScale(26, 0.70f);
        PatchRenderScale(30, 0.72f);

        // Zero-offset patch in ExecuteUbergraph_CharacterSelectWidget (Export 0):
        // Redirect @4966 (EX_JumpIfNot -> 2922 inside Tick, after @4788 open-guard) to a ZERO-FLICKER signature-diff hook:
        // Every 1.5s, hashes all players' SaveGameStateComponent.ItemUpgradeSelections (WeaponID + EquippedOverclock + EquippedUpgrades.Length).
        // First pass records baseline without rebuilding; subsequent passes ONLY trigger vanilla @4980 rebuild when data ACTUALLY changed
        // (and never while BuildTeam/BuildLocal is hovered), guaranteeing 0 flicker when loadouts are unchanged!
        var uberFunc = (FunctionExport)asset.Exports[0];
        var clsExp = (ClassExport)asset.Exports[15];
        var uberIdx = FPackageIndex.FromExport(0);
        var clsIdx = FPackageIndex.FromExport(15);

        var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
        var cdoMathLib = EnsureCdo(asset, "/Script/Engine", "KismetMathLibrary");
        var clsSysLib = EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary");
        var cdoSysLib = EnsureCdo(asset, "/Script/Engine", "KismetSystemLibrary");
        var clsArrLib = EnsureClass(asset, "/Script/Engine", "KismetArrayLibrary");
        var cdoArrLib = EnsureCdo(asset, "/Script/Engine", "KismetArrayLibrary");
        var clsStrLib = EnsureClass(asset, "/Script/Engine", "KismetStringLibrary");
        var cdoStrLib = EnsureCdo(asset, "/Script/Engine", "KismetStringLibrary");
        var clsGuidLib = EnsureClass(asset, "/Script/Engine", "KismetGuidLibrary");
        var cdoGuidLib = EnsureCdo(asset, "/Script/Engine", "KismetGuidLibrary");
        var clsGameFuncLib = EnsureClass(asset, "/Script/FSD", "GameFunctionLibrary");
        var cdoGameFuncLib = EnsureCdo(asset, "/Script/FSD", "GameFunctionLibrary");
        var clsFsdGameState = EnsureClass(asset, "/Script/FSD", "FSDGameState");
        var clsFsdPS = EnsureClass(asset, "/Script/FSD", "FSDPlayerState");
        var clsSGSC = EnsureClass(asset, "/Script/FSD", "SaveGameStateComponent");
        var structItemUpgSel = EnsureScriptStruct(asset, "/Script/FSD", "ItemUpgradeSelection");
        var clsWidget = EnsureClass(asset, "/Script/UMG", "Widget");

        var fnAddF = EnsureFunction(asset, clsMathLib, "Add_FloatFloat");
        var fnGreaterEqF = EnsureFunction(asset, clsMathLib, "GreaterEqual_FloatFloat");
        var fnAddInt = EnsureFunction(asset, clsMathLib, "Add_IntInt");
        var fnLessInt = EnsureFunction(asset, clsMathLib, "Less_IntInt");
        var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
        var fnArrLen = EnsureFunction(asset, clsArrLib, "Array_Length");
        var fnArrGet = EnsureFunction(asset, clsArrLib, "Array_Get");
        var fnConcatStr = EnsureFunction(asset, clsStrLib, "Concat_StrStr");
        var fnBuildStrInt = EnsureFunction(asset, clsStrLib, "BuildString_Int");
        var fnEqStr = EnsureFunction(asset, clsStrLib, "EqualEqual_StrStr");
        var fnGuidToStr = EnsureFunction(asset, clsGuidLib, "Conv_GuidToString");
        var fnGetGameState = EnsureFunction(asset, clsGameFuncLib, "GetFSDGameState");
        var fnGetNetPlayers = EnsureFunction(asset, clsFsdGameState, "GetNetworkSortedPlayerArray");
        var fnIsHovered = EnsureFunction(asset, clsWidget, "IsHovered");

        var podFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var strFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var clsProps = clsExp.LoadedProperties.ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "BI_SyncTimer"))
            clsProps.Add(MakeGenericProp(asset, "FloatProperty", "BI_SyncTimer", 4, podFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "BI_LastSig"))
            clsProps.Add(MakeGenericProp(asset, "StrProperty", "BI_LastSig", 16, strFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        AddLocalProps(uberFunc,
            MakeBoolProp(asset, "CS_Cond"),
            MakeGenericProp(asset, "IntProperty", "CS_PLen", 4, podFlags),
            MakeGenericProp(asset, "IntProperty", "CS_PIdx", 4, podFlags),
            MakeGenericProp(asset, "IntProperty", "CS_SLen", 4, podFlags),
            MakeGenericProp(asset, "IntProperty", "CS_SIdx", 4, podFlags),
            MakeGenericProp(asset, "IntProperty", "CS_ULen", 4, podFlags),
            MakeGenericProp(asset, "StrProperty", "CS_Sig", 16, strFlags),
            MakeObjectProp(asset, uberIdx, "CS_GS", clsFsdGameState, podFlags),
            MakeArrayProp(asset, "CS_Players", MakeObjectProp(asset, uberIdx, "CS_Players", clsFsdPS, podFlags)),
            MakeObjectProp(asset, uberIdx, "CS_PS", clsFsdPS, podFlags),
            MakeObjectProp(asset, uberIdx, "CS_SGSC", clsSGSC, podFlags | EPropertyFlags.CPF_InstancedReference),
            MakeStructProp(asset, "CS_Sel", structItemUpgSel, 48));

        var code = uberFunc.ScriptBytecode.ToList();
        int idx4966 = -1, endIdx = -1;
        uint off = 0, trampOff = 0;
        for (int i = 0; i < code.Count; i++)
        {
            if (off == 4966) idx4966 = i;
            if (code[i] is EX_EndOfScript)
            {
                endIdx = i;
                trampOff = off;
                break;
            }
            off += code[i].GetSize(asset);
        }
        if (idx4966 < 0 || endIdx < 0 || code[idx4966] is not EX_JumpIfNot jif4966 || jif4966.CodeOffset != 2922)
            throw new Exception($"Unexpected CharacterSelectWidget Tick layout (idx4966={idx4966}, endIdx={endIdx})");

        var asm = new KismetAssembler(asset);
        asm.Label("csTimerHook");
        // Throttle signature scan to every 1.5s
        asm.Emit(Let(Inst(asset, clsIdx, "BI_SyncTimer"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF,
                Inst(asset, clsIdx, "BI_SyncTimer"),
                Local(asset, uberIdx, "K2Node_Event_InDeltaTime"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "CS_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterEqF,
                Inst(asset, clsIdx, "BI_SyncTimer"), FloatConst(1.5f))));
        asm.JumpIfNot("csSkipRefresh", Local(asset, uberIdx, "CS_Cond"));
        asm.Emit(Let(Inst(asset, clsIdx, "BI_SyncTimer"), FloatConst(0.0f)));

        // Compute live loadout fingerprint across all players in GameState
        asm.Emit(Let(Local(asset, uberIdx, "CS_Sig"), StrConst("")));
        asm.Emit(LetObj(Local(asset, uberIdx, "CS_GS"),
            CallOn(asset, ObjConst(cdoGameFuncLib), fnGetGameState, new EX_Self())));
        asm.Emit(LetBool(Local(asset, uberIdx, "CS_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "CS_GS"))));
        asm.JumpIfNot("csSkipRefresh", Local(asset, uberIdx, "CS_Cond"));

        asm.Emit(Let(Local(asset, uberIdx, "CS_Players"),
            CallOn(asset, Local(asset, uberIdx, "CS_GS"), fnGetNetPlayers)));
        asm.Emit(Let(Local(asset, uberIdx, "CS_PLen"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen, Local(asset, uberIdx, "CS_Players"))));
        asm.Emit(Let(Local(asset, uberIdx, "CS_PIdx"), new EX_IntZero()));

        asm.Label("csPLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "CS_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "CS_PIdx"), Local(asset, uberIdx, "CS_PLen"))));
        asm.JumpIfNot("csCompareSig", Local(asset, uberIdx, "CS_Cond"));

        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            Local(asset, uberIdx, "CS_Players"), Local(asset, uberIdx, "CS_PIdx"), Local(asset, uberIdx, "CS_PS")));
        asm.Emit(LetBool(Local(asset, uberIdx, "CS_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "CS_PS"))));
        asm.JumpIfNot("csPNext", Local(asset, uberIdx, "CS_Cond"));

        asm.Emit(LetObj(Local(asset, uberIdx, "CS_SGSC"),
            Ctx(asset, Local(asset, uberIdx, "CS_PS"), Inst(asset, clsFsdPS, "SaveGameStateComponent"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "CS_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "CS_SGSC"))));
        asm.JumpIfNot("csPNext", Local(asset, uberIdx, "CS_Cond"));

        asm.Emit(Let(Local(asset, uberIdx, "CS_SLen"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen,
                Ctx(asset, Local(asset, uberIdx, "CS_SGSC"), Inst(asset, clsSGSC, "ItemUpgradeSelections")))));
        asm.Emit(Let(Local(asset, uberIdx, "CS_SIdx"), new EX_IntZero()));

        asm.Label("csSLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "CS_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "CS_SIdx"), Local(asset, uberIdx, "CS_SLen"))));
        asm.JumpIfNot("csPNext", Local(asset, uberIdx, "CS_Cond"));

        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            Ctx(asset, Local(asset, uberIdx, "CS_SGSC"), Inst(asset, clsSGSC, "ItemUpgradeSelections")),
            Local(asset, uberIdx, "CS_SIdx"), Local(asset, uberIdx, "CS_Sel")));
        asm.Emit(Let(Local(asset, uberIdx, "CS_ULen"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen,
                StructMember(asset, structItemUpgSel, "EquippedUpgrades", Local(asset, uberIdx, "CS_Sel")))));
        asm.Emit(Let(Local(asset, uberIdx, "CS_Sig"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "CS_Sig"),
                CallOn(asset, ObjConst(cdoGuidLib), fnGuidToStr,
                    StructMember(asset, structItemUpgSel, "WeaponID", Local(asset, uberIdx, "CS_Sel"))))));
        asm.Emit(Let(Local(asset, uberIdx, "CS_Sig"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "CS_Sig"),
                CallOn(asset, ObjConst(cdoGuidLib), fnGuidToStr,
                    StructMember(asset, structItemUpgSel, "EquippedOverclock", Local(asset, uberIdx, "CS_Sel"))))));
        asm.Emit(Let(Local(asset, uberIdx, "CS_Sig"),
            CallOn(asset, ObjConst(cdoStrLib), fnBuildStrInt,
                Local(asset, uberIdx, "CS_Sig"), StrConst(":"), Local(asset, uberIdx, "CS_ULen"), StrConst("|"))));

        asm.Emit(Let(Local(asset, uberIdx, "CS_SIdx"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "CS_SIdx"), new EX_IntOne())));
        asm.Jump("csSLoop");

        asm.Label("csPNext");
        asm.Emit(Let(Local(asset, uberIdx, "CS_PIdx"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "CS_PIdx"), new EX_IntOne())));
        asm.Jump("csPLoop");

        // Compare signature against BI_LastSig
        asm.Label("csCompareSig");
        // First capture (BI_LastSig == ""): record baseline without rebuilding (zero initial flicker!)
        asm.Emit(LetBool(Local(asset, uberIdx, "CS_Cond"),
            CallOn(asset, ObjConst(cdoStrLib), fnEqStr, Inst(asset, clsIdx, "BI_LastSig"), StrConst(""))));
        asm.JumpIfNot("csDiffCheck", Local(asset, uberIdx, "CS_Cond"));
        asm.Emit(Let(Inst(asset, clsIdx, "BI_LastSig"), Local(asset, uberIdx, "CS_Sig")));
        asm.Jump("csSkipRefresh");

        asm.Label("csDiffCheck");
        // Identical data -> DO NOTHING (0 flicker!)
        asm.Emit(LetBool(Local(asset, uberIdx, "CS_Cond"),
            CallOn(asset, ObjConst(cdoStrLib), fnEqStr, Inst(asset, clsIdx, "BI_LastSig"), Local(asset, uberIdx, "CS_Sig"))));
        asm.JumpIfNot("csChkHover", Local(asset, uberIdx, "CS_Cond"));
        asm.Jump("csSkipRefresh");

        // Data actually changed! Wait if mouse is hovering BuildTeam/BuildLocal so tooltips never flicker
        asm.Label("csChkHover");
        asm.Emit(LetBool(Local(asset, uberIdx, "CS_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "BuildTeam"))));
        asm.JumpIfNot("csChkLocalHover", Local(asset, uberIdx, "CS_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "CS_Cond"),
            CallOn(asset, Inst(asset, clsIdx, "BuildTeam"), fnIsHovered)));
        asm.JumpIfNot("csChkLocalHover", Local(asset, uberIdx, "CS_Cond"));
        asm.Jump("csSkipRefresh");

        asm.Label("csChkLocalHover");
        asm.Emit(LetBool(Local(asset, uberIdx, "CS_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "BuildLocal"))));
        asm.JumpIfNot("csDoRefresh", Local(asset, uberIdx, "CS_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "CS_Cond"),
            CallOn(asset, Inst(asset, clsIdx, "BuildLocal"), fnIsHovered)));
        asm.JumpIfNot("csDoRefresh", Local(asset, uberIdx, "CS_Cond"));
        asm.Jump("csSkipRefresh");

        // Commit new signature and trigger vanilla @4980 rebuild chain
        asm.Label("csDoRefresh");
        asm.Emit(Let(Inst(asset, clsIdx, "BI_LastSig"), Local(asset, uberIdx, "CS_Sig")));
        asm.Emit(new EX_Jump { CodeOffset = 4980 });

        asm.Label("csSkipRefresh");
        asm.Emit(new EX_Jump { CodeOffset = 2922 });
        asm.Emit(new EX_EndOfScript());

        var appended = asm.Build(trampOff);
        uint hookOff = asm.GetLabelOffset("csTimerHook");
        jif4966.CodeOffset = hookOff;
        code.RemoveAt(endIdx);
        code.InsertRange(endIdx, appended);
        uberFunc.ScriptBytecode = code.ToArray();

        if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == structItemUpgSel.Index))
            uberFunc.SerializationBeforeSerializationDependencies.Add(structItemUpgSel);
        SyncFunctionDeps(uberFunc, cdoMathLib, fnAddF, fnGreaterEqF, fnAddInt, fnLessInt,
            cdoSysLib, fnIsValid, cdoArrLib, fnArrLen, fnArrGet,
            cdoStrLib, fnConcatStr, fnBuildStrInt, fnEqStr, cdoGuidLib, fnGuidToStr,
            cdoGameFuncLib, fnGetGameState, clsFsdGameState, fnGetNetPlayers, clsFsdPS, clsSGSC, structItemUpgSel,
            clsWidget, fnIsHovered);
        foreach (var n in new[] { "FloatProperty", "BoolProperty", "IntProperty", "StrProperty", "ObjectProperty", "ArrayProperty", "StructProperty", "SaveGameStateComponent", "ItemUpgradeSelections", "WeaponID", "EquippedOverclock", "EquippedUpgrades" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "CharacterSelectWidget.uasset");
        asset.Write(outPath);
        var reloadCheck = new UAsset(outPath, EngineVersion.VER_UE4_27);
        Console.WriteLine($"Wrote {outPath} (MLSI+HUD compat + zero-flicker sig-diff hook=@{hookOff}, reload exports={reloadCheck.Exports.Count})");
    }
}
