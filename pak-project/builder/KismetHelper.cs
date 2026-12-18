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

namespace BiBuilder;

public static class AssetHelpers
{
    public static FPackageIndex EnsureImport(UAsset asset, string classPackage, string className, string objectName, FPackageIndex outer)
    {
        for (int i = 0; i < asset.Imports.Count; i++)
        {
            var imp = asset.Imports[i];
            if (imp.ClassPackage.ToString() == classPackage
                && imp.ClassName.ToString() == className
                && imp.ObjectName.ToString() == objectName
                && imp.OuterIndex.Index == outer.Index)
            {
                return FPackageIndex.FromImport(i);
            }
        }
        var newImp = new Import(classPackage, className, outer, objectName, false, asset);
        asset.Imports.Add(newImp);
        return FPackageIndex.FromImport(asset.Imports.Count - 1);
    }

    public static FPackageIndex EnsurePackage(UAsset asset, string packagePath)
        => EnsureImport(asset, "/Script/CoreUObject", "Package", packagePath, new FPackageIndex(0));

    public static FPackageIndex EnsureClass(UAsset asset, string packagePath, string className)
        => EnsureImport(asset, "/Script/CoreUObject", "Class", className, EnsurePackage(asset, packagePath));

    public static FPackageIndex EnsureScriptStruct(UAsset asset, string packagePath, string structName)
        => EnsureImport(asset, "/Script/CoreUObject", "ScriptStruct", structName, EnsurePackage(asset, packagePath));

    public static FPackageIndex EnsureEnum(UAsset asset, string packagePath, string enumName)
        => EnsureImport(asset, "/Script/CoreUObject", "Enum", enumName, EnsurePackage(asset, packagePath));

    public static FPackageIndex EnsureCdo(UAsset asset, string packagePath, string className)
        => EnsureImport(asset, packagePath, className, "Default__" + className, EnsurePackage(asset, packagePath));

    public static FPackageIndex EnsureFunction(UAsset asset, FPackageIndex ownerClass, string funcName)
        => EnsureImport(asset, "/Script/CoreUObject", "Function", funcName, ownerClass);

    public static FPackageIndex EnsureWidgetBpClass(UAsset asset, string assetPath, string className)
        => EnsureImport(asset, "/Script/UMG", "WidgetBlueprintGeneratedClass", className, EnsurePackage(asset, assetPath));

    public static FPackageIndex EnsureBpClass(UAsset asset, string assetPath, string className)
        => EnsureImport(asset, "/Script/Engine", "BlueprintGeneratedClass", className, EnsurePackage(asset, assetPath));

    public static FPackageIndex EnsureBpCdo(UAsset asset, string assetPath, string className)
        => EnsureImport(asset, assetPath, className, "Default__" + className, EnsurePackage(asset, assetPath));

    public static KismetPropertyPointer EmptyRValue()
        => new KismetPropertyPointer(new FFieldPath(Array.Empty<FName>(), new FPackageIndex(0)));

    public static KismetPropertyPointer PropPtr(UAsset asset, FPackageIndex owner, string propName)
        => new KismetPropertyPointer(new FFieldPath(new[] { FName.FromString(asset, propName) }, owner));

    public static EX_Context Ctx(UAsset asset, KismetExpression objExpr, KismetExpression ctxExpr)
    {
        return new EX_Context
        {
            ObjectExpression = objExpr,
            Offset = ctxExpr.GetSize(asset),
            RValuePointer = EmptyRValue(),
            ContextExpression = ctxExpr
        };
    }

    public static EX_LocalVariable Local(UAsset asset, FPackageIndex funcExport, string name)
        => new EX_LocalVariable { Variable = PropPtr(asset, funcExport, name) };

    public static EX_InstanceVariable Inst(UAsset asset, FPackageIndex classExport, string name)
        => new EX_InstanceVariable { Variable = PropPtr(asset, classExport, name) };

