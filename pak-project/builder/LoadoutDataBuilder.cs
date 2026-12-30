using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UAssetAPI;
using UAssetAPI.ExportTypes;
using UAssetAPI.Kismet.Bytecode;
using UAssetAPI.Kismet.Bytecode.Expressions;
using UAssetAPI.UnrealTypes;
using static BiBuilder.AssetHelpers;

namespace BiBuilder;

public static class LoadoutDataBuilder
{
    // =========================================================================
    // LoadoutData.uasset — 3rd-party Mod Compatibility Hardening
    //   1) FindItemUpgradesFor (Export 4): reverse scan ItemUpgrades (Len-1 -> 0)
    //      so duplicate / stale WeaponID entries from preset-manager mods resolve
    //      to the most recent entry instead of stale index 0.
    //   2) BuildFromPlayerState (Export 1): zero-offset surgical patch removing
    //      per-tier single-upgrade break & nullptr padding, collecting ALL
    //      equipped UItemUpgrade* per tier (compatible with multi-upgrade /
    //      all-upgrades / custom-tier weapon mods).
    // =========================================================================
    public static void BuildLoadoutData(string baseDir, string outDir)
    {
        var asset = new UAsset(Path.Combine(baseDir, "LoadoutData.uasset"), EngineVersion.VER_UE4_27);

        PatchBuildFromPlayerState(asset);
        PatchFindItemUpgradesFor(asset);

        // Ensure CDO TemplateIndex is registered in SBC for strict EDL audit compliance
        var cdo = asset.Exports[6];
        if (cdo.TemplateIndex.Index < 0 && !cdo.SerializationBeforeCreateDependencies.Any(d => d.Index == cdo.TemplateIndex.Index))
            cdo.SerializationBeforeCreateDependencies.Add(cdo.TemplateIndex);

        string outPath = Path.Combine(outDir, "LoadoutData.uasset");
        asset.Write(outPath);
        Console.WriteLine($"Wrote {outPath}");
    }

    private static void PatchBuildFromPlayerState(UAsset asset)
    {
        var fn = (FunctionExport)asset.Exports[1];
        if (fn.ObjectName.ToString() != "BuildFromPlayerState")
            throw new Exception($"Expected Export[1] to be BuildFromPlayerState, got {fn.ObjectName}");

        var code = fn.ScriptBytecode.ToList();
        int idx3496 = -1, idx4614 = -1, endIdx = -1;
        uint off = 0, sz3496 = 0, sz4614 = 0, endOff = 0, popOff4682 = 0;

        for (int i = 0; i < code.Count; i++)
        {
            uint sz = code[i].GetSize(asset);
            if (off == 3496) { idx3496 = i; sz3496 = sz; }
            if (off == 4614) { idx4614 = i; sz4614 = sz; }
            if (off == 4682) { popOff4682 = off; }
            if (code[i] is EX_EndOfScript)
            {
                endIdx = i;
                endOff = off;
                break;
            }
            off += sz;
        }

        if (idx3496 < 0 || idx4614 < 0 || endIdx < 0 || popOff4682 != 4682)
            throw new Exception($"Unexpected BuildFromPlayerState layout (idx3496={idx3496}, idx4614={idx4614}, endIdx={endIdx}, pop4682={popOff4682})");
        if (code[idx3496] is not EX_LetBool || sz3496 < 5)
            throw new Exception($"Expected EX_LetBool (>=5 bytes) at @3496, got {code[idx3496].GetType().Name} ({sz3496} bytes)");
        if (code[idx4614] is not EX_Let || sz4614 < 5)
            throw new Exception($"Expected EX_Let (>=5 bytes) at @4614, got {code[idx4614].GetType().Name} ({sz4614} bytes)");

        // Clone the exact original Array_Add(L.Upgrades, L.Upgrade) instruction from @4614
        var arrayAddInst = code[idx4614];

        // Replace @4614 (68 bytes) in-place with EX_Jump -> @4682 (5 bytes) + EX_Nothing padding (zero offset shift!)
        var skipPad = new List<KismetExpression> { new EX_Jump { CodeOffset = popOff4682 } };
        for (uint p = 5; p < sz4614; p++)
            skipPad.Add(new EX_Nothing());

        // Replace @3496 (11 bytes) in-place with EX_Jump -> endOff (5 bytes) + EX_Nothing padding (zero offset shift!)
        var hookPad = new List<KismetExpression> { new EX_Jump { CodeOffset = endOff } };
        for (uint p = 5; p < sz3496; p++)
            hookPad.Add(new EX_Nothing());

        // Apply replacements from highest index to lowest so indices stay valid
        code.RemoveAt(endIdx);
        code.InsertRange(endIdx, new KismetExpression[]
        {
            arrayAddInst,
            new EX_PopExecutionFlow(),
            new EX_EndOfScript()
        });

        code.RemoveAt(idx4614);
        code.InsertRange(idx4614, skipPad);

        code.RemoveAt(idx3496);
        code.InsertRange(idx3496, hookPad);

        fn.ScriptBytecode = code.ToArray();
    }

