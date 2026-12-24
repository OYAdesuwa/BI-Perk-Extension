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

public static class ColorPickerBuilder
{
    // Helper to create a brand-new NormalExport (Slot or Widget) inside a UAsset cloned from ItemTooltip
    private static int AppendExport(UAsset asset, NormalExport template, string objName, FPackageIndex outer,
        FPackageIndex clsIdx, FPackageIndex tplIdx, List<PropertyData> data, params FPackageIndex[] extraCreateDeps)
    {
        var exp = new NormalExport(asset, Array.Empty<byte>())
        {
            ObjectName = FName.FromString(asset, objName),
            OuterIndex = outer,
            ClassIndex = clsIdx,
            SuperIndex = new FPackageIndex(0),
            TemplateIndex = tplIdx,
            ObjectFlags = template.ObjectFlags,
            bForcedExport = template.bForcedExport,
            bNotForClient = template.bNotForClient,
            bNotForServer = template.bNotForServer,
            PackageGuid = Guid.Empty,
            PackageFlags = template.PackageFlags,
            bNotAlwaysLoadedForEditorGame = template.bNotAlwaysLoadedForEditorGame,
            bIsAsset = false,
            Data = data,
            CreateBeforeCreateDependencies = new List<FPackageIndex> { outer },
            SerializationBeforeCreateDependencies = new List<FPackageIndex> { clsIdx, tplIdx },
            CreateBeforeSerializationDependencies = new List<FPackageIndex> { outer },
            SerializationBeforeSerializationDependencies = new List<FPackageIndex>(),
            Extras = Array.Empty<byte>(),
        };
        foreach (var d in extraCreateDeps)
        {
            if (d.Index != 0 && !exp.CreateBeforeSerializationDependencies.Any(x => x.Index == d.Index))
                exp.CreateBeforeSerializationDependencies.Add(d);
        }
        asset.Exports.Add(exp);
        return asset.Exports.Count - 1;
    }

