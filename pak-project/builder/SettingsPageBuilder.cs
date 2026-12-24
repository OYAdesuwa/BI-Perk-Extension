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
using static BiBuilder.SettingsBuilder;

namespace BiBuilder;

public static class SettingsPageBuilder
{
    public static void BuildSettingsPage(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "LoadoutPage.uasset"), EngineVersion.VER_UE4_27);
        var uberFunc = (FunctionExport)asset.Exports[0];
        var onInitFunc = (FunctionExport)asset.Exports[1];
        var hubOpenedFunc = (FunctionExport)asset.Exports[2];
        var hubClosedFunc = (FunctionExport)asset.Exports[3];
        var clsExp = (ClassExport)asset.Exports[6];
        var uberIdx = FPackageIndex.FromExport(0);
        var clsIdx = FPackageIndex.FromExport(6);

        var clsSettingsSave = EnsureBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/BI_SettingsSave", "BI_SettingsSave_C");
        var clsStateMgr = EnsureBpClass(asset, "/Game/_Interop/StateManager/StateManager", "StateManager_C");
        var cdoStateMgr = EnsureBpCdo(asset, "/Game/_Interop/StateManager/StateManager", "StateManager_C");
        var fnGetState = EnsureFunction(asset, clsStateMgr, "GetGameInstanceState");
        var fnRegState = EnsureFunction(asset, clsStateMgr, "RegisterGameInstanceState");

        var clsHeaderRow = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/SettingsHeaderRow", "SettingsHeaderRow_C");
        var clsKeyRow = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/SettingsKeyRow", "SettingsKeyRow_C");
        var clsPresetRow = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/SettingsPresetRow", "SettingsPresetRow_C");
        var clsSwatchBtn = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/SettingsSwatchBtn", "SettingsSwatchBtn_C");
        var clsColorRow = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/SettingsColorRow", "SettingsColorRow_C");
        var clsSliderRow = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/SettingsSliderRow", "SettingsSliderRow_C");
        var clsModeRow = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/SettingsModeRow", "SettingsModeRow_C");
        var clsCheckRow = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/SettingsCheckRow", "SettingsCheckRow_C");
        var clsRowBtn = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/SettingsRowButton", "SettingsRowButton_C");
        var fnApplyLabel = EnsureFunction(asset, clsRowBtn, "ApplyLabel");
        var fnSwatchStyle = EnsureFunction(asset, clsSwatchBtn, "ApplyStyle");

        var clsLoadoutData = EnsureBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/LoadoutData", "LoadoutData_C");
        var fnLdInit = EnsureFunction(asset, clsLoadoutData, "Init");
        var fnBuildFromPS = EnsureFunction(asset, clsLoadoutData, "BuildFromPlayerState");
        var clsLoadoutPlayers = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/LoadoutPlayers", "LoadoutPlayers_C");
        var structBiBuild = EnsureImport(asset, "/Script/Engine", "UserDefinedStruct", "BI_Build",
            EnsurePackage(asset, "/Game/_AssemblyStorm/BuildInspector/Build/BI_Build"));
        var clsFsdGameState = EnsureClass(asset, "/Script/FSD", "FSDGameState");
        var clsFsdPlayerState = EnsureClass(asset, "/Script/FSD", "FSDPlayerState");
        var clsPlayerChar = EnsureClass(asset, "/Script/FSD", "PlayerCharacter");
        var clsGameFuncLib = EnsureClass(asset, "/Script/FSD", "GameFunctionLibrary");
        var cdoGameFuncLib = EnsureCdo(asset, "/Script/FSD", "GameFunctionLibrary");
        var clsArrLib = EnsureClass(asset, "/Script/Engine", "KismetArrayLibrary");
        var cdoArrLib = EnsureCdo(asset, "/Script/Engine", "KismetArrayLibrary");

        var clsObject = EnsureClass(asset, "/Script/CoreUObject", "Object");
        var clsGameplayStatics = EnsureClass(asset, "/Script/Engine", "GameplayStatics");
        var cdoGameplayStatics = EnsureCdo(asset, "/Script/Engine", "GameplayStatics");
        var clsSysLib = EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary");
        var cdoSysLib = EnsureCdo(asset, "/Script/Engine", "KismetSystemLibrary");
        var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
        var cdoMathLib = EnsureCdo(asset, "/Script/Engine", "KismetMathLibrary");
        var clsStrLib = EnsureClass(asset, "/Script/Engine", "KismetStringLibrary");
        var cdoStrLib = EnsureCdo(asset, "/Script/Engine", "KismetStringLibrary");
        var clsIntlLib = EnsureClass(asset, "/Script/Engine", "KismetInternationalizationLibrary");
        var cdoIntlLib = EnsureCdo(asset, "/Script/Engine", "KismetInternationalizationLibrary");
        var clsInputLib = EnsureClass(asset, "/Script/Engine", "KismetInputLibrary");
        var cdoInputLib = EnsureCdo(asset, "/Script/Engine", "KismetInputLibrary");
        var clsWidgetBpLib = EnsureClass(asset, "/Script/UMG", "WidgetBlueprintLibrary");
        var cdoWidgetBpLib = EnsureCdo(asset, "/Script/UMG", "WidgetBlueprintLibrary");
        var clsVBox = EnsureClass(asset, "/Script/UMG", "VerticalBox");
        var clsVBoxSlot = EnsureClass(asset, "/Script/UMG", "VerticalBoxSlot");
        var clsHBox = EnsureClass(asset, "/Script/UMG", "HorizontalBox");
        var cdoHBox = EnsureCdo(asset, "/Script/UMG", "HorizontalBox");
        var clsHBoxSlot = EnsureClass(asset, "/Script/UMG", "HorizontalBoxSlot");
        var clsOverlay = EnsureClass(asset, "/Script/UMG", "Overlay");
        var cdoOverlay = EnsureCdo(asset, "/Script/UMG", "Overlay");
        var clsOverlaySlot = EnsureClass(asset, "/Script/UMG", "OverlaySlot");
        var cdoOverlaySlot = EnsureCdo(asset, "/Script/UMG", "OverlaySlot");
        EnsureEnum(asset, "/Script/SlateCore", "EHorizontalAlignment");
        EnsureEnum(asset, "/Script/SlateCore", "EVerticalAlignment");
        EnsureScriptStruct(asset, "/Script/SlateCore", "Margin");

        // Upgrade LoadoutPage WidgetTree root to UOverlay so top-right mode-switch pill floats at 0px vertical cost!
        // Existing exports: [8]=VerticalBox_2 (idx 9), [9]=WidgetTree (idx 10).
        // Append [10]=Overlay_Root (idx 11), [11]=OverlaySlot_Content (idx 12), [12]=OverlaySlot_Btn (idx 13), [13]=HBox_TopRight (idx 14).
        var idxVBox2 = FPackageIndex.FromExport(8);
        var idxWidgetTree = FPackageIndex.FromExport(9);
        var idxOvRoot = FPackageIndex.FromExport(10);
        var idxOvSlotContent = FPackageIndex.FromExport(11);
        var idxOvSlotBtn = FPackageIndex.FromExport(12);
        var idxHBoxTopRight = FPackageIndex.FromExport(13);

        var ovRootExp = new NormalExport
        {
            Asset = asset,
            Extras = Array.Empty<byte>(),
            ObjectName = FName.FromString(asset, "Overlay_Root"),
            OuterIndex = idxWidgetTree,
            ClassIndex = clsOverlay,
            TemplateIndex = cdoOverlay,
            ObjectFlags = EObjectFlags.RF_Transactional,
            Data = new List<PropertyData>
            {
                new ArrayPropertyData(FName.FromString(asset, "Slots"))
                {
                    ArrayType = FName.FromString(asset, "ObjectProperty"),
                    Value = new PropertyData[]
                    {
                        new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = idxOvSlotContent },
                        new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = idxOvSlotBtn }
                    }
                }
            },
            SerializationBeforeCreateDependencies = new List<FPackageIndex> { clsOverlay, cdoOverlay },
            CreateBeforeCreateDependencies = new List<FPackageIndex> { idxWidgetTree },
            CreateBeforeSerializationDependencies = new List<FPackageIndex> { idxOvSlotContent, idxOvSlotBtn }
        };

        var ovSlotContentExp = new NormalExport
        {
            Asset = asset,
            Extras = Array.Empty<byte>(),
            ObjectName = FName.FromString(asset, "OverlaySlot_Content"),
            OuterIndex = idxOvRoot,
            ClassIndex = clsOverlaySlot,
            TemplateIndex = cdoOverlaySlot,
            ObjectFlags = EObjectFlags.RF_Transactional,
            Data = new List<PropertyData>
            {
                MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Fill"),
                MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Fill"),
                new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = idxOvRoot },
                new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = idxVBox2 }
            },
            SerializationBeforeCreateDependencies = new List<FPackageIndex> { clsOverlaySlot, cdoOverlaySlot },
            CreateBeforeCreateDependencies = new List<FPackageIndex> { idxOvRoot },
            CreateBeforeSerializationDependencies = new List<FPackageIndex> { idxOvRoot, idxVBox2 }
        };

        var ovSlotBtnExp = new NormalExport
        {
            Asset = asset,
            Extras = Array.Empty<byte>(),
            ObjectName = FName.FromString(asset, "OverlaySlot_Btn"),
            OuterIndex = idxOvRoot,
            ClassIndex = clsOverlaySlot,
            TemplateIndex = cdoOverlaySlot,
            ObjectFlags = EObjectFlags.RF_Transactional,
            Data = new List<PropertyData>
            {
                MakeMarginProp(asset, "Padding", 0f, 4f, 8f, 0f),
                MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Right"),
                MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Top"),
                new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = idxOvRoot },
                new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = idxHBoxTopRight }
            },
            SerializationBeforeCreateDependencies = new List<FPackageIndex> { clsOverlaySlot, cdoOverlaySlot },
            CreateBeforeCreateDependencies = new List<FPackageIndex> { idxOvRoot },
            CreateBeforeSerializationDependencies = new List<FPackageIndex> { idxOvRoot, idxHBoxTopRight }
        };

        var hboxTopRightExp = new NormalExport
        {
            Asset = asset,
            Extras = Array.Empty<byte>(),
            ObjectName = FName.FromString(asset, "HBox_TopRight"),
            OuterIndex = idxWidgetTree,
            ClassIndex = clsHBox,
            TemplateIndex = cdoHBox,
            ObjectFlags = EObjectFlags.RF_Transactional,
            Data = new List<PropertyData>
            {
                new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = idxOvSlotBtn },
                new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true }
            },
            SerializationBeforeCreateDependencies = new List<FPackageIndex> { clsHBox, cdoHBox },
            CreateBeforeCreateDependencies = new List<FPackageIndex> { idxWidgetTree },
            CreateBeforeSerializationDependencies = new List<FPackageIndex> { idxOvSlotBtn }
        };

        asset.Exports.Add(ovRootExp);
        asset.Exports.Add(ovSlotContentExp);
        asset.Exports.Add(ovSlotBtnExp);
        asset.Exports.Add(hboxTopRightExp);

        var vbox2Exp = (NormalExport)asset.Exports[8];
        SetPropertyValue(vbox2Exp, "Slot", p => { ((ObjectPropertyData)p).Value = idxOvSlotContent; return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = idxOvSlotContent });
        if (!vbox2Exp.CreateBeforeSerializationDependencies.Any(d => d.Index == idxOvSlotContent.Index))
            vbox2Exp.CreateBeforeSerializationDependencies.Add(idxOvSlotContent);

        var widgetTreeExp = (NormalExport)asset.Exports[9];
        SetPropertyValue(widgetTreeExp, "RootWidget", p => { ((ObjectPropertyData)p).Value = idxOvRoot; return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = idxOvRoot });
        if (!widgetTreeExp.CreateBeforeSerializationDependencies.Any(d => d.Index == idxOvRoot.Index))
            widgetTreeExp.CreateBeforeSerializationDependencies.Add(idxOvRoot);
        var clsPanelWidget = EnsureClass(asset, "/Script/UMG", "PanelWidget");
        var clsPanelSlot = EnsureClass(asset, "/Script/UMG", "PanelSlot");
        var clsInputKeySel = EnsureClass(asset, "/Script/UMG", "InputKeySelector");
        var clsSlider = EnsureClass(asset, "/Script/UMG", "Slider");
        var clsSpinBox = EnsureClass(asset, "/Script/UMG", "SpinBox");
        var clsBorder = EnsureClass(asset, "/Script/UMG", "Border");
        var clsCombo = EnsureClass(asset, "/Script/UMG", "ComboBoxString");
        var clsCheckBox = EnsureClass(asset, "/Script/UMG", "CheckBox");

        var structTimerHandle = EnsureScriptStruct(asset, "/Script/Engine", "TimerHandle");
        var structKey = EnsureScriptStruct(asset, "/Script/InputCore", "Key");
        var structChord = EnsureScriptStruct(asset, "/Script/Slate", "InputChord");
        var structLinearColor = EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");

        var fnLoadGame = EnsureFunction(asset, clsGameplayStatics, "LoadGameFromSlot");
        var fnCreateSave = EnsureFunction(asset, clsGameplayStatics, "CreateSaveGameObject");
        var fnSaveGame = EnsureFunction(asset, clsGameplayStatics, "SaveGameToSlot");
        var fnSpawnObj = EnsureFunction(asset, clsGameplayStatics, "SpawnObject");
        var fnGetFsdGameState = EnsureFunction(asset, clsGameFuncLib, "GetFSDGameState");
        var fnGetPS = EnsureFunction(asset, clsPlayerChar, "GetPlayerState");
        var fnArrLen = EnsureFunction(asset, clsArrLib, "Array_Length");
        var fnArrGet = EnsureFunction(asset, clsArrLib, "Array_Get");
        var fnArrAdd = EnsureFunction(asset, clsArrLib, "Array_Add");
        var fnArrRemove = EnsureFunction(asset, clsArrLib, "Array_Remove");
        var fnArrClear = EnsureFunction(asset, clsArrLib, "Array_Clear");
        var fnSetArrProp = EnsureFunction(asset, clsArrLib, "SetArrayPropertyByName");
        var fnSetTimer = EnsureFunction(asset, clsSysLib, "K2_SetTimer");
        var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
        var fnSetIntProp = EnsureFunction(asset, clsSysLib, "SetIntPropertyByName");
        var fnSetFloatProp = EnsureFunction(asset, clsSysLib, "SetFloatPropertyByName");
        var fnSetBoolProp = EnsureFunction(asset, clsSysLib, "SetBoolPropertyByName");
        var fnSetStrProp = EnsureFunction(asset, clsSysLib, "SetStringPropertyByName");
        var fnSetObjProp = EnsureFunction(asset, clsSysLib, "SetObjectPropertyByName");
        var fnSetStructProp = EnsureFunction(asset, clsSysLib, "SetStructurePropertyByName");
        var fnMulF = EnsureFunction(asset, clsMathLib, "Multiply_FloatFloat");
        var fnAddF = EnsureFunction(asset, clsMathLib, "Add_FloatFloat");
        var fnSubF = EnsureFunction(asset, clsMathLib, "Subtract_FloatFloat");
        var fnDivF = EnsureFunction(asset, clsMathLib, "Divide_FloatFloat");
        var fnAbs = EnsureFunction(asset, clsMathLib, "Abs");
        var fnRound = EnsureFunction(asset, clsMathLib, "Round");
        var fnConvIntToF = EnsureFunction(asset, clsMathLib, "Conv_IntToFloat");
        var fnMakeColor = EnsureFunction(asset, clsMathLib, "MakeColor");
        var fnNeqF = EnsureFunction(asset, clsMathLib, "NotEqual_FloatFloat");
        var fnLessF = EnsureFunction(asset, clsMathLib, "Less_FloatFloat");
        var fnGreaterF = EnsureFunction(asset, clsMathLib, "Greater_FloatFloat");
        var fnNeqBool = EnsureFunction(asset, clsMathLib, "NotEqual_BoolBool");
        var fnNotBool = EnsureFunction(asset, clsMathLib, "Not_PreBool");
        var fnEqInt = EnsureFunction(asset, clsMathLib, "EqualEqual_IntInt");
        var fnNeqInt = EnsureFunction(asset, clsMathLib, "NotEqual_IntInt");
        var fnAddInt = EnsureFunction(asset, clsMathLib, "Add_IntInt");
        var fnLessInt = EnsureFunction(asset, clsMathLib, "Less_IntInt");
        var fnBitAnd = EnsureFunction(asset, clsMathLib, "And_IntInt");
        var fnBitOr = EnsureFunction(asset, clsMathLib, "Or_IntInt");
        var fnStartsWith = EnsureFunction(asset, clsStrLib, "StartsWith");
        var fnGetCurrLang = EnsureFunction(asset, clsIntlLib, "GetCurrentLanguage");
        var fnKeyIsValid = EnsureFunction(asset, clsInputLib, "Key_IsValid");
        var fnEqKey = EnsureFunction(asset, clsInputLib, "EqualEqual_KeyKey");
        var fnCreateWidget = EnsureFunction(asset, clsWidgetBpLib, "Create");
        var fnAddChildVBox = EnsureFunction(asset, clsVBox, "AddChildToVerticalBox");
        var fnSetVBoxHAlign = EnsureFunction(asset, clsVBoxSlot, "SetHorizontalAlignment");
        var fnAddChildHBox = EnsureFunction(asset, clsHBox, "AddChildToHorizontalBox");
        var fnPanelAddChild = EnsureFunction(asset, clsPanelWidget, "AddChild");
        var fnSetSelKey = EnsureFunction(asset, clsInputKeySel, "SetSelectedKey");
        var fnSetAllowMod = EnsureFunction(asset, clsInputKeySel, "SetAllowModifierKeys");
        var fnGetIsSelecting = EnsureFunction(asset, clsInputKeySel, "GetIsSelectingKey");
        var fnSliderGet = EnsureFunction(asset, clsSlider, "GetValue");
        var fnSliderSet = EnsureFunction(asset, clsSlider, "SetValue");
        var fnSpinGet = EnsureFunction(asset, clsSpinBox, "GetValue");
        var fnSpinSet = EnsureFunction(asset, clsSpinBox, "SetValue");
        var fnSetBrushColor = EnsureFunction(asset, clsBorder, "SetBrushColor");
        var fnComboAdd = EnsureFunction(asset, clsCombo, "AddOption");
        var fnComboSetIdx = EnsureFunction(asset, clsCombo, "SetSelectedIndex");
        var fnComboGetIdx = EnsureFunction(asset, clsCombo, "GetSelectedIndex");
        var fnChkIsChecked = EnsureFunction(asset, clsCheckBox, "IsChecked");
        var fnChkSetChecked = EnsureFunction(asset, clsCheckBox, "SetIsChecked");

        var objFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var widgetFlags = objFlags | EPropertyFlags.CPF_InstancedReference;
        var editNumFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | objFlags;
        var strFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        // Instance references + swatch callback payload
        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
        var clsProps = clsExp.LoadedProperties.ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "HBox_TopRight"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "HBox_TopRight", clsHBox, instWidgetFlags));
        clsProps.Add(MakeBoolProp(asset, "bPageOpen"));
        clsProps.Add(MakeBoolProp(asset, "bPresetDeleteMode"));
        clsProps.Add(MakeGenericProp(asset, "IntProperty", "PickedGroup", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "IntProperty", "PickedAction", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "IntProperty", "PickedSlot", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickedR", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickedG", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickedB", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "Picked2R", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "Picked2G", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "Picked2B", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickedAccR", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickedAccG", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickedAccB", 4, editNumFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefKeySel", clsInputKeySel, widgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefCursorKeySel", clsInputKeySel, widgetFlags));

        // 3 color groups: Bg (Tone A), Bg2 (Tone B), Acc (Independent Text/Highlight)
        foreach (var grp in new[] { "Bg", "Bg2", "Acc" })
        {
            clsProps.Add(MakeObjectProp(asset, clsIdx, $"Ref{grp}R", clsSlider, widgetFlags));
            clsProps.Add(MakeObjectProp(asset, clsIdx, $"Ref{grp}G", clsSlider, widgetFlags));
            clsProps.Add(MakeObjectProp(asset, clsIdx, $"Ref{grp}B", clsSlider, widgetFlags));
            clsProps.Add(MakeObjectProp(asset, clsIdx, $"Ref{grp}SpR", clsSpinBox, widgetFlags));
            clsProps.Add(MakeObjectProp(asset, clsIdx, $"Ref{grp}SpG", clsSpinBox, widgetFlags));
            clsProps.Add(MakeObjectProp(asset, clsIdx, $"Ref{grp}SpB", clsSpinBox, widgetFlags));
            clsProps.Add(MakeObjectProp(asset, clsIdx, $"Ref{grp}Prev", clsBorder, widgetFlags));
        }

        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefBgAlpha", clsSlider, widgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefAlphaSpin", clsSpinBox, widgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefScaleSlider", clsSlider, widgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefScaleSpin", clsSpinBox, widgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "LoadoutDataRef", clsLoadoutData, objFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefComboTrigger", clsCombo, widgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefComboVisual", clsCombo, widgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefComboMode", clsCombo, widgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefChkWeapons", clsCheckBox, widgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefChkTools", clsCheckBox, widgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefChkGrenade", clsCheckBox, widgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefChkArmor", clsCheckBox, widgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefChkPickaxe", clsCheckBox, widgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefChkPerks", clsCheckBox, widgetFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeStructProp(asset, "S_Timer", structTimerHandle, 8),
            MakeObjectProp(asset, uberIdx, "S_BaseObj", clsObject, objFlags),
            MakeObjectProp(asset, uberIdx, "S_Settings", clsSettingsSave, objFlags),
            MakeObjectProp(asset, uberIdx, "S_Hdr", clsHeaderRow, widgetFlags),
            MakeObjectProp(asset, uberIdx, "S_KeyRow", clsKeyRow, widgetFlags),
            MakeObjectProp(asset, uberIdx, "S_PresetRow", clsPresetRow, widgetFlags),
            MakeObjectProp(asset, uberIdx, "S_SwBtn", clsSwatchBtn, widgetFlags),
            MakeObjectProp(asset, uberIdx, "S_ColRow", clsColorRow, widgetFlags),
            MakeObjectProp(asset, uberIdx, "S_SliderRow", clsSliderRow, widgetFlags),
            MakeObjectProp(asset, uberIdx, "S_ModeRow", clsModeRow, widgetFlags),
            MakeObjectProp(asset, uberIdx, "S_ChkRow", clsCheckRow, widgetFlags),
            MakeObjectProp(asset, uberIdx, "S_Btn", clsRowBtn, widgetFlags),
            MakeObjectProp(asset, uberIdx, "S_VSlot", clsVBoxSlot, widgetFlags),
            MakeObjectProp(asset, uberIdx, "S_HSlot", clsHBoxSlot, widgetFlags),
            MakeObjectProp(asset, uberIdx, "S_PSlot", clsPanelSlot, widgetFlags),
            MakeObjectProp(asset, uberIdx, "S_SwBox", clsPanelWidget, widgetFlags),
            MakeStructProp(asset, "S_Key", structKey, 24),
            MakeStructProp(asset, "S_SavedKey", structKey, 24),
            MakeStructProp(asset, "S_Chord", structChord, 32),
            MakeStructProp(asset, "S_CleanChord", structChord, 32),
            MakeStructProp(asset, "S_Color", structLinearColor, 16),
            MakeGenericProp(asset, "FloatProperty", "S_F1", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_F2", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_F3", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_F4", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_F5", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_F6", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_F7", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_F8", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_F9", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_SpVal", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_SavedF", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_Diff", 4, objFlags),
            MakeGenericProp(asset, "IntProperty", "S_ModeIdx", 4, objFlags),
            MakeGenericProp(asset, "IntProperty", "S_Mask", 4, objFlags),
            MakeGenericProp(asset, "IntProperty", "S_Bit", 4, objFlags),
            MakeBoolProp(asset, "S_Cond"),
            MakeBoolProp(asset, "S_IsZh"),
            MakeBoolProp(asset, "S_Dirty"),
            MakeBoolProp(asset, "S_BoolVal"),
            MakeGenericProp(asset, "StrProperty", "S_Lang", 16, strFlags),
            MakeGenericProp(asset, "StrProperty", "S_Lbl", 16, strFlags),
            MakeGenericProp(asset, "StrProperty", "S_Opt0", 16, strFlags),
            MakeGenericProp(asset, "StrProperty", "S_Opt1", 16, strFlags),
            MakeObjectProp(asset, uberIdx, "S_GameState", clsFsdGameState, objFlags),
            MakeObjectProp(asset, uberIdx, "S_Char", clsPlayerChar, objFlags),
            MakeObjectProp(asset, uberIdx, "S_PS", clsFsdPlayerState, objFlags),
            MakeObjectProp(asset, uberIdx, "S_RowWidget", clsLoadoutPlayers, widgetFlags),
            MakeStructProp(asset, "S_Build", structBiBuild, 48),
            MakeArrayProp(asset, "S_AllBuilds", MakeStructProp(asset, "S_AllBuilds", structBiBuild, 48)),
            MakeArrayProp(asset, "S_ChunkBuilds", MakeStructProp(asset, "S_ChunkBuilds", structBiBuild, 48)),
            MakeGenericProp(asset, "IntProperty", "S_Len", 4, objFlags),
            MakeGenericProp(asset, "IntProperty", "S_Idx", 4, objFlags),
            MakeGenericProp(asset, "IntProperty", "S_ChunkCnt", 4, objFlags),
            MakeGenericProp(asset, "IntProperty", "S_Dummy", 4, objFlags),
        };
        uberFunc.FunctionFlags |= EFunctionFlags.FUNC_HasDefaults;

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));

        // Helper: set clean zero-modifier FInputChord onto target UInputKeySelector from S_Key
        void EmitSetCleanKey(string refProp)
        {
            // S_CleanChord is a local FInputChord zero-initialized by UE4 Ubergraph (bShift/bCtrl/bAlt/bCmd == 0)
            asm.Emit(Let(StructMember(asset, structChord, "Key", Local(asset, uberIdx, "S_CleanChord")),
                Local(asset, uberIdx, "S_Key")));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, refProp), fnSetSelKey, Local(asset, uberIdx, "S_CleanChord")));
        }

        // Helper: push R/G/B floats (0..1) into a color group's Sliders, 0..255 SpinBoxes, and Preview Border
        void EmitPushColorGroupToUI(string grp, KismetExpression rExpr, KismetExpression gExpr, KismetExpression bExpr)
        {
            asm.Emit(Let(Local(asset, uberIdx, "S_F1"), rExpr));
            asm.Emit(Let(Local(asset, uberIdx, "S_F2"), gExpr));
            asm.Emit(Let(Local(asset, uberIdx, "S_F3"), bExpr));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, $"Ref{grp}R"), fnSliderSet, Local(asset, uberIdx, "S_F1")));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, $"Ref{grp}G"), fnSliderSet, Local(asset, uberIdx, "S_F2")));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, $"Ref{grp}B"), fnSliderSet, Local(asset, uberIdx, "S_F3")));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, $"Ref{grp}SpR"), fnSpinSet,
                CallOn(asset, ObjConst(cdoMathLib), fnConvIntToF,
                    CallOn(asset, ObjConst(cdoMathLib), fnRound,
                        CallOn(asset, ObjConst(cdoMathLib), fnMulF, Local(asset, uberIdx, "S_F1"), FloatConst(255.0f))))));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, $"Ref{grp}SpG"), fnSpinSet,
                CallOn(asset, ObjConst(cdoMathLib), fnConvIntToF,
                    CallOn(asset, ObjConst(cdoMathLib), fnRound,
                        CallOn(asset, ObjConst(cdoMathLib), fnMulF, Local(asset, uberIdx, "S_F2"), FloatConst(255.0f))))));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, $"Ref{grp}SpB"), fnSpinSet,
                CallOn(asset, ObjConst(cdoMathLib), fnConvIntToF,
                    CallOn(asset, ObjConst(cdoMathLib), fnRound,
                        CallOn(asset, ObjConst(cdoMathLib), fnMulF, Local(asset, uberIdx, "S_F3"), FloatConst(255.0f))))));
            asm.Emit(Let(Local(asset, uberIdx, "S_Color"),
                CallOn(asset, ObjConst(cdoMathLib), fnMakeColor,
                    Local(asset, uberIdx, "S_F1"), Local(asset, uberIdx, "S_F2"), Local(asset, uberIdx, "S_F3"), FloatConst(1.0f))));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, $"Ref{grp}Prev"), fnSetBrushColor, Local(asset, uberIdx, "S_Color")));
        }

        // OnInitialized: start 0.05s SyncSettingsFromUI timer (no-op unless bPageOpen==true)
        asm.Label("initEntry");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPageOpen"), new EX_False()));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPresetDeleteMode"), new EX_False()));
        asm.Emit(Let(Local(asset, uberIdx, "S_Timer"),
            CallOn(asset, ObjConst(cdoSysLib), fnSetTimer,
                new EX_Self(), StrConst("SyncSettingsFromUI"), FloatConst(0.05f), new EX_True(), FloatConst(0.1f), FloatConst(0.0f))));
        asm.Emit(Ret(new EX_Nothing()));

        // HubPageClosed: disable sync & clear children
        asm.Label("closedEntry");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPageOpen"), new EX_False()));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPresetDeleteMode"), new EX_False()));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), "ClearChildren"));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "HBox_TopRight"), "ClearChildren"));
        asm.Emit(Ret(new EX_Nothing()));

        // ApplyPickedColor: invoked by SettingsSwatchBtn
        //   PickedAction: 0=System Preset (or color-row quick swatch when PickedSlot==0),
        //                 1=Custom Preset (SlotIdx=0..N-1), 2=Add Current Color (+), 3=Toggle Delete Mode (-)
        asm.Label("pickEntry");
        EmitEnsureSettings(asset, asm, uberIdx, cdoStateMgr, fnGetState, fnRegState,
            cdoGameplayStatics, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, clsSettingsSave,
            "S_BaseObj", "S_Settings", "S_Cond", "pkSet");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "S_Settings"))));
        asm.JumpIfNot("pickDone", Local(asset, uberIdx, "S_Cond"));

        // Action 3: Toggle Preset Delete Mode (-) -> rebuild UI immediately
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "PickedAction"), IntConst(3))));
        asm.JumpIfNot("pkChkAdd", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPresetDeleteMode"),
            CallOn(asset, ObjConst(cdoMathLib), fnNotBool, Inst(asset, clsIdx, "bPresetDeleteMode"))));
        asm.Jump("refreshEntry");

        // Action 2: Add Current Color (Bg1 + Bg2 + Accent) as new Custom Preset (+)
        asm.Label("pkChkAdd");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "PickedAction"), IntConst(2))));
        asm.JumpIfNot("pkChkCustom", Local(asset, uberIdx, "S_Cond"));
        var addPairs = new (string SaveProp, string ArrProp)[]
        {
            ("BgR", "CustBgR"), ("BgG", "CustBgG"), ("BgB", "CustBgB"),
            ("Bg2R", "CustBg2R"), ("Bg2G", "CustBg2G"), ("Bg2B", "CustBg2B"),
            ("AccentR", "CustAccR"), ("AccentG", "CustAccG"), ("AccentB", "CustAccB"),
        };
        foreach (var (sp, ap) in addPairs)
        {
            asm.Emit(Let(Local(asset, uberIdx, "S_F1"),
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, sp))));
            asm.Emit(Let(Local(asset, uberIdx, "S_Dummy"),
                CallOn(asset, ObjConst(cdoArrLib), fnArrAdd,
                    Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, ap)),
                    Local(asset, uberIdx, "S_F1"))));
        }
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPresetDeleteMode"), new EX_False()));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnSaveGame, Local(asset, uberIdx, "S_Settings"), StrConst(SaveSlotName), new EX_IntZero())));
        asm.Jump("refreshEntry");

        // Action 1: Custom Preset (Delete if bPresetDeleteMode==true, else Apply Bg1 + Bg2 + Accent!)
        asm.Label("pkChkCustom");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "PickedAction"), IntConst(1))));
        asm.JumpIfNot("pkChkSysDel", Local(asset, uberIdx, "S_Cond"));
        asm.JumpIfNot("pkApplyCustom", Inst(asset, clsIdx, "bPresetDeleteMode"));
        // Remove custom preset at PickedSlot from all 9 parallel arrays
        foreach (var ap in new[] { "CustBgR", "CustBgG", "CustBgB", "CustBg2R", "CustBg2G", "CustBg2B", "CustAccR", "CustAccG", "CustAccB" })
        {
            asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrRemove,
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, ap)),
                Inst(asset, clsIdx, "PickedSlot")));
        }
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnSaveGame, Local(asset, uberIdx, "S_Settings"), StrConst(SaveSlotName), new EX_IntZero())));
        asm.Jump("refreshEntry");

        asm.Label("pkApplyCustom");
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "BgR"), Inst(asset, clsIdx, "PickedR")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "BgG"), Inst(asset, clsIdx, "PickedG")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "BgB"), Inst(asset, clsIdx, "PickedB")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2R"), Inst(asset, clsIdx, "Picked2R")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2G"), Inst(asset, clsIdx, "Picked2G")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2B"), Inst(asset, clsIdx, "Picked2B")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "AccentR"), Inst(asset, clsIdx, "PickedAccR")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "AccentG"), Inst(asset, clsIdx, "PickedAccG")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "AccentB"), Inst(asset, clsIdx, "PickedAccB")));
        EmitPushColorGroupToUI("Bg", Inst(asset, clsIdx, "PickedR"), Inst(asset, clsIdx, "PickedG"), Inst(asset, clsIdx, "PickedB"));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "RefBg2R"))));
        asm.JumpIfNot("pkCustSkipBg2", Local(asset, uberIdx, "S_Cond"));
        EmitPushColorGroupToUI("Bg2", Inst(asset, clsIdx, "Picked2R"), Inst(asset, clsIdx, "Picked2G"), Inst(asset, clsIdx, "Picked2B"));
        asm.Label("pkCustSkipBg2");
        EmitPushColorGroupToUI("Acc", Inst(asset, clsIdx, "PickedAccR"), Inst(asset, clsIdx, "PickedAccG"), Inst(asset, clsIdx, "PickedAccB"));
        asm.Jump("pkSave");

        // Action 0 with PickedSlot > 0 and bPresetDeleteMode == true: Hide System Preset bit in HiddenSysMask[VisualStyle]
        asm.Label("pkChkSysDel");
        asm.JumpIfNot("pkNormalApply", Inst(asset, clsIdx, "bPresetDeleteMode"));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnNeqInt, Inst(asset, clsIdx, "PickedSlot"), new EX_IntZero())));
        asm.JumpIfNot("pkNormalApply", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"),
            Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "VisualStyle"))));
        for (int mi = 0; mi < 5; mi++)
        {
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "S_ModeIdx"), IntConst(mi))));
            asm.JumpIfNot($"pkDelMaskNext{mi}", Local(asset, uberIdx, "S_Cond"));
            asm.Emit(Let(Local(asset, uberIdx, "S_Mask"),
                CallOn(asset, ObjConst(cdoMathLib), fnBitOr,
                    Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, $"HiddenSysMask{mi}")),
                    Inst(asset, clsIdx, "PickedSlot"))));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp,
                Local(asset, uberIdx, "S_Settings"), NameConst(asset, $"HiddenSysMask{mi}"), Local(asset, uberIdx, "S_Mask")));
            asm.Jump("pkDelMaskSave");
            asm.Label($"pkDelMaskNext{mi}");
        }
        asm.Label("pkDelMaskSave");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnSaveGame, Local(asset, uberIdx, "S_Settings"), StrConst(SaveSlotName), new EX_IntZero())));
        asm.Jump("refreshEntry");

        asm.Label("pkNormalApply");
        // Group 0: Tone A
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "PickedGroup"), IntConst(0))));
        asm.JumpIfNot("pkChk1", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "BgR"), Inst(asset, clsIdx, "PickedR")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "BgG"), Inst(asset, clsIdx, "PickedG")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "BgB"), Inst(asset, clsIdx, "PickedB")));
        EmitPushColorGroupToUI("Bg", Inst(asset, clsIdx, "PickedR"), Inst(asset, clsIdx, "PickedG"), Inst(asset, clsIdx, "PickedB"));
        asm.Jump("pkSave");

        // Group 1: Tone B
        asm.Label("pkChk1");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "PickedGroup"), IntConst(1))));
        asm.JumpIfNot("pkChk2", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2R"), Inst(asset, clsIdx, "PickedR")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2G"), Inst(asset, clsIdx, "PickedG")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2B"), Inst(asset, clsIdx, "PickedB")));
        EmitPushColorGroupToUI("Bg2", Inst(asset, clsIdx, "PickedR"), Inst(asset, clsIdx, "PickedG"), Inst(asset, clsIdx, "PickedB"));
        asm.Jump("pkSave");

        // Group 2: Independent Text/Highlight Accent
        asm.Label("pkChk2");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "PickedGroup"), IntConst(2))));
        asm.JumpIfNot("pkChk3", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "AccentR"), Inst(asset, clsIdx, "PickedR")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "AccentG"), Inst(asset, clsIdx, "PickedG")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "AccentB"), Inst(asset, clsIdx, "PickedB")));
        EmitPushColorGroupToUI("Acc", Inst(asset, clsIdx, "PickedR"), Inst(asset, clsIdx, "PickedG"), Inst(asset, clsIdx, "PickedB"));
        asm.Jump("pkSave");

        // Group 3: Dual-Tone System Preset (updates BOTH Tone A & Tone B!)
        asm.Label("pkChk3");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "PickedGroup"), IntConst(3))));
        asm.JumpIfNot("pickDone", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "BgR"), Inst(asset, clsIdx, "PickedR")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "BgG"), Inst(asset, clsIdx, "PickedG")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "BgB"), Inst(asset, clsIdx, "PickedB")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2R"), Inst(asset, clsIdx, "Picked2R")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2G"), Inst(asset, clsIdx, "Picked2G")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2B"), Inst(asset, clsIdx, "Picked2B")));
        EmitPushColorGroupToUI("Bg", Inst(asset, clsIdx, "PickedR"), Inst(asset, clsIdx, "PickedG"), Inst(asset, clsIdx, "PickedB"));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "RefBg2R"))));
        asm.JumpIfNot("pkSave", Local(asset, uberIdx, "S_Cond"));
        EmitPushColorGroupToUI("Bg2", Inst(asset, clsIdx, "Picked2R"), Inst(asset, clsIdx, "Picked2G"), Inst(asset, clsIdx, "Picked2B"));

        asm.Label("pkSave");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnSaveGame, Local(asset, uberIdx, "S_Settings"), StrConst(SaveSlotName), new EX_IntZero())));
        asm.Label("pickDone");
        asm.Emit(Ret(new EX_Nothing()));

        // ToggleViewMode: flip bOverlayMode (Mod Hub Classic View <-> Overlay Console), save, rebuild page
        asm.Label("toggleModeEntry");
        EmitEnsureSettings(asset, asm, uberIdx, cdoStateMgr, fnGetState, fnRegState,
            cdoGameplayStatics, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, clsSettingsSave,
            "S_BaseObj", "S_Settings", "S_Cond", "tgSet");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "S_Settings"))));
        asm.JumpIfNot("uiDone", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_BoolVal"),
            CallOn(asset, ObjConst(cdoMathLib), fnNotBool,
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "bOverlayMode")))));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "S_Settings"), NameConst(asset, "bOverlayMode"), Local(asset, uberIdx, "S_BoolVal")));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnSaveGame, Local(asset, uberIdx, "S_Settings"), StrConst(SaveSlotName), new EX_IntZero())));
        asm.Jump("refreshEntry");

        // ResetDefaults: restore all fields in BI_SettingsSave (keep bOverlayMode active), save to slot, rebuild UI
        asm.Label("resetEntry");
        EmitEnsureSettings(asset, asm, uberIdx, cdoStateMgr, fnGetState, fnRegState,
            cdoGameplayStatics, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, clsSettingsSave,
            "S_BaseObj", "S_Settings", "S_Cond", "rstSet");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "S_Settings"))));
        asm.JumpIfNot("uiDone", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "S_Key"), KeyConst(asset, structKey, "CapsLock")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStructProp,
            Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Hotkey"), Local(asset, uberIdx, "S_Key")));
        asm.Emit(Let(Local(asset, uberIdx, "S_Key"), KeyConst(asset, structKey, "MiddleMouseButton")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStructProp,
            Local(asset, uberIdx, "S_Settings"), NameConst(asset, "CursorKey"), Local(asset, uberIdx, "S_Key")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "VisualStyle"), new EX_IntZero()));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "BgR"), FloatConst(DefBgR)));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "BgG"), FloatConst(DefBgG)));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "BgB"), FloatConst(DefBgB)));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2R"), FloatConst(DefBg2R)));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2G"), FloatConst(DefBg2G)));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2B"), FloatConst(DefBg2B)));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "AccentR"), FloatConst(DefAccentR)));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "AccentG"), FloatConst(DefAccentG)));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "AccentB"), FloatConst(DefAccentB)));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "BgAlpha"), FloatConst(DefBgAlpha)));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "OverlayScale"), FloatConst(DefOverlayScale)));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "bAuroraBreathing"), new EX_False()));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "bToggleMode"), new EX_False()));
        foreach (var bp in new[] { "bCompactMode", "bShowWeapons", "bShowTools", "bShowGrenade", "bShowArmor", "bShowPickaxe", "bShowPerks" })
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, bp), new EX_True()));
        // Restore ONLY system presets (clear HiddenSysMask0..4); preserve all user-added custom presets!
        for (int mi = 0; mi < 5; mi++)
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, $"HiddenSysMask{mi}"), new EX_IntZero()));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPresetDeleteMode"), new EX_False()));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnSaveGame, Local(asset, uberIdx, "S_Settings"), StrConst(SaveSlotName), new EX_IntZero())));
        asm.Jump("refreshEntry");

        // SyncSettingsFromUI (0.05s while bPageOpen==true)
        asm.Label("syncEntry");
        asm.JumpIfNot("syncDone", Inst(asset, clsIdx, "bPageOpen"));
        EmitEnsureSettings(asset, asm, uberIdx, cdoStateMgr, fnGetState, fnRegState,
            cdoGameplayStatics, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, clsSettingsSave,
            "S_BaseObj", "S_Settings", "S_Cond", "sySet");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "S_Settings"))));
        asm.JumpIfNot("syncDone", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Dirty"), new EX_False()));

        // 1) Sync UInputKeySelector -> Hotkey (skip while actively selecting; strip any modifier bits!)
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "RefKeySel"))));
        asm.JumpIfNot("syCursorKey", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, Inst(asset, clsIdx, "RefKeySel"), fnGetIsSelecting)));
        asm.JumpIfNot("syKeyRead", Local(asset, uberIdx, "S_Cond"));
        asm.Jump("syCursorKey");
        asm.Label("syKeyRead");
        asm.Emit(Let(Local(asset, uberIdx, "S_Chord"),
            Ctx(asset, Inst(asset, clsIdx, "RefKeySel"), Inst(asset, clsInputKeySel, "SelectedKey"))));
        asm.Emit(Let(Local(asset, uberIdx, "S_Key"),
            StructMember(asset, structChord, "Key", Local(asset, uberIdx, "S_Chord"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoInputLib), fnKeyIsValid, Local(asset, uberIdx, "S_Key"))));
        asm.JumpIfNot("syCursorKey", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "S_SavedKey"),
            Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "Hotkey"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoInputLib), fnEqKey, Local(asset, uberIdx, "S_Key"), Local(asset, uberIdx, "S_SavedKey"))));
        asm.JumpIfNot("syKeySave", Local(asset, uberIdx, "S_Cond"));
        asm.Jump("syCursorKey");
        asm.Label("syKeySave");
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStructProp,
            Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Hotkey"), Local(asset, uberIdx, "S_Key")));
        EmitSetCleanKey("RefKeySel");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Dirty"), new EX_True()));

        // 1b) Sync UInputKeySelector -> CursorKey (supports keyboard & mouse buttons!)
        asm.Label("syCursorKey");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "RefCursorKeySel"))));
        asm.JumpIfNot("syBg", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, Inst(asset, clsIdx, "RefCursorKeySel"), fnGetIsSelecting)));
        asm.JumpIfNot("syCurKeyRead", Local(asset, uberIdx, "S_Cond"));
        asm.Jump("syBg");
        asm.Label("syCurKeyRead");
        asm.Emit(Let(Local(asset, uberIdx, "S_Chord"),
            Ctx(asset, Inst(asset, clsIdx, "RefCursorKeySel"), Inst(asset, clsInputKeySel, "SelectedKey"))));
        asm.Emit(Let(Local(asset, uberIdx, "S_Key"),
            StructMember(asset, structChord, "Key", Local(asset, uberIdx, "S_Chord"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoInputLib), fnKeyIsValid, Local(asset, uberIdx, "S_Key"))));
        asm.JumpIfNot("syBg", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "S_SavedKey"),
            Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "CursorKey"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoInputLib), fnEqKey, Local(asset, uberIdx, "S_Key"), Local(asset, uberIdx, "S_SavedKey"))));
        asm.JumpIfNot("syCurKeySave", Local(asset, uberIdx, "S_Cond"));
        asm.Jump("syBg");
        asm.Label("syCurKeySave");
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStructProp,
            Local(asset, uberIdx, "S_Settings"), NameConst(asset, "CursorKey"), Local(asset, uberIdx, "S_Key")));
        EmitSetCleanKey("RefCursorKeySel");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Dirty"), new EX_True()));

        // Bidirectional sync helper: RGB Sliders (0..1) <-> RGB SpinBoxes (0..255) <-> BI_SettingsSave + live 1:1 preview
        void EmitSyncColorGroup(string tag, string nextTag, string grp, string propR, string propG, string propB)
        {
            asm.Label(tag);
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, $"Ref{grp}R"))));
            asm.JumpIfNot(nextTag, Local(asset, uberIdx, "S_Cond"));

            foreach (var (ch, prop) in new[] { ("R", propR), ("G", propG), ("B", propB) })
            {
                string slRef = $"Ref{grp}{ch}";
                string spRef = $"Ref{grp}Sp{ch}";
                string lblChkSp = $"{tag}_sp_{ch}";
                string lblNext = $"{tag}_nx_{ch}";

                asm.Emit(Let(Local(asset, uberIdx, "S_F1"), CallOn(asset, Inst(asset, clsIdx, slRef), fnSliderGet)));
                asm.Emit(Let(Local(asset, uberIdx, "S_SpVal"),
                    CallOn(asset, ObjConst(cdoMathLib), fnDivF, CallOn(asset, Inst(asset, clsIdx, spRef), fnSpinGet), FloatConst(255.0f))));
                asm.Emit(Let(Local(asset, uberIdx, "S_SavedF"),
                    Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, prop))));

                // Did Slider move? |Slider - Saved| > 0.0045
                asm.Emit(Let(Local(asset, uberIdx, "S_Diff"),
                    CallOn(asset, ObjConst(cdoMathLib), fnAbs,
                        CallOn(asset, ObjConst(cdoMathLib), fnSubF, Local(asset, uberIdx, "S_F1"), Local(asset, uberIdx, "S_SavedF")))));
                asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                    CallOn(asset, ObjConst(cdoMathLib), fnGreaterF, Local(asset, uberIdx, "S_Diff"), FloatConst(0.0045f))));
                asm.JumpIfNot(lblChkSp, Local(asset, uberIdx, "S_Cond"));

                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
                    Local(asset, uberIdx, "S_Settings"), NameConst(asset, prop), Local(asset, uberIdx, "S_F1")));
                asm.Emit(CallOn(asset, Inst(asset, clsIdx, spRef), fnSpinSet,
                    CallOn(asset, ObjConst(cdoMathLib), fnConvIntToF,
                        CallOn(asset, ObjConst(cdoMathLib), fnRound,
                            CallOn(asset, ObjConst(cdoMathLib), fnMulF, Local(asset, uberIdx, "S_F1"), FloatConst(255.0f))))));
                asm.Emit(LetBool(Local(asset, uberIdx, "S_Dirty"), new EX_True()));
                asm.Jump(lblNext);

                // Else did SpinBox (0..255) change? |Spin/255 - Saved| > 0.0045
                asm.Label(lblChkSp);
                asm.Emit(Let(Local(asset, uberIdx, "S_Diff"),
                    CallOn(asset, ObjConst(cdoMathLib), fnAbs,
                        CallOn(asset, ObjConst(cdoMathLib), fnSubF, Local(asset, uberIdx, "S_SpVal"), Local(asset, uberIdx, "S_SavedF")))));
                asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                    CallOn(asset, ObjConst(cdoMathLib), fnGreaterF, Local(asset, uberIdx, "S_Diff"), FloatConst(0.0045f))));
                asm.JumpIfNot(lblNext, Local(asset, uberIdx, "S_Cond"));

                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
                    Local(asset, uberIdx, "S_Settings"), NameConst(asset, prop), Local(asset, uberIdx, "S_SpVal")));
                asm.Emit(CallOn(asset, Inst(asset, clsIdx, slRef), fnSliderSet, Local(asset, uberIdx, "S_SpVal")));
                asm.Emit(LetBool(Local(asset, uberIdx, "S_Dirty"), new EX_True()));

                asm.Label(lblNext);
            }

            // Update 1:1 live preview swatch from current saved values
            asm.Emit(Let(Local(asset, uberIdx, "S_Color"),
                CallOn(asset, ObjConst(cdoMathLib), fnMakeColor,
                    Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, propR)),
                    Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, propG)),
                    Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, propB)),
                    FloatConst(1.0f))));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, $"Ref{grp}Prev"), fnSetBrushColor, Local(asset, uberIdx, "S_Color")));
        }

        // 2) Sync 3 Independent Color Groups + Opacity
        EmitSyncColorGroup("syBg", "syBg2", "Bg", "BgR", "BgG", "BgB");
        EmitSyncColorGroup("syBg2", "syAcc", "Bg2", "Bg2R", "Bg2G", "Bg2B");
        EmitSyncColorGroup("syAcc", "syAlpha", "Acc", "AccentR", "AccentG", "AccentB");

        // Helper: bidirectional sync between normalized Slider [0..1] <-> SpinBox [minPct..maxPct] <-> Float prop [minVal..maxVal]
        void EmitSyncNormSlider(string tag, string nextTag, string slRef, string spRef, string prop, float minVal, float span)
        {
            asm.Label(tag);
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, slRef))));
            asm.JumpIfNot(nextTag, Local(asset, uberIdx, "S_Cond"));

            // S_F1 = minVal + Slider * span
            asm.Emit(Let(Local(asset, uberIdx, "S_F1"),
                CallOn(asset, ObjConst(cdoMathLib), fnAddF, FloatConst(minVal),
                    CallOn(asset, ObjConst(cdoMathLib), fnMulF, CallOn(asset, Inst(asset, clsIdx, slRef), fnSliderGet), FloatConst(span)))));
            // S_SpVal = Spin / 100.0 (clamped to [minVal, minVal+span])
            asm.Emit(Let(Local(asset, uberIdx, "S_SpVal"),
                CallOn(asset, ObjConst(cdoMathLib), fnDivF, CallOn(asset, Inst(asset, clsIdx, spRef), fnSpinGet), FloatConst(100.0f))));
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                CallOn(asset, ObjConst(cdoMathLib), fnLessF, Local(asset, uberIdx, "S_SpVal"), FloatConst(minVal))));
            asm.JumpIfNot($"{tag}_hi", Local(asset, uberIdx, "S_Cond"));
            asm.Emit(Let(Local(asset, uberIdx, "S_SpVal"), FloatConst(minVal)));
            asm.Label($"{tag}_hi");
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                CallOn(asset, ObjConst(cdoMathLib), fnGreaterF, Local(asset, uberIdx, "S_SpVal"), FloatConst(minVal + span))));
            asm.JumpIfNot($"{tag}_cmp", Local(asset, uberIdx, "S_Cond"));
            asm.Emit(Let(Local(asset, uberIdx, "S_SpVal"), FloatConst(minVal + span)));

            asm.Label($"{tag}_cmp");
            asm.Emit(Let(Local(asset, uberIdx, "S_SavedF"),
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, prop))));

            // Did Slider move?
            asm.Emit(Let(Local(asset, uberIdx, "S_Diff"),
                CallOn(asset, ObjConst(cdoMathLib), fnAbs,
                    CallOn(asset, ObjConst(cdoMathLib), fnSubF, Local(asset, uberIdx, "S_F1"), Local(asset, uberIdx, "S_SavedF")))));
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                CallOn(asset, ObjConst(cdoMathLib), fnGreaterF, Local(asset, uberIdx, "S_Diff"), FloatConst(0.008f))));
            asm.JumpIfNot($"{tag}_chkSp", Local(asset, uberIdx, "S_Cond"));

            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
                Local(asset, uberIdx, "S_Settings"), NameConst(asset, prop), Local(asset, uberIdx, "S_F1")));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, spRef), fnSpinSet,
                CallOn(asset, ObjConst(cdoMathLib), fnConvIntToF,
                    CallOn(asset, ObjConst(cdoMathLib), fnRound,
                        CallOn(asset, ObjConst(cdoMathLib), fnMulF, Local(asset, uberIdx, "S_F1"), FloatConst(100.0f))))));
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Dirty"), new EX_True()));
            asm.Jump(nextTag);

            // Else did SpinBox change?
            asm.Label($"{tag}_chkSp");
            asm.Emit(Let(Local(asset, uberIdx, "S_Diff"),
                CallOn(asset, ObjConst(cdoMathLib), fnAbs,
                    CallOn(asset, ObjConst(cdoMathLib), fnSubF, Local(asset, uberIdx, "S_SpVal"), Local(asset, uberIdx, "S_SavedF")))));
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                CallOn(asset, ObjConst(cdoMathLib), fnGreaterF, Local(asset, uberIdx, "S_Diff"), FloatConst(0.008f))));
            asm.JumpIfNot(nextTag, Local(asset, uberIdx, "S_Cond"));

            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
                Local(asset, uberIdx, "S_Settings"), NameConst(asset, prop), Local(asset, uberIdx, "S_SpVal")));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, slRef), fnSliderSet,
                CallOn(asset, ObjConst(cdoMathLib), fnDivF,
                    CallOn(asset, ObjConst(cdoMathLib), fnSubF, Local(asset, uberIdx, "S_SpVal"), FloatConst(minVal)),
                    FloatConst(span))));
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Dirty"), new EX_True()));
        }

        EmitSyncNormSlider("syAlpha", "syScale", "RefBgAlpha", "RefAlphaSpin", "BgAlpha", 0.10f, 0.85f);
        EmitSyncNormSlider("syScale", "syTrigger", "RefScaleSlider", "RefScaleSpin", "OverlayScale", 0.60f, 0.80f);

        // 3a-0) Sync Trigger Mode ComboBox (0 = Hold, 1 = Toggle)
        asm.Label("syTrigger");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "RefComboTrigger"))));
        asm.JumpIfNot("syAurora", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"), CallOn(asset, Inst(asset, clsIdx, "RefComboTrigger"), fnComboGetIdx)));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_BoolVal"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "S_ModeIdx"), new EX_IntOne())));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnNeqBool, Local(asset, uberIdx, "S_BoolVal"),
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "bToggleMode")))));
        asm.JumpIfNot("syAurora", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "S_Settings"), NameConst(asset, "bToggleMode"), Local(asset, uberIdx, "S_BoolVal")));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Dirty"), new EX_True()));

        // 3a) Sync Visual Style ComboBox (0..4) -> save & rebuild dynamic presets/color rows immediately on change!
        asm.Label("syAurora");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "RefComboVisual"))));
        asm.JumpIfNot("syMode", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"), CallOn(asset, Inst(asset, clsIdx, "RefComboVisual"), fnComboGetIdx)));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnNeqInt, Local(asset, uberIdx, "S_ModeIdx"),
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "VisualStyle")))));
        asm.JumpIfNot("syMode", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp,
            Local(asset, uberIdx, "S_Settings"), NameConst(asset, "VisualStyle"), Local(asset, uberIdx, "S_ModeIdx")));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_BoolVal"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "S_ModeIdx"), new EX_IntOne())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "S_Settings"), NameConst(asset, "bAuroraBreathing"), Local(asset, uberIdx, "S_BoolVal")));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnSaveGame, Local(asset, uberIdx, "S_Settings"), StrConst(SaveSlotName), new EX_IntZero())));
        asm.Jump("refreshEntry");

        // 3b) Sync Mode ComboBox
        asm.Label("syMode");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "RefComboMode"))));
        asm.JumpIfNot("syChecks", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"), CallOn(asset, Inst(asset, clsIdx, "RefComboMode"), fnComboGetIdx)));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_BoolVal"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "S_ModeIdx"), new EX_IntZero())));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnNeqBool, Local(asset, uberIdx, "S_BoolVal"),
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "bCompactMode")))));
        asm.JumpIfNot("syChecks", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "S_Settings"), NameConst(asset, "bCompactMode"), Local(asset, uberIdx, "S_BoolVal")));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Dirty"), new EX_True()));

        // 4) Sync 6 CheckBoxes
        asm.Label("syChecks");
        var checkSpecs = new (string RefProp, string SaveProp, string Tag)[]
        {
            ("RefChkWeapons", "bShowWeapons", "ckW"),
            ("RefChkTools",   "bShowTools",   "ckT"),
            ("RefChkGrenade", "bShowGrenade", "ckG"),
            ("RefChkArmor",   "bShowArmor",   "ckA"),
            ("RefChkPickaxe", "bShowPickaxe", "ckP"),
            ("RefChkPerks",   "bShowPerks",   "ckK"),
        };
        foreach (var (refP, saveP, tag) in checkSpecs)
        {
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, refP))));
            asm.JumpIfNot($"{tag}_done", Local(asset, uberIdx, "S_Cond"));
            asm.Emit(LetBool(Local(asset, uberIdx, "S_BoolVal"), CallOn(asset, Inst(asset, clsIdx, refP), fnChkIsChecked)));
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                CallOn(asset, ObjConst(cdoMathLib), fnNeqBool, Local(asset, uberIdx, "S_BoolVal"),
                    Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, saveP)))));
            asm.JumpIfNot($"{tag}_done", Local(asset, uberIdx, "S_Cond"));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
                Local(asset, uberIdx, "S_Settings"), NameConst(asset, saveP), Local(asset, uberIdx, "S_BoolVal")));
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Dirty"), new EX_True()));
            asm.Label($"{tag}_done");
        }

        asm.JumpIfNot("syncDone", Local(asset, uberIdx, "S_Dirty"));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnSaveGame, Local(asset, uberIdx, "S_Settings"), StrConst(SaveSlotName), new EX_IntZero())));

        asm.Label("syncDone");
        asm.Emit(Ret(new EX_Nothing()));

        // =====================================================================
        // HubPageOpened / RefreshSettingsUI
        // =====================================================================
        asm.Label("refreshEntry");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPageOpen"), new EX_False()));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), "ClearChildren"));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "HBox_TopRight"), "ClearChildren"));
        EmitEnsureSettings(asset, asm, uberIdx, cdoStateMgr, fnGetState, fnRegState,
            cdoGameplayStatics, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, clsSettingsSave,
            "S_BaseObj", "S_Settings", "S_Cond", "uiSet");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "S_Settings"))));
        asm.JumpIfNot("uiDone", Local(asset, uberIdx, "S_Cond"));

        // Legacy save migration for Bg2 RGB if all 0
        asm.Emit(Let(Local(asset, uberIdx, "S_F1"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF,
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "Bg2R")),
                CallOn(asset, ObjConst(cdoMathLib), fnAddF,
                    Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "Bg2G")),
                    Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "Bg2B"))))));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessF, Local(asset, uberIdx, "S_F1"), FloatConst(0.005f))));
        asm.JumpIfNot("uiBg2Ready", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2R"), FloatConst(DefBg2R)));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2G"), FloatConst(DefBg2G)));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Bg2B"), FloatConst(DefBg2B)));
        asm.Label("uiBg2Ready");

        asm.Emit(Let(Local(asset, uberIdx, "S_Lang"), CallOn(asset, ObjConst(cdoIntlLib), fnGetCurrLang)));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_IsZh"),
            CallOn(asset, ObjConst(cdoStrLib), fnStartsWith, Local(asset, uberIdx, "S_Lang"), StrConst("zh"), ByteConst(1))));

        void EmitBiText(string tag, string zh, string en, string localName = "S_Lbl")
        {
            asm.Emit(Let(Local(asset, uberIdx, localName), StrConst(en)));
            asm.JumpIfNot($"{tag}_t", Local(asset, uberIdx, "S_IsZh"));
            asm.Emit(Let(Local(asset, uberIdx, localName), UniStrConst(zh)));
            asm.Label($"{tag}_t");
        }

        void EmitHeader(string tag, int style, string zh, string en)
        {
            EmitBiText(tag, zh, en);
            asm.Emit(LetObj(Local(asset, uberIdx, "S_Hdr"),
                CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsHeaderRow), new EX_NoObject())));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
                Local(asset, uberIdx, "S_Hdr"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp,
                Local(asset, uberIdx, "S_Hdr"), NameConst(asset, "HeaderStyle"), IntConst(style)));
            asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
                CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_Hdr"))));
        }

        void EmitSwatchButton(string tag, string zh, string en, int grp, float w, float h,
            float r, float g, float b, float r2 = 0f, float g2 = 0f, float b2 = 0f,
            bool isDual = false, int actionType = 0, int slotIdx = 0)
        {
            if (zh.Length > 0 || en.Length > 0)
                EmitBiText(tag, zh, en);
            else
                asm.Emit(Let(Local(asset, uberIdx, "S_Lbl"), StrConst("")));

            asm.Emit(LetObj(Local(asset, uberIdx, "S_SwBtn"),
                CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsSwatchBtn), new EX_NoObject())));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "bDualSwatch"), isDual ? (KismetExpression)new EX_True() : new EX_False()));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "TargetGroup"), IntConst(grp)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "ActionType"), IntConst(actionType)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "SlotIdx"), IntConst(slotIdx)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "BtnWidth"), FloatConst(w)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "BtnHeight"), FloatConst(h)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "PickR"), FloatConst(r)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "PickG"), FloatConst(g)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "PickB"), FloatConst(b)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "Pick2R"), FloatConst(r2)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "Pick2G"), FloatConst(g2)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "Pick2B"), FloatConst(b2)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetObjProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "ParentPage"), new EX_Self()));
            asm.Emit(CallOn(asset, Local(asset, uberIdx, "S_SwBtn"), fnSwatchStyle));
            asm.Emit(LetObj(Local(asset, uberIdx, "S_PSlot"),
                CallOn(asset, Local(asset, uberIdx, "S_SwBox"), fnPanelAddChild, Local(asset, uberIdx, "S_SwBtn"))));
        }

        // Helper: emit top-right floating mode-switch pill (ActionType = 1, 0px vertical cost inside Overlay_Root!)
        void EmitModeSwitchBtn(string tag, string zh, string en)
        {
            EmitBiText(tag, zh, en);
            asm.Emit(LetObj(Local(asset, uberIdx, "S_Btn"),
                CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsRowBtn), new EX_NoObject())));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
                Local(asset, uberIdx, "S_Btn"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp,
                Local(asset, uberIdx, "S_Btn"), NameConst(asset, "ActionType"), IntConst(1)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetObjProp,
                Local(asset, uberIdx, "S_Btn"), NameConst(asset, "ParentPage"), new EX_Self()));
            asm.Emit(CallOn(asset, Local(asset, uberIdx, "S_Btn"), fnApplyLabel));
            asm.Emit(LetObj(Local(asset, uberIdx, "S_HSlot"),
                CallOn(asset, Inst(asset, clsIdx, "HBox_TopRight"), fnAddChildHBox, Local(asset, uberIdx, "S_Btn"))));
        }

        // Branch on bOverlayMode: false (default) = Classic Mod Hub Loadout View, true = Overlay Console
        asm.JumpIfNot("classicViewMode", Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "bOverlayMode")));
        asm.Jump("overlayConsoleMode");

        // =====================================================================
        // Branch A (Default): Classic Mod Hub Loadout View + 0px-height top-right pill
        // =====================================================================
        asm.Label("classicViewMode");
        EmitModeSwitchBtn("btnToOv", "浮窗模式", "Overlay Mode");

        // Ensure LoadoutDataRef initialized once
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "LoadoutDataRef"))));
        asm.JumpIfNot("cvSpawnLD", Local(asset, uberIdx, "S_Cond"));
        asm.Jump("cvGather");
        asm.Label("cvSpawnLD");
        asm.Emit(LetObj(Local(asset, uberIdx, "S_BaseObj"),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnSpawnObj, ObjConst(clsLoadoutData), new EX_Self())));
        asm.Emit(LetObj(Inst(asset, clsIdx, "LoadoutDataRef"),
            DynCast(clsLoadoutData, Local(asset, uberIdx, "S_BaseObj"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "LoadoutDataRef"))));
        asm.JumpIfNot("uiDone", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "LoadoutDataRef"), fnLdInit));

        // Gather all active player builds (same 4-per-row chunked layout as v1.1.0 + multi-player lobby scrolling)
        asm.Label("cvGather");
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrClear, Local(asset, uberIdx, "S_AllBuilds")));
        asm.Emit(LetObj(Local(asset, uberIdx, "S_GameState"),
            CallOn(asset, ObjConst(cdoGameFuncLib), fnGetFsdGameState, new EX_Self())));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "S_GameState"))));
        asm.JumpIfNot("uiDone", Local(asset, uberIdx, "S_Cond"));

        asm.Emit(Let(Local(asset, uberIdx, "S_Len"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen,
                Ctx(asset, Local(asset, uberIdx, "S_GameState"), Inst(asset, clsFsdGameState, "ActivePlayerCharacters")))));
        asm.Emit(Let(Local(asset, uberIdx, "S_Idx"), new EX_IntZero()));
        asm.Label("cvCharLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "S_Idx"), Local(asset, uberIdx, "S_Len"))));
        asm.JumpIfNot("cvBuildRows", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            Ctx(asset, Local(asset, uberIdx, "S_GameState"), Inst(asset, clsFsdGameState, "ActivePlayerCharacters")),
            Local(asset, uberIdx, "S_Idx"), Local(asset, uberIdx, "S_Char")));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "S_Char"))));
        asm.JumpIfNot("cvCharNext", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(LetObj(Local(asset, uberIdx, "S_PS"),
            DynCast(clsFsdPlayerState, CallOn(asset, Local(asset, uberIdx, "S_Char"), fnGetPS))));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "S_PS"))));
        asm.JumpIfNot("cvCharNext", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "LoadoutDataRef"), fnBuildFromPS,
            Local(asset, uberIdx, "S_PS"), Local(asset, uberIdx, "S_Build")));
        asm.Emit(Let(Local(asset, uberIdx, "S_Dummy"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrAdd, Local(asset, uberIdx, "S_AllBuilds"), Local(asset, uberIdx, "S_Build"))));
        asm.Label("cvCharNext");
        asm.Emit(Let(Local(asset, uberIdx, "S_Idx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "S_Idx"), new EX_IntOne())));
        asm.Jump("cvCharLoop");

        asm.Label("cvBuildRows");
        asm.Emit(Let(Local(asset, uberIdx, "S_Len"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen, Local(asset, uberIdx, "S_AllBuilds"))));
        asm.Emit(Let(Local(asset, uberIdx, "S_Idx"), new EX_IntZero()));
        asm.Label("cvRowLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "S_Idx"), Local(asset, uberIdx, "S_Len"))));
        asm.JumpIfNot("uiDone", Local(asset, uberIdx, "S_Cond"));

        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrClear, Local(asset, uberIdx, "S_ChunkBuilds")));
        asm.Emit(Let(Local(asset, uberIdx, "S_ChunkCnt"), new EX_IntZero()));
        asm.Label("cvChunkFill");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "S_ChunkCnt"), IntConst(4))));
        asm.JumpIfNot("cvEmitRow", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "S_Idx"), Local(asset, uberIdx, "S_Len"))));
        asm.JumpIfNot("cvEmitRow", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            Local(asset, uberIdx, "S_AllBuilds"), Local(asset, uberIdx, "S_Idx"), Local(asset, uberIdx, "S_Build")));
        asm.Emit(Let(Local(asset, uberIdx, "S_Dummy"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrAdd, Local(asset, uberIdx, "S_ChunkBuilds"), Local(asset, uberIdx, "S_Build"))));
        asm.Emit(Let(Local(asset, uberIdx, "S_Idx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "S_Idx"), new EX_IntOne())));
        asm.Emit(Let(Local(asset, uberIdx, "S_ChunkCnt"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "S_ChunkCnt"), new EX_IntOne())));
        asm.Jump("cvChunkFill");

        asm.Label("cvEmitRow");
        asm.Emit(LetObj(Local(asset, uberIdx, "S_RowWidget"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsLoadoutPlayers), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnSetArrProp,
            Local(asset, uberIdx, "S_RowWidget"), NameConst(asset, "Builds"), Local(asset, uberIdx, "S_ChunkBuilds")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "S_RowWidget"), NameConst(asset, "ShowNames"), new EX_True()));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "S_RowWidget"), NameConst(asset, "bForceFullClassic"), new EX_True()));
        asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
            CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_RowWidget"))));
        asm.Jump("cvRowLoop");

        // =====================================================================
        // Branch B: Overlay Settings Console + top-right switch back pill
        // =====================================================================
        asm.Label("overlayConsoleMode");
        EmitModeSwitchBtn("btnToHub", "返回查看", "Mod Hub View");

        // UI2 Top Header Block (clean, zero parenthetical clutter)
        EmitHeader("hdrTitle", 0, "Better Build Inspector  v2.0.7", "Better Build Inspector  v2.0.7");

        // Section 1: Basic Settings
        EmitHeader("secBasic", 1, "基本设置", "Basic Settings");

        // Hotkey Row (UInputKeySelector, zero-modifier clean init!)
        EmitBiText("lblKey", "浮层快捷键", "Overlay Hotkey");
        asm.Emit(LetObj(Local(asset, uberIdx, "S_KeyRow"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsKeyRow), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
            Local(asset, uberIdx, "S_KeyRow"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
        asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
            CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_KeyRow"))));
        asm.Emit(LetObj(Inst(asset, clsIdx, "RefKeySel"),
            Ctx(asset, Local(asset, uberIdx, "S_KeyRow"), Inst(asset, clsKeyRow, "InputKeySelector_0"))));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefKeySel"), fnSetAllowMod, new EX_False()));
        asm.Emit(Let(Local(asset, uberIdx, "S_Key"),
            Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "Hotkey"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoInputLib), fnKeyIsValid, Local(asset, uberIdx, "S_Key"))));
        asm.JumpIfNot("initDefKey", Local(asset, uberIdx, "S_Cond"));
        asm.Jump("applyInitKey");
        asm.Label("initDefKey");
        asm.Emit(Let(Local(asset, uberIdx, "S_Key"), KeyConst(asset, structKey, "CapsLock")));
        asm.Label("applyInitKey");
        EmitSetCleanKey("RefKeySel");

        // Cursor Toggle Hotkey Row (UInputKeySelector, default MiddleMouseButton)
        EmitBiText("lblCurKey", "光标切换快捷键", "Cursor Toggle Key");
        asm.Emit(LetObj(Local(asset, uberIdx, "S_KeyRow"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsKeyRow), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
            Local(asset, uberIdx, "S_KeyRow"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
        asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
            CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_KeyRow"))));
        asm.Emit(LetObj(Inst(asset, clsIdx, "RefCursorKeySel"),
            Ctx(asset, Local(asset, uberIdx, "S_KeyRow"), Inst(asset, clsKeyRow, "InputKeySelector_0"))));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefCursorKeySel"), fnSetAllowMod, new EX_False()));
        asm.Emit(Let(Local(asset, uberIdx, "S_Key"),
            Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "CursorKey"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoInputLib), fnKeyIsValid, Local(asset, uberIdx, "S_Key"))));
        asm.JumpIfNot("initDefCurKey", Local(asset, uberIdx, "S_Cond"));
        asm.Jump("applyInitCurKey");
        asm.Label("initDefCurKey");
        asm.Emit(Let(Local(asset, uberIdx, "S_Key"), KeyConst(asset, structKey, "MiddleMouseButton")));
        asm.Label("applyInitCurKey");
        EmitSetCleanKey("RefCursorKeySel");

        // Trigger Mode Row (0 = Hold, 1 = Toggle)
        EmitBiText("lblTrig", "快捷键触发方式", "Hotkey Trigger Mode");
        EmitBiText("trgOpt0", "按住显示", "Hold", "S_Opt0");
        EmitBiText("trgOpt1", "按键切换", "Toggle", "S_Opt1");
        asm.Emit(LetObj(Local(asset, uberIdx, "S_ModeRow"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsModeRow), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
            Local(asset, uberIdx, "S_ModeRow"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
        asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
            CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_ModeRow"))));
        asm.Emit(LetObj(Inst(asset, clsIdx, "RefComboTrigger"),
            Ctx(asset, Local(asset, uberIdx, "S_ModeRow"), Inst(asset, clsModeRow, "ComboBox_Mode"))));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefComboTrigger"), fnComboAdd, Local(asset, uberIdx, "S_Opt0")));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefComboTrigger"), fnComboAdd, Local(asset, uberIdx, "S_Opt1")));
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"), new EX_IntZero()));
        asm.JumpIfNot("setTrgIdx", Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "bToggleMode")));
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"), new EX_IntOne()));
        asm.Label("setTrgIdx");
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefComboTrigger"), fnComboSetIdx, Local(asset, uberIdx, "S_ModeIdx")));

        // Display Mode Row
        EmitBiText("lblMode", "加点显示模式", "Upgrade Display Mode");
        EmitBiText("opt0", "简略", "Compact", "S_Opt0");
        EmitBiText("opt1", "全部", "Full", "S_Opt1");
        asm.Emit(LetObj(Local(asset, uberIdx, "S_ModeRow"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsModeRow), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
            Local(asset, uberIdx, "S_ModeRow"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
        asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
            CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_ModeRow"))));
        asm.Emit(LetObj(Inst(asset, clsIdx, "RefComboMode"),
            Ctx(asset, Local(asset, uberIdx, "S_ModeRow"), Inst(asset, clsModeRow, "ComboBox_Mode"))));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefComboMode"), fnComboAdd, Local(asset, uberIdx, "S_Opt0")));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefComboMode"), fnComboAdd, Local(asset, uberIdx, "S_Opt1")));
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"), IntConst(1)));
        asm.JumpIfNot("setModeIdx", Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "bCompactMode")));
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"), new EX_IntZero()));
        asm.Label("setModeIdx");
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefComboMode"), fnComboSetIdx, Local(asset, uberIdx, "S_ModeIdx")));

        // Section 2: Appearance & Visual Style (dynamically expands matching presets & color controls!)
        EmitHeader("secColor", 1, "外观与视觉风格", "Appearance & Visual Style");

        // Clear optional Bg2 reference so Solid Glass mode never polls stale widgets
        asm.Emit(LetObj(Inst(asset, clsIdx, "RefBg2R"), new EX_NoObject()));

        // Resolve VisualStyle (clamp removed >=3 back to 0; legacy save migration: if VisualStyle==0 && bAuroraBreathing==true -> 1)
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"),
            Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "VisualStyle"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "S_ModeIdx"), IntConst(3))));
        asm.JumpIfNot("visClamp0", Local(asset, uberIdx, "S_Cond"));
        asm.Jump("visMigChk");
        asm.Label("visClamp0");
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"), new EX_IntZero()));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp,
            Local(asset, uberIdx, "S_Settings"), NameConst(asset, "VisualStyle"), Local(asset, uberIdx, "S_ModeIdx")));
        asm.Label("visMigChk");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "S_ModeIdx"), new EX_IntZero())));
        asm.JumpIfNot("visStyleReady", Local(asset, uberIdx, "S_Cond"));
        asm.JumpIfNot("visStyleReady", Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "bAuroraBreathing")));
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"), new EX_IntOne()));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp,
            Local(asset, uberIdx, "S_Settings"), NameConst(asset, "VisualStyle"), Local(asset, uberIdx, "S_ModeIdx")));
        asm.Label("visStyleReady");

        // 2a-0) Visual Style Selector (0=Static Aurora, 1=Breathing Aurora, 2=Solid Glass)
        EmitBiText("lblVisMode", "浮窗视觉风格", "Overlay Visual Style");
        asm.Emit(LetObj(Local(asset, uberIdx, "S_ModeRow"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsModeRow), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
            Local(asset, uberIdx, "S_ModeRow"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
        asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
            CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_ModeRow"))));
        asm.Emit(LetObj(Inst(asset, clsIdx, "RefComboVisual"),
            Ctx(asset, Local(asset, uberIdx, "S_ModeRow"), Inst(asset, clsModeRow, "ComboBox_Mode"))));
        var visOptions = new (string Tag, string Zh, string En)[]
        {
            ("vis0", "静态极光渐变", "Static Aurora"),
            ("vis1", "呼吸极光流光", "Breathing Aurora"),
            ("vis2", "纯色毛玻璃",   "Solid Glass"),
        };
        foreach (var (vTag, vZh, vEn) in visOptions)
        {
            EmitBiText(vTag, vZh, vEn, "S_Opt0");
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefComboVisual"), fnComboAdd, Local(asset, uberIdx, "S_Opt0")));
        }
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefComboVisual"), fnComboSetIdx, Local(asset, uberIdx, "S_ModeIdx")));

        // 8 quick-pick swatches attached under every color row
        var quickSwatches = new (float R, float G, float B)[]
        {
            (0.06f, 0.56f, 0.58f), // Aurora Teal
            (0.11f, 0.69f, 0.46f), // Emerald
            (0.23f, 0.52f, 0.92f), // Ice Blue
            (0.54f, 0.22f, 0.84f), // Aurora Violet
            (0.84f, 0.23f, 0.38f), // Crimson
            (0.94f, 0.72f, 0.19f), // Amber Gold
            (0.11f, 0.14f, 0.22f), // Midnight Slate
            (0.95f, 0.94f, 0.90f), // Warm Ivory
        };

        void EmitColorRow(string tag, string zh, string en, string grp, int grpId, string propR, string propG, string propB)
        {
            EmitBiText(tag, zh, en);
            asm.Emit(LetObj(Local(asset, uberIdx, "S_ColRow"),
                CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsColorRow), new EX_NoObject())));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
                Local(asset, uberIdx, "S_ColRow"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
            asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
                CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_ColRow"))));

            asm.Emit(LetObj(Inst(asset, clsIdx, $"Ref{grp}R"), Ctx(asset, Local(asset, uberIdx, "S_ColRow"), Inst(asset, clsColorRow, "Slider_R"))));
            asm.Emit(LetObj(Inst(asset, clsIdx, $"Ref{grp}G"), Ctx(asset, Local(asset, uberIdx, "S_ColRow"), Inst(asset, clsColorRow, "Slider_G"))));
            asm.Emit(LetObj(Inst(asset, clsIdx, $"Ref{grp}B"), Ctx(asset, Local(asset, uberIdx, "S_ColRow"), Inst(asset, clsColorRow, "Slider_B"))));
            asm.Emit(LetObj(Inst(asset, clsIdx, $"Ref{grp}SpR"), Ctx(asset, Local(asset, uberIdx, "S_ColRow"), Inst(asset, clsColorRow, "Spin_R"))));
            asm.Emit(LetObj(Inst(asset, clsIdx, $"Ref{grp}SpG"), Ctx(asset, Local(asset, uberIdx, "S_ColRow"), Inst(asset, clsColorRow, "Spin_G"))));
            asm.Emit(LetObj(Inst(asset, clsIdx, $"Ref{grp}SpB"), Ctx(asset, Local(asset, uberIdx, "S_ColRow"), Inst(asset, clsColorRow, "Spin_B"))));
            asm.Emit(LetObj(Inst(asset, clsIdx, $"Ref{grp}Prev"), Ctx(asset, Local(asset, uberIdx, "S_ColRow"), Inst(asset, clsColorRow, "Border_Preview"))));

            EmitPushColorGroupToUI(grp,
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, propR)),
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, propG)),
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, propB)));

            // Populate 8 clickable quick-pick color swatches directly underneath
            asm.Emit(LetObj(Local(asset, uberIdx, "S_SwBox"),
                Ctx(asset, Local(asset, uberIdx, "S_ColRow"), Inst(asset, clsColorRow, "HorizontalBox_Swatches"))));
            for (int i = 0; i < quickSwatches.Length; i++)
                EmitSwatchButton($"{tag}_sw{i}", "", "", grpId, 34f, 22f, quickSwatches[i].R, quickSwatches[i].G, quickSwatches[i].B);
        }

        // Compact unified preset palette: pure-color swatches (no text!) + dynamic custom presets + [+] Add + [-] Delete Mode
        void EmitPresetRow(string tag, string zh, string en, int grpId, bool isDual, (string Tag, float R1, float G1, float B1, float R2, float G2, float B2)[] presets)
        {
            EmitBiText(tag, zh, en);
            asm.Emit(LetObj(Local(asset, uberIdx, "S_PresetRow"),
                CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsPresetRow), new EX_NoObject())));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
                Local(asset, uberIdx, "S_PresetRow"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
            asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
                CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_PresetRow"))));
            asm.Emit(LetObj(Local(asset, uberIdx, "S_SwBox"),
                Ctx(asset, Local(asset, uberIdx, "S_PresetRow"), Inst(asset, clsPresetRow, "HorizontalBox_Presets"))));

            // Load current VisualStyle's HiddenSysMask into S_Mask
            asm.Emit(Let(Local(asset, uberIdx, "S_Mask"), new EX_IntZero()));
            for (int mi = 0; mi < 5; mi++)
            {
                asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                    CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "S_ModeIdx"), IntConst(mi))));
                asm.JumpIfNot($"{tag}_mnext{mi}", Local(asset, uberIdx, "S_Cond"));
                asm.Emit(Let(Local(asset, uberIdx, "S_Mask"),
                    Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, $"HiddenSysMask{mi}"))));
                asm.Jump($"{tag}_mready");
                asm.Label($"{tag}_mnext{mi}");
            }
            asm.Label($"{tag}_mready");

            // 1) System presets (skip any hidden bit; show compact 'x' only when delete mode is active)
            for (int pi = 0; pi < presets.Length; pi++)
            {
                var p = presets[pi];
                int bit = 1 << pi;
                asm.Emit(Let(Local(asset, uberIdx, "S_Bit"),
                    CallOn(asset, ObjConst(cdoMathLib), fnBitAnd, Local(asset, uberIdx, "S_Mask"), IntConst(bit))));
                asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                    CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "S_Bit"), new EX_IntZero())));
                asm.JumpIfNot($"{tag}_skip{pi}", Local(asset, uberIdx, "S_Cond"));

                asm.Emit(Let(Local(asset, uberIdx, "S_Lbl"), StrConst("")));
                asm.JumpIfNot($"{tag}_lblok{pi}", Inst(asset, clsIdx, "bPresetDeleteMode"));
                asm.Emit(Let(Local(asset, uberIdx, "S_Lbl"), StrConst("x")));
                asm.Label($"{tag}_lblok{pi}");

                asm.Emit(LetObj(Local(asset, uberIdx, "S_SwBtn"),
                    CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsSwatchBtn), new EX_NoObject())));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "bDualSwatch"), isDual ? (KismetExpression)new EX_True() : new EX_False()));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "TargetGroup"), IntConst(grpId)));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "ActionType"), new EX_IntZero()));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "SlotIdx"), IntConst(bit)));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "BtnWidth"), FloatConst(28f)));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "BtnHeight"), FloatConst(20f)));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "PickR"), FloatConst(p.R1)));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "PickG"), FloatConst(p.G1)));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "PickB"), FloatConst(p.B1)));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "Pick2R"), FloatConst(p.R2)));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "Pick2G"), FloatConst(p.G2)));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "Pick2B"), FloatConst(p.B2)));
                asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetObjProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "ParentPage"), new EX_Self()));
                asm.Emit(CallOn(asset, Local(asset, uberIdx, "S_SwBtn"), fnSwatchStyle));
                asm.Emit(LetObj(Local(asset, uberIdx, "S_PSlot"),
                    CallOn(asset, Local(asset, uberIdx, "S_SwBox"), fnPanelAddChild, Local(asset, uberIdx, "S_SwBtn"))));
                asm.Label($"{tag}_skip{pi}");
            }

            // 2) User-added dynamic custom presets (appended inline right after system presets!)
            asm.Emit(Let(Local(asset, uberIdx, "S_Len"),
                CallOn(asset, ObjConst(cdoArrLib), fnArrLen,
                    Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "CustBgR")))));
            asm.Emit(Let(Local(asset, uberIdx, "S_Idx"), new EX_IntZero()));
            asm.Label($"{tag}_custLoop");
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "S_Idx"), Local(asset, uberIdx, "S_Len"))));
            asm.JumpIfNot($"{tag}_custDone", Local(asset, uberIdx, "S_Cond"));

            var custReadSpecs = new (string ArrProp, string LocalF)[]
            {
                ("CustBgR", "S_F1"), ("CustBgG", "S_F2"), ("CustBgB", "S_F3"),
                ("CustBg2R", "S_F4"), ("CustBg2G", "S_F5"), ("CustBg2B", "S_F6"),
                ("CustAccR", "S_F7"), ("CustAccG", "S_F8"), ("CustAccB", "S_F9"),
            };
            foreach (var (ap, lf) in custReadSpecs)
            {
                asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
                    Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, ap)),
                    Local(asset, uberIdx, "S_Idx"), Local(asset, uberIdx, lf)));
            }
            asm.Emit(Let(Local(asset, uberIdx, "S_Lbl"), StrConst("")));
            asm.JumpIfNot($"{tag}_clblok", Inst(asset, clsIdx, "bPresetDeleteMode"));
            asm.Emit(Let(Local(asset, uberIdx, "S_Lbl"), StrConst("x")));
            asm.Label($"{tag}_clblok");

            asm.Emit(LetObj(Local(asset, uberIdx, "S_SwBtn"),
                CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsSwatchBtn), new EX_NoObject())));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "bDualSwatch"), isDual ? (KismetExpression)new EX_True() : new EX_False()));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "TargetGroup"), IntConst(3)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "ActionType"), IntConst(1)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "SlotIdx"), Local(asset, uberIdx, "S_Idx")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "BtnWidth"), FloatConst(28f)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "BtnHeight"), FloatConst(20f)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "PickR"), Local(asset, uberIdx, "S_F1")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "PickG"), Local(asset, uberIdx, "S_F2")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "PickB"), Local(asset, uberIdx, "S_F3")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "Pick2R"), Local(asset, uberIdx, "S_F4")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "Pick2G"), Local(asset, uberIdx, "S_F5")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "Pick2B"), Local(asset, uberIdx, "S_F6")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "PickAccR"), Local(asset, uberIdx, "S_F7")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "PickAccG"), Local(asset, uberIdx, "S_F8")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "PickAccB"), Local(asset, uberIdx, "S_F9")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetObjProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "ParentPage"), new EX_Self()));
            asm.Emit(CallOn(asset, Local(asset, uberIdx, "S_SwBtn"), fnSwatchStyle));
            asm.Emit(LetObj(Local(asset, uberIdx, "S_PSlot"),
                CallOn(asset, Local(asset, uberIdx, "S_SwBox"), fnPanelAddChild, Local(asset, uberIdx, "S_SwBtn"))));

            asm.Emit(Let(Local(asset, uberIdx, "S_Idx"),
                CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "S_Idx"), new EX_IntOne())));
            asm.Jump($"{tag}_custLoop");
            asm.Label($"{tag}_custDone");

            // 3) [+] Add current color button & [-] Delete mode toggle button
            EmitSwatchButton($"{tag}_add", "+", "+", 0, 26f, 20f, 0.16f, 0.46f, 0.56f, 0f, 0f, 0f, false, 2, 0);
            asm.JumpIfNot($"{tag}_delOff", Inst(asset, clsIdx, "bPresetDeleteMode"));
            EmitSwatchButton($"{tag}_delOn", "OK", "OK", 0, 32f, 20f, 0.78f, 0.18f, 0.18f, 0f, 0f, 0f, false, 3, 0);
            asm.Jump($"{tag}_delDone");
            asm.Label($"{tag}_delOff");
            EmitSwatchButton($"{tag}_delBtn", "-", "-", 0, 26f, 20f, 0.28f, 0.28f, 0.32f, 0f, 0f, 0f, false, 3, 0);
            asm.Label($"{tag}_delDone");
        }

        // Dynamic palette & color rows per VisualStyle:
        //   2 = Solid Glass (single color preset + Background Color only)
        //   0/1 = Aurora Static/Breathing (dual-tone frosted glass presets + Tone A + Tone B)
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "S_ModeIdx"), IntConst(2))));
        asm.JumpIfNot("visAuroraColors", Local(asset, uberIdx, "S_Cond"));
        EmitPresetRow("lblPreSolid", "纯色预设", "Solid Presets", 0, false, new (string, float, float, float, float, float, float)[]
        {
            ("sol0", 0.09f, 0.10f, 0.12f, 0f, 0f, 0f),
            ("sol1", 0.12f, 0.18f, 0.25f, 0f, 0f, 0f),
            ("sol2", 0.24f, 0.20f, 0.14f, 0f, 0f, 0f),
            ("sol3", 0.18f, 0.11f, 0.28f, 0f, 0f, 0f),
            ("sol4", 0.13f, 0.21f, 0.15f, 0f, 0f, 0f),
            ("sol5", 0.22f, 0.34f, 0.44f, 0f, 0f, 0f),
        });
        EmitColorRow("colSolBg", "背景纯色", "Background Color", "Bg", 0, "BgR", "BgG", "BgB");
        asm.Jump("visAfterColors");

        asm.Label("visAuroraColors");
        EmitPresetRow("lblPre", "极光双色预设", "Aurora Presets", 3, true, new (string, float, float, float, float, float, float)[]
        {
            ("pre0", 0.06f, 0.56f, 0.58f,  0.26f, 0.12f, 0.44f),
            ("pre1", 0.54f, 0.18f, 0.58f,  0.13f, 0.18f, 0.40f),
            ("pre2", 0.53f, 0.44f, 0.24f,  0.13f, 0.16f, 0.23f),
            ("pre3", 0.07f, 0.49f, 0.38f,  0.05f, 0.13f, 0.24f),
            ("pre4", 0.66f, 0.15f, 0.30f,  0.12f, 0.09f, 0.27f),
            ("pre5", 0.45f, 0.68f, 0.82f,  0.18f, 0.30f, 0.52f),
        });
        EmitColorRow("colBg",  "极光主色调 A", "Aurora Tone A", "Bg",  0, "BgR", "BgG", "BgB");
        EmitColorRow("colBg2", "极光副色调 B", "Aurora Tone B", "Bg2", 1, "Bg2R", "Bg2G", "Bg2B");

        asm.Label("visAfterColors");
        EmitColorRow("colAcc", "文本与高亮色调", "Text Color", "Acc", 2, "AccentR", "AccentG", "AccentB");

        // 2c) Opacity & Overlay Scale Sliders (normalized Slider + integer % SpinBox)
        void EmitNormSliderRow(string tag, string zh, string en, string slRef, string spRef, string prop, float minVal, float span, float defVal, float minValid)
        {
            EmitBiText(tag, zh, en);
            asm.Emit(LetObj(Local(asset, uberIdx, "S_SliderRow"),
                CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsSliderRow), new EX_NoObject())));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
                Local(asset, uberIdx, "S_SliderRow"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
            asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
                CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_SliderRow"))));
            asm.Emit(LetObj(Inst(asset, clsIdx, slRef),
                Ctx(asset, Local(asset, uberIdx, "S_SliderRow"), Inst(asset, clsSliderRow, "Slider_Val"))));
            asm.Emit(LetObj(Inst(asset, clsIdx, spRef),
                Ctx(asset, Local(asset, uberIdx, "S_SliderRow"), Inst(asset, clsSliderRow, "Spin_Pct"))));
            asm.Emit(Let(Local(asset, uberIdx, "S_F1"),
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, prop))));
            asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
                CallOn(asset, ObjConst(cdoMathLib), fnLessF, Local(asset, uberIdx, "S_F1"), FloatConst(minValid))));
            asm.JumpIfNot($"{tag}_ok", Local(asset, uberIdx, "S_Cond"));
            asm.Emit(Let(Local(asset, uberIdx, "S_F1"), FloatConst(defVal)));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
                Local(asset, uberIdx, "S_Settings"), NameConst(asset, prop), Local(asset, uberIdx, "S_F1")));
            asm.Label($"{tag}_ok");
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, slRef), fnSliderSet,
                CallOn(asset, ObjConst(cdoMathLib), fnDivF,
                    CallOn(asset, ObjConst(cdoMathLib), fnSubF, Local(asset, uberIdx, "S_F1"), FloatConst(minVal)),
                    FloatConst(span))));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, spRef), fnSpinSet,
                CallOn(asset, ObjConst(cdoMathLib), fnConvIntToF,
                    CallOn(asset, ObjConst(cdoMathLib), fnRound,
                        CallOn(asset, ObjConst(cdoMathLib), fnMulF, Local(asset, uberIdx, "S_F1"), FloatConst(100.0f))))));
        }

        EmitNormSliderRow("lblAlpha", "浮窗透明度", "Overlay Opacity", "RefBgAlpha", "RefAlphaSpin", "BgAlpha", 0.10f, 0.85f, DefBgAlpha, 0.08f);
        EmitNormSliderRow("lblScale", "浮窗缩放大小", "Overlay Scale", "RefScaleSlider", "RefScaleSpin", "OverlayScale", 0.60f, 0.80f, DefOverlayScale, 0.50f);

        // Section 3: Display Items (clean labels, zero parentheses)
        EmitHeader("secItems", 1, "显示项目", "Display Items");

        var checkUiSpecs = new (string RefProp, string SaveProp, string Zh, string En, string Tag)[]
        {
            ("RefChkWeapons", "bShowWeapons", "展示主 / 副武器", "Show Primary & Secondary Weapons", "uiW"),
            ("RefChkTools",   "bShowTools",   "展示探险装备",    "Show Traversal, Class & Flare Tools", "uiT"),
            ("RefChkGrenade", "bShowGrenade", "展示手雷",        "Show Grenade", "uiG"),
            ("RefChkArmor",   "bShowArmor",   "展示护甲",        "Show Armor", "uiA"),
            ("RefChkPickaxe", "bShowPickaxe", "展示镐子",        "Show Pickaxe", "uiP"),
            ("RefChkPerks",   "bShowPerks",   "展示特长",        "Show Perks", "uiK"),
        };
        foreach (var (refP, saveP, zh, en, tag) in checkUiSpecs)
        {
            EmitBiText(tag, zh, en);
            asm.Emit(LetObj(Local(asset, uberIdx, "S_ChkRow"),
                CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsCheckRow), new EX_NoObject())));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
                Local(asset, uberIdx, "S_ChkRow"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
            asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
                CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_ChkRow"))));
            asm.Emit(LetObj(Inst(asset, clsIdx, refP),
                Ctx(asset, Local(asset, uberIdx, "S_ChkRow"), Inst(asset, clsCheckRow, "CheckBox_0"))));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, refP), fnChkSetChecked,
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, saveP))));
        }

        // Bottom UI2 orange Reset Defaults button
        EmitBiText("lblRst", "恢复默认设置", "Reset to Defaults");
        asm.Emit(LetObj(Local(asset, uberIdx, "S_Btn"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsRowBtn), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
            Local(asset, uberIdx, "S_Btn"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetObjProp,
            Local(asset, uberIdx, "S_Btn"), NameConst(asset, "ParentPage"), new EX_Self()));
        asm.Emit(CallOn(asset, Local(asset, uberIdx, "S_Btn"), fnApplyLabel));
        asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
            CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_Btn"))));

        asm.Emit(LetBool(Inst(asset, clsIdx, "bPageOpen"), new EX_True()));

        asm.Label("uiDone");
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        uint initOff = asm.GetLabelOffset("initEntry");
        uint closedOff = asm.GetLabelOffset("closedEntry");
        uint pickOff = asm.GetLabelOffset("pickEntry");
        uint toggleOff = asm.GetLabelOffset("toggleModeEntry");
        uint resetOff = asm.GetLabelOffset("resetEntry");
        uint syncOff = asm.GetLabelOffset("syncEntry");
        uint refreshOff = asm.GetLabelOffset("refreshEntry");

        ((EX_IntConst)((EX_LocalFinalFunction)onInitFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)initOff;
        ((EX_IntConst)((EX_LocalFinalFunction)hubOpenedFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)refreshOff;
        ((EX_IntConst)((EX_LocalFinalFunction)hubClosedFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)closedOff;

        AddCustomEvent(asset, clsExp, hubOpenedFunc, clsIdx, uberIdx, "RefreshSettingsUI", refreshOff);
        AddCustomEvent(asset, clsExp, hubOpenedFunc, clsIdx, uberIdx, "ToggleViewMode", toggleOff);
        AddCustomEvent(asset, clsExp, hubOpenedFunc, clsIdx, uberIdx, "ResetDefaults", resetOff);
        AddCustomEvent(asset, clsExp, hubOpenedFunc, clsIdx, uberIdx, "SyncSettingsFromUI", syncOff);
        AddCustomEvent(asset, clsExp, hubOpenedFunc, clsIdx, uberIdx, "ApplyPickedColor", pickOff);

        foreach (var st in new[] { structTimerHandle, structKey, structChord, structLinearColor, structBiBuild })
        {
            if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == st.Index))
                uberFunc.SerializationBeforeSerializationDependencies.Add(st);
        }
        SyncFunctionDeps(uberFunc, clsSettingsSave, clsStateMgr, cdoStateMgr, fnGetState, fnRegState,
            clsHeaderRow, clsKeyRow, clsPresetRow, clsSwatchBtn, clsColorRow, clsSliderRow, clsModeRow, clsCheckRow, clsRowBtn,
            fnApplyLabel, fnSwatchStyle,
            clsLoadoutData, fnLdInit, fnBuildFromPS, clsLoadoutPlayers, structBiBuild,
            clsFsdGameState, clsFsdPlayerState, clsPlayerChar, cdoGameFuncLib, fnGetFsdGameState, fnGetPS,
            cdoArrLib, fnArrLen, fnArrGet, fnArrAdd, fnArrRemove, fnArrClear, fnSetArrProp,
            clsObject, clsGameplayStatics, cdoGameplayStatics, clsSysLib, cdoSysLib, clsMathLib, cdoMathLib,
            clsStrLib, cdoStrLib, clsIntlLib, cdoIntlLib, clsInputLib, cdoInputLib, clsWidgetBpLib, cdoWidgetBpLib,
            clsVBox, clsVBoxSlot, clsHBox, clsHBoxSlot, clsPanelWidget, clsPanelSlot, clsInputKeySel, clsSlider, clsSpinBox, clsBorder, clsCombo, clsCheckBox,
            structTimerHandle, structKey, structChord, structLinearColor,
            fnLoadGame, fnCreateSave, fnSaveGame, fnSpawnObj, fnSetTimer, fnIsValid,
            fnSetIntProp, fnSetFloatProp, fnSetBoolProp, fnSetStrProp, fnSetObjProp, fnSetStructProp,
            fnMulF, fnAddF, fnSubF, fnDivF, fnAbs, fnRound, fnConvIntToF, fnMakeColor, fnNeqF, fnLessF, fnGreaterF,
            fnNeqBool, fnNotBool, fnEqInt, fnNeqInt, fnAddInt, fnLessInt, fnBitAnd, fnBitOr, fnStartsWith, fnGetCurrLang, fnKeyIsValid, fnEqKey,
            fnCreateWidget, fnAddChildVBox, fnSetVBoxHAlign, fnAddChildHBox, fnPanelAddChild,
            fnSetSelKey, fnSetAllowMod, fnGetIsSelecting, fnSliderGet, fnSliderSet, fnSpinGet, fnSpinSet, fnSetBrushColor,
            fnComboAdd, fnComboSetIdx, fnComboGetIdx, fnChkIsChecked, fnChkSetChecked);
        SyncExportDeps(clsExp, clsHBox, clsLoadoutData, clsInputKeySel, clsSlider, clsSpinBox, clsBorder, clsCombo, clsCheckBox);

        foreach (var n in new[] { "BoolProperty", "IntProperty", "FloatProperty", "StrProperty", "ObjectProperty", "ArrayProperty", "StructProperty", "ByteProperty", "TimerHandle", "Key", "InputChord", "LinearColor", "Margin", "EHorizontalAlignment", "EVerticalAlignment", "HAlign_Fill", "HAlign_Right", "VAlign_Fill", "VAlign_Top" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "LoadoutPage.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath} (init=@{initOff}, refresh=@{refreshOff}, toggle=@{toggleOff}, sync=@{syncOff}, pick=@{pickOff}, reset=@{resetOff})");
    }
}
