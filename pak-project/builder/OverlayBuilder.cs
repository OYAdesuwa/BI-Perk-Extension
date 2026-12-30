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

public static class OverlayBuilder
{
    // =========================================================================
    // 0. GradStrip.uasset (1x1 pure-white solid UBorder for 24-band spatial Aurora gradient)
    // =========================================================================
    public static void BuildGradStrip(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "ItemTooltip.uasset"), EngineVersion.VER_UE4_27);
        asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/GradStrip");
        asset.PackageGuid = Guid.NewGuid();

        var uberFunc = (FunctionExport)asset.Exports[0];
        var clsExp = (ClassExport)asset.Exports[2];
        var cdoExp = (NormalExport)asset.Exports[3];
        uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_GradStrip");
        clsExp.ObjectName = FName.FromString(asset, "GradStrip_C");
        cdoExp.ObjectName = FName.FromString(asset, "Default__GradStrip_C");
        FixFuncMap(asset, clsExp, "ExecuteUbergraph_ItemTooltip", "ExecuteUbergraph_GradStrip");

        EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        EnsureEnum(asset, "/Script/UMG", "ESlateVisibility");

        var widgetTree = (NormalExport)asset.Exports[25];
        SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(6); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(6) });

        var border = (NormalExport)asset.Exports[6];
        border.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "Slots" or "Background" or "BrushColor" or "Padding" or "Visibility");
        border.Data.Add(MakeLinearColorProp(asset, "BrushColor", 1.0f, 1.0f, 1.0f, 1.0f));
        border.Data.Add(MakeMarginProp(asset, "Padding", 0f, 0f, 0f, 0f));
        border.Data.Add(new EnumPropertyData(FName.FromString(asset, "Visibility"))
        {
            EnumType = FName.FromString(asset, "ESlateVisibility"),
            Value = FName.FromString(asset, "ESlateVisibility::SelfHitTestInvisible")
        });

        var clsProps = clsExp.LoadedProperties.Where(p => p.Name.ToString() is not ("Item" or "TextBlockDescription" or "TextBlockName")).ToList();
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[] { entryPointProp };
        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, FPackageIndex.FromExport(0), "EntryPoint")));
        asm.Label("entry10");
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());
        uberFunc.ScriptBytecode = asm.Build();

        foreach (var n in new[] { "LinearColor", "Margin", "EnumProperty", "ESlateVisibility" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "GradStrip.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath}");
    }

    // =========================================================================
    // 1. OverlayWidget.uasset (Spatial 2-Color Aurora Frosted-Glass Overlay)
    //    - Zero OuterIndex modifications!
    //    - Border_Rim (2px glowing aurora rim) -> BackgroundBlur_1 (10.0) -> Overlay_Root:
    //        Layer 0 (Fill): VerticalBox_Grad (24 GradStrip bands -> silky spatial ToneA->ToneB gradient + gentle flow)
    //        Layer 1 (Fill): Border_Panel (transparent padding) -> VerticalBox_91 (ScrollBox_Content + independent Accent hint)
    // =========================================================================
    public static void BuildOverlayWidget(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "ItemTooltip.uasset"), EngineVersion.VER_UE4_27);
        asset.FolderName = FString.FromString("/Game/_AssemblyStorm/BuildInspector/OverlayWidget");
        asset.PackageGuid = Guid.NewGuid();

        var uberFunc = (FunctionExport)asset.Exports[0];
        var constructFunc = (FunctionExport)asset.Exports[1];
        var clsExp = (ClassExport)asset.Exports[2];
        var cdoExp = (NormalExport)asset.Exports[3];
        uberFunc.ObjectName = FName.FromString(asset, "ExecuteUbergraph_OverlayWidget");
        clsExp.ObjectName = FName.FromString(asset, "OverlayWidget_C");
        cdoExp.ObjectName = FName.FromString(asset, "Default__OverlayWidget_C");
        FixFuncMap(asset, clsExp, "ExecuteUbergraph_ItemTooltip", "ExecuteUbergraph_OverlayWidget");

        var clsScrollBox = EnsureClass(asset, "/Script/UMG", "ScrollBox");
        var cdoScrollBox = EnsureCdo(asset, "/Script/UMG", "ScrollBox");
        var clsPanelWidget = EnsureClass(asset, "/Script/UMG", "PanelWidget");
        var clsPanelSlot = EnsureClass(asset, "/Script/UMG", "PanelSlot");
        var clsBorder = EnsureClass(asset, "/Script/UMG", "Border");
        var clsBgBlur = EnsureClass(asset, "/Script/UMG", "BackgroundBlur");
        var clsWidget = EnsureClass(asset, "/Script/UMG", "Widget");
        var clsUserWidget = EnsureClass(asset, "/Script/UMG", "UserWidget");
        var structLinearColor = EnsureScriptStruct(asset, "/Script/CoreUObject", "LinearColor");
        EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
        var structChildSize = EnsureScriptStruct(asset, "/Script/UMG", "SlateChildSize");
        var enumSizeRule = EnsureEnum(asset, "/Script/UMG", "ESlateSizeRule");
        var enumVisibility = EnsureEnum(asset, "/Script/UMG", "ESlateVisibility");
        var enumClipping = EnsureEnum(asset, "/Script/SlateCore", "EWidgetClipping");
        var enumConsumeWheel = EnsureEnum(asset, "/Script/SlateCore", "EConsumeMouseWheel");
        EnsureEnum(asset, "/Script/SlateCore", "EHorizontalAlignment");
        EnsureEnum(asset, "/Script/SlateCore", "EVerticalAlignment");

        // RootWidget = Border_0? No, use SizeBox_0 (idx 15) -> SizeBoxSlot_0 (17) -> BackgroundBlur_1 (4) -> BackgroundBlurSlot_0 (5) -> Border_3 (6) -> BorderSlot_0 (7) -> VerticalBox_91 (22)
        // Wait: wrap SizeBox_0 in a fullscreen centered container? Even simpler:
        // RootWidget = BackgroundBlur_1? No, SizeBox_0 centered inside Border_3?
        // To center the frosted-glass panel on screen without stretching fullscreen:
        // RootWidget = Border_3 (idx 6, transparent fullscreen wrapper, HAlign_Center, VAlign_Center)
        //   -> BorderSlot_0 (7, HAlign_Center, VAlign_Center) -> SizeBox_0 (15, MaxDesiredHeight=840)
        //   -> SizeBoxSlot_0 (17) -> BackgroundBlur_1 (4, BlurStrength=8.0, Padding=0)
        //   -> BackgroundBlurSlot_0 (5) -> Overlay/VerticalBox? Wait: we need a tinted Border inside BackgroundBlur_1!
        //   We can convert Export 8 (HorizontalBox_0, Outer=WidgetTree) in-place to Border_Panel (UBorder)!
        //   Export 9 (HorizontalBoxSlot_1, Outer=Export 8) -> convert in-place to BorderSlot!
        //   That gives ZERO OuterIndex changes AND crisp centered frosted glass over the game!
        var clsBorderSlot = EnsureClass(asset, "/Script/UMG", "BorderSlot");
        var cdoBorderSlot = EnsureCdo(asset, "/Script/UMG", "BorderSlot");
        var cdoBorder = EnsureCdo(asset, "/Script/UMG", "Border");
        var clsOverlay = EnsureClass(asset, "/Script/UMG", "Overlay");
        var cdoOverlay = EnsureCdo(asset, "/Script/UMG", "Overlay");
        var clsOverlaySlot = EnsureClass(asset, "/Script/UMG", "OverlaySlot");
        var cdoOverlaySlot = EnsureCdo(asset, "/Script/UMG", "OverlaySlot");
        var clsImage = EnsureClass(asset, "/Script/UMG", "Image");
        var cdoImage = EnsureCdo(asset, "/Script/UMG", "Image");
        var clsSizeBox = EnsureClass(asset, "/Script/UMG", "SizeBox");
        var texGradPkg = EnsurePackage(asset, "/Game/Art/Textures/T_Gradient_LinearTransparent");
        var texGrad = EnsureImport(asset, "/Script/Engine", "Texture2D", "T_Gradient_LinearTransparent", texGradPkg);
        EnsureScriptStruct(asset, "/Script/SlateCore", "SlateBrush");
        var structVec2 = EnsureScriptStruct(asset, "/Script/CoreUObject", "Vector2D");

        var widgetTree = (NormalExport)asset.Exports[25];
        SetPropertyValue(widgetTree, "RootWidget", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(6); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "RootWidget")) { Value = FPackageIndex.FromExport(6) });

        // Border_3 (idx 6): transparent fullscreen centering wrapper
        var rootCenter = (NormalExport)asset.Exports[6];
        rootCenter.Data.RemoveAll(p => p.Name.ToString() is "Slot" or "Background" or "BrushColor" or "Padding" or "HorizontalAlignment" or "VerticalAlignment" or "Visibility");
        rootCenter.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.0f, 0.0f, 0.0f, 0.0f));
        rootCenter.Data.Add(MakeMarginProp(asset, "Padding", 24f, 24f, 24f, 24f));
        rootCenter.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Center"));
        rootCenter.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));
        rootCenter.Data.Add(new EnumPropertyData(FName.FromString(asset, "Visibility"))
        {
            EnumType = FName.FromString(asset, "ESlateVisibility"),
            Value = FName.FromString(asset, "ESlateVisibility::SelfHitTestInvisible")
        });

        var rootSlot = (NormalExport)asset.Exports[7];
        SetPropertyValue(rootSlot, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(15); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(15) });
        rootSlot.Data.RemoveAll(p => p.Name.ToString() is "HorizontalAlignment" or "VerticalAlignment");
        rootSlot.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Center"));
        rootSlot.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Center"));

        // SizeBox_0 (idx 15): max height 800 + ClipToBounds so 5-16+ player lobbies scroll cleanly without overflowing HUD
        var sizeBox0 = (NormalExport)asset.Exports[15];
        SyncExportDeps(sizeBox0, enumClipping);
        sizeBox0.Data.RemoveAll(p => p.Name.ToString() is "WidthOverride" or "bOverride_WidthOverride" or "HeightOverride" or "bOverride_HeightOverride" or "MinDesiredWidth" or "MinDesiredHeight" or "MaxDesiredWidth" or "bOverride_MaxDesiredWidth" or "MaxDesiredHeight" or "bOverride_MaxDesiredHeight" or "Slot" or "bIsVariable" or "Clipping");
        sizeBox0.Data.Add(new FloatPropertyData(FName.FromString(asset, "MaxDesiredHeight")) { Value = 800f });
        sizeBox0.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_MaxDesiredHeight")) { Value = true });
        sizeBox0.Data.Add(new FloatPropertyData(FName.FromString(asset, "MaxDesiredWidth")) { Value = 1760f });
        sizeBox0.Data.Add(new BoolPropertyData(FName.FromString(asset, "bOverride_MaxDesiredWidth")) { Value = true });
        sizeBox0.Data.Add(new EnumPropertyData(FName.FromString(asset, "Clipping"))
        {
            EnumType = FName.FromString(asset, "EWidgetClipping"),
            Value = FName.FromString(asset, "EWidgetClipping::ClipToBounds")
        });
        sizeBox0.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(7) });
        sizeBox0.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var sbSlot0 = (NormalExport)asset.Exports[17];
        SetPropertyValue(sbSlot0, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(16); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(16) });

        // Convert Export 16 (SizeBox_3, Outer=WidgetTree) in-place to Border_Rim (2px glowing Aurora outer rim)
        var rimBorder = (NormalExport)asset.Exports[16];
        rimBorder.ClassIndex = clsBorder;
        rimBorder.TemplateIndex = cdoBorder;
        rimBorder.ObjectName = FName.FromString(asset, "Border_Rim");
        SyncCreateDeps(rimBorder, clsBorder, cdoBorder);
        rimBorder.Data.Clear();
        rimBorder.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.22f, 0.72f, 0.90f, 0.76f));
        rimBorder.Data.Add(MakeMarginProp(asset, "Padding", 2f, 2f, 2f, 2f));
        rimBorder.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(17) });
        rimBorder.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });
        rimBorder.Data.Add(new ArrayPropertyData(FName.FromString(asset, "Slots"))
        {
            ArrayType = FName.FromString(asset, "ObjectProperty"),
            Value = new PropertyData[] { new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(18) } }
        });

        // Convert Export 18 (SizeBoxSlot_0, Outer=Export 16) in-place to BorderSlot_Rim
        var rimSlot = (NormalExport)asset.Exports[18];
        rimSlot.ClassIndex = clsBorderSlot;
        rimSlot.TemplateIndex = cdoBorderSlot;
        rimSlot.ObjectName = FName.FromString(asset, "BorderSlot_Rim");
        SyncCreateDeps(rimSlot, clsBorderSlot, cdoBorderSlot);
        rimSlot.Data.Clear();
        rimSlot.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(16) });
        rimSlot.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(4) });

        // BackgroundBlur_1 (idx 4): crisp frosted glass BlurStrength = 10.0
        var bgBlur = (NormalExport)asset.Exports[4];
        bgBlur.Data.RemoveAll(p => p.Name.ToString() is "BlurStrength" or "Padding" or "Slot" or "bIsVariable");
        bgBlur.Data.Add(new FloatPropertyData(FName.FromString(asset, "BlurStrength")) { Value = 10.0f });
        bgBlur.Data.Add(MakeMarginProp(asset, "Padding", 0f, 0f, 0f, 0f));
        bgBlur.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(18) });
        bgBlur.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        var bgSlot = (NormalExport)asset.Exports[5];
        SetPropertyValue(bgSlot, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(8); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(8) });

        // Convert Export 8 (HorizontalBox_0, Outer=WidgetTree) in-place to Overlay_Root (UOverlay)
        //   Slot 0 (Export 9, Outer=8)  -> Border_Base (Export 12, solid Tone A with CurAlpha — ZERO seams!)
        //   Slot 1 (Export 11, Outer=8) -> Image_Grad (Export 19, GPU linear alpha gradient texture tinted with Tone B!)
        //   Slot 2 (Export 10, Outer=8) -> Border_Panel (Export 13, transparent padding wrapper -> VerticalBox_91)
        var ovRoot = (NormalExport)asset.Exports[8];
        ovRoot.ClassIndex = clsOverlay;
        ovRoot.TemplateIndex = cdoOverlay;
        ovRoot.ObjectName = FName.FromString(asset, "Overlay_Root");
        SyncCreateDeps(ovRoot, clsOverlay, cdoOverlay);
        ovRoot.Data.Clear();
        ovRoot.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(5) });
        ovRoot.Data.Add(new ArrayPropertyData(FName.FromString(asset, "Slots"))
        {
            ArrayType = FName.FromString(asset, "ObjectProperty"),
            Value = new PropertyData[]
            {
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(9) },
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(11) },
                new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(10) }
            }
        });

        // Export 9 (Outer=8) -> OverlaySlot_Base (HAlign_Fill, VAlign_Fill)
        var ovSlotBase = (NormalExport)asset.Exports[9];
        ovSlotBase.ClassIndex = clsOverlaySlot;
        ovSlotBase.TemplateIndex = cdoOverlaySlot;
        ovSlotBase.ObjectName = FName.FromString(asset, "OverlaySlot_Base");
        SyncCreateDeps(ovSlotBase, clsOverlaySlot, cdoOverlaySlot);
        ovSlotBase.Data.Clear();
        ovSlotBase.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(8) });
        ovSlotBase.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(12) });
        ovSlotBase.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Fill"));
        ovSlotBase.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Fill"));

        // Export 12 (Image_141, Outer=WidgetTree) -> Border_Base (solid Tone A glass base)
        var baseBorder = (NormalExport)asset.Exports[12];
        baseBorder.ClassIndex = clsBorder;
        baseBorder.TemplateIndex = cdoBorder;
        baseBorder.ObjectName = FName.FromString(asset, "Border_Base");
        SyncCreateDeps(baseBorder, clsBorder, cdoBorder);
        baseBorder.Data.Clear();
        baseBorder.Data.Add(MakeLinearColorProp(asset, "BrushColor", SettingsBuilder.DefBgR, SettingsBuilder.DefBgG, SettingsBuilder.DefBgB, SettingsBuilder.DefBgAlpha));
        baseBorder.Data.Add(MakeMarginProp(asset, "Padding", 0f, 0f, 0f, 0f));
        baseBorder.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(9) });
        baseBorder.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });
        baseBorder.Data.Add(new EnumPropertyData(FName.FromString(asset, "Visibility"))
        {
            EnumType = FName.FromString(asset, "ESlateVisibility"),
            Value = FName.FromString(asset, "ESlateVisibility::SelfHitTestInvisible")
        });

        // Export 11 (Outer=8) -> OverlaySlot_Grad (HAlign_Fill, VAlign_Fill)
        var ovSlotGrad = (NormalExport)asset.Exports[11];
        ovSlotGrad.ClassIndex = clsOverlaySlot;
        ovSlotGrad.TemplateIndex = cdoOverlaySlot;
        ovSlotGrad.ObjectName = FName.FromString(asset, "OverlaySlot_Grad");
        SyncCreateDeps(ovSlotGrad, clsOverlaySlot, cdoOverlaySlot);
        ovSlotGrad.Data.Clear();
        ovSlotGrad.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(8) });
        ovSlotGrad.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(19) });
        ovSlotGrad.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Fill"));
        ovSlotGrad.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Fill"));

        // Export 19 (Spacer_100, Outer=WidgetTree) -> Image_Grad (GPU smooth linear gradient tinted with Tone B!)
        var imgGrad = (NormalExport)asset.Exports[19];
        imgGrad.ClassIndex = clsImage;
        imgGrad.TemplateIndex = cdoImage;
        imgGrad.ObjectName = FName.FromString(asset, "Image_Grad");
        SyncCreateDeps(imgGrad, clsImage, cdoImage);
        SyncExportDeps(imgGrad, texGrad);
        imgGrad.Data.Clear();
        var gradBrush = new StructPropertyData(FName.FromString(asset, "Brush"), FName.FromString(asset, "SlateBrush"));
        gradBrush.Value.Add(new ObjectPropertyData(FName.FromString(asset, "ResourceObject")) { Value = texGrad });
        imgGrad.Data.Add(gradBrush);
        imgGrad.Data.Add(MakeLinearColorProp(asset, "ColorAndOpacity", SettingsBuilder.DefBg2R, SettingsBuilder.DefBg2G, SettingsBuilder.DefBg2B, SettingsBuilder.DefBgAlpha));
        imgGrad.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(11) });
        imgGrad.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });
        imgGrad.Data.Add(new EnumPropertyData(FName.FromString(asset, "Visibility"))
        {
            EnumType = FName.FromString(asset, "ESlateVisibility"),
            Value = FName.FromString(asset, "ESlateVisibility::SelfHitTestInvisible")
        });

        // Export 10 (Outer=8) -> OverlaySlot_Panel (HAlign_Fill, VAlign_Fill)
        var ovSlotPanel = (NormalExport)asset.Exports[10];
        ovSlotPanel.ClassIndex = clsOverlaySlot;
        ovSlotPanel.TemplateIndex = cdoOverlaySlot;
        ovSlotPanel.ObjectName = FName.FromString(asset, "OverlaySlot_Panel");
        SyncCreateDeps(ovSlotPanel, clsOverlaySlot, cdoOverlaySlot);
        ovSlotPanel.Data.Clear();
        ovSlotPanel.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(8) });
        ovSlotPanel.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(13) });
        ovSlotPanel.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Fill"));
        ovSlotPanel.Data.Add(MakeByteEnumProp(asset, "VerticalAlignment", "EVerticalAlignment", "VAlign_Fill"));

        // Export 13 (ScaleBox_5, Outer=WidgetTree) -> Border_Panel (transparent padding wrapper above gradient)
        var panelBorder = (NormalExport)asset.Exports[13];
        panelBorder.ClassIndex = clsBorder;
        panelBorder.TemplateIndex = cdoBorder;
        panelBorder.ObjectName = FName.FromString(asset, "Border_Panel");
        SyncCreateDeps(panelBorder, clsBorder, cdoBorder);
        panelBorder.Data.Clear();
        panelBorder.Data.Add(MakeLinearColorProp(asset, "BrushColor", 0.0f, 0.0f, 0.0f, 0.0f));
        panelBorder.Data.Add(MakeMarginProp(asset, "Padding", 12f, 10f, 12f, 8f));
        panelBorder.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(10) });
        panelBorder.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });
        panelBorder.Data.Add(new ArrayPropertyData(FName.FromString(asset, "Slots"))
        {
            ArrayType = FName.FromString(asset, "ObjectProperty"),
            Value = new PropertyData[] { new ObjectPropertyData(FName.FromString(asset, "Slots")) { Value = FPackageIndex.FromExport(14) } }
        });

        // Export 14 (ScaleBoxSlot_0, Outer=Export 13) -> BorderSlot_Panel
        var panelSlot = (NormalExport)asset.Exports[14];
        panelSlot.ClassIndex = clsBorderSlot;
        panelSlot.TemplateIndex = cdoBorderSlot;
        panelSlot.ObjectName = FName.FromString(asset, "BorderSlot_Panel");
        SyncCreateDeps(panelSlot, clsBorderSlot, cdoBorderSlot);
        panelSlot.Data.Clear();
        panelSlot.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Parent")) { Value = FPackageIndex.FromExport(13) });
        panelSlot.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(22) });

        // VerticalBox_91 (idx 22): Slot 0 = ScrollBox_Content (idx 20), Slot 1 = TextBlockName (idx 21)
        var rootVBox = (NormalExport)asset.Exports[22];
        SetPropertyValue(rootVBox, "Slot", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(14); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(14) });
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

        // Export 24 (VerticalBoxSlot_1): Fill height + HAlign_Fill so ScrollBox_Content obeys SizeBox_0 MaxDesiredHeight
        // and activates vertical scrollbar for 5+ player lobbies (LoadoutPlayers inside stays HAlign_Center for solo centering)
        var vSlotScroll = (NormalExport)asset.Exports[24];
        SyncExportDeps(vSlotScroll, structChildSize, enumSizeRule);
        vSlotScroll.Data.RemoveAll(p => p.Name.ToString() is "HorizontalAlignment" or "Padding" or "Size");
        var fillSize = new StructPropertyData(FName.FromString(asset, "Size"), FName.FromString(asset, "SlateChildSize"));
        fillSize.Value.Add(new FloatPropertyData(FName.FromString(asset, "Value")) { Value = 1.0f });
        fillSize.Value.Add(MakeByteEnumProp(asset, "SizeRule", "ESlateSizeRule", "ESlateSizeRule::Fill"));
        vSlotScroll.Data.Add(fillSize);
        vSlotScroll.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Fill"));

        // Convert Export 20 (TextBlockDescription, Slot=VerticalBoxSlot_1 idx 24) in-place to ScrollBox_Content
        var scrollBox = (NormalExport)asset.Exports[20];
        scrollBox.ClassIndex = clsScrollBox;
        scrollBox.TemplateIndex = cdoScrollBox;
        scrollBox.ObjectName = FName.FromString(asset, "ScrollBox_Content");
        SyncCreateDeps(scrollBox, clsScrollBox, cdoScrollBox);
        SyncExportDeps(scrollBox, enumVisibility, enumConsumeWheel);
        scrollBox.Data.Clear();
        scrollBox.Data.Add(new EnumPropertyData(FName.FromString(asset, "ScrollBarVisibility"))
        {
            EnumType = FName.FromString(asset, "ESlateVisibility"),
            Value = FName.FromString(asset, "ESlateVisibility::Visible")
        });
        scrollBox.Data.Add(new BoolPropertyData(FName.FromString(asset, "AlwaysShowScrollbar")) { Value = false });
        scrollBox.Data.Add(new EnumPropertyData(FName.FromString(asset, "ConsumeMouseWheel"))
        {
            EnumType = FName.FromString(asset, "EConsumeMouseWheel"),
            Value = FName.FromString(asset, "EConsumeMouseWheel::Always")
        });
        scrollBox.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(24) });
        scrollBox.Data.Add(new BoolPropertyData(FName.FromString(asset, "bIsVariable")) { Value = true });

        // VerticalBoxSlot_0 (idx 23) -> TextBlockName (idx 21, bottom-right subtle 10pt hint)
        var vSlotHint = (NormalExport)asset.Exports[23];
        SetPropertyValue(vSlotHint, "Content", p => { ((ObjectPropertyData)p).Value = FPackageIndex.FromExport(21); return true; },
            () => new ObjectPropertyData(FName.FromString(asset, "Content")) { Value = FPackageIndex.FromExport(21) });
        vSlotHint.Data.RemoveAll(p => p.Name.ToString() is "HorizontalAlignment" or "Padding");
        vSlotHint.Data.Add(MakeByteEnumProp(asset, "HorizontalAlignment", "EHorizontalAlignment", "HAlign_Right"));
        vSlotHint.Data.Add(MakeMarginProp(asset, "Padding", 0f, 5f, 2f, 0f));

        var hintText = (NormalExport)asset.Exports[21];
        hintText.Data.RemoveAll(p => p.Name.ToString() is "Visibility" or "ColorAndOpacity" or "Slot");
        hintText.Data.Add(MakeSlateColorProp(asset, "ColorAndOpacity", 0.82f, 0.86f, 0.92f, 0.72f));
        hintText.Data.Add(new ObjectPropertyData(FName.FromString(asset, "Slot")) { Value = FPackageIndex.FromExport(23) });
        SetTextFontSize(asset, hintText, 10);

        // Imports for overlay refresh logic (4-player chunked LoadoutPlayers inside ScrollBox_Content)
        var clsSettingsSave = EnsureBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/BI_SettingsSave", "BI_SettingsSave_C");
        var clsStateMgr = EnsureBpClass(asset, "/Game/_Interop/StateManager/StateManager", "StateManager_C");
        var cdoStateMgr = EnsureBpCdo(asset, "/Game/_Interop/StateManager/StateManager", "StateManager_C");
        var fnGetState = EnsureFunction(asset, clsStateMgr, "GetGameInstanceState");
        var fnRegState = EnsureFunction(asset, clsStateMgr, "RegisterGameInstanceState");

        var clsLoadoutData = EnsureBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/LoadoutData", "LoadoutData_C");
        var fnLdInit = EnsureFunction(asset, clsLoadoutData, "Init");
        var fnBuildFromPS = EnsureFunction(asset, clsLoadoutData, "BuildFromPlayerState");
        var clsLoadoutPlayers = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/LoadoutPlayers", "LoadoutPlayers_C");
        var structBiBuild = EnsureImport(asset, "/Script/Engine", "UserDefinedStruct", "BI_Build",
            EnsurePackage(asset, "/Game/_AssemblyStorm/BuildInspector/Build/BI_Build"));

        var clsObject = EnsureClass(asset, "/Script/CoreUObject", "Object");
        var clsFsdGameState = EnsureClass(asset, "/Script/FSD", "FSDGameState");
        var clsFsdPlayerState = EnsureClass(asset, "/Script/FSD", "FSDPlayerState");
        var clsPlayerChar = EnsureClass(asset, "/Script/FSD", "PlayerCharacter");
        var clsGameFuncLib = EnsureClass(asset, "/Script/FSD", "GameFunctionLibrary");
        var cdoGameFuncLib = EnsureCdo(asset, "/Script/FSD", "GameFunctionLibrary");
        var clsGameplayStatics = EnsureClass(asset, "/Script/Engine", "GameplayStatics");
        var cdoGameplayStatics = EnsureCdo(asset, "/Script/Engine", "GameplayStatics");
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
        var clsInputLib = EnsureClass(asset, "/Script/Engine", "KismetInputLibrary");
        var cdoInputLib = EnsureCdo(asset, "/Script/Engine", "KismetInputLibrary");
        var clsTextBlock = EnsureClass(asset, "/Script/UMG", "TextBlock");
        var clsWidgetBpLib = EnsureClass(asset, "/Script/UMG", "WidgetBlueprintLibrary");
        var cdoWidgetBpLib = EnsureCdo(asset, "/Script/UMG", "WidgetBlueprintLibrary");
        var structKey = EnsureScriptStruct(asset, "/Script/InputCore", "Key");
        var structSlateColor = EnsureScriptStruct(asset, "/Script/SlateCore", "SlateColor");
        var structTimerHandle = EnsureScriptStruct(asset, "/Script/Engine", "TimerHandle");
        var fnGetFsdGameState = EnsureFunction(asset, clsGameFuncLib, "GetFSDGameState");
        var fnGetPS = EnsureFunction(asset, clsPlayerChar, "GetPlayerState");
        var fnSpawnObj = EnsureFunction(asset, clsGameplayStatics, "SpawnObject");
        var fnLoadGame = EnsureFunction(asset, clsGameplayStatics, "LoadGameFromSlot");
        var fnCreateSave = EnsureFunction(asset, clsGameplayStatics, "CreateSaveGameObject");
        var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
        var fnSetTimer = EnsureFunction(asset, clsSysLib, "K2_SetTimer");
        var fnSetBoolProp = EnsureFunction(asset, clsSysLib, "SetBoolPropertyByName");
        var fnSetArrProp = EnsureFunction(asset, clsArrLib, "SetArrayPropertyByName");
        var fnArrLen = EnsureFunction(asset, clsArrLib, "Array_Length");
        var fnArrGet = EnsureFunction(asset, clsArrLib, "Array_Get");
        var fnArrAdd = EnsureFunction(asset, clsArrLib, "Array_Add");
        var fnArrClear = EnsureFunction(asset, clsArrLib, "Array_Clear");
        var fnAddInt = EnsureFunction(asset, clsMathLib, "Add_IntInt");
        var fnLessInt = EnsureFunction(asset, clsMathLib, "Less_IntInt");
        var fnEqInt = EnsureFunction(asset, clsMathLib, "EqualEqual_IntInt");
        var fnMulF = EnsureFunction(asset, clsMathLib, "Multiply_FloatFloat");
        var fnAddF = EnsureFunction(asset, clsMathLib, "Add_FloatFloat");
        var fnSubF = EnsureFunction(asset, clsMathLib, "Subtract_FloatFloat");
        var fnLessF = EnsureFunction(asset, clsMathLib, "Less_FloatFloat");
        var fnGreaterF = EnsureFunction(asset, clsMathLib, "Greater_FloatFloat");
        var fnGreaterEqF = EnsureFunction(asset, clsMathLib, "GreaterEqual_FloatFloat");
        var fnLessEqF = EnsureFunction(asset, clsMathLib, "LessEqual_FloatFloat");
        var fnMakeColor = EnsureFunction(asset, clsMathLib, "MakeColor");
        var fnImgSetColor = EnsureFunction(asset, clsImage, "SetColorAndOpacity");
        var fnImgSetTex = EnsureFunction(asset, clsImage, "SetBrushFromTexture");
        var fnSetRenderScale = EnsureFunction(asset, clsWidget, "SetRenderScale");
        var fnSetRenderOpacity = EnsureFunction(asset, clsWidget, "SetRenderOpacity");
        var fnSetBlurStrength = EnsureFunction(asset, clsBgBlur, "SetBlurStrength");
        var fnStartsWith = EnsureFunction(asset, clsStrLib, "StartsWith");
        var fnConcatStr = EnsureFunction(asset, clsStrLib, "Concat_StrStr");
        var fnConvStrToText = EnsureFunction(asset, clsTextLib, "Conv_StringToText");
        var fnConvTextToStr = EnsureFunction(asset, clsTextLib, "Conv_TextToString");
        var fnGetCurrLang = EnsureFunction(asset, clsIntlLib, "GetCurrentLanguage");
        var fnKeyIsValid = EnsureFunction(asset, clsInputLib, "Key_IsValid");
        var fnKeyDispName = EnsureFunction(asset, clsInputLib, "Key_GetDisplayName");
        var fnCreateWidget = EnsureFunction(asset, clsWidgetBpLib, "Create");
        var fnAddChild = EnsureFunction(asset, clsPanelWidget, "AddChild");
        var fnSetBrushColor = EnsureFunction(asset, clsBorder, "SetBrushColor");
        var fnSetTextColor = EnsureFunction(asset, clsTextBlock, "SetColorAndOpacity");
        var fnSetVisibility = EnsureFunction(asset, clsWidget, "SetVisibility");

        var clsIdx = FPackageIndex.FromExport(2);
        var uberIdx = FPackageIndex.FromExport(0);
        var instWidgetFlags = EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ExportObject | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_InstancedReference | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_RepSkip | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_PersistentInstance | EPropertyFlags.CPF_HasGetValueTypeHash;
        var objFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var widgetFlags = objFlags | EPropertyFlags.CPF_InstancedReference;
        var editBoolFlags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor;
        var intFlags = objFlags;
        var strFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        var clsProps = clsExp.LoadedProperties.Where(p => p.Name.ToString() is not ("Item" or "TextBlockDescription")).ToList();
        if (!clsProps.Any(p => p.Name.ToString() == "SizeBox_0"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "SizeBox_0", clsSizeBox, instWidgetFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "BackgroundBlur_1"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "BackgroundBlur_1", clsBgBlur, instWidgetFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "Border_Rim"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "Border_Rim", clsBorder, instWidgetFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "Border_Base"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "Border_Base", clsBorder, instWidgetFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "Image_Grad"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "Image_Grad", clsImage, instWidgetFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "Border_Panel"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "Border_Panel", clsBorder, instWidgetFlags));
        if (!clsProps.Any(p => p.Name.ToString() == "ScrollBox_Content"))
            clsProps.Add(MakeObjectProp(asset, clsIdx, "ScrollBox_Content", clsScrollBox, instWidgetFlags));
        clsProps.Add(MakeObjectProp(asset, clsIdx, "LoadoutDataRef", clsLoadoutData, objFlags));
        clsProps.Add(MakeBoolProp(asset, "bCursorActive", editBoolFlags));
        clsProps.Add(MakeBoolProp(asset, "bOverlayActive"));
        clsProps.Add(MakeBoolProp(asset, "bAuroraRev"));
        clsProps.Add(MakeBoolProp(asset, "bCurBreathing"));
        clsProps.Add(MakeGenericProp(asset, "IntProperty", "CurStyle", 4, intFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "AuroraPhase", 4, intFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "CurBgR", 4, intFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "CurBgG", 4, intFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "CurBgB", 4, intFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "CurBg2R", 4, intFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "CurBg2G", 4, intFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "CurBg2B", 4, intFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "CurAccR", 4, intFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "CurAccG", 4, intFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "CurAccB", 4, intFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "CurAlpha", 4, intFlags));
        clsProps.Add(MakeGenericProp(asset, "FloatProperty", "CurScale", 4, intFlags));
        clsExp.LoadedProperties = clsProps.ToArray();

        var entryPointProp = uberFunc.LoadedProperties.First(p => p.Name.ToString() == "EntryPoint");
        uberFunc.LoadedProperties = new FProperty[]
        {
            entryPointProp,
            MakeStructProp(asset, "O_Timer", structTimerHandle, 8),
            MakeObjectProp(asset, uberIdx, "O_BaseObj", clsObject, objFlags),
            MakeObjectProp(asset, uberIdx, "O_Settings", clsSettingsSave, objFlags),
            MakeObjectProp(asset, uberIdx, "O_GameState", clsFsdGameState, objFlags),
            MakeObjectProp(asset, uberIdx, "O_Char", clsPlayerChar, objFlags),
            MakeObjectProp(asset, uberIdx, "O_PS", clsFsdPlayerState, objFlags),
            MakeObjectProp(asset, uberIdx, "O_RowWidget", clsLoadoutPlayers, widgetFlags),
            MakeObjectProp(asset, uberIdx, "O_Slot", clsPanelSlot, widgetFlags),
            MakeStructProp(asset, "O_Build", structBiBuild, 48),
            MakeArrayProp(asset, "O_AllBuilds", MakeStructProp(asset, "O_AllBuilds", structBiBuild, 48)),
            MakeArrayProp(asset, "O_ChunkBuilds", MakeStructProp(asset, "O_ChunkBuilds", structBiBuild, 48)),
            MakeStructProp(asset, "O_Key", structKey, 24),
            MakeStructProp(asset, "O_CursorKey", structKey, 24),
            MakeStructProp(asset, "O_Col", structLinearColor, 16),
            MakeGenericProp(asset, "FloatProperty", "O_T1", 4, intFlags),
            MakeGenericProp(asset, "FloatProperty", "O_T2", 4, intFlags),
            MakeGenericProp(asset, "FloatProperty", "O_T3", 4, intFlags),
            MakeGenericProp(asset, "FloatProperty", "O_Blend", 4, intFlags),
            MakeGenericProp(asset, "FloatProperty", "O_InvBlend", 4, intFlags),
            MakeGenericProp(asset, "FloatProperty", "O_Shift", 4, intFlags),
            MakeGenericProp(asset, "FloatProperty", "O_InvShift", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "O_Len", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "O_Idx", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "O_ChunkCnt", 4, intFlags),
            MakeGenericProp(asset, "IntProperty", "O_Dummy", 4, intFlags),
            MakeBoolProp(asset, "O_Cond"),
            MakeBoolProp(asset, "O_IsZh"),
            MakeBoolProp(asset, "O_Toggle"),
            MakeGenericProp(asset, "StrProperty", "O_Lang", 16, strFlags),
            MakeGenericProp(asset, "StrProperty", "O_KeyDisp", 16, strFlags),
            MakeGenericProp(asset, "StrProperty", "O_CurKeyDisp", 16, strFlags),
            MakeGenericProp(asset, "StrProperty", "O_HintStr", 16, strFlags),
            MakeGenericProp(asset, "TextProperty", "O_KeyText", 24, EPropertyFlags.CPF_None),
            MakeGenericProp(asset, "TextProperty", "O_HintText", 24, EPropertyFlags.CPF_None),
        };
        uberFunc.FunctionFlags |= EFunctionFlags.FUNC_HasDefaults;

        var asm = new KismetAssembler(asset);
        asm.Emit(CompJump(Local(asset, uberIdx, "EntryPoint")));

        // Construct (@10): start collapsed + start lightweight 0.05s AuroraTick timer
        asm.Label("entry10");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bOverlayActive"), new EX_False()));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bAuroraRev"), new EX_False()));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bCurBreathing"), new EX_False()));
        asm.Emit(Let(Inst(asset, clsIdx, "CurStyle"), new EX_IntZero()));
        asm.Emit(Let(Inst(asset, clsIdx, "AuroraPhase"), FloatConst(0.0f)));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBgR"), FloatConst(SettingsBuilder.DefBgR)));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBgG"), FloatConst(SettingsBuilder.DefBgG)));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBgB"), FloatConst(SettingsBuilder.DefBgB)));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBg2R"), FloatConst(SettingsBuilder.DefBg2R)));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBg2G"), FloatConst(SettingsBuilder.DefBg2G)));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBg2B"), FloatConst(SettingsBuilder.DefBg2B)));
        asm.Emit(Let(Inst(asset, clsIdx, "CurAccR"), FloatConst(SettingsBuilder.DefAccentR)));
        asm.Emit(Let(Inst(asset, clsIdx, "CurAccG"), FloatConst(SettingsBuilder.DefAccentG)));
        asm.Emit(Let(Inst(asset, clsIdx, "CurAccB"), FloatConst(SettingsBuilder.DefAccentB)));
        asm.Emit(Let(Inst(asset, clsIdx, "CurAlpha"), FloatConst(SettingsBuilder.DefBgAlpha)));
        asm.Emit(Let(Inst(asset, clsIdx, "CurScale"), FloatConst(SettingsBuilder.DefOverlayScale)));
        asm.Emit(CallOn(asset, new EX_Self(), fnSetVisibility, ByteConst(1)));
        asm.Emit(Let(Local(asset, uberIdx, "O_Timer"),
            CallOn(asset, ObjConst(cdoSysLib), fnSetTimer,
                new EX_Self(), StrConst("AuroraTick"), FloatConst(0.05f), new EX_True(), FloatConst(0.05f), FloatConst(0.0f))));
        asm.Emit(Ret(new EX_Nothing()));

        // RefreshOverlay custom event
        asm.Label("refreshEntry");
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "ScrollBox_Content"), "ClearChildren"));

        // Ensure LoadoutDataRef initialized once
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "LoadoutDataRef"))));
        asm.JumpIfNot("ovSpawnLD", Local(asset, uberIdx, "O_Cond"));
        asm.Jump("ovLoadSettings");
        asm.Label("ovSpawnLD");
        asm.Emit(LetObj(Local(asset, uberIdx, "O_BaseObj"),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnSpawnObj, ObjConst(clsLoadoutData), new EX_Self())));
        asm.Emit(LetObj(Inst(asset, clsIdx, "LoadoutDataRef"),
            DynCast(clsLoadoutData, Local(asset, uberIdx, "O_BaseObj"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "LoadoutDataRef"))));
        asm.JumpIfNot("ovLoadSettings", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "LoadoutDataRef"), fnLdInit));

        // Load settings & snapshot Aurora Tone A, Tone B & Opacity
        asm.Label("ovLoadSettings");
        SettingsBuilder.EmitEnsureSettings(asset, asm, uberIdx, cdoStateMgr, fnGetState, fnRegState,
            cdoGameplayStatics, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, clsSettingsSave,
            "O_BaseObj", "O_Settings", "O_Cond", "ovSet");
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "O_Settings"))));
        asm.JumpIfNot("ovGatherBuilds", Local(asset, uberIdx, "O_Cond"));

        asm.Emit(Let(Inst(asset, clsIdx, "CurBgR"), Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "BgR"))));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBgG"), Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "BgG"))));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBgB"), Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "BgB"))));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBg2R"), Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "Bg2R"))));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBg2G"), Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "Bg2G"))));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBg2B"), Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "Bg2B"))));
        // Legacy save fallback: if Bg2 RGB are all 0, initialize to DefBg2
        asm.Emit(Let(Local(asset, uberIdx, "O_T1"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF, Inst(asset, clsIdx, "CurBg2R"),
                CallOn(asset, ObjConst(cdoMathLib), fnAddF, Inst(asset, clsIdx, "CurBg2G"), Inst(asset, clsIdx, "CurBg2B")))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessF, Local(asset, uberIdx, "O_T1"), FloatConst(0.005f))));
        asm.JumpIfNot("ovBg2Ok", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBg2R"), FloatConst(SettingsBuilder.DefBg2R)));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBg2G"), FloatConst(SettingsBuilder.DefBg2G)));
        asm.Emit(Let(Inst(asset, clsIdx, "CurBg2B"), FloatConst(SettingsBuilder.DefBg2B)));
        asm.Label("ovBg2Ok");
        asm.Emit(Let(Inst(asset, clsIdx, "CurAccR"), Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "AccentR"))));
        asm.Emit(Let(Inst(asset, clsIdx, "CurAccG"), Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "AccentG"))));
        asm.Emit(Let(Inst(asset, clsIdx, "CurAccB"), Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "AccentB"))));
        asm.Emit(Let(Inst(asset, clsIdx, "CurAlpha"), Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "BgAlpha"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessF, Inst(asset, clsIdx, "CurAlpha"), FloatConst(0.08f))));
        asm.JumpIfNot("ovAlphaOk", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(Let(Inst(asset, clsIdx, "CurAlpha"), FloatConst(SettingsBuilder.DefBgAlpha)));
        asm.Label("ovAlphaOk");
        // Resolve VisualStyle (0=StaticAurora, 1=BreathingAurora, 2=SolidGlass; clamp any removed >=3 back to 0)
        asm.Emit(Let(Inst(asset, clsIdx, "CurStyle"),
            Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "VisualStyle"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Inst(asset, clsIdx, "CurStyle"), IntConst(3))));
        asm.JumpIfNot("ovStyleClamp", Local(asset, uberIdx, "O_Cond"));
        asm.Jump("ovStyleMig");
        asm.Label("ovStyleClamp");
        asm.Emit(Let(Inst(asset, clsIdx, "CurStyle"), new EX_IntZero()));
        asm.Label("ovStyleMig");
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "CurStyle"), new EX_IntZero())));
        asm.JumpIfNot("ovStyleSet", Local(asset, uberIdx, "O_Cond"));
        asm.JumpIfNot("ovStyleSet", Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "bAuroraBreathing")));
        asm.Emit(Let(Inst(asset, clsIdx, "CurStyle"), new EX_IntOne()));
        asm.Label("ovStyleSet");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bCurBreathing"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "CurStyle"), new EX_IntOne())));

        // Dynamic BlurStrength: 0.0 at <=15% opacity (crystal-clear see-through) -> 10.0 at 95%
        asm.Emit(Let(Local(asset, uberIdx, "O_T1"),
            CallOn(asset, ObjConst(cdoMathLib), fnMulF,
                CallOn(asset, ObjConst(cdoMathLib), fnSubF, Inst(asset, clsIdx, "CurAlpha"), FloatConst(0.15f)),
                FloatConst(12.5f))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessF, Local(asset, uberIdx, "O_T1"), FloatConst(0.0f))));
        asm.JumpIfNot("ovBlurHi", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "O_T1"), FloatConst(0.0f)));
        asm.Label("ovBlurHi");
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterF, Local(asset, uberIdx, "O_T1"), FloatConst(10.0f))));
        asm.JumpIfNot("ovBlurSet", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "O_T1"), FloatConst(10.0f)));
        asm.Label("ovBlurSet");
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "BackgroundBlur_1"), fnSetBlurStrength, Local(asset, uberIdx, "O_T1")));

        // Dynamic Content RenderOpacity: 0.55 at 10% opacity -> 1.00 at >=77% (clean see-through yet readable)
        asm.Emit(Let(Local(asset, uberIdx, "O_T1"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF, FloatConst(0.50f),
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurAlpha"), FloatConst(0.65f)))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessF, Local(asset, uberIdx, "O_T1"), FloatConst(0.55f))));
        asm.JumpIfNot("ovOpHi", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "O_T1"), FloatConst(0.55f)));
        asm.Label("ovOpHi");
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterF, Local(asset, uberIdx, "O_T1"), FloatConst(1.0f))));
        asm.JumpIfNot("ovOpSet", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "O_T1"), FloatConst(1.0f)));
        asm.Label("ovOpSet");
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_Panel"), fnSetRenderOpacity, Local(asset, uberIdx, "O_T1")));

        // OverlayScale (0.60 ~ 1.40, fallback to 1.00 for legacy saves)
        asm.Emit(Let(Inst(asset, clsIdx, "CurScale"), Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "OverlayScale"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessF, Inst(asset, clsIdx, "CurScale"), FloatConst(0.50f))));
        asm.JumpIfNot("ovScaleOk", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(Let(Inst(asset, clsIdx, "CurScale"), FloatConst(SettingsBuilder.DefOverlayScale)));
        asm.Label("ovScaleOk");
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "SizeBox_0"), fnSetRenderScale,
            new EX_StructConst
            {
                Struct = structVec2,
                StructSize = 8,
                Value = new KismetExpression[] { Inst(asset, clsIdx, "CurScale"), Inst(asset, clsIdx, "CurScale") }
            }));
        // Apply subtle translucent bottom-right hint tint (Accent RGB at 0.72 opacity so it never distracts)
        asm.Emit(Let(Local(asset, uberIdx, "O_Col"),
            CallOn(asset, ObjConst(cdoMathLib), fnMakeColor,
                Inst(asset, clsIdx, "CurAccR"), Inst(asset, clsIdx, "CurAccG"), Inst(asset, clsIdx, "CurAccB"), FloatConst(0.72f))));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "TextBlockName"), fnSetTextColor,
            new EX_StructConst
            {
                Struct = structSlateColor,
                StructSize = 40,
                Value = new KismetExpression[] { Local(asset, uberIdx, "O_Col"), ByteConst(0) }
            }));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bOverlayActive"), new EX_True()));

        // Gather all active player builds (supports 1..16+ players)
        asm.Label("ovGatherBuilds");
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrClear, Local(asset, uberIdx, "O_AllBuilds")));
        asm.Emit(LetObj(Local(asset, uberIdx, "O_GameState"),
            CallOn(asset, ObjConst(cdoGameFuncLib), fnGetFsdGameState, new EX_Self())));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "O_GameState"))));
        asm.JumpIfNot("ovUpdateHint", Local(asset, uberIdx, "O_Cond"));

        asm.Emit(Let(Local(asset, uberIdx, "O_Len"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen,
                Ctx(asset, Local(asset, uberIdx, "O_GameState"), Inst(asset, clsFsdGameState, "ActivePlayerCharacters")))));
        asm.Emit(Let(Local(asset, uberIdx, "O_Idx"), new EX_IntZero()));
        asm.Label("ovCharLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "O_Idx"), Local(asset, uberIdx, "O_Len"))));
        asm.JumpIfNot("ovBuildRows", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            Ctx(asset, Local(asset, uberIdx, "O_GameState"), Inst(asset, clsFsdGameState, "ActivePlayerCharacters")),
            Local(asset, uberIdx, "O_Idx"), Local(asset, uberIdx, "O_Char")));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "O_Char"))));
        asm.JumpIfNot("ovCharNext", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(LetObj(Local(asset, uberIdx, "O_PS"),
            DynCast(clsFsdPlayerState, CallOn(asset, Local(asset, uberIdx, "O_Char"), fnGetPS))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "O_PS"))));
        asm.JumpIfNot("ovCharNext", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "LoadoutDataRef"), fnBuildFromPS,
            Local(asset, uberIdx, "O_PS"), Local(asset, uberIdx, "O_Build")));
        asm.Emit(Let(Local(asset, uberIdx, "O_Dummy"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrAdd, Local(asset, uberIdx, "O_AllBuilds"), Local(asset, uberIdx, "O_Build"))));
        asm.Label("ovCharNext");
        asm.Emit(Let(Local(asset, uberIdx, "O_Idx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "O_Idx"), new EX_IntOne())));
        asm.Jump("ovCharLoop");

        // Chunk O_AllBuilds into rows of 4 players each (for 5..16+ player lobbies!)
        asm.Label("ovBuildRows");
        asm.Emit(Let(Local(asset, uberIdx, "O_Len"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen, Local(asset, uberIdx, "O_AllBuilds"))));
        asm.Emit(Let(Local(asset, uberIdx, "O_Idx"), new EX_IntZero()));
        asm.Label("ovRowLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "O_Idx"), Local(asset, uberIdx, "O_Len"))));
        asm.JumpIfNot("ovShowSelf", Local(asset, uberIdx, "O_Cond"));

        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrClear, Local(asset, uberIdx, "O_ChunkBuilds")));
        asm.Emit(Let(Local(asset, uberIdx, "O_ChunkCnt"), new EX_IntZero()));
        asm.Label("ovChunkFill");
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "O_ChunkCnt"), IntConst(4))));
        asm.JumpIfNot("ovEmitRow", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "O_Idx"), Local(asset, uberIdx, "O_Len"))));
        asm.JumpIfNot("ovEmitRow", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            Local(asset, uberIdx, "O_AllBuilds"), Local(asset, uberIdx, "O_Idx"), Local(asset, uberIdx, "O_Build")));
        asm.Emit(Let(Local(asset, uberIdx, "O_Dummy"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrAdd, Local(asset, uberIdx, "O_ChunkBuilds"), Local(asset, uberIdx, "O_Build"))));
        asm.Emit(Let(Local(asset, uberIdx, "O_Idx"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "O_Idx"), new EX_IntOne())));
        asm.Emit(Let(Local(asset, uberIdx, "O_ChunkCnt"), CallOn(asset, ObjConst(cdoMathLib), fnAddInt, Local(asset, uberIdx, "O_ChunkCnt"), new EX_IntOne())));
        asm.Jump("ovChunkFill");

        asm.Label("ovEmitRow");
        asm.Emit(LetObj(Local(asset, uberIdx, "O_RowWidget"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsLoadoutPlayers), new EX_NoObject())));
        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnSetArrProp,
            Local(asset, uberIdx, "O_RowWidget"), NameConst(asset, "Builds"), Local(asset, uberIdx, "O_ChunkBuilds")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "O_RowWidget"), NameConst(asset, "ShowNames"), new EX_True()));
        // Solo player (O_Len == 1): center card inside overlay; 2+ players (incl. 5+ row 2): keep classic left alignment
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, "O_Len"), new EX_IntOne())));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "O_RowWidget"), NameConst(asset, "bCenterRow"), Local(asset, uberIdx, "O_Cond")));
        asm.Emit(LetObj(Local(asset, uberIdx, "O_Slot"),
            CallOn(asset, Inst(asset, clsIdx, "ScrollBox_Content"), fnAddChild, Local(asset, uberIdx, "O_RowWidget"))));
        asm.Jump("ovRowLoop");

        asm.Label("ovShowSelf");
        // ESlateVisibility::SelfHitTestInvisible = 4
        asm.Emit(CallOn(asset, new EX_Self(), fnSetVisibility, ByteConst(4)));

        // UpdateHintText custom event (shared tail of RefreshOverlay)
        asm.Label("ovUpdateHint");
        asm.Emit(Let(Local(asset, uberIdx, "O_Key"), KeyConst(asset, structKey, "CapsLock")));
        asm.Emit(Let(Local(asset, uberIdx, "O_CursorKey"), KeyConst(asset, structKey, "MiddleMouseButton")));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Toggle"), new EX_False()));
        SettingsBuilder.EmitEnsureSettings(asset, asm, uberIdx, cdoStateMgr, fnGetState, fnRegState,
            cdoGameplayStatics, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, clsSettingsSave,
            "O_BaseObj", "O_Settings", "O_Cond", "ovHintSet");
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "O_Settings"))));
        asm.JumpIfNot("ovKeyNameMap", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Toggle"),
            Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "bToggleMode"))));
        asm.Emit(Let(Local(asset, uberIdx, "O_Key"), Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "Hotkey"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoInputLib), fnKeyIsValid, Local(asset, uberIdx, "O_Key"))));
        asm.JumpIfNot("ovKeyFallback", Local(asset, uberIdx, "O_Cond"));
        asm.Jump("ovReadCurKey");
        asm.Label("ovKeyFallback");
        asm.Emit(Let(Local(asset, uberIdx, "O_Key"), KeyConst(asset, structKey, "CapsLock")));

        asm.Label("ovReadCurKey");
        asm.Emit(Let(Local(asset, uberIdx, "O_CursorKey"), Ctx(asset, Local(asset, uberIdx, "O_Settings"), Inst(asset, clsSettingsSave, "CursorKey"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoInputLib), fnKeyIsValid, Local(asset, uberIdx, "O_CursorKey"))));
        asm.JumpIfNot("ovCurKeyFallback", Local(asset, uberIdx, "O_Cond"));
        asm.Jump("ovKeyNameMap");
        asm.Label("ovCurKeyFallback");
        asm.Emit(Let(Local(asset, uberIdx, "O_CursorKey"), KeyConst(asset, structKey, "MiddleMouseButton")));

        asm.Label("ovKeyNameMap");
        asm.Emit(Let(Local(asset, uberIdx, "O_KeyText"),
            CallOn(asset, ObjConst(cdoInputLib), fnKeyDispName, Local(asset, uberIdx, "O_Key"))));
        asm.Emit(Let(Local(asset, uberIdx, "O_KeyDisp"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvTextToStr, Local(asset, uberIdx, "O_KeyText"))));
        asm.Emit(Let(Local(asset, uberIdx, "O_KeyText"),
            CallOn(asset, ObjConst(cdoInputLib), fnKeyDispName, Local(asset, uberIdx, "O_CursorKey"))));
        asm.Emit(Let(Local(asset, uberIdx, "O_CurKeyDisp"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvTextToStr, Local(asset, uberIdx, "O_KeyText"))));

        asm.Emit(Let(Local(asset, uberIdx, "O_Lang"), CallOn(asset, ObjConst(cdoIntlLib), fnGetCurrLang)));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_IsZh"),
            CallOn(asset, ObjConst(cdoStrLib), fnStartsWith, Local(asset, uberIdx, "O_Lang"), StrConst("zh"), ByteConst(1))));
        asm.JumpIfNot("ovHintEn", Local(asset, uberIdx, "O_IsZh"));

        // ZH hint (dynamic CursorKey + Hold vs Toggle)
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, StrConst("["), Local(asset, uberIdx, "O_CurKeyDisp"))));
        asm.JumpIfNot("ovHintZhShow", Inst(asset, clsIdx, "bCursorActive"));
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "O_HintStr"), UniStrConst("] 收回光标  |  "))));
        asm.Jump("ovHintZhAct");
        asm.Label("ovHintZhShow");
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "O_HintStr"), UniStrConst("] 启用光标  |  "))));
        asm.Label("ovHintZhAct");
        asm.JumpIfNot("ovHintZhHold", Local(asset, uberIdx, "O_Toggle"));
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "O_HintStr"), UniStrConst("再按 "))));
        asm.Jump("ovHintZhTail");
        asm.Label("ovHintZhHold");
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "O_HintStr"), UniStrConst("松开 "))));
        asm.Label("ovHintZhTail");
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "O_HintStr"), Local(asset, uberIdx, "O_KeyDisp"))));
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "O_HintStr"), UniStrConst(" 关闭"))));
        asm.Jump("ovApplyHint");

        // EN hint (dynamic CursorKey + Hold vs Toggle)
        asm.Label("ovHintEn");
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, StrConst("["), Local(asset, uberIdx, "O_CurKeyDisp"))));
        asm.JumpIfNot("ovHintEnShow", Inst(asset, clsIdx, "bCursorActive"));
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "O_HintStr"), StrConst("] Hide Cursor  |  "))));
        asm.Jump("ovHintEnAct");
        asm.Label("ovHintEnShow");
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "O_HintStr"), StrConst("] Enable Cursor  |  "))));
        asm.Label("ovHintEnAct");
        asm.JumpIfNot("ovHintEnHold", Local(asset, uberIdx, "O_Toggle"));
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "O_HintStr"), StrConst("Press "))));
        asm.Jump("ovHintEnTail");
        asm.Label("ovHintEnHold");
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "O_HintStr"), StrConst("Release "))));
        asm.Label("ovHintEnTail");
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "O_HintStr"), Local(asset, uberIdx, "O_KeyDisp"))));
        asm.Emit(Let(Local(asset, uberIdx, "O_HintStr"),
            CallOn(asset, ObjConst(cdoStrLib), fnConcatStr, Local(asset, uberIdx, "O_HintStr"), StrConst(" to Close"))));

        asm.Label("ovApplyHint");
        asm.Emit(Let(Local(asset, uberIdx, "O_HintText"),
            CallOn(asset, ObjConst(cdoTextLib), fnConvStrToText, Local(asset, uberIdx, "O_HintStr"))));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "TextBlockName"), "SetText", Local(asset, uberIdx, "O_HintText")));
        // Immediately apply current Aurora colors so first frame is never stale
        asm.Jump("auroraApply");

        // ClearOverlay custom event
        asm.Label("clearEntry");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bOverlayActive"), new EX_False()));
        asm.Emit(CallVirtOn(asset, Inst(asset, clsIdx, "ScrollBox_Content"), "ClearChildren"));
        asm.Emit(CallOn(asset, new EX_Self(), fnSetVisibility, ByteConst(1)));
        asm.Emit(Ret(new EX_Nothing()));

        // AuroraTick custom event (0.05s smooth dual-tone Aurora shift; short-circuits when hidden or Static Gradient)
        asm.Label("auroraTickEntry");
        asm.JumpIfNot("auroraDone", Inst(asset, clsIdx, "bOverlayActive"));
        asm.JumpIfNot("auroraDone", Inst(asset, clsIdx, "bCurBreathing"));
        asm.JumpIfNot("auroraFwd", Inst(asset, clsIdx, "bAuroraRev"));
        // Reverse: AuroraPhase -= 0.025 (4.0s full smooth breathing cycle)
        asm.Emit(Let(Inst(asset, clsIdx, "AuroraPhase"),
            CallOn(asset, ObjConst(cdoMathLib), fnSubF, Inst(asset, clsIdx, "AuroraPhase"), FloatConst(0.025f))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessEqF, Inst(asset, clsIdx, "AuroraPhase"), FloatConst(0.0f))));
        asm.JumpIfNot("auroraApply", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(Let(Inst(asset, clsIdx, "AuroraPhase"), FloatConst(0.0f)));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bAuroraRev"), new EX_False()));
        asm.Jump("auroraApply");

        asm.Label("auroraFwd");
        asm.Emit(Let(Inst(asset, clsIdx, "AuroraPhase"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF, Inst(asset, clsIdx, "AuroraPhase"), FloatConst(0.025f))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterEqF, Inst(asset, clsIdx, "AuroraPhase"), FloatConst(1.0f))));
        asm.JumpIfNot("auroraApply", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(Let(Inst(asset, clsIdx, "AuroraPhase"), FloatConst(1.0f)));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bAuroraRev"), new EX_True()));

        // Visual Style paint dispatch (2=Solid Glass, 3=DRG Terminal, 4=DRG Tactical, 0/1=Aurora)
        asm.Label("auroraApply");
        // Style 2: Solid Glass (single-tone base, gradient hidden, subtle matching rim)
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Inst(asset, clsIdx, "CurStyle"), IntConst(2))));
        asm.JumpIfNot("visPaintAurora", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "O_Col"),
            CallOn(asset, ObjConst(cdoMathLib), fnMakeColor,
                Inst(asset, clsIdx, "CurBgR"), Inst(asset, clsIdx, "CurBgG"), Inst(asset, clsIdx, "CurBgB"), Inst(asset, clsIdx, "CurAlpha"))));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_Base"), fnSetBrushColor, Local(asset, uberIdx, "O_Col")));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Image_Grad"), fnImgSetColor,
            LinearColorConst(structLinearColor, 0.0f, 0.0f, 0.0f, 0.0f)));
        asm.Emit(Let(Local(asset, uberIdx, "O_T1"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF, FloatConst(0.20f),
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, FloatConst(0.80f), Inst(asset, clsIdx, "CurBgR")))));
        asm.Emit(Let(Local(asset, uberIdx, "O_T2"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF, FloatConst(0.20f),
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, FloatConst(0.80f), Inst(asset, clsIdx, "CurBgG")))));
        asm.Emit(Let(Local(asset, uberIdx, "O_T3"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF, FloatConst(0.20f),
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, FloatConst(0.80f), Inst(asset, clsIdx, "CurBgB")))));
        asm.Emit(Let(Local(asset, uberIdx, "O_Shift"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF, FloatConst(0.25f),
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurAlpha"), FloatConst(0.65f)))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterF, Local(asset, uberIdx, "O_Shift"), FloatConst(0.85f))));
        asm.JumpIfNot("visSolidRim", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "O_Shift"), FloatConst(0.85f)));
        asm.Label("visSolidRim");
        asm.Emit(Let(Local(asset, uberIdx, "O_Col"),
            CallOn(asset, ObjConst(cdoMathLib), fnMakeColor,
                Local(asset, uberIdx, "O_T1"), Local(asset, uberIdx, "O_T2"), Local(asset, uberIdx, "O_T3"), Local(asset, uberIdx, "O_Shift"))));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_Rim"), fnSetBrushColor, Local(asset, uberIdx, "O_Col")));
        asm.Jump("auroraDone");

        // Style 0/1: Static Gradient vs Breathing Aurora blend calculation
        asm.Label("visPaintAurora");
        asm.JumpIfNot("auroraStaticVals", Inst(asset, clsIdx, "bCurBreathing"));
        asm.Emit(Let(Local(asset, uberIdx, "O_T1"),
            CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "AuroraPhase"), Inst(asset, clsIdx, "AuroraPhase"))));
        asm.Emit(Let(Local(asset, uberIdx, "O_T2"),
            CallOn(asset, ObjConst(cdoMathLib), fnSubF, FloatConst(3.0f),
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, FloatConst(2.0f), Inst(asset, clsIdx, "AuroraPhase")))));
        asm.Emit(Let(Local(asset, uberIdx, "O_Blend"),
            CallOn(asset, ObjConst(cdoMathLib), fnMulF, Local(asset, uberIdx, "O_T1"), Local(asset, uberIdx, "O_T2"))));
        asm.Emit(Let(Local(asset, uberIdx, "O_InvBlend"),
            CallOn(asset, ObjConst(cdoMathLib), fnSubF, FloatConst(1.0f), Local(asset, uberIdx, "O_Blend"))));
        // Full-range breathing shift (0.0 -> 1.0): Tone A and Tone B smoothly swap top <-> bottom!
        asm.Emit(Let(Local(asset, uberIdx, "O_Shift"), Local(asset, uberIdx, "O_Blend")));
        asm.Emit(Let(Local(asset, uberIdx, "O_InvShift"), Local(asset, uberIdx, "O_InvBlend")));
        asm.Jump("auroraPaint");

        asm.Label("auroraStaticVals");
        asm.Emit(Let(Local(asset, uberIdx, "O_Blend"), FloatConst(0.5f)));
        asm.Emit(Let(Local(asset, uberIdx, "O_InvBlend"), FloatConst(0.5f)));
        asm.Emit(Let(Local(asset, uberIdx, "O_Shift"), FloatConst(0.0f)));
        asm.Emit(Let(Local(asset, uberIdx, "O_InvShift"), FloatConst(1.0f)));

        asm.Label("auroraPaint");

        // 1) Border_Base (solid GPU Layer 0): Lerp(ToneA, ToneB, Shift) at CurAlpha
        asm.Emit(Let(Local(asset, uberIdx, "O_T1"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF,
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurBgR"), Local(asset, uberIdx, "O_InvShift")),
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurBg2R"), Local(asset, uberIdx, "O_Shift")))));
        asm.Emit(Let(Local(asset, uberIdx, "O_T2"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF,
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurBgG"), Local(asset, uberIdx, "O_InvShift")),
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurBg2G"), Local(asset, uberIdx, "O_Shift")))));
        asm.Emit(Let(Local(asset, uberIdx, "O_T3"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF,
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurBgB"), Local(asset, uberIdx, "O_InvShift")),
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurBg2B"), Local(asset, uberIdx, "O_Shift")))));
        asm.Emit(Let(Local(asset, uberIdx, "O_Col"),
            CallOn(asset, ObjConst(cdoMathLib), fnMakeColor,
                Local(asset, uberIdx, "O_T1"), Local(asset, uberIdx, "O_T2"), Local(asset, uberIdx, "O_T3"), Inst(asset, clsIdx, "CurAlpha"))));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_Base"), fnSetBrushColor, Local(asset, uberIdx, "O_Col")));

        // 2) Image_Grad (GPU vertical linear alpha gradient Layer 1): boosted alpha min(CurAlpha * 1.55, 0.92) so low-opacity gradient stays vivid!
        asm.Emit(Let(Local(asset, uberIdx, "O_T1"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF,
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurBg2R"), Local(asset, uberIdx, "O_InvShift")),
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurBgR"), Local(asset, uberIdx, "O_Shift")))));
        asm.Emit(Let(Local(asset, uberIdx, "O_T2"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF,
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurBg2G"), Local(asset, uberIdx, "O_InvShift")),
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurBgG"), Local(asset, uberIdx, "O_Shift")))));
        asm.Emit(Let(Local(asset, uberIdx, "O_T3"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF,
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurBg2B"), Local(asset, uberIdx, "O_InvShift")),
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurBgB"), Local(asset, uberIdx, "O_Shift")))));
        asm.Emit(Let(Local(asset, uberIdx, "O_Shift"),
            CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurAlpha"), FloatConst(1.55f))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterF, Local(asset, uberIdx, "O_Shift"), FloatConst(0.92f))));
        asm.JumpIfNot("auroraGradSet", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "O_Shift"), FloatConst(0.92f)));
        asm.Label("auroraGradSet");
        asm.Emit(Let(Local(asset, uberIdx, "O_Col"),
            CallOn(asset, ObjConst(cdoMathLib), fnMakeColor,
                Local(asset, uberIdx, "O_T1"), Local(asset, uberIdx, "O_T2"), Local(asset, uberIdx, "O_T3"), Local(asset, uberIdx, "O_Shift"))));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Image_Grad"), fnImgSetColor, Local(asset, uberIdx, "O_Col")));

        // 3) Glowing 2px Aurora Rim (fades smoothly with CurAlpha: min(0.22 + CurAlpha * 0.65, 0.85))
        void EmitRimChannel(string outLocal, string aProp, string bProp)
        {
            asm.Emit(Let(Local(asset, uberIdx, outLocal),
                CallOn(asset, ObjConst(cdoMathLib), fnAddF, FloatConst(0.18f),
                    CallOn(asset, ObjConst(cdoMathLib), fnMulF, FloatConst(0.82f),
                        CallOn(asset, ObjConst(cdoMathLib), fnAddF,
                            CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, aProp), Local(asset, uberIdx, "O_Blend")),
                            CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, bProp), Local(asset, uberIdx, "O_InvBlend")))))));
        }
        EmitRimChannel("O_T1", "CurBgR", "CurBg2R");
        EmitRimChannel("O_T2", "CurBgG", "CurBg2G");
        EmitRimChannel("O_T3", "CurBgB", "CurBg2B");
        asm.Emit(Let(Local(asset, uberIdx, "O_Shift"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddF, FloatConst(0.22f),
                CallOn(asset, ObjConst(cdoMathLib), fnMulF, Inst(asset, clsIdx, "CurAlpha"), FloatConst(0.65f)))));
        asm.Emit(LetBool(Local(asset, uberIdx, "O_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterF, Local(asset, uberIdx, "O_Shift"), FloatConst(0.85f))));
        asm.JumpIfNot("auroraRimSet", Local(asset, uberIdx, "O_Cond"));
        asm.Emit(Let(Local(asset, uberIdx, "O_Shift"), FloatConst(0.85f)));
        asm.Label("auroraRimSet");
        asm.Emit(Let(Local(asset, uberIdx, "O_Col"),
            CallOn(asset, ObjConst(cdoMathLib), fnMakeColor,
                Local(asset, uberIdx, "O_T1"), Local(asset, uberIdx, "O_T2"), Local(asset, uberIdx, "O_T3"), Local(asset, uberIdx, "O_Shift"))));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "Border_Rim"), fnSetBrushColor, Local(asset, uberIdx, "O_Col")));

        asm.Label("auroraDone");
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        uberFunc.ScriptBytecode = asm.Build();
        uint refreshOff = asm.GetLabelOffset("refreshEntry");
        uint updateHintOff = asm.GetLabelOffset("ovUpdateHint");
        uint clearOff = asm.GetLabelOffset("clearEntry");
        uint auroraTickOff = asm.GetLabelOffset("auroraTickEntry");

        AddCustomEvent(asset, clsExp, constructFunc, clsIdx, uberIdx, "RefreshOverlay", refreshOff);
        AddCustomEvent(asset, clsExp, constructFunc, clsIdx, uberIdx, "UpdateHintText", updateHintOff);
        AddCustomEvent(asset, clsExp, constructFunc, clsIdx, uberIdx, "ClearOverlay", clearOff);
        AddCustomEvent(asset, clsExp, constructFunc, clsIdx, uberIdx, "AuroraTick", auroraTickOff);

        foreach (var st in new[] { structBiBuild, structKey, structLinearColor, structSlateColor, structTimerHandle, structVec2 })
        {
            if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == st.Index))
                uberFunc.SerializationBeforeSerializationDependencies.Add(st);
        }
        SyncFunctionDeps(uberFunc, clsSettingsSave, clsStateMgr, cdoStateMgr, fnGetState, fnRegState,
            clsLoadoutData, fnLdInit, fnBuildFromPS, clsLoadoutPlayers, structBiBuild, clsObject,
            clsFsdGameState, clsFsdPlayerState, clsPlayerChar, cdoGameFuncLib, fnGetFsdGameState, fnGetPS,
            cdoGameplayStatics, fnSpawnObj, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, fnSetTimer, fnSetBoolProp, fnSetArrProp,
            cdoArrLib, fnArrLen, fnArrGet, fnArrAdd, fnArrClear, cdoMathLib, fnAddInt, fnLessInt, fnEqInt,
            fnMulF, fnAddF, fnSubF, fnLessF, fnGreaterF, fnGreaterEqF, fnLessEqF, fnMakeColor,
            cdoStrLib, fnStartsWith, fnConcatStr, cdoTextLib, fnConvStrToText, fnConvTextToStr, cdoIntlLib, fnGetCurrLang,
            cdoInputLib, fnKeyIsValid, fnKeyDispName, clsTextBlock, fnSetTextColor,
            clsImage, fnImgSetColor, texGrad, clsWidget, fnSetRenderScale, fnSetRenderOpacity, clsBgBlur, fnSetBlurStrength, clsSizeBox,
            cdoWidgetBpLib, fnCreateWidget, fnAddChild, fnSetBrushColor, fnSetVisibility,
            structLinearColor, structKey, structSlateColor, structTimerHandle, structVec2);
        SyncExportDeps(clsExp, clsSizeBox, clsBgBlur, clsBorder, clsImage, clsScrollBox, clsLoadoutData);

        foreach (var n in new[] { "BoolProperty", "IntProperty", "FloatProperty", "StrProperty", "TextProperty", "ObjectProperty", "ArrayProperty", "StructProperty", "EnumProperty", "ByteProperty", "LinearColor", "SlateColor", "SlateBrush", "ResourceObject", "SlateChildSize", "ESlateSizeRule", "ESlateSizeRule::Fill", "ESlateVisibility", "ESlateVisibility::Visible", "EWidgetClipping", "EWidgetClipping::ClipToBounds", "EConsumeMouseWheel", "EConsumeMouseWheel::Always", "Vector2D", "Key", "TimerHandle", "Margin", "EHorizontalAlignment", "EVerticalAlignment", "HAlign_Center", "HAlign_Right", "HAlign_Fill", "VAlign_Center", "VAlign_Fill" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "OverlayWidget.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath} (Refresh=@{refreshOff}, UpdateHint=@{updateHintOff}, Clear=@{clearOff}, AuroraTick=@{auroraTickOff})");
    }

    // =========================================================================
    // 2. BuildInspector.uasset
    //    - SyncLocalPerks (3.0s loop, 3-pass Passive/Active/Season7 Proficiency, cap 32)
    //    - PollOverlayInput (0.03s loop: hold Hotkey -> show CS2 overlay; MiddleMouseButton toggles cursor;
    //      release Hotkey -> force GameOnly + hide cursor + destroy tooltips; WindowManager.AnyWindowsOpen guard)
    //    - ReceiveDestroyed: force cleanup on map transition
    // =========================================================================
    public static void BuildBuildInspector(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "BuildInspector.uasset"), EngineVersion.VER_UE4_27);
        var uberFunc = (FunctionExport)asset.Exports[0];
        var beginPlayFunc = (FunctionExport)asset.Exports[1];
        var modHubOpenedFunc = (FunctionExport)asset.Exports[2];
        var clsExp = (ClassExport)asset.Exports[7];
        var uberIdx = FPackageIndex.FromExport(0);
        var clsIdx = FPackageIndex.FromExport(7);

        var clsGameplayStatics = EnsureClass(asset, "/Script/Engine", "GameplayStatics");
        var cdoGameplayStatics = EnsureCdo(asset, "/Script/Engine", "GameplayStatics");
        var clsPlayerController = EnsureClass(asset, "/Script/Engine", "PlayerController");
        var clsController = EnsureClass(asset, "/Script/Engine", "Controller");
        var clsActor = EnsureClass(asset, "/Script/Engine", "Actor");
        var clsObject = EnsureClass(asset, "/Script/CoreUObject", "Object");
        var clsSysLib = EnsureClass(asset, "/Script/Engine", "KismetSystemLibrary");
        var cdoSysLib = EnsureCdo(asset, "/Script/Engine", "KismetSystemLibrary");
        var clsArrLib = EnsureClass(asset, "/Script/Engine", "KismetArrayLibrary");
        var cdoArrLib = EnsureCdo(asset, "/Script/Engine", "KismetArrayLibrary");
        var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
        var cdoMathLib = EnsureCdo(asset, "/Script/Engine", "KismetMathLibrary");
        var clsStrLib = EnsureClass(asset, "/Script/Engine", "KismetStringLibrary");
        var cdoStrLib = EnsureCdo(asset, "/Script/Engine", "KismetStringLibrary");
        var clsInputLib = EnsureClass(asset, "/Script/Engine", "KismetInputLibrary");
        var cdoInputLib = EnsureCdo(asset, "/Script/Engine", "KismetInputLibrary");
        var clsWidgetBpLib = EnsureClass(asset, "/Script/UMG", "WidgetBlueprintLibrary");
        var cdoWidgetBpLib = EnsureCdo(asset, "/Script/UMG", "WidgetBlueprintLibrary");
        var clsUserWidget = EnsureClass(asset, "/Script/UMG", "UserWidget");
        var structTimerHandle = EnsureScriptStruct(asset, "/Script/Engine", "TimerHandle");
        var structKey = EnsureScriptStruct(asset, "/Script/InputCore", "Key");

        var clsFsdPCBase = EnsureClass(asset, "/Script/FSD", "FSDPlayerControllerBase");
        var clsFsdPC = EnsureClass(asset, "/Script/FSD", "FSDPlayerController");
        var clsFsdPS = EnsureClass(asset, "/Script/FSD", "FSDPlayerState");
        var clsWindowMgr = EnsureClass(asset, "/Script/FSD", "WindowManager");
        var clsPlayerChar = EnsureClass(asset, "/Script/FSD", "PlayerCharacter");
        var clsPlayerCharId = EnsureClass(asset, "/Script/FSD", "PlayerCharacterID");
        var clsPerkFuncLib = EnsureClass(asset, "/Script/FSD", "PerkFunctionLibrary");
        var cdoPerkFuncLib = EnsureCdo(asset, "/Script/FSD", "PerkFunctionLibrary");
        var clsPerkAsset = EnsureClass(asset, "/Script/FSD", "PerkAsset");
        var enumUsageType = EnsureEnum(asset, "/Script/FSD", "EPerkUsageType");

        var clsSettingsSave = EnsureBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/BI_SettingsSave", "BI_SettingsSave_C");
        var clsStateMgr = EnsureBpClass(asset, "/Game/_Interop/StateManager/StateManager", "StateManager_C");
        var cdoStateMgr = EnsureBpCdo(asset, "/Game/_Interop/StateManager/StateManager", "StateManager_C");
        var fnGetState = EnsureFunction(asset, clsStateMgr, "GetGameInstanceState");
        var fnRegState = EnsureFunction(asset, clsStateMgr, "RegisterGameInstanceState");
        var clsOverlayWidget = EnsureWidgetBpClass(asset, "/Game/_AssemblyStorm/BuildInspector/OverlayWidget", "OverlayWidget_C");
        var fnOvRefresh = EnsureFunction(asset, clsOverlayWidget, "RefreshOverlay");
        var fnOvUpdateHint = EnsureFunction(asset, clsOverlayWidget, "UpdateHintText");
        var fnOvClear = EnsureFunction(asset, clsOverlayWidget, "ClearOverlay");

        var fnSetTimer = EnsureFunction(asset, clsSysLib, "K2_SetTimer");
        var fnIsValid = EnsureFunction(asset, clsSysLib, "IsValid");
        var fnGetObjName = EnsureFunction(asset, clsSysLib, "GetObjectName");
        var fnSetBoolProp = EnsureFunction(asset, clsSysLib, "SetBoolPropertyByName");
        var fnGetPlayerController = EnsureFunction(asset, clsGameplayStatics, "GetPlayerController");
        var fnLoadGame = EnsureFunction(asset, clsGameplayStatics, "LoadGameFromSlot");
        var fnCreateSave = EnsureFunction(asset, clsGameplayStatics, "CreateSaveGameObject");
        var fnIsKeyDown = EnsureFunction(asset, clsPlayerController, "IsInputKeyDown");
        var fnGetViewSize = EnsureFunction(asset, clsPlayerController, "GetViewportSize");
        var fnSetMouseLoc = EnsureFunction(asset, clsPlayerController, "SetMouseLocation");
        var fnKeyIsValid = EnsureFunction(asset, clsInputLib, "Key_IsValid");
        var fnDivInt = EnsureFunction(asset, clsMathLib, "Divide_IntInt");
        var fnAnyWindowsOpen = EnsureFunction(asset, clsWindowMgr, "AnyWindowsOpen");
        var fnSetInputGameOnly = EnsureFunction(asset, clsWidgetBpLib, "SetInputMode_GameOnly");
        var fnSetInputGameUI = EnsureFunction(asset, clsWidgetBpLib, "SetInputMode_GameAndUIEx");
        var fnSetFocusViewport = EnsureFunction(asset, clsWidgetBpLib, "SetFocusToGameViewport");
        var fnCreateWidget = EnsureFunction(asset, clsWidgetBpLib, "Create");
        var fnAddToViewport = EnsureFunction(asset, clsUserWidget, "AddToViewport");
        var fnIsInViewport = EnsureFunction(asset, clsUserWidget, "IsInViewport");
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
        var fnStartsWith = EnsureFunction(asset, clsStrLib, "StartsWith");

        var objLocalFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash;
        var widgetLocalFlags = objLocalFlags | EPropertyFlags.CPF_InstancedReference;
        var intLocalFlags = objLocalFlags;
        var strLocalFlags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_HasGetValueTypeHash;

        // Instance state on BuildInspector_C
        var clsProps = clsExp.LoadedProperties.ToList();
        clsProps.Add(MakeObjectProp(asset, clsIdx, "OverlayRef", clsOverlayWidget, widgetLocalFlags));
        clsProps.Add(MakeBoolProp(asset, "bOverlayOpen"));
        clsProps.Add(MakeBoolProp(asset, "bCursorActive"));
        clsProps.Add(MakeBoolProp(asset, "bPrevMidDown"));
        clsProps.Add(MakeBoolProp(asset, "bPrevHotkeyDown"));
        clsExp.LoadedProperties = clsProps.ToArray();

        AddLocalProps(uberFunc,
            MakeStructProp(asset, "L_TimerHandle", structTimerHandle, 8),
            MakeStructProp(asset, "L_Hotkey", structKey, 24),
            MakeStructProp(asset, "L_CursorKey", structKey, 24),
            MakeObjectProp(asset, uberIdx, "L_BaseObj", clsObject, objLocalFlags),
            MakeObjectProp(asset, uberIdx, "L_Settings", clsSettingsSave, objLocalFlags),
            MakeObjectProp(asset, uberIdx, "L_LocalPC", clsPlayerController, objLocalFlags),
            MakeObjectProp(asset, uberIdx, "L_FsdPCBase", clsFsdPCBase, objLocalFlags),
            MakeObjectProp(asset, uberIdx, "L_FsdPC", clsFsdPC, objLocalFlags),
            MakeObjectProp(asset, uberIdx, "L_WinMgr", clsWindowMgr, widgetLocalFlags),
            MakeObjectProp(asset, uberIdx, "L_LocalPS", clsFsdPS, objLocalFlags),
            MakeObjectProp(asset, uberIdx, "L_PlayerChar", clsPlayerChar, objLocalFlags),
            MakeObjectProp(asset, uberIdx, "L_CharID", clsPlayerCharId, objLocalFlags),
            MakeArrayProp(asset, "L_Perks", MakeObjectProp(asset, uberIdx, "L_Perks", clsPerkAsset, objLocalFlags)),
            MakeObjectProp(asset, uberIdx, "L_Perk", clsPerkAsset, objLocalFlags),
            MakeGenericProp(asset, "IntProperty", "L_ViewW", 4, intLocalFlags),
            MakeGenericProp(asset, "IntProperty", "L_ViewH", 4, intLocalFlags),
            MakeGenericProp(asset, "IntProperty", "L_Len", 4, intLocalFlags),
            MakeGenericProp(asset, "IntProperty", "L_Idx", 4, intLocalFlags),
            MakeGenericProp(asset, "IntProperty", "L_Pass", 4, intLocalFlags),
            MakeGenericProp(asset, "IntProperty", "L_Count", 4, intLocalFlags),
            MakeGenericProp(asset, "IntProperty", "L_Rank", 4, intLocalFlags),
            MakeBoolProp(asset, "L_Cond"),
            MakeBoolProp(asset, "L_IsProf"),
            MakeBoolProp(asset, "L_KeyDown"),
            MakeBoolProp(asset, "L_MidDown"),
            MakeBoolProp(asset, "L_OverlayMode"),
            MakeBoolProp(asset, "L_ToggleMode"),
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

        int origBeginPlayEntry = ((EX_IntConst)((EX_LocalFinalFunction)beginPlayFunc.ScriptBytecode[0]).Parameters[0]).Value;

        var asm = new KismetAssembler(asset);

        // 1) ReceiveBeginPlay hook: preload settings, arm 3.0s SyncLocalPerks + 0.03s PollOverlayInput
        asm.Label("beginPlayHook");
        SettingsBuilder.EmitEnsureSettings(asset, asm, uberIdx, cdoStateMgr, fnGetState, fnRegState,
            cdoGameplayStatics, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, clsSettingsSave,
            "L_BaseObj", "L_Settings", "L_Cond", "biInitSet");
        asm.Emit(Let(Local(asset, uberIdx, "L_TimerHandle"),
            CallOn(asset, ObjConst(cdoSysLib), fnSetTimer,
                new EX_Self(), StrConst("SyncLocalPerks"), FloatConst(3.0f), new EX_True(), FloatConst(2.0f), FloatConst(0.0f))));
        asm.Emit(Let(Local(asset, uberIdx, "L_TimerHandle"),
            CallOn(asset, ObjConst(cdoSysLib), fnSetTimer,
                new EX_Self(), StrConst("PollOverlayInput"), FloatConst(0.015f), new EX_True(), FloatConst(0.5f), FloatConst(0.0f))));
        asm.Emit(new EX_Jump { CodeOffset = (uint)origBeginPlayEntry });

        // 2) SyncLocalPerks (3-pass: Passive -> Active -> Season 7 Proficiency, cap 32)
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

        // Guard: IsOnSpaceRig || HasGeneratedLevel || IsValid(PlayerCharacter)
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

        asm.Emit(Let(Local(asset, uberIdx, "L_Pass"), new EX_IntZero()));
        asm.Label("encPassLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Pass"), IntConst(3))));
        asm.JumpIfNot("encFinish", Local(asset, uberIdx, "L_Cond"));

        asm.Emit(Let(Local(asset, uberIdx, "L_Idx"), new EX_IntZero()));
        asm.Label("encItemLoop");
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_Len"))));
        asm.JumpIfNot("encPassNext", Local(asset, uberIdx, "L_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt, Local(asset, uberIdx, "L_Count"), IntConst(32))));
        asm.JumpIfNot("encFinish", Local(asset, uberIdx, "L_Cond"));

        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            Local(asset, uberIdx, "L_Perks"), Local(asset, uberIdx, "L_Idx"), Local(asset, uberIdx, "L_Perk")));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_Perk"))));
        asm.JumpIfNot("encItemNext", Local(asset, uberIdx, "L_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
            Ctx(asset, Local(asset, uberIdx, "L_Perk"), Inst(asset, clsPerkAsset, "bIsEquippable"))));
        asm.JumpIfNot("encItemNext", Local(asset, uberIdx, "L_Cond"));
        EmitPerkMatchesPass(asset, asm, uberIdx, cdoSysLib, fnGetObjName, cdoStrLib, fnStartsWith, cdoMathLib, fnEqInt, fnIsUsageType,
            "L_Perk", "L_Pass", "L_ObjName", "L_IsProf", "L_Cond", "ep", "encItemNext");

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
        asm.Emit(CallOn(asset, Local(asset, uberIdx, "L_FsdPC"), fnSetGenStatus, Local(asset, uberIdx, "L_Payload"), FloatConst(1.0f)));
        asm.Label("syncDone");
        asm.Emit(new EX_Jump { CodeOffset = retOff });

        // 3) PollOverlayInput (0.015s timer)
        asm.Label("pollEntry");
        asm.Emit(LetObj(Local(asset, uberIdx, "L_LocalPC"),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnGetPlayerController, new EX_Self(), new EX_IntZero())));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_LocalPC"))));
        asm.JumpIfNot("pollDone", Local(asset, uberIdx, "L_Cond"));

        // Read bOverlayMode, bToggleMode, Hotkey & CursorKey from cached settings
        asm.Emit(LetBool(Local(asset, uberIdx, "L_OverlayMode"), new EX_False()));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_ToggleMode"), new EX_False()));
        asm.Emit(Let(Local(asset, uberIdx, "L_Hotkey"), KeyConst(asset, structKey, "CapsLock")));
        asm.Emit(Let(Local(asset, uberIdx, "L_CursorKey"), KeyConst(asset, structKey, "MiddleMouseButton")));
        SettingsBuilder.EmitEnsureSettings(asset, asm, uberIdx, cdoStateMgr, fnGetState, fnRegState,
            cdoGameplayStatics, fnLoadGame, fnCreateSave, cdoSysLib, fnIsValid, clsSettingsSave,
            "L_BaseObj", "L_Settings", "L_Cond", "biPollSet");
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
            CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_Settings"))));
        asm.JumpIfNot("pollChkMode", Local(asset, uberIdx, "L_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_OverlayMode"),
            Ctx(asset, Local(asset, uberIdx, "L_Settings"), Inst(asset, clsSettingsSave, "bOverlayMode"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_ToggleMode"),
            Ctx(asset, Local(asset, uberIdx, "L_Settings"), Inst(asset, clsSettingsSave, "bToggleMode"))));
        asm.Emit(Let(Local(asset, uberIdx, "L_Hotkey"),
            Ctx(asset, Local(asset, uberIdx, "L_Settings"), Inst(asset, clsSettingsSave, "Hotkey"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
            CallOn(asset, ObjConst(cdoInputLib), fnKeyIsValid, Local(asset, uberIdx, "L_Hotkey"))));
        asm.JumpIfNot("pollKeyFallback", Local(asset, uberIdx, "L_Cond"));
        asm.Jump("pollReadCurKey");
        asm.Label("pollKeyFallback");
        asm.Emit(Let(Local(asset, uberIdx, "L_Hotkey"), KeyConst(asset, structKey, "CapsLock")));

        asm.Label("pollReadCurKey");
        asm.Emit(Let(Local(asset, uberIdx, "L_CursorKey"),
            Ctx(asset, Local(asset, uberIdx, "L_Settings"), Inst(asset, clsSettingsSave, "CursorKey"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
            CallOn(asset, ObjConst(cdoInputLib), fnKeyIsValid, Local(asset, uberIdx, "L_CursorKey"))));
        asm.JumpIfNot("pollCurKeyFallback", Local(asset, uberIdx, "L_Cond"));
        asm.Jump("pollChkMode");
        asm.Label("pollCurKeyFallback");
        asm.Emit(Let(Local(asset, uberIdx, "L_CursorKey"), KeyConst(asset, structKey, "MiddleMouseButton")));

        // Master guard: when in default Mod Hub View Mode (bOverlayMode == false), NEVER listen to hotkeys!
        asm.Label("pollChkMode");
        asm.JumpIfNot("pollModeOff", Local(asset, uberIdx, "L_OverlayMode"));
        asm.Jump("pollChkWin");
        asm.Label("pollModeOff");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPrevHotkeyDown"), new EX_False()));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPrevMidDown"), new EX_False()));
        asm.JumpIfNot("pollDone", Inst(asset, clsIdx, "bOverlayOpen"));
        asm.Jump("forceCleanup");

        // Check WindowManager.AnyWindowsOpen() (ESC / terminals / ModHub)
        asm.Label("pollChkWin");
        asm.Emit(LetObj(Local(asset, uberIdx, "L_FsdPCBase"), DynCast(clsFsdPCBase, Local(asset, uberIdx, "L_LocalPC"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_FsdPCBase"))));
        asm.JumpIfNot("pollCheckKey", Local(asset, uberIdx, "L_Cond"));
        asm.Emit(LetObj(Local(asset, uberIdx, "L_WinMgr"),
            Ctx(asset, Local(asset, uberIdx, "L_FsdPCBase"), Inst(asset, clsFsdPCBase, "WindowManager"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_WinMgr"))));
        asm.JumpIfNot("pollCheckKey", Local(asset, uberIdx, "L_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"),
            CallOn(asset, Local(asset, uberIdx, "L_WinMgr"), fnAnyWindowsOpen)));
        asm.JumpIfNot("pollCheckKey", Local(asset, uberIdx, "L_Cond"));

        // A game window (ESC/terminal/ModHub) is open -> hide overlay ONLY, NEVER touch InputMode/Cursor!
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPrevHotkeyDown"), new EX_False()));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPrevMidDown"), new EX_False()));
        asm.JumpIfNot("pollDone", Inst(asset, clsIdx, "bOverlayOpen"));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bOverlayOpen"), new EX_False()));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bCursorActive"), new EX_False()));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "OverlayRef"))));
        asm.JumpIfNot("pollDone", Local(asset, uberIdx, "L_Cond"));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "OverlayRef"), fnOvClear));
        asm.Jump("pollDone");

        asm.Label("pollCheckKey");
        asm.Emit(LetBool(Local(asset, uberIdx, "L_KeyDown"),
            CallOn(asset, Local(asset, uberIdx, "L_LocalPC"), fnIsKeyDown, Local(asset, uberIdx, "L_Hotkey"))));

        // Branch on Trigger Mode: Toggle vs Hold
        asm.JumpIfNot("pollHoldBranch", Local(asset, uberIdx, "L_ToggleMode"));

        // --- Toggle Mode: rising-edge flips bOverlayOpen ---
        asm.JumpIfNot("pollTgKeyUp", Local(asset, uberIdx, "L_KeyDown"));
        asm.JumpIfNot("pollTgEdge", Inst(asset, clsIdx, "bPrevHotkeyDown"));
        // Still holding key after edge -> keep checking middle mouse if open
        asm.JumpIfNot("pollDone", Inst(asset, clsIdx, "bOverlayOpen"));
        asm.Jump("pollCheckMid");

        asm.Label("pollTgKeyUp");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPrevHotkeyDown"), new EX_False()));
        asm.JumpIfNot("pollDone", Inst(asset, clsIdx, "bOverlayOpen"));
        asm.Jump("pollCheckMid");

        asm.Label("pollTgEdge");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPrevHotkeyDown"), new EX_True()));
        asm.JumpIfNot("pollOpenOverlay", Inst(asset, clsIdx, "bOverlayOpen"));
        asm.Jump("forceCleanup");

        // --- Hold Mode (default): hold to show, release to hide ---
        asm.Label("pollHoldBranch");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPrevHotkeyDown"), Local(asset, uberIdx, "L_KeyDown")));
        asm.JumpIfNot("pollKeyReleased", Local(asset, uberIdx, "L_KeyDown"));
        asm.JumpIfNot("pollOpenOverlay", Inst(asset, clsIdx, "bOverlayOpen"));

        // Already open -> rock-solid IsInputKeyDown(L_CursorKey) rising-edge detection (never misses while moving!)
        asm.Label("pollCheckMid");
        asm.Emit(LetBool(Local(asset, uberIdx, "L_MidDown"),
            CallOn(asset, Local(asset, uberIdx, "L_LocalPC"), fnIsKeyDown, Local(asset, uberIdx, "L_CursorKey"))));
        asm.JumpIfNot("pollMidUp", Local(asset, uberIdx, "L_MidDown"));
        asm.JumpIfNot("pollMidEdge", Inst(asset, clsIdx, "bPrevMidDown"));
        asm.Jump("pollDone");
        asm.Label("pollMidUp");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPrevMidDown"), new EX_False()));
        asm.Jump("pollDone");

        asm.Label("pollMidEdge");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPrevMidDown"), new EX_True()));
        asm.JumpIfNot("pollEnableCursor", Inst(asset, clsIdx, "bCursorActive"));
        // Disable cursor (keep overlay open)
        asm.Emit(LetBool(Inst(asset, clsIdx, "bCursorActive"), new EX_False()));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "L_LocalPC"), NameConst(asset, "bShowMouseCursor"), new EX_False()));
        asm.Emit(CallOn(asset, ObjConst(cdoWidgetBpLib), fnSetInputGameOnly, Local(asset, uberIdx, "L_LocalPC")));
        asm.Emit(CallOn(asset, ObjConst(cdoWidgetBpLib), fnSetFocusViewport));
        asm.Jump("pollSyncHint");

        asm.Label("pollEnableCursor");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bCursorActive"), new EX_True()));
        // Always center cursor on screen center over the overlay
        asm.Emit(CallOn(asset, Local(asset, uberIdx, "L_LocalPC"), fnGetViewSize,
            Local(asset, uberIdx, "L_ViewW"), Local(asset, uberIdx, "L_ViewH")));
        asm.Emit(Let(Local(asset, uberIdx, "L_ViewW"),
            CallOn(asset, ObjConst(cdoMathLib), fnDivInt, Local(asset, uberIdx, "L_ViewW"), IntConst(2))));
        asm.Emit(Let(Local(asset, uberIdx, "L_ViewH"),
            CallOn(asset, ObjConst(cdoMathLib), fnDivInt, Local(asset, uberIdx, "L_ViewH"), IntConst(2))));
        asm.Emit(CallOn(asset, Local(asset, uberIdx, "L_LocalPC"), fnSetMouseLoc,
            Local(asset, uberIdx, "L_ViewW"), Local(asset, uberIdx, "L_ViewH")));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "L_LocalPC"), NameConst(asset, "bShowMouseCursor"), new EX_True()));
        // Focus = nullptr, LockMode = DoNotLock (0), bHideCursorDuringCapture = false
        asm.Emit(CallOn(asset, ObjConst(cdoWidgetBpLib), fnSetInputGameUI,
            Local(asset, uberIdx, "L_LocalPC"), new EX_NoObject(), ByteConst(0), new EX_False()));

        asm.Label("pollSyncHint");
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "OverlayRef"))));
        asm.JumpIfNot("pollDone", Local(asset, uberIdx, "L_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Inst(asset, clsIdx, "OverlayRef"), NameConst(asset, "bCursorActive"), Inst(asset, clsIdx, "bCursorActive")));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "OverlayRef"), fnOvUpdateHint));
        asm.Jump("pollDone");

        // Open overlay (with explicit LocalPC owner + IsInViewport self-healing for mission/late-join transitions!)
        asm.Label("pollOpenOverlay");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPrevMidDown"), new EX_False()));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "OverlayRef"))));
        asm.JumpIfNot("pollCreateOv", Local(asset, uberIdx, "L_Cond"));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, Inst(asset, clsIdx, "OverlayRef"), fnIsInViewport)));
        asm.JumpIfNot("pollReAddOv", Local(asset, uberIdx, "L_Cond"));
        asm.Jump("pollDoShow");
        asm.Label("pollReAddOv");
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "OverlayRef"), fnAddToViewport, IntConst(50)));
        asm.Jump("pollDoShow");
        asm.Label("pollCreateOv");
        asm.Emit(LetObj(Inst(asset, clsIdx, "OverlayRef"),
            CallOn(asset, ObjConst(cdoWidgetBpLib), fnCreateWidget, new EX_Self(), ObjConst(clsOverlayWidget), Local(asset, uberIdx, "L_LocalPC"))));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "OverlayRef"))));
        asm.JumpIfNot("pollDone", Local(asset, uberIdx, "L_Cond"));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "OverlayRef"), fnAddToViewport, IntConst(50)));

        asm.Label("pollDoShow");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bOverlayOpen"), new EX_True()));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bCursorActive"), new EX_False()));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Inst(asset, clsIdx, "OverlayRef"), NameConst(asset, "bCursorActive"), new EX_False()));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "OverlayRef"), fnOvRefresh));
        asm.Jump("pollDone");

        // Hotkey released -> close overlay + force GameOnly & hide cursor if active
        asm.Label("pollKeyReleased");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPrevMidDown"), new EX_False()));
        asm.JumpIfNot("pollDone", Inst(asset, clsIdx, "bOverlayOpen"));
        asm.Label("forceCleanup");
        asm.Emit(LetBool(Inst(asset, clsIdx, "bOverlayOpen"), new EX_False()));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bPrevMidDown"), new EX_False()));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Inst(asset, clsIdx, "OverlayRef"))));
        asm.JumpIfNot("chkRestoreCursor", Local(asset, uberIdx, "L_Cond"));
        asm.Emit(CallOn(asset, Inst(asset, clsIdx, "OverlayRef"), fnOvClear));

        asm.Label("chkRestoreCursor");
        asm.JumpIfNot("pollDone", Inst(asset, clsIdx, "bCursorActive"));
        asm.Emit(LetBool(Inst(asset, clsIdx, "bCursorActive"), new EX_False()));
        asm.Emit(LetObj(Local(asset, uberIdx, "L_LocalPC"),
            CallOn(asset, ObjConst(cdoGameplayStatics), fnGetPlayerController, new EX_Self(), new EX_IntZero())));
        asm.Emit(LetBool(Local(asset, uberIdx, "L_Cond"), CallOn(asset, ObjConst(cdoSysLib), fnIsValid, Local(asset, uberIdx, "L_LocalPC"))));
        asm.JumpIfNot("pollDone", Local(asset, uberIdx, "L_Cond"));
        asm.Emit(CallOn(asset, ObjConst(cdoSysLib), fnSetBoolProp,
            Local(asset, uberIdx, "L_LocalPC"), NameConst(asset, "bShowMouseCursor"), new EX_False()));
        asm.Emit(CallOn(asset, ObjConst(cdoWidgetBpLib), fnSetInputGameOnly, Local(asset, uberIdx, "L_LocalPC")));
        asm.Emit(CallOn(asset, ObjConst(cdoWidgetBpLib), fnSetFocusViewport));

        asm.Label("pollDone");
        asm.Emit(new EX_Jump { CodeOffset = retOff });
        asm.Emit(new EX_EndOfScript());

        var appended = asm.Build(trampOff);
        uint beginPlayHookOff = asm.GetLabelOffset("beginPlayHook");
        uint syncEntryOff = asm.GetLabelOffset("syncEntry");
        uint pollEntryOff = asm.GetLabelOffset("pollEntry");
        uint cleanupOff = asm.GetLabelOffset("forceCleanup");

        code.RemoveAt(endIdx);
        code.InsertRange(endIdx, appended);
        uberFunc.ScriptBytecode = code.ToArray();

        ((EX_IntConst)((EX_LocalFinalFunction)beginPlayFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)beginPlayHookOff;
        ((EX_IntConst)((EX_LocalFinalFunction)modHubOpenedFunc.ScriptBytecode[0]).Parameters[0]).Value = (int)syncEntryOff;

        AddCustomEvent(asset, clsExp, modHubOpenedFunc, clsIdx, uberIdx, "SyncLocalPerks", syncEntryOff);
        AddCustomEvent(asset, clsExp, modHubOpenedFunc, clsIdx, uberIdx, "PollOverlayInput", pollEntryOff);

        // Override AActor::ReceiveDestroyed (0-param) for guaranteed map-transition cursor cleanup
        var fnSuperDestroyed = EnsureFunction(asset, clsActor, "ReceiveDestroyed");
        AddCustomEvent(asset, clsExp, beginPlayFunc, clsIdx, uberIdx, "ReceiveDestroyed", cleanupOff);
        var destroyedExp = (FunctionExport)asset.Exports[^1];
        destroyedExp.SuperStruct = fnSuperDestroyed;
        destroyedExp.FunctionFlags = EFunctionFlags.FUNC_Event | EFunctionFlags.FUNC_Public | EFunctionFlags.FUNC_BlueprintEvent;
        if (!destroyedExp.SerializationBeforeCreateDependencies.Any(d => d.Index == fnSuperDestroyed.Index))
            destroyedExp.SerializationBeforeCreateDependencies.Add(fnSuperDestroyed);

        if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == structTimerHandle.Index))
            uberFunc.SerializationBeforeSerializationDependencies.Add(structTimerHandle);
        if (!uberFunc.SerializationBeforeSerializationDependencies.Any(x => x.Index == structKey.Index))
            uberFunc.SerializationBeforeSerializationDependencies.Add(structKey);
        SyncFunctionDeps(uberFunc,
            clsGameplayStatics, cdoGameplayStatics, clsPlayerController, clsController, clsActor, clsObject,
            clsSysLib, cdoSysLib, clsArrLib, cdoArrLib, clsMathLib, cdoMathLib, clsStrLib, cdoStrLib, clsInputLib, cdoInputLib,
            clsWidgetBpLib, cdoWidgetBpLib, clsUserWidget, structTimerHandle, structKey,
            clsFsdPCBase, clsFsdPC, clsFsdPS, clsWindowMgr, clsPlayerChar, clsPlayerCharId, clsPerkFuncLib, cdoPerkFuncLib, clsPerkAsset, enumUsageType,
            clsSettingsSave, clsStateMgr, cdoStateMgr, fnGetState, fnRegState, clsOverlayWidget, fnOvRefresh, fnOvUpdateHint, fnOvClear,
            fnSetTimer, fnIsValid, fnGetObjName, fnSetBoolProp, fnGetPlayerController, fnLoadGame, fnCreateSave,
            fnIsKeyDown, fnGetViewSize, fnSetMouseLoc, fnKeyIsValid, fnDivInt, fnAnyWindowsOpen, fnSetInputGameOnly, fnSetInputGameUI, fnSetFocusViewport,
            fnCreateWidget, fnAddToViewport, fnIsInViewport, fnSetGenStatus, fnGetSelectedCharId, fnGetCharEquippedPerks,
            fnIsUsageType, fnGetCurrentRank, fnArrLen, fnArrGet, fnAddInt, fnLessInt, fnEqInt, fnConcatStr, fnBuildStrInt, fnEqStr, fnStartsWith);
        SyncExportDeps(clsExp, clsOverlayWidget);

        foreach (var n in new[] { "StructProperty", "ArrayProperty", "ByteProperty", "StrProperty", "IntProperty", "BoolProperty", "ObjectProperty", "TimerHandle", "Key" })
            asset.AddNameReference(FString.FromString(n));

        string outPath = Path.Combine(outDir, "BuildInspector.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath} (beginPlay=@{beginPlayHookOff}, Sync=@{syncEntryOff}, Poll=@{pollEntryOff}, Destroyed=@{cleanupOff})");
    }
}