    public static EX_ObjectConst ObjConst(FPackageIndex idx) => new EX_ObjectConst { Value = idx };
    public static EX_IntConst IntConst(int v) => new EX_IntConst { Value = v };
    public static EX_ByteConst ByteConst(byte v) => new EX_ByteConst { Value = v };
    public static EX_FloatConst FloatConst(float v) => new EX_FloatConst { Value = v };
    public static EX_StringConst StrConst(string v) => new EX_StringConst { Value = v };
    public static EX_UnicodeStringConst UniStrConst(string v) => new EX_UnicodeStringConst { Value = v };
    public static EX_NameConst NameConst(UAsset asset, string v) => new EX_NameConst { Value = FName.FromString(asset, v) };
    public static EX_ComputedJump CompJump(KismetExpression expr) => new EX_ComputedJump { CodeOffsetExpression = expr };
    public static EX_Return Ret(KismetExpression expr) => new EX_Return { ReturnExpression = expr };
    public static EX_Let Let(KismetExpression lhs, KismetExpression rhs) => new EX_Let { Value = EmptyRValue(), Variable = lhs, Expression = rhs };
    public static EX_LetObj LetObj(KismetExpression lhs, KismetExpression rhs) => new EX_LetObj { VariableExpression = lhs, AssignmentExpression = rhs };
    public static EX_LetBool LetBool(KismetExpression lhs, KismetExpression rhs) => new EX_LetBool { VariableExpression = lhs, AssignmentExpression = rhs };
    public static EX_DynamicCast DynCast(FPackageIndex cls, KismetExpression target) => new EX_DynamicCast { ClassPtr = cls, Target = target };
    public static EX_StructMemberContext StructMember(UAsset asset, FPackageIndex structIdx, string fieldName, KismetExpression structExpr)
        => new EX_StructMemberContext { StructMemberExpression = PropPtr(asset, structIdx, fieldName), StructExpression = structExpr };

    public static EX_StructConst LinearColorConst(FPackageIndex structLinearColor, float r, float g, float b, float a)
        => new EX_StructConst
        {
            Struct = structLinearColor,
            StructSize = 16,
            Value = new KismetExpression[]
            {
                new EX_FloatConst { Value = r },
                new EX_FloatConst { Value = g },
                new EX_FloatConst { Value = b },
                new EX_FloatConst { Value = a },
            }
        };

    public static EX_StructConst KeyConst(UAsset asset, FPackageIndex structKey, string keyName)
        => new EX_StructConst
        {
            Struct = structKey,
            StructSize = 24,
            Value = new KismetExpression[]
            {
                NameConst(asset, keyName)
            }
        };

    public static void SyncFunctionDeps(FunctionExport func, params FPackageIndex[] deps)
    {
        foreach (var d in deps)
        {
            if (!func.CreateBeforeSerializationDependencies.Any(x => x.Index == d.Index))
                func.CreateBeforeSerializationDependencies.Add(d);
        }
    }

    public static void SyncExportDeps(Export exp, params FPackageIndex[] deps)
    {
        foreach (var d in deps)
        {
            if (!exp.CreateBeforeSerializationDependencies.Any(x => x.Index == d.Index))
                exp.CreateBeforeSerializationDependencies.Add(d);
        }
    }

    public static void FixFuncMap(UAsset asset, ClassExport clsExp, string oldName, string newName)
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

    public static void SyncCreateDeps(Export exp, FPackageIndex clsIdx, FPackageIndex templateIdx)
    {
        if (!exp.SerializationBeforeCreateDependencies.Any(x => x.Index == clsIdx.Index))
            exp.SerializationBeforeCreateDependencies.Add(clsIdx);
        if (!exp.SerializationBeforeCreateDependencies.Any(x => x.Index == templateIdx.Index))
            exp.SerializationBeforeCreateDependencies.Add(templateIdx);
    }

