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
        var clsHBoxSlot = EnsureClass(asset, "/Script/UMG", "HorizontalBoxSlot");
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
        var fnEqInt = EnsureFunction(asset, clsMathLib, "EqualEqual_IntInt");
        var fnStartsWith = EnsureFunction(asset, clsStrLib, "StartsWith");
        var fnGetCurrLang = EnsureFunction(asset, clsIntlLib, "GetCurrentLanguage");
        var fnKeyIsValid = EnsureFunction(asset, clsInputLib, "Key_IsValid");
        var fnEqKey = EnsureFunction(asset, clsInputLib, "EqualEqual_KeyKey");
        var fnCreateWidget = EnsureFunction(asset, clsWidgetBpLib, "Create");
        var fnAddChildVBox = EnsureFunction(asset, clsVBox, "AddChildToVerticalBox");
        var fnAddChildHBox = EnsureFunction(asset, clsHBox, "AddChildToHorizontalBox");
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
        var clsProps = clsExp.LoadedProperties.ToList();
        clsProps.Add(MakeBoolProp(asset, "bPageOpen"));
        clsProps.Add(MakeGenericProp(asset, "IntProperty", "PickedGroup", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickedR", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickedG", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickedB", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "Picked2R", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "Picked2G", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "Picked2B", 4, editNumFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefKeySel", clsInputKeySel, widgetFlags));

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
        clsProps.Add(MakeObjectProp(asset, clsIdx, "RefComboAurora", clsCombo, widgetFlags));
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
            MakeObjectProp(asset, uberIdx, "S_SwBox", clsHBox, widgetFlags),
            MakeStructProp(asset, "S_Key", structKey, 24),
            MakeStructProp(asset, "S_SavedKey", structKey, 24),
            MakeStructProp(asset, "S_Chord", structChord, 32),
            MakeStructProp(asset, "S_CleanChord", structChord, 32),
            MakeStructProp(asset, "S_Color", structLinearColor, 16),
            MakeGenericProp(asset, "FloatProperty", "S_F1", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_F2", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_F3", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_SpVal", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_SavedF", 4, objFlags),
            MakeGenericProp(asset, "FloatProperty", "S_Diff", 4, objFlags),
            MakeGenericProp(asset, "IntProperty", "S_ModeIdx", 4, objFlags),
            MakeBoolProp(asset, "S_Cond"),
            MakeBoolProp(asset, "S_IsZh"),
            MakeBoolProp(asset, "S_Dirty"),
            MakeBoolProp(asset, "S_BoolVal"),
            MakeGenericProp(asset, "StrProperty", "S_Lang", 16, strFlags),
            MakeGenericProp(asset, "StrProperty", "S_Lbl", 16, strFlags),
            MakeGenericProp(asset, "StrProperty", "S_Opt0", 16, strFlags),
            MakeGenericProp(asset, "StrProperty", "S_Opt1", 16, strFlags),
        };
        uberFunc.FunctionFlags |= EFunctionFlags.FUNC_HasDefaults;

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));

        // Helper: set clean zero-modifier FInputChord onto RefKeySel from S_Key
        void EmitSetCleanHotkey()
        {
            // S_CleanChord is a local FInputChord zero-initialized by UE4 Ubergraph (bShift/bCtrl/bAlt/bCmd == 0)
            asm.Emit(Let(StructMember(asset, structChord, "Key", Local(asset, uberIdx, "S_CleanChord")),
                Local(asset, uberIdx, "S_Key")));
            asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefKeySel"), fnSetSelKey, Local(asset, uberIdx, "S_CleanChord")));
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
        asm.Emit(Let(Local(asset, uberIdx, "S_Timer"),
            CallOn(asset, ObjConst(cdoSysLib), fnSetTimer,
                new EX_Self(), StrConst("SyncSettingsFromUI"), FloatConst(0.05f), new EX_True(), FloatConst(0.1f), FloatConst(0.0f))));
        asm.Emit(Ret(new EX_Nothing()));

        // HubPageClosed: disable sync & clear children
        asm.Label("closedEntry");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPageOpen"), new EX_False()));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), "ClearChildren"));
        asm.Emit(Ret(new EX_Nothing()));

        // ApplyPickedColor: invoked by SettingsSwatchBtn (TargetGroup 0=BgA, 1=BgB, 2=Accent, 3=Aurora Dual-Tone Preset)
        asm.Label("pickEntry");
        EmitEnsureSettings(asset, asm, uberIdx, cdoStateMgr, fnGetState, fnRegState,
            cdoGameplayStatics, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, clsSettingsSave,
            "S_BaseObj", "S_Settings", "S_Cond", "pkSet");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "S_Settings"))));
        asm.JumpIfNot("pickDone", Local(asset, uberIdx, "S_Cond"));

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

        // Group 3: Dual-Tone Aurora Preset (updates BOTH Tone A & Tone B!)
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
        EmitPushColorGroupToUI("Bg2", Inst(asset, clsIdx, "Picked2R"), Inst(asset, clsIdx, "Picked2G"), Inst(asset, clsIdx, "Picked2B"));

        asm.Label("pkSave");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnSaveGame, Local(asset, uberIdx, "S_Settings"), StrConst(SaveSlotName), new EX_IntZero())));
        asm.Label("pickDone");
        asm.Emit(Ret(new EX_Nothing()));

        // ResetDefaults: restore all fields in BI_SettingsSave, save to slot, rebuild UI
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
        foreach (var bp in new[] { "bCompactMode", "bShowWeapons", "bShowTools", "bShowGrenade", "bShowArmor", "bShowPickaxe", "bShowPerks" })
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp, Local(asset, uberIdx, "S_Settings"), NameConst(asset, bp), new EX_True()));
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
        asm.JumpIfNot("syBg", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, Inst(asset, clsIdx, "RefKeySel"), fnGetIsSelecting)));
        asm.JumpIfNot("syKeyRead", Local(asset, uberIdx, "S_Cond"));
        asm.Jump("syBg");
        asm.Label("syKeyRead");
        asm.Emit(Let(Local(asset, uberIdx, "S_Chord"),
            Ctx(asset, Inst(asset, clsIdx, "RefKeySel"), Inst(asset, clsInputKeySel, "SelectedKey"))));
        asm.Emit(Let(Local(asset, uberIdx, "S_Key"),
            StructMember(asset, structChord, "Key", Local(asset, uberIdx, "S_Chord"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoInputLib), fnKeyIsValid, Local(asset, uberIdx, "S_Key"))));
        asm.JumpIfNot("syBg", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "S_SavedKey"),
            Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "Hotkey"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoInputLib), fnEqKey, Local(asset, uberIdx, "S_Key"), Local(asset, uberIdx, "S_SavedKey"))));
        asm.JumpIfNot("syKeySave", Local(asset, uberIdx, "S_Cond"));
        asm.Jump("syBg");
        asm.Label("syKeySave");
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStructProp,
            Local(asset, uberIdx, "S_Settings"), NameConst(asset, "Hotkey"), Local(asset, uberIdx, "S_Key")));
        // Re-apply clean zero-modifier chord so RefKeySel NEVER shows Alt+/Cmd+/Ctrl+!
        EmitSetCleanHotkey();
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
        EmitSyncNormSlider("syScale", "syAurora", "RefScaleSlider", "RefScaleSpin", "OverlayScale", 0.60f, 0.80f);

        // 3a) Sync Aurora Effect ComboBox (0 = Static Gradient, 1 = Breathing Aurora)
        asm.Label("syAurora");
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "RefComboAurora"))));
        asm.JumpIfNot("syMode", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"), CallOn(asset, Inst(asset, clsIdx, "RefComboAurora"), fnComboGetIdx)));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_BoolVal"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "S_ModeIdx"), new EX_IntOne())));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnNeqBool, Local(asset, uberIdx, "S_BoolVal"),
                Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "bAuroraBreathing")))));
        asm.JumpIfNot("syMode", Local(asset, uberIdx, "S_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "S_Settings"), NameConst(asset, "bAuroraBreathing"), Local(asset, uberIdx, "S_BoolVal")));
        asm.Emit(LetBool(Local(asset, uberIdx, "S_Dirty"), new EX_True()));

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
            float r, float g, float b, float r2 = 0f, float g2 = 0f, float b2 = 0f)
        {
            if (zh.Length > 0 || en.Length > 0)
                EmitBiText(tag, zh, en);
            else
                asm.Emit(Let(Local(asset, uberIdx, "S_Lbl"), StrConst("")));

            asm.Emit(LetObj(Local(asset, uberIdx, "S_SwBtn"),
                CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsSwatchBtn), new EX_NoObject())));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
            asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp, Local(asset, uberIdx, "S_SwBtn"), NameConst(asset, "TargetGroup"), IntConst(grp)));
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
            asm.Emit(LetObj(Local(asset, uberIdx, "S_HSlot"),
                CallOn(asset, Local(asset, uberIdx, "S_SwBox"), fnAddChildHBox, Local(asset, uberIdx, "S_SwBtn"))));
        }

        // UI2 Top Header Block (clean, zero parenthetical clutter)
        EmitHeader("hdrTitle", 0, "Better Build Inspector  v2.0", "Better Build Inspector  v2.0");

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
        EmitSetCleanHotkey();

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

        // Section 2: Appearance & Aurora Dual-Tone Gradient + Independent Text Color + Opacity + Scale
        EmitHeader("secColor", 1, "外观与极光配色", "Appearance & Aurora Colors");

        // 2a-0) Aurora Effect Mode Row (0 = Static Vertical Gradient, 1 = Breathing Aurora)
        EmitBiText("lblAuroraMode", "极光光效", "Aurora Effect");
        EmitBiText("aurOpt0", "静态渐变", "Static Gradient", "S_Opt0");
        EmitBiText("aurOpt1", "呼吸流光", "Breathing Aurora", "S_Opt1");
        asm.Emit(LetObj(Local(asset, uberIdx, "S_ModeRow"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsModeRow), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
            Local(asset, uberIdx, "S_ModeRow"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
        asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
            CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_ModeRow"))));
        asm.Emit(LetObj(Inst(asset, clsIdx, "RefComboAurora"),
            Ctx(asset, Local(asset, uberIdx, "S_ModeRow"), Inst(asset, clsModeRow, "ComboBox_Mode"))));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefComboAurora"), fnComboAdd, Local(asset, uberIdx, "S_Opt0")));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefComboAurora"), fnComboAdd, Local(asset, uberIdx, "S_Opt1")));
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"), new EX_IntZero()));
        asm.JumpIfNot("setAurIdx", Ctx(asset, Local(asset, uberIdx, "S_Settings"), Inst(asset, clsSettingsSave, "bAuroraBreathing")));
        asm.Emit(Let(Local(asset, uberIdx, "S_ModeIdx"), new EX_IntOne()));
        asm.Label("setAurIdx");
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "RefComboAurora"), fnComboSetIdx, Local(asset, uberIdx, "S_ModeIdx")));

        // 2a) Aurora Dual-Tone Preset Palette Row (6 one-click presets, crisp 110x32 pills)
        EmitBiText("lblPre", "极光双色预设", "Aurora Presets");
        asm.Emit(LetObj(Local(asset, uberIdx, "S_PresetRow"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsPresetRow), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetStrProp,
            Local(asset, uberIdx, "S_PresetRow"), NameConst(asset, "LabelText"), Local(asset, uberIdx, "S_Lbl")));
        asm.Emit(LetObj(Local(asset, uberIdx, "S_VSlot"),
            CallOn(asset, Inst(asset, clsIdx, "VerticalBox_2"), fnAddChildVBox, Local(asset, uberIdx, "S_PresetRow"))));
        asm.Emit(LetObj(Local(asset, uberIdx, "S_SwBox"),
            Ctx(asset, Local(asset, uberIdx, "S_PresetRow"), Inst(asset, clsPresetRow, "HorizontalBox_Presets"))));

        var auroraPresets = new (string Tag, string Zh, string En, float R1, float G1, float B1, float R2, float G2, float B2)[]
        {
            ("pre0", "极光青紫", "Teal-Violet",  0.06f, 0.56f, 0.58f,  0.26f, 0.12f, 0.44f),
            ("pre1", "紫夜星云", "Nebula",       0.54f, 0.18f, 0.58f,  0.13f, 0.18f, 0.40f),
            ("pre2", "晨曦微光", "Dawn Glow",    0.53f, 0.44f, 0.24f,  0.13f, 0.16f, 0.23f),
            ("pre3", "深海翡翠", "Deep Jade",    0.07f, 0.49f, 0.38f,  0.05f, 0.13f, 0.24f),
            ("pre4", "绯红极夜", "Crimson",      0.66f, 0.15f, 0.30f,  0.12f, 0.09f, 0.27f),
            ("pre5", "霜雪冰蓝", "Frost Ice",    0.45f, 0.68f, 0.82f,  0.18f, 0.30f, 0.52f),
        };
        foreach (var p in auroraPresets)
            EmitSwatchButton(p.Tag, p.Zh, p.En, 3, 110f, 32f, p.R1, p.G1, p.B1, p.R2, p.G2, p.B2);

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

        // 2b) 3 Independent Color Rows (clean labels, zero parentheses)
        EmitColorRow("colBg",  "极光主色调 A", "Aurora Tone A",  "Bg",  0, "BgR", "BgG", "BgB");
        EmitColorRow("colBg2", "极光副色调 B", "Aurora Tone B",  "Bg2", 1, "Bg2R", "Bg2G", "Bg2B");
        EmitColorRow("colAcc", "文本与高亮色调", "Text Color",    "Acc", 2, "AccentR", "AccentG", "AccentB");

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
        uint resetOff = asm.GetLabelOffset("resetEntry");
        uint syncOff = asm.GetLabelOffset("syncEntry");
        uint refreshOff = asm.GetLabelOffset("refreshEntry");

        ((EX_IntConst)((EX_LocalFinalFunction)onInitFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)initOff;
        ((EX_IntConst)((EX_LocalFinalFunction)hubOpenedFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)refreshOff;
        ((EX_IntConst)((EX_LocalFinalFunction)hubClosedFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)closedOff;

        AddCustomEvent(asset, clsExp, hubOpenedFunc, clsIdx, uberIdx, "RefreshSettingsUI", refreshOff);
        AddCustomEvent(asset, clsExp, hubOpenedFunc, clsIdx, uberIdx, "ResetDefaults", resetOff);
        AddCustomEvent(asset, clsExp, hubOpenedFunc, clsIdx, uberIdx, "SyncSettingsFromUI", syncOff);
        AddCustomEvent(asset, clsExp, hubOpenedFunc, clsIdx, uberIdx, "ApplyPickedColor", pickOff);

        foreach (var st in new[] { structTimerHandle, structKey, structChord, structLinearColor })
        {
            if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == st.Index))
                uberFunc.SerializationBeforeSerializationDependencies.Add(st);
        }
        SyncFunctionDeps(uberFunc, clsSettingsSave, clsStateMgr, cdoStateMgr, fnGetState, fnRegState,
            clsHeaderRow, clsKeyRow, clsPresetRow, clsSwatchBtn, clsColorRow, clsSliderRow, clsModeRow, clsCheckRow, clsRowBtn,
            fnApplyLabel, fnSwatchStyle,
            clsObject, clsGameplayStatics, cdoGameplayStatics, clsSysLib, cdoSysLib, clsMathLib, cdoMathLib,
            clsStrLib, cdoStrLib, clsIntlLib, cdoIntlLib, clsInputLib, cdoInputLib, clsWidgetBpLib, cdoWidgetBpLib,
            clsVBox, clsVBoxSlot, clsHBox, clsHBoxSlot, clsInputKeySel, clsSlider, clsSpinBox, clsBorder, clsCombo, clsCheckBox,
            structTimerHandle, structKey, structChord, structLinearColor,
            fnLoadGame, fnCreateSave, fnSaveGame, fnSetTimer, fnIsValid,
            fnSetIntProp, fnSetFloatProp, fnSetBoolProp, fnSetStrProp, fnSetObjProp, fnSetStructProp,
            fnMulF, fnAddF, fnSubF, fnDivF, fnAbs, fnRound, fnConvIntToF, fnMakeColor, fnNeqF, fnLessF, fnGreaterF,
            fnNeqBool, fnEqInt, fnStartsWith, fnGetCurrLang, fnKeyIsValid, fnEqKey, fnCreateWidget, fnAddChildVBox, fnAddChildHBox,
            fnSetSelKey, fnSetAllowMod, fnGetIsSelecting, fnSliderGet, fnSliderSet, fnSpinGet, fnSpinSet, fnSetBrushColor,
            fnComboAdd, fnComboSetIdx, fnComboGetIdx, fnChkIsChecked, fnChkSetChecked);
        SyncExportDeps(clsExp, clsInputKeySel, clsSlider, clsSpinBox, clsBorder, clsCombo, clsCheckBox);

        foreach (var n in new[] { "BoolProperty", "IntProperty", "FloatProperty", "StrProperty", "ObjectProperty", "StructProperty", "TimerHandle", "Key", "InputChord", "LinearColor" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "LoadoutPage.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath} (init=@{initOff}, refresh=@{refreshOff}, sync=@{syncOff}, pick=@{pickOff}, reset=@{resetOff})");
    }
}