    private static void PatchFindItemUpgradesFor(UAsset asset)
    {
        var fn = (FunctionExport)asset.Exports[4];
        if (fn.ObjectName.ToString() != "FindItemUpgradesFor")
            throw new Exception($"Expected Export[4] to be FindItemUpgradesFor, got {fn.ObjectName}");

        var fnIdx = FPackageIndex.FromExport(4);

        // Extract original @678 default FItemUpgradeSelection assignment (211 bytes) so we preserve exact struct layout
        KismetExpression? defaultUpgradesLet = null;
        uint off = 0;
        foreach (var ins in fn.ScriptBytecode)
        {
            if (off == 678 && ins is EX_Let)
            {
                defaultUpgradesLet = ins;
                break;
            }
            off += ins.GetSize(asset);
        }
        if (defaultUpgradesLet == null)
            throw new Exception("Could not locate original default struct assignment at @678 in FindItemUpgradesFor");

        var clsArrLib = EnsureClass(asset, "/Script/Engine", "KismetArrayLibrary");
        var cdoArrLib = EnsureCdo(asset, "/Script/Engine", "KismetArrayLibrary");
        var clsMathLib = EnsureClass(asset, "/Script/Engine", "KismetMathLibrary");
        var cdoMathLib = EnsureCdo(asset, "/Script/Engine", "KismetMathLibrary");
        var clsGuidLib = EnsureClass(asset, "/Script/Engine", "KismetGuidLibrary");
        var cdoGuidLib = EnsureCdo(asset, "/Script/Engine", "KismetGuidLibrary");
        var clsItemId = EnsureClass(asset, "/Script/FSD", "ItemID");
        var structItemUpgSel = EnsureScriptStruct(asset, "/Script/FSD", "ItemUpgradeSelection");
        var structGuid = EnsureScriptStruct(asset, "/Script/CoreUObject", "Guid");

        var fnArrLen = EnsureFunction(asset, clsArrLib, "Array_Length");
        var fnArrGet = EnsureFunction(asset, clsArrLib, "Array_Get");
        var fnAddInt = EnsureFunction(asset, clsMathLib, "Add_IntInt");
        var fnSubInt = EnsureFunction(asset, clsMathLib, "Subtract_IntInt");
        var fnLessInt = EnsureFunction(asset, clsMathLib, "Less_IntInt");
        var fnGreaterInt = EnsureFunction(asset, clsMathLib, "Greater_IntInt");
        var fnGreaterEqInt = EnsureFunction(asset, clsMathLib, "GreaterEqual_IntInt");
        var fnEqGuid = EnsureFunction(asset, clsGuidLib, "EqualEqual_GuidGuid");

        KismetExpression LocalOut(string propName) => new EX_LocalOutVariable
        {
            Variable = new KismetPropertyPointer
            {
                New = new FFieldPath(
                    new FName[] { FName.FromString(asset, propName) },
                    fnIdx)
            }
        };

        var asm = new KismetAssembler(asset);

        // 2-Pass reverse scan over ItemUpgrades (Len-1 -> 0):
        //   Pass 0 (Temp_int_Loop_Counter_Variable == 0): prefer entries with EquippedUpgrades.Length > 0
        //          so empty/stale placeholder selections never shadow real equipped weapon upgrades.
        //   Pass 1 (Temp_int_Loop_Counter_Variable == 1): fallback to any matching WeaponID
        //          (supports grenades, flares, and genuinely un-upgraded items).
        asm.Emit(Let(Local(asset, fnIdx, "Temp_int_Loop_Counter_Variable"), new EX_IntZero()));

        asm.Label("passLoop");
        asm.Emit(LetBool(Local(asset, fnIdx, "CallFunc_Less_IntInt_ReturnValue"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt,
                Local(asset, fnIdx, "Temp_int_Loop_Counter_Variable"), IntConst(2))));
        asm.JumpIfNot("notFound", Local(asset, fnIdx, "CallFunc_Less_IntInt_ReturnValue"));

        asm.Emit(Let(Local(asset, fnIdx, "CallFunc_Array_Length_ReturnValue"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen, LocalOut("ItemUpgrades"))));
        asm.Emit(Let(Local(asset, fnIdx, "Temp_int_Array_Index_Variable"),
            CallOn(asset, ObjConst(cdoMathLib), fnSubInt,
                Local(asset, fnIdx, "CallFunc_Array_Length_ReturnValue"), new EX_IntOne())));

        asm.Label("outerLoop");
        asm.Emit(LetBool(Local(asset, fnIdx, "CallFunc_Less_IntInt_ReturnValue"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterEqInt,
                Local(asset, fnIdx, "Temp_int_Array_Index_Variable"), new EX_IntZero())));
        asm.JumpIfNot("passNext", Local(asset, fnIdx, "CallFunc_Less_IntInt_ReturnValue"));

        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            LocalOut("ItemUpgrades"),
            Local(asset, fnIdx, "Temp_int_Array_Index_Variable"),
            Local(asset, fnIdx, "CallFunc_Array_Get_Item")));

        // In Pass 0, skip entries whose EquippedUpgrades array is empty
        asm.Emit(LetBool(Local(asset, fnIdx, "CallFunc_Less_IntInt_ReturnValue_1"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt,
                Local(asset, fnIdx, "Temp_int_Loop_Counter_Variable"), new EX_IntOne())));
        asm.JumpIfNot("startInner", Local(asset, fnIdx, "CallFunc_Less_IntInt_ReturnValue_1"));
        asm.Emit(Let(Local(asset, fnIdx, "Temp_int_Loop_Counter_Variable_1"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen,
                StructMember(asset, structItemUpgSel, "EquippedUpgrades", Local(asset, fnIdx, "CallFunc_Array_Get_Item")))));
        asm.Emit(LetBool(Local(asset, fnIdx, "CallFunc_Less_IntInt_ReturnValue_1"),
            CallOn(asset, ObjConst(cdoMathLib), fnGreaterInt,
                Local(asset, fnIdx, "Temp_int_Loop_Counter_Variable_1"), new EX_IntZero())));
        asm.JumpIfNot("outerNext", Local(asset, fnIdx, "CallFunc_Less_IntInt_ReturnValue_1"));

        // Inner loop: scan candidate Items (0 .. Items.Length - 1)
        asm.Label("startInner");
        asm.Emit(Let(Local(asset, fnIdx, "CallFunc_Array_Length_ReturnValue_1"),
            CallOn(asset, ObjConst(cdoArrLib), fnArrLen, LocalOut("Items"))));
        asm.Emit(Let(Local(asset, fnIdx, "Temp_int_Array_Index_Variable_1"), new EX_IntZero()));

        asm.Label("innerLoop");
        asm.Emit(LetBool(Local(asset, fnIdx, "CallFunc_Less_IntInt_ReturnValue_1"),
            CallOn(asset, ObjConst(cdoMathLib), fnLessInt,
                Local(asset, fnIdx, "Temp_int_Array_Index_Variable_1"),
                Local(asset, fnIdx, "CallFunc_Array_Length_ReturnValue_1"))));
        asm.JumpIfNot("outerNext", Local(asset, fnIdx, "CallFunc_Less_IntInt_ReturnValue_1"));

        asm.Emit(CallOn(asset, ObjConst(cdoArrLib), fnArrGet,
            LocalOut("Items"),
            Local(asset, fnIdx, "Temp_int_Array_Index_Variable_1"),
            Local(asset, fnIdx, "CallFunc_Array_Get_Item_1")));

        asm.Emit(LetBool(Local(asset, fnIdx, "CallFunc_EqualEqual_GuidGuid_ReturnValue"),
            CallOn(asset, ObjConst(cdoGuidLib), fnEqGuid,
                Ctx(asset, Local(asset, fnIdx, "CallFunc_Array_Get_Item_1"), Inst(asset, clsItemId, "SavegameID")),
                StructMember(asset, structItemUpgSel, "WeaponID", Local(asset, fnIdx, "CallFunc_Array_Get_Item")))));
        asm.JumpIfNot("innerNext", Local(asset, fnIdx, "CallFunc_EqualEqual_GuidGuid_ReturnValue"));

        // Match found (latest non-empty entry in Pass 0, or fallback in Pass 1)
        asm.Emit(Let(LocalOut("Upgrades"), Local(asset, fnIdx, "CallFunc_Array_Get_Item")));
        asm.Emit(LetBool(LocalOut("Found"), new EX_True()));
        asm.Jump("done");

        asm.Label("innerNext");
        asm.Emit(Let(Local(asset, fnIdx, "Temp_int_Array_Index_Variable_1"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddInt,
                Local(asset, fnIdx, "Temp_int_Array_Index_Variable_1"), new EX_IntOne())));
        asm.Jump("innerLoop");

        asm.Label("outerNext");
        asm.Emit(Let(Local(asset, fnIdx, "Temp_int_Array_Index_Variable"),
            CallOn(asset, ObjConst(cdoMathLib), fnSubInt,
                Local(asset, fnIdx, "Temp_int_Array_Index_Variable"), new EX_IntOne())));
        asm.Jump("outerLoop");

        asm.Label("passNext");
        asm.Emit(Let(Local(asset, fnIdx, "Temp_int_Loop_Counter_Variable"),
            CallOn(asset, ObjConst(cdoMathLib), fnAddInt,
                Local(asset, fnIdx, "Temp_int_Loop_Counter_Variable"), new EX_IntOne())));
        asm.Jump("passLoop");

        asm.Label("notFound");
        asm.Emit(defaultUpgradesLet);
        asm.Emit(LetBool(LocalOut("Found"), new EX_False()));

        asm.Label("done");
        asm.Emit(Ret(new EX_Nothing()));
        asm.Emit(new EX_EndOfScript());

        fn.ScriptBytecode = asm.Build();
        SyncFunctionDeps(fn, cdoArrLib, fnArrLen, fnArrGet, cdoMathLib, fnAddInt, fnSubInt, fnLessInt, fnGreaterInt, fnGreaterEqInt, cdoGuidLib, fnEqGuid, clsItemId, structItemUpgSel, structGuid);
        foreach (var st in new[] { structItemUpgSel, structGuid })
        {
            if (!fn.SerializationBeforeSerializationDependencies.Any(x => x.Index == st.Index))
                fn.SerializationBeforeSerializationDependencies.Add(st);
        }
    }
}