    // Shared 3-pass perk classifier: Pass 0 = Passive, Pass 1 = Active, Pass 2 = Season 7 Proficiency
    // Jumps to skipLabel if localPerk does not belong to localPass.
    public static void EmitPerkMatchesPass(
        UAsset asset, KismetAssembler asm, FPackageIndex uberIdx,
        FPackageIndex cdoSysLib, FPackageIndex fnGetObjName,
        FPackageIndex cdoStrLib, FPackageIndex fnStartsWith,
        FPackageIndex cdoMathLib, FPackageIndex fnEqInt,
        FPackageIndex fnIsUsageType,
        string localPerk, string localPass, string localObjName, string localIsProf, string localCond,
        string prefix, string skipLabel)
    {
        asm.Emit(Let(Local(asset, uberIdx, localObjName),
            CallOn(asset, ObjConst(cdoSysLib), fnGetObjName, Local(asset, uberIdx, localPerk))));
        asm.Emit(LetBool(Local(asset, uberIdx, localIsProf),
            CallOn(asset, ObjConst(cdoStrLib), fnStartsWith,
                Local(asset, uberIdx, localObjName), StrConst("Proficiency_"), ByteConst(1))));
        asm.JumpIfNot(prefix + "_chkU", Local(asset, uberIdx, localIsProf));
        asm.Jump(prefix + "_match");

        asm.Label(prefix + "_chkU");
        asm.Emit(LetBool(Local(asset, uberIdx, localCond),
            CallOn(asset, Local(asset, uberIdx, localPerk), fnIsUsageType, ByteConst(0))));
        asm.JumpIfNot(prefix + "_chkA", Local(asset, uberIdx, localCond));
        asm.Jump(prefix + "_match");
        asm.Label(prefix + "_chkA");
        asm.Emit(LetBool(Local(asset, uberIdx, localCond),
            CallOn(asset, Local(asset, uberIdx, localPerk), fnIsUsageType, ByteConst(1))));
        asm.JumpIfNot(prefix + "_markP", Local(asset, uberIdx, localCond));
        asm.Jump(prefix + "_match");
        asm.Label(prefix + "_markP");
        asm.Emit(LetBool(Local(asset, uberIdx, localIsProf), new EX_True()));

        asm.Label(prefix + "_match");
        // Pass 2 -> requires localIsProf == true
        asm.Emit(LetBool(Local(asset, uberIdx, localCond),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, localPass), IntConst(2))));
        asm.JumpIfNot(prefix + "_notP2", Local(asset, uberIdx, localCond));
        asm.JumpIfNot(skipLabel, Local(asset, uberIdx, localIsProf));
        asm.Jump(prefix + "_ok");

        // Pass 0 or 1 -> requires !localIsProf and IsUsageType(Pass)
        asm.Label(prefix + "_notP2");
        asm.JumpIfNot(prefix + "_notProf", Local(asset, uberIdx, localIsProf));
        asm.Jump(skipLabel);
        asm.Label(prefix + "_notProf");
        asm.Emit(LetBool(Local(asset, uberIdx, localCond),
            CallOn(asset, ObjConst(cdoMathLib), fnEqInt, Local(asset, uberIdx, localPass), new EX_IntZero())));
        asm.JumpIfNot(prefix + "_wantAct", Local(asset, uberIdx, localCond));
        asm.Emit(LetBool(Local(asset, uberIdx, localCond),
            CallOn(asset, Local(asset, uberIdx, localPerk), fnIsUsageType, ByteConst(0))));
        asm.JumpIfNot(skipLabel, Local(asset, uberIdx, localCond));
        asm.Jump(prefix + "_ok");

        asm.Label(prefix + "_wantAct");
        asm.Emit(LetBool(Local(asset, uberIdx, localCond),
            CallOn(asset, Local(asset, uberIdx, localPerk), fnIsUsageType, ByteConst(1))));
        asm.JumpIfNot(skipLabel, Local(asset, uberIdx, localCond));

        asm.Label(prefix + "_ok");
    }

    public static EX_FinalFunction CallStatic(FPackageIndex funcImp, params KismetExpression[] args)
        => new EX_FinalFunction { StackNode = funcImp, Parameters = args };

    public static EX_Context CallOn(UAsset asset, KismetExpression obj, FPackageIndex funcImp, params KismetExpression[] args)
        => Ctx(asset, obj, new EX_FinalFunction { StackNode = funcImp, Parameters = args });

    public static EX_Context CallVirtOn(UAsset asset, KismetExpression obj, string funcName, params KismetExpression[] args)
        => Ctx(asset, obj, new EX_VirtualFunction { VirtualFunctionName = FName.FromString(asset, funcName), Parameters = args });

    public static StructPropertyData MakeMarginProp(UAsset asset, string name, float left, float top, float right, float bottom)
    {
        var s = new StructPropertyData(FName.FromString(asset, name), FName.FromString(asset, "Margin"));
        s.Value.Add(new FloatPropertyData(FName.FromString(asset, "Left")) { Value = left });
        s.Value.Add(new FloatPropertyData(FName.FromString(asset, "Top")) { Value = top });
        s.Value.Add(new FloatPropertyData(FName.FromString(asset, "Right")) { Value = right });
        s.Value.Add(new FloatPropertyData(FName.FromString(asset, "Bottom")) { Value = bottom });
        return s;
    }

    public static StructPropertyData MakeLinearColorProp(UAsset asset, string name, float r, float g, float b, float a)
    {
        var s = new StructPropertyData(FName.FromString(asset, name), FName.FromString(asset, "LinearColor"));
        s.Value.Add(new LinearColorPropertyData(FName.FromString(asset, name)) { Value = new FLinearColor(r, g, b, a) });
        return s;
    }

    public static StructPropertyData MakeSlateColorProp(UAsset asset, string name, float r, float g, float b, float a)
    {
        var sc = new StructPropertyData(FName.FromString(asset, name), FName.FromString(asset, "SlateColor"));
        sc.Value.Add(MakeLinearColorProp(asset, "SpecifiedColor", r, g, b, a));
        return sc;
    }

    public static BytePropertyData MakeByteEnumProp(UAsset asset, string name, string enumType, string enumValue)
    {
        return new BytePropertyData(FName.FromString(asset, name))
        {
            ByteType = BytePropertyType.FName,
            EnumType = FName.FromString(asset, enumType),
            EnumValue = FName.FromString(asset, enumValue)
        };
    }

    public static void SetTextFontSize(UAsset asset, NormalExport textExp, int fontSize)
    {
        var fontProp = textExp.Data.FirstOrDefault(p => p.Name.ToString() == "Font") as StructPropertyData;
        if (fontProp == null) return;
        var sizeProp = fontProp.Value.FirstOrDefault(p => p.Name.ToString() == "Size") as IntPropertyData;
        if (sizeProp != null) sizeProp.Value = fontSize;
        else fontProp.Value.Add(new IntPropertyData(FName.FromString(asset, "Size")) { Value = fontSize });
    }

    public static FObjectProperty MakeObjectProp(UAsset asset, FPackageIndex owner, string name, FPackageIndex propClass,
        EPropertyFlags flags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash)
    {
        return new FObjectProperty
        {
            SerializedType = FName.FromString(asset, "ObjectProperty"),
            Name = FName.FromString(asset, name),
            Flags = EObjectFlags.RF_Public,
            ArrayDim = EArrayDim.TArray,
            ElementSize = 8,
            PropertyFlags = flags,
            RepIndex = 0,
            RepNotifyFunc = FName.FromString(asset, "None"),
            BlueprintReplicationCondition = ELifetimeCondition.COND_None,
            PropertyClass = propClass
        };
    }

    public static FGenericProperty MakeGenericProp(UAsset asset, string serializedType, string name, int elemSize,
        EPropertyFlags flags = EPropertyFlags.CPF_Edit | EPropertyFlags.CPF_BlueprintVisible | EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash)
    {
        return new FGenericProperty
        {
            SerializedType = FName.FromString(asset, serializedType),
            Name = FName.FromString(asset, name),
            Flags = EObjectFlags.RF_Public,
            ArrayDim = EArrayDim.TArray,
            ElementSize = elemSize,
            PropertyFlags = flags,
            RepIndex = 0,
            RepNotifyFunc = FName.FromString(asset, "None"),
            BlueprintReplicationCondition = ELifetimeCondition.COND_None
        };
    }

    public static FByteProperty MakeByteProp(UAsset asset, string name, FPackageIndex? enumIdx = null,
        EPropertyFlags flags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor | EPropertyFlags.CPF_HasGetValueTypeHash)
    {
        return new FByteProperty
        {
            SerializedType = FName.FromString(asset, "ByteProperty"),
            Name = FName.FromString(asset, name),
            Flags = EObjectFlags.RF_Public,
            ArrayDim = EArrayDim.TArray,
            ElementSize = 1,
            PropertyFlags = flags,
            RepIndex = 0,
            RepNotifyFunc = FName.FromString(asset, "None"),
            BlueprintReplicationCondition = ELifetimeCondition.COND_None,
            Enum = enumIdx ?? new FPackageIndex(0)
        };
    }

    public static FBoolProperty MakeBoolProp(UAsset asset, string name,
        EPropertyFlags flags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_IsPlainOldData | EPropertyFlags.CPF_NoDestructor)
    {
        return new FBoolProperty
        {
            SerializedType = FName.FromString(asset, "BoolProperty"),
            Name = FName.FromString(asset, name),
            Flags = EObjectFlags.RF_Public,
            ArrayDim = EArrayDim.TArray,
            ElementSize = 1,
            PropertyFlags = flags,
            RepIndex = 0,
            RepNotifyFunc = FName.FromString(asset, "None"),
            BlueprintReplicationCondition = ELifetimeCondition.COND_None,
            FieldSize = 1,
            ByteOffset = 0,
            ByteMask = 1,
            FieldMask = 255,
            NativeBool = true,
            Value = true
        };
    }

    public static FStructProperty MakeStructProp(UAsset asset, string name, FPackageIndex structIdx, int elemSize,
        EPropertyFlags flags = EPropertyFlags.CPF_ZeroConstructor | EPropertyFlags.CPF_NoDestructor)
    {
        return new FStructProperty
        {
            SerializedType = FName.FromString(asset, "StructProperty"),
            Name = FName.FromString(asset, name),
            Flags = EObjectFlags.RF_Public,
            ArrayDim = EArrayDim.TArray,
            ElementSize = elemSize,
            PropertyFlags = flags,
            RepIndex = 0,
            RepNotifyFunc = FName.FromString(asset, "None"),
            BlueprintReplicationCondition = ELifetimeCondition.COND_None,
            Struct = structIdx
        };
    }

    public static FArrayProperty MakeArrayProp(UAsset asset, string name, FProperty inner,
        EPropertyFlags flags = EPropertyFlags.CPF_ZeroConstructor)
    {
        return new FArrayProperty
        {
            SerializedType = FName.FromString(asset, "ArrayProperty"),
            Name = FName.FromString(asset, name),
            Flags = EObjectFlags.RF_Public,
            ArrayDim = EArrayDim.TArray,
            ElementSize = 16,
            PropertyFlags = flags,
            RepIndex = 0,
            RepNotifyFunc = FName.FromString(asset, "None"),
            BlueprintReplicationCondition = ELifetimeCondition.COND_None,
            Inner = inner
        };
    }

    public static FPackageIndex AddEventDestruct(
        UAsset asset, ClassExport clsExp, FunctionExport constructFunc,
        FPackageIndex clsIdx, FPackageIndex uberIdx, FPackageIndex clsUserWidget, uint destructEntryOffset)
    {
        var fnSuperDestruct = EnsureFunction(asset, clsUserWidget, "Destruct");
        var destructFunc = new FunctionExport(asset, Array.Empty<byte>())
        {
            ObjectName = FName.FromString(asset, "Destruct"),
            OuterIndex = clsIdx,
            ClassIndex = constructFunc.ClassIndex,
            SuperIndex = new FPackageIndex(0),
            TemplateIndex = constructFunc.TemplateIndex,
            ObjectFlags = constructFunc.ObjectFlags,
            bForcedExport = constructFunc.bForcedExport,
            bNotForClient = constructFunc.bNotForClient,
            bNotForServer = constructFunc.bNotForServer,
            PackageGuid = Guid.Empty,
            PackageFlags = constructFunc.PackageFlags,
            bNotAlwaysLoadedForEditorGame = constructFunc.bNotAlwaysLoadedForEditorGame,
            bIsAsset = false,
            Field = new UField(),
            SuperStruct = fnSuperDestruct,
            Children = Array.Empty<FPackageIndex>(),
            LoadedProperties = Array.Empty<FProperty>(),
            FunctionFlags = constructFunc.FunctionFlags,
            Data = new List<PropertyData>(),
            ScriptBytecode = new KismetExpression[]
            {
                new EX_LocalFinalFunction
                {
                    StackNode = uberIdx,
                    Parameters = new KismetExpression[] { new EX_IntConst { Value = (int)destructEntryOffset } }
                },
                new EX_Return { ReturnExpression = new EX_Nothing() },
                new EX_EndOfScript()
            },
            CreateBeforeCreateDependencies = new List<FPackageIndex> { clsIdx, fnSuperDestruct },
            SerializationBeforeCreateDependencies = new List<FPackageIndex>(),
            CreateBeforeSerializationDependencies = new List<FPackageIndex> { uberIdx, clsUserWidget },
            SerializationBeforeSerializationDependencies = new List<FPackageIndex> { fnSuperDestruct },
            Extras = constructFunc.Extras != null ? (byte[])constructFunc.Extras.Clone() : new byte[8],
            ObjectGuid = null
        };

        asset.Exports.Add(destructFunc);
        var destructIdx = FPackageIndex.FromExport(asset.Exports.Count - 1);

        var children = clsExp.Children?.ToList() ?? new List<FPackageIndex>();
        children.Insert(0, destructIdx);
        clsExp.Children = children.ToArray();

        clsExp.FuncMap.Add(FName.FromString(asset, "Destruct"), destructIdx);

        if (!clsExp.CreateBeforeSerializationDependencies.Any(x => x.Index == destructIdx.Index))
            clsExp.CreateBeforeSerializationDependencies.Add(destructIdx);

        return destructIdx;
    }

    public static FPackageIndex AddCustomEvent(
        UAsset asset, ClassExport clsExp, FunctionExport templateFunc,
        FPackageIndex clsIdx, FPackageIndex uberIdx, string eventName, uint entryOffset)
    {
        var customFunc = new FunctionExport(asset, Array.Empty<byte>())
        {
            ObjectName = FName.FromString(asset, eventName),
            OuterIndex = clsIdx,
            ClassIndex = templateFunc.ClassIndex,
            SuperIndex = new FPackageIndex(0),
            TemplateIndex = templateFunc.TemplateIndex,
            ObjectFlags = templateFunc.ObjectFlags,
            bForcedExport = templateFunc.bForcedExport,
            bNotForClient = templateFunc.bNotForClient,
            bNotForServer = templateFunc.bNotForServer,
            PackageGuid = Guid.Empty,
            PackageFlags = templateFunc.PackageFlags,
            bNotAlwaysLoadedForEditorGame = templateFunc.bNotAlwaysLoadedForEditorGame,
            bIsAsset = false,
            Field = new UField(),
            SuperStruct = new FPackageIndex(0),
            Children = Array.Empty<FPackageIndex>(),
            LoadedProperties = Array.Empty<FProperty>(),
            FunctionFlags = templateFunc.FunctionFlags,
            Data = new List<PropertyData>(),
            ScriptBytecode = new KismetExpression[]
            {
                new EX_LocalFinalFunction
                {
                    StackNode = uberIdx,
                    Parameters = new KismetExpression[] { new EX_IntConst { Value = (int)entryOffset } }
                },
                new EX_Return { ReturnExpression = new EX_Nothing() },
                new EX_EndOfScript()
            },
            CreateBeforeCreateDependencies = new List<FPackageIndex> { clsIdx },
            SerializationBeforeCreateDependencies = new List<FPackageIndex>(),
            CreateBeforeSerializationDependencies = new List<FPackageIndex> { uberIdx },
            SerializationBeforeSerializationDependencies = new List<FPackageIndex>(),
            Extras = templateFunc.Extras != null && templateFunc.Extras.Length == 8
                ? (byte[])templateFunc.Extras.Clone()
                : new byte[8],
            ObjectGuid = null
        };

        asset.Exports.Add(customFunc);
        var funcIdx = FPackageIndex.FromExport(asset.Exports.Count - 1);

        var children = clsExp.Children?.ToList() ?? new List<FPackageIndex>();
        children.Insert(0, funcIdx);
        clsExp.Children = children.ToArray();

        clsExp.FuncMap.Add(FName.FromString(asset, eventName), funcIdx);

        if (!clsExp.CreateBeforeSerializationDependencies.Any(x => x.Index == funcIdx.Index))
            clsExp.CreateBeforeSerializationDependencies.Add(funcIdx);

        return funcIdx;
    }

    public static void AddLocalProps(FunctionExport func, params FProperty[] props)
    {
        var list = func.LoadedProperties?.ToList() ?? new List<FProperty>();
        list.AddRange(props);
        func.LoadedProperties = list.ToArray();
    }

    public static void SetPropertyValue(NormalExport exp, string name, Func<PropertyData, bool> updater, Func<PropertyData> creator)
    {
        for (int i = 0; i < exp.Data.Count; i++)
        {
            if (exp.Data[i].Name.ToString() == name)
            {
                if (updater(exp.Data[i])) return;
            }
        }
        exp.Data.Add(creator());
    }
}