    // =========================================================================
    // 1. SettingsSwatchBtn.uasset (Reusable clickable color swatch / Aurora preset pill)
    //    Cloned from CharacterSelectWidget.uasset (reuses its compiled Button_0.OnClicked!)
    //    OnClicked -> writes PickedGroup/R/G/B/R2/G2/B2 to ParentPage & calls ApplyPickedColor
    // =========================================================================
    public static void BuildSettingsSwatchBtn(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "CharacterSelectWidget.uasset"), EngineVersion.VER_UE4_27);
        asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/SettingsSwatchBtn");
        asset.PackageGuid = Guid.NewGuid();

        var uberFunc = (FunctionExport)asset.Exports[0];
        var clickFunc = (FunctionExport)asset.Exports[1];
        var onInitFunc = (FunctionExport)asset.Exports[9];
        var clsExp = (ClassExport)asset.Exports[15];
        var cdoExp = (NormalExport)asset.Exports[16];
        var clsIdx = FPackageIndex.FromExport(15);
        var uberIdx = FPackageIndex.FromExport(0);

        uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_SettingsSwatchBtn");
        clsExp.ObjectName = FName.FromString(asset, "SettingsSwatchBtn_C");
        cdoExp.ObjectName = FName.FromString(asset, "Default__SettingsSwatchBtn_C");
        FixFuncMap(asset, clsExp, "ExecuteUbergraph_CharacterSelectWidget", "ExecuteUbergraph_SettingsSwatchBtn");

        EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
        EnsureEnum(asset, "/Script/SlateCore", "EHorizontalAlignment");
        EnsureEnum(asset, "/Script/SlateCore", "EVerticalAlignment");

        var widgetTree = (NormalExport)asset.Exports[33];
        SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(30); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(30) });

        var sizeBox0 = (NormalExport)asset.Exports[30];
        sizeBox0.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "WidthOverride" or "HeightOverride" or "MinDesiredWidth" or "MinDesiredHeight" or "MaxDesiredWidth" or "bOverride_MaxDesiredWidth" or "bOverride_MinDesiredWidth" or "bOverride_WidthOverride" or "bOverride_HeightOverride" or "RenderTransform");
        sizeBox0.Data.Add(new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 28f });
        sizeBox0.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_WidthOverride")) { Value = true });
        sizeBox0.Data.Add(new FloatPropertyData(FName.FromString(asset, "HeightOverride")) { Value = 20f });
        sizeBox0.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_HeightOverride")) { Value = true });
        SetPropertyValue(sizeBox0, "bIsVariable", p => { ((BoolPropertyData)p).Value = true; return true; },
            () => new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        SetPropertyValue(cdoExp, "bHasScriptImplementedTick", p => { ((BoolPropertyData)p).Value = false; return true; },
            () => new BoolPropertyData(FName.FromString(asset, "bHasScriptImplementedTick")) { Value = false });

        var sbSlot0 = (NormalExport)asset.Exports[31];
        SetPropertyValue(sbSlot0, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(17); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(17) });
        sbSlot0.Data.RemoveAll(p => p.Name.ToString() == "Padding");
        sbSlot0.Data.Add(MakeMarginProp(asset, "Padding", 1f, 1f, 1f, 1f));

        var btn0 = (NormalExport)asset.Exports[17];
        btn0.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "BackgroundColor" or "Visibility");
        btn0.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(31) });
        btn0.Data.Add(MakeLinearColorProp(asset, "BackgroundColor", 0.25f, 0.65f, 0.85f, 1.0f));

        // Add UOverlay inside Button_0 so dual-tone swatches show a crisp 4px bottom secondary-color bar without any text!
        var clsOverlay = EnsureClass(asset, "/Script/UMG", "Overlay");
        var cdoOverlay = EnsureCdo(asset, "/Script/UMG", "Overlay");
        var clsOverlaySlot = EnsureClass(asset, "/Script/UMG", "OverlaySlot");
        var cdoOverlaySlot = EnsureCdo(asset, "/Script/UMG", "OverlaySlot");
        var clsSizeBox = EnsureClass(asset, "/Script/UMG", "SizeBox");
        var cdoSizeBox = EnsureCdo(asset, "/Script/UMG", "SizeBox");
        var clsSizeBoxSlot = EnsureClass(asset, "/Script/UMG", "SizeBoxSlot");
        var cdoSizeBoxSlot = EnsureCdo(asset, "/Script/UMG", "SizeBoxSlot");
        var clsBorder = EnsureClass(asset, "/Script/UMG", "Border");
        var cdoBorder = EnsureCdo(asset, "/Script/UMG", "Border");
        EnsureEnum(asset, "/Script/UMG", "ESlateVisibility");

        int ovIdx = AppendExport(asset, btn0, "Overlay_Sw", FPackageIndex.FromExport(33), clsOverlay, cdoOverlay, new List<PropertyData>());
        int ovSlotTxtIdx = AppendExport(asset, btn0, "OverlaySlot_Txt", FPackageIndex.FromExport(ovIdx), clsOverlaySlot, cdoOverlaySlot, new List<PropertyData>());
        int ovSlotSubIdx = AppendExport(asset, btn0, "OverlaySlot_Sub", FPackageIndex.FromExport(ovIdx), clsOverlaySlot, cdoOverlaySlot, new List<PropertyData>());
        int sbSubIdx = AppendExport(asset, btn0, "SizeBox_Sub", FPackageIndex.FromExport(33), clsSizeBox, cdoSizeBox, new List<PropertyData>());
        int sbSubSlotIdx = AppendExport(asset, btn0, "SizeBoxSlot_Sub", FPackageIndex.FromExport(sbSubIdx), clsSizeBoxSlot, cdoSizeBoxSlot, new List<PropertyData>());
        int bdrSubIdx = AppendExport(asset, btn0, "Border_Sub", FPackageIndex.FromExport(33), clsBorder, cdoBorder, new List<PropertyData>());

        var btnSlot0 = (NormalExport)asset.Exports[18];
        SetPropertyValue(btnSlot0, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(ovIdx); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(ovIdx) });
        btnSlot0.Data.RemoveAll(p => p.Name.ToString() is "HorizontalAlignment" or "VerticalAlignment" or "Padding");
        btnSlot0.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Fill"));
        btnSlot0.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Fill"));
        btnSlot0.Data.Add(MakeMarginProp(asset, "Padding", 0f, 0f, 0f, 0f));

        var ovSw = (NormalExport)asset.Exports[ovIdx];
        ovSw.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(18) });
        ovSw.Data.Add(new ArrayPropertyData(FName.FromString(asset, "Slots"))
        {
            ArrayType = FName.FromString(asset, "ObjectProperty"),
            Value = new PropertyData[]
            {
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(ovSlotSubIdx) },
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(ovSlotTxtIdx) }
            }
        });

        var ovSlotSub = (NormalExport)asset.Exports[ovSlotSubIdx];
        ovSlotSub.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(ovIdx) });
        ovSlotSub.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(sbSubIdx) });
        ovSlotSub.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Fill"));
        ovSlotSub.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Bottom"));

        var sbSub = (NormalExport)asset.Exports[sbSubIdx];
        sbSub.Data.Add(new FloatPropertyData(FName.FromString(asset, "HeightOverride")) { Value = 5f });
        sbSub.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_HeightOverride")) { Value = true });
        sbSub.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(ovSlotSubIdx) });
        sbSub.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });
        sbSub.Data.Add(new EnumPropertyData(FName.FromString(asset, "Visibility"))
        {
            EnumType = FName.FromString(asset, "ESlateVisibility"),
            Value = FName.FromString(asset, "ESlateVisibility::Collapsed")
        });
        sbSub.Data.Add(new ArrayPropertyData(FName.FromString(asset, "Slots"))
        {
            ArrayType = FName.FromString(asset, "ObjectProperty"),
            Value = new PropertyData[] { new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(sbSubSlotIdx) } }
        });

        var sbSubSlot = (NormalExport)asset.Exports[sbSubSlotIdx];
        sbSubSlot.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(sbSubIdx) });
        sbSubSlot.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(bdrSubIdx) });
        sbSubSlot.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Fill"));
        sbSubSlot.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Fill"));

        var bdrSub = (NormalExport)asset.Exports[bdrSubIdx];
        bdrSub.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(sbSubSlotIdx) });
        bdrSub.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });
        bdrSub.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.25f, 0.12f, 0.44f, 1.0f));
        bdrSub.Data.Add(MakeMarginProp(asset, "Padding", 0f, 0f, 0f, 0f));

        var ovSlotTxt = (NormalExport)asset.Exports[ovSlotTxtIdx];
        ovSlotTxt.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(ovIdx) });
        ovSlotTxt.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(32) });
        ovSlotTxt.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Center"));
        ovSlotTxt.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));

        var text0 = (NormalExport)asset.Exports[32];
        text0.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "ColorAndOpacity" or "Visibility");
        text0.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(ovSlotTxtIdx) });
        text0.Data.Add(MakeSlateColorProp(asset, "ColorAndOpacity", 0.98f, 0.98f, 1.0f, 1.0f));
        SetPropertyValue(text0, "bIsVariable", p => { ((BoolPropertyData)p).Value = true; return true; },
            () => new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var clsObject = EnsureClass(asset, "/Script/CoreUObject", "Object");
        var clsWidget = EnsureClass(asset, "/Script/UMG", "Widget");
        var clsButton = EnsureClass(asset, "/Script/UMG", "Button");
        var clsTextBlock = EnsureClass(asset, "/Script/UMG", "TextBlock");
        var clsSysLib = EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary");
        var cdoSysLib = EnsureCdo(asset, "/Script/Engine", "KismetSystemLibrary");
        var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
        var cdoMathLib = EnsureCdo(asset, "/Script/Engine", "KismetMathLibrary");
        var clsTextLib = EnsureClass(asset, "/Script/Engine", "KismetTextLibrary");
        var cdoTextLib = EnsureCdo(asset, "/Script/Engine", "KismetTextLibrary");
        var structLinearColor = EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        var structVec2 = EnsureScriptStruct(asset, "/Script/CoreUObject", "Vector2D");

        var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
        var fnSetIntProp = EnsureFunction(asset, clsSysLib, "SetIntPropertyByName");
        var fnSetFloatProp = EnsureFunction(asset, clsSysLib, "SetFloatPropertyByName");
        var fnMakeColor = EnsureFunction(asset, clsMathLib, "MakeColor");
        var fnGreaterF = EnsureFunction(asset, clsMathLib, "Greater_FloatFloat");
        var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");
        var fnSetBgColor = EnsureFunction(asset, clsButton, "SetBackgroundColor");
        var fnSetBorderColor = EnsureFunction(asset, clsBorder, "SetBrushColor");
        var fnSetVisibility = EnsureFunction(asset, clsWidget, "SetVisibility");
        var fnSetW = EnsureFunction(asset, clsSizeBox, "SetWidthOverride");
        var fnSetH = EnsureFunction(asset, clsSizeBox, "SetHeightOverride");
        var fnSetRenderScale = EnsureFunction(asset, clsWidget, "SetRenderScale");

        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
        var objFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var editNumFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | objFlags;
        var editBoolFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor;
        var widgetEditFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | objFlags | EPropertyFlags.CPF_InstancedReference;
        var editStrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        var clsProps = clsExp.LoadedProperties.ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "SizeBox_0"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "SizeBox_0", clsSizeBox, instWidgetFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "TextBlock_0"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "TextBlock_0", clsTextBlock, instWidgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "SizeBox_Sub", clsSizeBox, instWidgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "Border_Sub", clsBorder, instWidgetFlags));
        clsProps.Add(MakeGenericProp(asset, "StrProperty", "LabelText", 16, editStrFlags));
        clsProps.Add(MakeBoolProp(asset, "bDualSwatch", editBoolFlags));
        clsProps.Add(MakeGenericProp(asset, "IntProperty", "TargetGroup", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "IntProperty", "ActionType", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "IntProperty", "SlotIdx", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "BtnWidth", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "BtnHeight", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickR", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickG", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickB", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "Pick2R", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "Pick2G", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "Pick2B", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickAccR", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickAccG", 4, editNumFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "PickAccB", 4, editNumFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "ParentPage", clsObject, widgetEditFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeBoolProp(asset, "SW_Cond"),
            MakeStructProp(asset, "SW_Col", structLinearColor, 16),
            MakeGenericProp(asset, "TextProperty", "SW_Text", 24, EPropertyFlags.CPF_None),
        };
        uberFunc.FunctionFlags |= EFunctionFlags.FUNC_HasDefaults;

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));

        // ApplyStyle: apply swatch color, crisp 0.56x scaled label text (~13.5pt), and optional width/height
        asm.Label("styleEntry");
        asm.Emit(Let(Local(asset, uberIdx, "SW_Text"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Inst(asset, clsIdx, "LabelText"))));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlock_0"), "SetText", Local(asset, uberIdx, "SW_Text")));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "TextBlock_0"), fnSetRenderScale,
            new EX_StructConst
            {
                Struct = structVec2,
                StructSize = 8,
                Value = new KismetExpression[] { FloatConst(0.56f), FloatConst(0.56f) }
            }));
        asm.Emit(Let(Local(asset, uberIdx, "SW_Col"),
            CallOn(asset, ObjConst(cdoMathLib), fnMakeColor,
                Inst(asset, clsIdx, "PickR"), Inst(asset, clsIdx, "PickG"), Inst(asset, clsIdx, "PickB"), FloatConst(1.0f))));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Button_0"), fnSetBgColor, Local(asset, uberIdx, "SW_Col")));
        // Dual-tone bottom bar when bDualSwatch == true
        asm.JumpIfNot("swSubHide", Inst(asset, clsIdx, "bDualSwatch"));
        asm.Emit(Let(Local(asset, uberIdx, "SW_Col"),
            CallOn(asset, ObjConst(cdoMathLib), fnMakeColor,
                Inst(asset, clsIdx, "Pick2R"), Inst(asset, clsIdx, "Pick2G"), Inst(asset, clsIdx, "Pick2B"), FloatConst(1.0f))));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_Sub"), fnSetBorderColor, Local(asset, uberIdx, "SW_Col")));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "SizeBox_Sub"), fnSetVisibility, ByteConst(3)));
        asm.Jump("swCheckW");
        asm.Label("swSubHide");
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "SizeBox_Sub"), fnSetVisibility, ByteConst(1)));

        asm.Label("swCheckW");
        asm.Emit(LetBool(Local(asset, uberIdx, "SW_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterF, Inst(asset, clsIdx, "BtnWidth"), FloatConst(1.0f))));
        asm.JumpIfNot("chkH", Local(asset, uberIdx, "SW_Cond"));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "SizeBox_0"), fnSetW, Inst(asset, clsIdx, "BtnWidth")));
        asm.Label("chkH");
        asm.Emit(LetBool(Local(asset, uberIdx, "SW_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterF, Inst(asset, clsIdx, "BtnHeight"), FloatConst(1.0f))));
        asm.JumpIfNot("styleDone", Local(asset, uberIdx, "SW_Cond"));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "SizeBox_0"), fnSetH, Inst(asset, clsIdx, "BtnHeight")));
        asm.Label("styleDone");
        asm.Emit(Ret(new EX_Nothing()));

        // OnClicked -> pass picked values + ActionType + SlotIdx to ParentPage & invoke ApplyPickedColor
        asm.Label("clickEntry");
        asm.Emit(LetBool(Local(asset, uberIdx, "SW_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "ParentPage"))));
        asm.JumpIfNot("clickDone", Local(asset, uberIdx, "SW_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp,
            Inst(asset, clsIdx, "ParentPage"), NameConst(asset, "PickedGroup"), Inst(asset, clsIdx, "TargetGroup")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp,
            Inst(asset, clsIdx, "ParentPage"), NameConst(asset, "PickedAction"), Inst(asset, clsIdx, "ActionType")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetIntProp,
            Inst(asset, clsIdx, "ParentPage"), NameConst(asset, "PickedSlot"), Inst(asset, clsIdx, "SlotIdx")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
            Inst(asset, clsIdx, "ParentPage"), NameConst(asset, "PickedR"), Inst(asset, clsIdx, "PickR")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
            Inst(asset, clsIdx, "ParentPage"), NameConst(asset, "PickedG"), Inst(asset, clsIdx, "PickG")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
            Inst(asset, clsIdx, "ParentPage"), NameConst(asset, "PickedB"), Inst(asset, clsIdx, "PickB")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
            Inst(asset, clsIdx, "ParentPage"), NameConst(asset, "Picked2R"), Inst(asset, clsIdx, "Pick2R")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
            Inst(asset, clsIdx, "ParentPage"), NameConst(asset, "Picked2G"), Inst(asset, clsIdx, "Pick2G")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
            Inst(asset, clsIdx, "ParentPage"), NameConst(asset, "Picked2B"), Inst(asset, clsIdx, "Pick2B")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
            Inst(asset, clsIdx, "ParentPage"), NameConst(asset, "PickedAccR"), Inst(asset, clsIdx, "PickAccR")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
            Inst(asset, clsIdx, "ParentPage"), NameConst(asset, "PickedAccG"), Inst(asset, clsIdx, "PickAccG")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetFloatProp,
            Inst(asset, clsIdx, "ParentPage"), NameConst(asset, "PickedAccB"), Inst(asset, clsIdx, "PickAccB")));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "ParentPage"), "ApplyPickedColor"));
        asm.Label("clickDone");
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        uint styleOff = asm.GetLabelOffset("styleEntry");
        uint clickOff = asm.GetLabelOffset("clickEntry");

        ((EX_IntConst)((EX_LocalFinalFunction)clickFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)clickOff;
        ((EX_IntConst)((EX_LocalFinalFunction)onInitFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)styleOff;
        foreach (int idx in new[] { 2, 3, 4, 5, 6, 7, 8, 10 })
        {
            var f = (FunctionExport)asset.Exports[idx];
            f.ScriptBytecode = new KismetExpression[]
            {
                new EX_Return { ReturnExpression = new EX_Nothing() },
                new EX_EndOfScript()
            };
        }
        AddCustomEvent(asset, clsExp, onInitFunc, clsIdx, uberIdx, "ApplyStyle", styleOff);

        foreach (var st in new[] { structLinearColor, structVec2 })
        {
            if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == st.Index))
                uberFunc.SerializationBeforeSerializationDependencies.Add(st);
        }
        SyncFunctionDeps(uberFunc, clsObject, clsWidget, clsSizeBox, clsBorder, clsButton, clsTextBlock, cdoSysLib, fnIsValid, fnSetIntProp, fnSetFloatProp,
            cdoMathLib, fnMakeColor, fnGreaterF, cdoTextLib, fnConvStrToText, fnSetBgColor, fnSetBorderColor, fnSetVisibility, fnSetW, fnSetH, fnSetRenderScale, structLinearColor, structVec2);
        SyncExportDeps(clsExp, clsSizeBox, clsBorder, clsTextBlock, clsObject);

        foreach (var n in new[] { "BoolProperty", "IntProperty", "FloatProperty", "StrProperty", "TextProperty", "ObjectProperty", "ArrayProperty", "StructProperty", "EnumProperty", "ByteProperty", "LinearColor", "Vector2D", "SlateColor", "Margin", "ESlateVisibility", "EHorizontalAlignment", "EVerticalAlignment", "HAlign_Center", "HAlign_Fill", "VAlign_Center", "VAlign_Fill", "VAlign_Bottom" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "SettingsSwatchBtn.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath} (style=@{styleOff}, click=@{clickOff})");
    }

    // =========================================================================
    // 2. SettingsPresetRow.uasset (Label + HorizontalBox_Presets for 6 Aurora dual-tone preset pills)
    // =========================================================================
    public static void BuildSettingsPresetRow(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "ItemTooltip.uasset"), EngineVersion.VER_UE4_27);
        asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/SettingsPresetRow");
        asset.PackageGuid = Guid.NewGuid();

        var uberFunc = (FunctionExport)asset.Exports[0];
        var clsExp = (ClassExport)asset.Exports[2];
        var cdoExp = (NormalExport)asset.Exports[3];
        var clsIdx = FPackageIndex.FromExport(2);
        var uberIdx = FPackageIndex.FromExport(0);

        uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_SettingsPresetRow");
        clsExp.ObjectName = FName.FromString(asset, "SettingsPresetRow_C");
        cdoExp.ObjectName = FName.FromString(asset, "Default__SettingsPresetRow_C");
        FixFuncMap(asset, clsExp, "ExecuteUbergraph_ItemTooltip", "ExecuteUbergraph_SettingsPresetRow");

        var clsWrapBox = EnsureClass(asset, "/Script/UMG", "WrapBox");
        var cdoWrapBox = EnsureCdo(asset, "/Script/UMG", "WrapBox");
        EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        EnsureScriptStruct(asset, "/Script/CoreUObject", "Vector2D");
        EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
        EnsureEnum(asset, "/Script/SlateCore", "EVerticalAlignment");

        var widgetTree = (NormalExport)asset.Exports[25];
        SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(6); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(6) });

        var border = (NormalExport)asset.Exports[6];
        border.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "Background" or "BrushColor" or "Padding");
        border.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.0f, 0.0f, 0.0f, 0.0f));
        border.Data.Add(MakeMarginProp(asset, "Padding", 0f, 4f, 0f, 6f));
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

        var hSlot1 = (NormalExport)asset.Exports[10];
        SetPropertyValue(hSlot1, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(13); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(13) });
        hSlot1.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding");
        hSlot1.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));
        hSlot1.Data.Add(MakeMarginProp(asset, "Padding", 10f, 0f, 0f, 0f));

        // Convert Export 13 (ScaleBox_5, Outer=WidgetTree) in-place to WrapBox (auto-wrapping compact swatch grid!)
        var pBox = (NormalExport)asset.Exports[13];
        pBox.ClassIndex = clsWrapBox;
        pBox.TemplateIndex = cdoWrapBox;
        pBox.ObjectName = FName.FromString(asset, "HorizontalBox_Presets");
        SyncCreateDeps(pBox, clsWrapBox, cdoWrapBox);
        pBox.Data.Clear();
        pBox.Data.Add(new Vector2DPropertyData(FName.FromString(asset, "InnerSlotPadding")) { Value = new FVector2D(3f, 3f) });
        pBox.Data.Add(new FloatPropertyData(FName.FromString(asset, "WrapSize")) { Value = 680f });
        pBox.Data.Add(new BoolPropertyData(FName.FromString(asset, "bExplicitWrapSize")) { Value = true });
        pBox.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(10) });
        pBox.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var clsTextLib = EnsureClass(asset, "/Script/Engine", "KismetTextLibrary");
        var cdoTextLib = EnsureCdo(asset, "/Script/Engine", "KismetTextLibrary");
        var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");

        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
        var editStrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        var clsProps = clsExp.LoadedProperties.Where(p => p.Name.ToString() is not ("Item" or "TextBlockDescription")).ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "HorizontalBox_Presets"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "HorizontalBox_Presets", clsWrapBox, instWidgetFlags));
        clsProps.Add(MakeGenericProp(asset, "StrProperty", "LabelText", 16, editStrFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeGenericProp(asset, "TextProperty", "P_Text", 24, EPropertyFlags.CPF_None),
        };

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));
        asm.Label("entry10");
        asm.Emit(Let(Local(asset, uberIdx, "P_Text"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Inst(asset, clsIdx, "LabelText"))));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockName"), "SetText", Local(asset, uberIdx, "P_Text")));
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        SyncFunctionDeps(uberFunc, cdoTextLib, fnConvStrToText);
        SyncExportDeps(clsExp, clsWrapBox);

        foreach (var n in new[] { "BoolProperty", "FloatProperty", "StrProperty", "TextProperty", "ObjectProperty", "StructProperty", "Vector2D", "LinearColor", "SlateColor", "Margin", "ByteProperty", "EVerticalAlignment", "VAlign_Center" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "SettingsPresetRow.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath}");
    }

    // =========================================================================
    // 3. SettingsColorRow.uasset (Upgraded: Label + 3 RGB Sliders + 3 RGB 0~255 USpinBoxes + Live Preview + 8-Color Quick Swatch Bar)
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
        var clsSpinBox = EnsureClass(asset, "/Script/UMG", "SpinBox");
        var cdoSpinBox = EnsureCdo(asset, "/Script/UMG", "SpinBox");
        var clsBorder = EnsureClass(asset, "/Script/UMG", "Border");
        var cdoBorder = EnsureCdo(asset, "/Script/UMG", "Border");
        var clsVBox = EnsureClass(asset, "/Script/UMG", "VerticalBox");
        var cdoVBox = EnsureCdo(asset, "/Script/UMG", "VerticalBox");
        var clsVBoxSlot = EnsureClass(asset, "/Script/UMG", "VerticalBoxSlot");
        var cdoVBoxSlot = EnsureCdo(asset, "/Script/UMG", "VerticalBoxSlot");
        var clsHBox = EnsureClass(asset, "/Script/UMG", "HorizontalBox");
        var cdoHBox = EnsureCdo(asset, "/Script/UMG", "HorizontalBox");
        var clsHBoxSlot = EnsureClass(asset, "/Script/UMG", "HorizontalBoxSlot");
        var cdoHBoxSlot = EnsureCdo(asset, "/Script/UMG", "HorizontalBoxSlot");
        EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
        EnsureEnum(asset, "/Script/SlateCore", "EVerticalAlignment");
        EnsureEnum(asset, "/Script/UMG", "ESlateSizeRule");

        var widgetTreeIdx = FPackageIndex.FromExport(25);
        var templateVSlot = (NormalExport)asset.Exports[24];
        var templateHSlot = (NormalExport)asset.Exports[11];
        var templateWidget = (NormalExport)asset.Exports[19];

        // Append extra widgets/slots cleanly:
        // - VBox_Sliders (Outer=WidgetTree) with 3 VerticalBoxSlots -> Slider_R (4), Slider_G (12), Slider_B (19)
        // - VBox_Spins (Outer=WidgetTree) with 3 VerticalBoxSlots -> Spin_R, Spin_G, Spin_B (0..255 USpinBox)
        // - HBoxSlot_Prev (Outer=8) -> SizeBox_3 (16) -> Border_Preview (20)
        int vSlidersIdx = AppendExport(asset, templateWidget, "VBox_Sliders", widgetTreeIdx, clsVBox, cdoVBox, new List<PropertyData>());
        int slSlot0 = AppendExport(asset, templateVSlot, "VSlSlot_0", FPackageIndex.FromExport(vSlidersIdx), clsVBoxSlot, cdoVBoxSlot,
            new List<PropertyData>
            {
                new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(vSlidersIdx) },
                new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(4) },
                MakeMarginProp(asset, "Padding", 0f, 3f, 0f, 3f),
            }, FPackageIndex.FromExport(4));
        int slSlot1 = AppendExport(asset, templateVSlot, "VSlSlot_1", FPackageIndex.FromExport(vSlidersIdx), clsVBoxSlot, cdoVBoxSlot,
            new List<PropertyData>
            {
                new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(vSlidersIdx) },
                new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(12) },
                MakeMarginProp(asset, "Padding", 0f, 3f, 0f, 3f),
            }, FPackageIndex.FromExport(12));
        int slSlot2 = AppendExport(asset, templateVSlot, "VSlSlot_2", FPackageIndex.FromExport(vSlidersIdx), clsVBoxSlot, cdoVBoxSlot,
            new List<PropertyData>
            {
                new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(vSlidersIdx) },
                new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(19) },
                MakeMarginProp(asset, "Padding", 0f, 3f, 0f, 3f),
            }, FPackageIndex.FromExport(19));

        var vSliders = (NormalExport)asset.Exports[vSlidersIdx];
        vSliders.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(10) });
        vSliders.Data.Add(new ArrayPropertyData(FName.FromString(asset, "Slots"))
        {
            ArrayType = FName.FromString(asset, "ObjectProperty"),
            Value = new PropertyData[]
            {
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(slSlot0) },
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(slSlot1) },
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(slSlot2) },
            }
        });
        SyncExportDeps(vSliders, FPackageIndex.FromExport(slSlot0), FPackageIndex.FromExport(slSlot1), FPackageIndex.FromExport(slSlot2));

        // 3 USpinBoxes (0..255 integer RGB inputs) inside VBox_Spins
        int vSpinsIdx = AppendExport(asset, templateWidget, "VBox_Spins", widgetTreeIdx, clsVBox, cdoVBox, new List<PropertyData>());
        int spinRIdx = AppendExport(asset, templateWidget, "Spin_R", widgetTreeIdx, clsSpinBox, cdoSpinBox, new List<PropertyData>());
        int spinGIdx = AppendExport(asset, templateWidget, "Spin_G", widgetTreeIdx, clsSpinBox, cdoSpinBox, new List<PropertyData>());
        int spinBIdx = AppendExport(asset, templateWidget, "Spin_B", widgetTreeIdx, clsSpinBox, cdoSpinBox, new List<PropertyData>());

        int spSlot0 = AppendExport(asset, templateVSlot, "VSpSlot_0", FPackageIndex.FromExport(vSpinsIdx), clsVBoxSlot, cdoVBoxSlot,
            new List<PropertyData>
            {
                new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(vSpinsIdx) },
                new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(spinRIdx) },
                MakeMarginProp(asset, "Padding", 0f, 1f, 0f, 1f),
            }, FPackageIndex.FromExport(spinRIdx));
        int spSlot1 = AppendExport(asset, templateVSlot, "VSpSlot_1", FPackageIndex.FromExport(vSpinsIdx), clsVBoxSlot, cdoVBoxSlot,
            new List<PropertyData>
            {
                new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(vSpinsIdx) },
                new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(spinGIdx) },
                MakeMarginProp(asset, "Padding", 0f, 1f, 0f, 1f),
            }, FPackageIndex.FromExport(spinGIdx));
        int spSlot2 = AppendExport(asset, templateVSlot, "VSpSlot_2", FPackageIndex.FromExport(vSpinsIdx), clsVBoxSlot, cdoVBoxSlot,
            new List<PropertyData>
            {
                new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(vSpinsIdx) },
                new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(spinBIdx) },
                MakeMarginProp(asset, "Padding", 0f, 1f, 0f, 1f),
            }, FPackageIndex.FromExport(spinBIdx));

        void InitSpinBox(int expIdx, int slotIdx)
        {
            var sp = (NormalExport)asset.Exports[expIdx];
            sp.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(slotIdx) });
            sp.Data.Add(new FloatPropertyData(FName.FromString(asset, "MinValue")) { Value = 0f });
            sp.Data.Add(new FloatPropertyData(FName.FromString(asset, "MaxValue")) { Value = 255f });
            sp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_MinValue")) { Value = true });
            sp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_MaxValue")) { Value = true });
            sp.Data.Add(new FloatPropertyData(FName.FromString(asset, "MinSliderValue")) { Value = 0f });
            sp.Data.Add(new FloatPropertyData(FName.FromString(asset, "MaxSliderValue")) { Value = 255f });
            sp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_MinSliderValue")) { Value = true });
            sp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_MaxSliderValue")) { Value = true });
            sp.Data.Add(new IntPropertyData(FName.FromString(asset, "MinFractionalDigits")) { Value = 0 });
            sp.Data.Add(new IntPropertyData(FName.FromString(asset, "MaxFractionalDigits")) { Value = 0 });
            sp.Data.Add(new FloatPropertyData(FName.FromString(asset, "Delta")) { Value = 1f });
            sp.Data.Add(new FloatPropertyData(FName.FromString(asset, "MinDesiredWidth")) { Value = 58f });
            sp.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });
        }
        InitSpinBox(spinRIdx, spSlot0);
        InitSpinBox(spinGIdx, spSlot1);
        InitSpinBox(spinBIdx, spSlot2);

        var vSpins = (NormalExport)asset.Exports[vSpinsIdx];
        vSpins.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(11) });
        vSpins.Data.Add(new ArrayPropertyData(FName.FromString(asset, "Slots"))
        {
            ArrayType = FName.FromString(asset, "ObjectProperty"),
            Value = new PropertyData[]
            {
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(spSlot0) },
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(spSlot1) },
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(spSlot2) },
            }
        });
        SyncExportDeps(vSpins, FPackageIndex.FromExport(spSlot0), FPackageIndex.FromExport(spSlot1), FPackageIndex.FromExport(spSlot2));

        // 4th HorizontalBoxSlot (Outer=8) for Live Preview Swatch (SizeBox_3 idx 16)
        int hSlotPrev = AppendExport(asset, templateHSlot, "HorizontalBoxSlot_Prev", FPackageIndex.FromExport(8), clsHBoxSlot, cdoHBoxSlot,
            new List<PropertyData>
            {
                new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(8) },
                new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(16) },
                MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"),
                MakeMarginProp(asset, "Padding", 10f, 0f, 0f, 0f),
            }, FPackageIndex.FromExport(16));

        // Root = Border_3 (6) -> BorderSlot_0 (7) -> VerticalBox_91 (22):
        //   Row 0 (Slot 23): HorizontalBox_0 (8) -> [Label (15), VBox_Sliders (Fill), VBox_Spins (0~255), Border_Preview (16)]
        //   Row 1 (Slot 24): HorizontalBox_Swatches (13, 8 quick-pick color swatches)
        var widgetTree = (NormalExport)asset.Exports[25];
        SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(6); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(6) });

        var border = (NormalExport)asset.Exports[6];
        border.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "Background" or "BrushColor" or "Padding");
        border.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.0f, 0.0f, 0.0f, 0.0f));
        border.Data.Add(MakeMarginProp(asset, "Padding", 0f, 6f, 0f, 6f));
        SetPropertyValue((NormalExport)asset.Exports[7], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(22); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(22) });

        var outerVBox = (NormalExport)asset.Exports[22];
        SetPropertyValue(outerVBox, "Slot", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(7); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(7) });
        SetPropertyValue(outerVBox, "Slots",
            p =>
            {
                ((ArrayPropertyData)p).Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(23) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(24) }
                };
                return true;
            },
            () => new ArrayPropertyData(FName.FromString(asset, "Slots"))
            {
                ArrayType = FName.FromString(asset, "ObjectProperty"),
                Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(23) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(24) }
                }
            });

        var vSlotTop = (NormalExport)asset.Exports[23];
        SetPropertyValue(vSlotTop, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(8); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(8) });
        vSlotTop.Data.RemoveAll(p => p.Name.ToString() is "Padding" or "HorizontalAlignment");

        var vSlotSw = (NormalExport)asset.Exports[24];
        SetPropertyValue(vSlotSw, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(13); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(13) });
        vSlotSw.Data.RemoveAll(p => p.Name.ToString() is "Padding" or "HorizontalAlignment");
        vSlotSw.Data.Add(MakeMarginProp(asset, "Padding", 210f, 4f, 0f, 0f));

        // Convert Export 13 (ScaleBox_5, Outer=WidgetTree) in-place to HorizontalBox_Swatches
        var swBox = (NormalExport)asset.Exports[13];
        swBox.ClassIndex = clsHBox;
        swBox.TemplateIndex = cdoHBox;
        swBox.ObjectName = FName.FromString(asset, "HorizontalBox_Swatches");
        SyncCreateDeps(swBox, clsHBox, cdoHBox);
        swBox.Data.Clear();
        swBox.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(24) });
        swBox.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        // Top HorizontalBox_0 (8)
        var hbox = (NormalExport)asset.Exports[8];
        SetPropertyValue(hbox, "Slot", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(23); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(23) });
        SetPropertyValue(hbox, "Slots",
            p =>
            {
                ((ArrayPropertyData)p).Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(9) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(10) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(11) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(hSlotPrev) }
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
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(11) },
                    new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(hSlotPrev) }
                }
            });
        SyncExportDeps(hbox, FPackageIndex.FromExport(hSlotPrev));

        // Col 0: Label (220px)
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

        // Col 1: VBox_Sliders (Fill width, Slot 10 already has Size=Fill)
        var hSlot1 = (NormalExport)asset.Exports[10];
        SetPropertyValue(hSlot1, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(vSlidersIdx); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(vSlidersIdx) });
        hSlot1.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding");
        hSlot1.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));
        hSlot1.Data.Add(MakeMarginProp(asset, "Padding", 10f, 0f, 10f, 0f));

        // Col 2: VBox_Spins (0..255 numeric inputs, Slot 11)
        var hSlot2 = (NormalExport)asset.Exports[11];
        SetPropertyValue(hSlot2, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(vSpinsIdx); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(vSpinsIdx) });
        hSlot2.Data.RemoveAll(p => p.Name.ToString() is "VerticalAlignment" or "Padding");
        hSlot2.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));

        void SetupSlider(int expIdx, int slotIdx, string name, float r, float g, float b)
        {
            var sl = (NormalExport)asset.Exports[expIdx];
            sl.ClassIndex = clsSlider;
            sl.TemplateIndex = cdoSlider;
            sl.ObjectName = FName.FromString(asset, name);
            SyncCreateDeps(sl, clsSlider, cdoSlider);
            sl.Data.Clear();
            sl.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(slotIdx) });
            sl.Data.Add(MakeLinearColorProp(asset, "SliderBarColor", r, g, b, 1.0f));
            sl.Data.Add(MakeLinearColorProp(asset, "SliderHandleColor", 0.92f, 0.94f, 0.98f, 1.0f));
            sl.Data.Add(new FloatPropertyData(FName.FromString(asset, "MinValue")) { Value = 0.0f });
            sl.Data.Add(new FloatPropertyData(FName.FromString(asset, "MaxValue")) { Value = 1.0f });
            sl.Data.Add(new FloatPropertyData(FName.FromString(asset, "StepSize")) { Value = 0.004f });
            sl.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });
        }
        SetupSlider(4, slSlot0, "Slider_R", 0.95f, 0.14f, 0.14f);
        SetupSlider(12, slSlot1, "Slider_G", 0.14f, 0.88f, 0.20f);
        SetupSlider(19, slSlot2, "Slider_B", 0.18f, 0.42f, 1.00f);

        // Col 3: Live color preview swatch (84x68)
        var sbPrev = (NormalExport)asset.Exports[16];
        sbPrev.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "WidthOverride" or "bOverride_WidthOverride" or "HeightOverride" or "bOverride_HeightOverride");
        sbPrev.Data.Add(new FloatPropertyData(FName.FromString(asset, "WidthOverride")) { Value = 84f });
        sbPrev.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_WidthOverride")) { Value = true });
        sbPrev.Data.Add(new FloatPropertyData(FName.FromString(asset, "HeightOverride")) { Value = 68f });
        sbPrev.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_HeightOverride")) { Value = true });
        sbPrev.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(hSlotPrev) });
        SetPropertyValue((NormalExport)asset.Exports[18], "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(20); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(20) });

        var prevBorder = (NormalExport)asset.Exports[20];
        prevBorder.ClassIndex = clsBorder;
        prevBorder.TemplateIndex = cdoBorder;
        prevBorder.ObjectName = FName.FromString(asset, "Border_Preview");
        SyncCreateDeps(prevBorder, clsBorder, cdoBorder);
        prevBorder.Data.Clear();
        prevBorder.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(18) });
        prevBorder.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.06f, 0.56f, 0.58f, 1.0f));
        prevBorder.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var clsTextLib = EnsureClass(asset, "/Script/Engine", "KismetTextLibrary");
        var cdoTextLib = EnsureCdo(asset, "/Script/Engine", "KismetTextLibrary");
        var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");

        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
        var editStrFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        var clsProps = clsExp.LoadedProperties.Where(p => p.Name.ToString() is not ("Item" or "TextBlockDescription")).ToList();
        foreach (var (pName, pCls) in new[]
        {
            ("Slider_R", clsSlider), ("Slider_G", clsSlider), ("Slider_B", clsSlider),
            ("Spin_R", clsSpinBox), ("Spin_G", clsSpinBox), ("Spin_B", clsSpinBox),
            ("Border_Preview", clsBorder), ("HorizontalBox_Swatches", clsHBox)
        })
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
        SyncExportDeps(clsExp, clsSlider, clsSpinBox, clsBorder, clsHBox);

        foreach (var n in new[] { "BoolProperty", "IntProperty", "FloatProperty", "StrProperty", "TextProperty", "ObjectProperty", "LinearColor", "SlateColor", "Margin", "ByteProperty", "EVerticalAlignment", "VAlign_Center", "SliderBarColor", "SliderHandleColor", "MinValue", "MaxValue", "StepSize", "MinSliderValue", "MaxSliderValue", "bOverride_MinValue", "bOverride_MaxValue", "bOverride_MinSliderValue", "bOverride_MaxSliderValue", "MinFractionalDigits", "MaxFractionalDigits", "Delta", "MinDesiredWidth" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "SettingsColorRow.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath}");
    }
}
