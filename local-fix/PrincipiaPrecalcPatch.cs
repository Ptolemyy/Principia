// Compatibility fix for Principia Lie 2026110907, commit 242a88d95867b9d39557ed1a40269f51d979cdea.
// Source-equivalent change at the beginning of Precalc(): time_is_advancing_ = false;
// A PRELAUNCH TRACK_Phys -> IDLE frame skips AdvanceTime, which normally clears
// loaded_vessels_. Leaving the previous true flag runs FreeParts on stale loaded
// vessels with no freshly kept parts, aborting at vessel.cpp:178.
using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

class PrincipiaPrecalcPatch {
    static DefaultAssemblyResolver resolver=new DefaultAssemblyResolver();
    static AssemblyDefinition Read(string path) {
        resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        return AssemblyDefinition.ReadAssembly(path,new ReaderParameters { AssemblyResolver=resolver });
    }
    static MethodDefinition Precalc(AssemblyDefinition assembly) {
        var type=assembly.MainModule.Types.Single(t=>t.FullName==
            "principia.ksp_plugin_adapter.PrincipiaPluginAdapter");
        return type.Methods.Single(m=>m.Name=="Precalc" && !m.IsStatic && m.Parameters.Count==0);
    }
    static bool IsReset(MethodDefinition m) {
        var code=m.Body.Instructions;
        return code.Count>=3 && code[0].OpCode==OpCodes.Ldarg_0
            && code[1].OpCode==OpCodes.Ldc_I4_0 && code[2].OpCode==OpCodes.Stfld
            && ((FieldReference)code[2].Operand).Name=="time_is_advancing_";
    }
    static string InstructionKey(Instruction instruction, MethodDefinition method, int prefix) {
        var target=instruction.Operand as Instruction;
        if(target!=null) return instruction.OpCode+" -> "+(method.Body.Instructions.IndexOf(target)-prefix);
        var targets=instruction.Operand as Instruction[];
        if(targets!=null) return instruction.OpCode+" -> "+string.Join(",",targets.Select(
            x=>(method.Body.Instructions.IndexOf(x)-prefix).ToString()).ToArray());
        return instruction.OpCode+" "+(instruction.Operand==null?"":instruction.Operand.ToString());
    }
    static void Verify(string original, string patched) {
        var a=Read(original);
        var b=Read(patched);
        {
            var before=Precalc(a);var after=Precalc(b);
            if(!IsReset(after) || after.Body.Instructions.Count!=before.Body.Instructions.Count+3)
                throw new InvalidOperationException("Unexpected patch structure");
            for(int i=0;i<before.Body.Instructions.Count;i++)
                if(InstructionKey(before.Body.Instructions[i],before,0)!=
                   InstructionKey(after.Body.Instructions[i+3],after,3))
                    throw new InvalidOperationException("Original Precalc instructions changed");
            foreach(var ta in a.MainModule.Types) {
                var tb=b.MainModule.Types.Single(t=>t.FullName==ta.FullName);
                foreach(var ma in ta.Methods.Where(m=>m.HasBody && m!=before)) {
                    var mb=tb.Methods.Single(m=>m.FullName==ma.FullName);
                    if(ma.Body.Instructions.Count!=mb.Body.Instructions.Count)
                        throw new InvalidOperationException("Unrelated method length changed");
                    for(int i=0;i<ma.Body.Instructions.Count;i++)
                        if(InstructionKey(ma.Body.Instructions[i],ma,0)!=InstructionKey(mb.Body.Instructions[i],mb,0))
                            throw new InvalidOperationException("Unrelated method changed");
                }
            }
        }
    }
    static int Main(string[] args) {
        try {
            if(args.Length<2||args.Length>3)throw new ArgumentException("Usage: PrincipiaPrecalcPatch original.dll patched.dll [KSP Managed directory]");
            if(args.Length==3)resolver.AddSearchDirectory(args[2]);
            if(Path.GetFullPath(args[0])==Path.GetFullPath(args[1]))
                throw new ArgumentException("Output must be a separate file");
            var a=Read(args[0]);
            {
                if(a.Name.HasPublicKey)throw new InvalidOperationException("Refusing signed assembly");
                var m=Precalc(a);
                if(IsReset(m))throw new InvalidOperationException("Already patched");
                if(!m.Body.Instructions.Any(i=>i.OpCode==OpCodes.Ldstr &&
                    ((string)i.Operand).StartsWith("Skipping AdvanceTime and SetBodyFrames")))
                    throw new InvalidOperationException("Known skipped-frame branch missing");
                if(!m.Body.Instructions.Any(i=>i.Operand is MethodReference &&
                    ((MethodReference)i.Operand).Name=="AdvanceTime"))
                    throw new InvalidOperationException("Normal AdvanceTime path missing");
                var field=m.DeclaringType.Fields.Single(f=>f.Name=="time_is_advancing_" &&
                    !f.IsStatic && f.FieldType.MetadataType==MetadataType.Boolean);
                var il=m.Body.GetILProcessor();var first=m.Body.Instructions[0];
                il.InsertBefore(first,il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(first,il.Create(OpCodes.Ldc_I4_0));
                il.InsertBefore(first,il.Create(OpCodes.Stfld,field));
                a.Write(args[1]);
            }
            Verify(args[0],args[1]);
            Console.WriteLine("Verified: Precalc entry resets time_is_advancing_; original instructions preserved.");
            return 0;
        } catch(Exception error) {Console.Error.WriteLine(error);return 1;}
    }
}