public class KismetAssembler
{
    private readonly UAsset _asset;
    private readonly List<KismetExpression> _ins = new();
    private readonly Dictionary<string, int> _labelToIndex = new();
    private readonly List<(int insIdx, string label, Action<KismetExpression, uint> patcher)> _fixups = new();
    private Dictionary<string, uint> _builtLabelOffsets = new();

    public KismetAssembler(UAsset asset) => _asset = asset;

    public void Label(string name) => _labelToIndex[name] = _ins.Count;

    public void Emit(KismetExpression expr) => _ins.Add(expr);

    public void Jump(string label)
    {
        int idx = _ins.Count;
        var j = new EX_Jump { CodeOffset = 0 };
        _ins.Add(j);
        _fixups.Add((idx, label, (e, off) => ((EX_Jump)e).CodeOffset = off));
    }

    public void JumpIfNot(string label, KismetExpression cond)
    {
        int idx = _ins.Count;
        var j = new EX_JumpIfNot { CodeOffset = 0, BooleanExpression = cond };
        _ins.Add(j);
        _fixups.Add((idx, label, (e, off) => ((EX_JumpIfNot)e).CodeOffset = off));
    }

    public uint GetLabelOffset(string label)
    {
        if (!_builtLabelOffsets.TryGetValue(label, out uint off))
            throw new InvalidOperationException($"Label offset unavailable (call Build first): {label}");
        return off;
    }

    public KismetExpression[] Build(uint baseOffset = 0)
    {
        var offsets = new uint[_ins.Count + 1];
        uint cur = baseOffset;
        for (int i = 0; i < _ins.Count; i++)
        {
            offsets[i] = cur;
            cur += _ins[i].GetSize(_asset);
        }
        offsets[_ins.Count] = cur;

        _builtLabelOffsets = new Dictionary<string, uint>();
        foreach (var kv in _labelToIndex)
            _builtLabelOffsets[kv.Key] = offsets[kv.Value];

        foreach (var (insIdx, label, patcher) in _fixups)
        {
            if (!_labelToIndex.TryGetValue(label, out int targetIdx))
                throw new InvalidOperationException($"Undefined Kismet label: {label}");
            patcher(_ins[insIdx], offsets[targetIdx]);
        }
        return _ins.ToArray();
    }
}

public static class BytecodeAuditor
{
    public static void AuditAsset(string uassetPath)
    {
        var asset = new UAsset(uassetPath, EngineVersion.VER_UE4_27);
        int badJumps = 0;
        int ctxMismatches = 0;
        int funcCount = 0;

        var funcValidOffsets = new Dictionary<int, HashSet<uint>>();
        for (int i = 0; i < asset.Exports.Count; i++)
        {
            if (asset.Exports[i] is FunctionExport fe && fe.ScriptBytecode != null)
            {
                var set = new HashSet<uint>();
                uint off = 0;
                foreach (var ins in fe.ScriptBytecode)
                {
                    set.Add(off);
                    off += ins.GetSize(asset);
                }
                funcValidOffsets[i + 1] = set;
            }
        }

        for (int i = 0; i < asset.Exports.Count; i++)
        {
            var exp = asset.Exports[i];
            if (exp.OuterIndex.Index > 0 && !exp.CreateBeforeCreateDependencies.Any(d => d.Index == exp.OuterIndex.Index))
                throw new Exception($"EDL Audit FAILED for {uassetPath}: Export '{exp.ObjectName}' missing OuterIndex {exp.OuterIndex.Index} in CreateBeforeCreateDependencies");
            if (exp is not FunctionExport)
            {
                if (exp.ClassIndex.Index != 0 && !exp.SerializationBeforeCreateDependencies.Any(d => d.Index == exp.ClassIndex.Index))
                    throw new Exception($"EDL Audit FAILED for {uassetPath}: Export '{exp.ObjectName}' missing ClassIndex {exp.ClassIndex.Index} in SerializationBeforeCreateDependencies");
                if (exp.TemplateIndex.Index != 0 && !exp.SerializationBeforeCreateDependencies.Any(d => d.Index == exp.TemplateIndex.Index))
                    throw new Exception($"EDL Audit FAILED for {uassetPath}: Export '{exp.ObjectName}' missing TemplateIndex {exp.TemplateIndex.Index} in SerializationBeforeCreateDependencies");
            }

            if (exp is StructExport se && se.LoadedProperties != null)
            {
                foreach (var lp in se.LoadedProperties)
                {
                    if (lp is FGenericProperty gp && gp.SerializedType.ToString() is "ByteProperty" or "BoolProperty" or "ObjectProperty" or "StructProperty" or "ArrayProperty" or "EnumProperty")
                        throw new Exception($"Property Audit FAILED for {uassetPath}: '{lp.Name}' uses FGenericProperty for {gp.SerializedType}");
                }
            }
            if (exp is ClassExport ce && ce.FuncMap != null)
            {
                var childSet = new HashSet<int>((ce.Children ?? Array.Empty<FPackageIndex>()).Select(c => c.Index));
                foreach (var kv in ce.FuncMap)
                {
                    if (kv.Value.Index > 0)
                    {
                        var targetExp = asset.Exports[kv.Value.Index - 1];
                        var targetName = targetExp.ObjectName.ToString();
                        if (kv.Key.ToString() != targetName)
                            throw new Exception($"Audit FAILED for {uassetPath}: FuncMap key '{kv.Key}' != export '{targetName}'");
                        if (!childSet.Contains(kv.Value.Index))
                            throw new Exception($"Audit FAILED for {uassetPath}: FuncMap '{kv.Key}' ({kv.Value.Index}) missing from ClassExport.Children");
                        if (!targetName.StartsWith("ExecuteUbergraph_") && !ce.CreateBeforeSerializationDependencies.Any(d => d.Index == kv.Value.Index))
                            throw new Exception($"EDL Audit FAILED for {uassetPath}: Event '{targetName}' ({kv.Value.Index}) missing from ClassExport.CreateBeforeSerializationDependencies");
                    }
                }
            }
            if (exp is not FunctionExport fe || fe.ScriptBytecode == null) continue;
            if (fe.Extras == null || fe.Extras.Length != 8)
                throw new Exception($"FunctionExport Audit FAILED for {uassetPath}: '{fe.ObjectName}' Extras.Length={fe.Extras?.Length ?? 0} (expected 8)");
            funcCount++;
            var validOffsets = funcValidOffsets[i + 1];

            foreach (var ins in fe.ScriptBytecode)
            {
                CheckExpr(asset, fe, ins, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fe.ObjectName.ToString());
            }
        }

        Console.WriteLine($"[AUDIT] {Path.GetFileName(uassetPath)}: exports={asset.Exports.Count}, imports={asset.Imports.Count}, funcs={funcCount}, badJumps={badJumps}, ctxMismatches={ctxMismatches}");
        if (badJumps > 0 || ctxMismatches > 0)
            throw new Exception($"Audit FAILED for {uassetPath}: badJumps={badJumps}, ctxMismatches={ctxMismatches}");
    }

    private static void CheckExpr(
        UAsset asset, FunctionExport fe, KismetExpression? expr,
        HashSet<uint> validOffsets, Dictionary<int, HashSet<uint>> funcValidOffsets,
        ref int badJumps, ref int ctxMismatches, string fnName)
    {
        if (expr == null) return;
        switch (expr)
        {
            case EX_Jump j:
                if (!validOffsets.Contains(j.CodeOffset))
                {
                    Console.WriteLine($"  BAD JUMP in {fnName}: -> {j.CodeOffset}");
                    badJumps++;
                }
                break;
            case EX_JumpIfNot jn:
                if (!validOffsets.Contains(jn.CodeOffset))
                {
                    Console.WriteLine($"  BAD JUMPIFNOT in {fnName}: -> {jn.CodeOffset}");
                    badJumps++;
                }
                CheckExpr(asset, fe, jn.BooleanExpression, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fnName);
                break;
            case EX_PushExecutionFlow p:
                if (!validOffsets.Contains(p.PushingAddress))
                {
                    Console.WriteLine($"  BAD PUSHFLOW in {fnName}: -> {p.PushingAddress}");
                    badJumps++;
                }
                break;
            case EX_Context c:
                uint expected = c.ContextExpression.GetSize(asset);
                if (c.Offset != expected)
                {
                    Console.WriteLine($"  CTX MISMATCH in {fnName}: actual={c.Offset}, expected={expected}");
                    ctxMismatches++;
                }
                CheckExpr(asset, fe, c.ObjectExpression, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fnName);
                CheckExpr(asset, fe, c.ContextExpression, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fnName);
                break;
            case EX_Let l:
                CheckExpr(asset, fe, l.Variable, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fnName);
                CheckExpr(asset, fe, l.Expression, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fnName);
                break;
            case EX_LetObj l:
                CheckExpr(asset, fe, l.VariableExpression, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fnName);
                CheckExpr(asset, fe, l.AssignmentExpression, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fnName);
                break;
            case EX_LetBool l:
                CheckExpr(asset, fe, l.VariableExpression, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fnName);
                CheckExpr(asset, fe, l.AssignmentExpression, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fnName);
                break;
            case EX_LocalFinalFunction lf:
                if (lf.StackNode.Index > 0 && funcValidOffsets.TryGetValue(lf.StackNode.Index, out var targetOffsets))
                {
                    if (lf.Parameters.Length == 1 && lf.Parameters[0] is EX_IntConst ep && !targetOffsets.Contains((uint)ep.Value))
                    {
                        Console.WriteLine($"  BAD ENTRYPOINT in {fnName} -> export {lf.StackNode.Index} @{ep.Value}");
                        badJumps++;
                    }
                }
                foreach (var p in lf.Parameters) CheckExpr(asset, fe, p, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fnName);
                break;
            case EX_FinalFunction f:
                foreach (var p in f.Parameters) CheckExpr(asset, fe, p, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fnName);
                break;
            case EX_VirtualFunction f:
                foreach (var p in f.Parameters) CheckExpr(asset, fe, p, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fnName);
                break;
            case EX_StructConst sc:
                if (sc.Struct.Index == 0)
                    throw new Exception($"StructConst Audit FAILED in {fnName}: null Struct reference");
                if (sc.Struct.Index < 0 && !fe.CreateBeforeSerializationDependencies.Any(d => d.Index == sc.Struct.Index))
                    throw new Exception($"EDL Audit FAILED in {fnName}: EX_StructConst struct {sc.Struct.Index} missing from Function CBS");
                foreach (var v in sc.Value) CheckExpr(asset, fe, v, validOffsets, funcValidOffsets, ref badJumps, ref ctxMismatches, fnName);
                break;
        }
    }
}
