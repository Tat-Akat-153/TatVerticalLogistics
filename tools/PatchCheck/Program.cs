using System;
using System.Linq;
using Mono.Cecil;

class Program
{
    static void Main(string[] args)
    {
        Check(args.Length >= 2, "usage: PatchCheck <plugin.dll> <Assembly-CSharp.dll> [version]");
        string expectedVersion = args.Length >= 3 ? args[2] : "3.1.0";
        var asm = AssemblyDefinition.ReadAssembly(args[0]);
        var game = AssemblyDefinition.ReadAssembly(args[1]);
        var plugin = asm.MainModule.Types.Single(t => t.FullName == "TatVerticalLogistics.Plugin");
        var attr = plugin.CustomAttributes.Single(a => a.AttributeType.Name == "BepInPlugin");
        Console.WriteLine("BepInPlugin: " + string.Join(", ", attr.ConstructorArguments.Select(a => a.Value)));
        Check((string)attr.ConstructorArguments[0].Value == "io.github.tat-akat-153.tatverticallogistics", "GUID");
        Check((string)attr.ConstructorArguments[2].Value == expectedVersion, "version");
        Check(asm.Name.Version.ToString() == expectedVersion + ".0", "assembly version");
        Check(!asm.MainModule.Types.Any(t => t.FullName.Contains("LoadBank") || t.FullName.Contains("PowerRegistry")),
            "old content removed");

        var targets = new (string type, string method, string patch, bool getter)[]
        {
            ("BuildTool_Path", "DeterminePreviews", "VerticalBeltPreviewPatch", false),
            ("BuildTool_Path", "CreatePrebuilds", "VerticalBeltSegmentPatch", false),
            ("PlanetAuxData", "SnapLineNonAlloc", "VerticalBeltSamplerPatch", false),
            ("VFInput", "get__switchBeltsPathForHeight", "VerticalBeltTabPatch", true),
            ("BuildTool_Path", "_OnOpen", "VerticalBeltOpenPatch", false),
            ("BuildTool_Path", "_OnClose", "VerticalBeltClosePatch", false)
        };

        foreach (var target in targets)
        {
            var gt = game.MainModule.Types.FirstOrDefault(t => t.Name == target.type);
            Check(gt != null, "game type " + target.type);
            string methodName = target.getter ? "get__switchBeltsPathForHeight" : target.method;
            var gm = target.getter
                ? gt.Methods.FirstOrDefault(m => m.Name == "get__switchBeltsPathForHeight")
                : gt.Methods.FirstOrDefault(m => m.Name == target.method);
            Check(gm != null, "game method " + target.type + "." + methodName);
            var pt = asm.MainModule.Types.Single(t => t.Name == target.patch);
            foreach (var patchMethod in pt.Methods.Where(m => m.Name is "Prefix" or "Postfix"))
            {
                foreach (var p in patchMethod.Parameters)
                {
                    string name = p.Name;
                    if (name == "__instance")
                    {
                        Check(gm.HasThis, "__instance requires instance target");
                        Check(p.ParameterType.Name == target.type, "__instance type");
                    }
                    else if (name == "__result")
                    {
                        bool byRef = p.ParameterType.IsByReference;
                        var type = byRef ? ((ByReferenceType)p.ParameterType).ElementType : p.ParameterType;
                        if (target.patch == "VerticalBeltSamplerPatch")
                            Check(type.MetadataType == MetadataType.Int32 && byRef, "sampler __result ref int");
                        else if (target.patch == "VerticalBeltTabPatch")
                            Check(type.MetadataType == MetadataType.Boolean && byRef, "input __result ref bool");
                    }
                    else if (name == "forceVertical")
                    {
                        var native = gm.Parameters.FirstOrDefault(x => x.Name == name);
                        Check(native != null && native.ParameterType.MetadataType == MetadataType.Boolean &&
                            !native.ParameterType.IsByReference, "native forceVertical by-value bool binding");
                        Check(p.ParameterType is ByReferenceType pr &&
                            ((ByReferenceType)pr).ElementType.MetadataType == MetadataType.Boolean,
                            "Harmony forceVertical ref bool injection");
                    }
                    else if (name == "maxGridSlope")
                        Check(gm.Parameters.Any(x => x.Name == name &&
                            x.ParameterType is ByReferenceType br &&
                            br.ElementType.MetadataType == MetadataType.Single), "maxGridSlope ref float binding");
                    else if (name == "begin" || name == "end")
                        Check(gm.Parameters.Any(x => x.Name == name && x.ParameterType.Name == "Vector3"),
                            name + " Vector3 binding");
                    else if (name == "path")
                        Check(gm.Parameters.Any(x => x.Name == name && x.ParameterType.MetadataType == MetadataType.Int32),
                            "path int binding");
                    else if (name == "geodesic" || name == "begin_flat" || name == "useOldPath")
                        Check(gm.Parameters.Any(x => x.Name == name && x.ParameterType.MetadataType == MetadataType.Boolean),
                            name + " bool binding");
                    else if (name == "snaps")
                        Check(gm.Parameters.Any(x => x.Name == name && x.ParameterType is ArrayType),
                            "snaps Vector3[] binding");
                    else if (name != "__state")
                        throw new Exception("Unexpected patch parameter " + target.patch + "." + name);
                }
                Console.WriteLine($"{target.patch}.{patchMethod.Name}: binds to {target.type}.{gm.Name}");
            }
        }

        var sampler = game.MainModule.Types.Single(t => t.Name == "PlanetAuxData")
            .Methods.Single(m => m.Name == "SnapLineNonAlloc");
        Check(sampler.Parameters.Count == 9, "native sampler parameter count");
        Check(sampler.ReturnType.MetadataType == MetadataType.Int32, "native sampler returns int");
        Check(sampler.Parameters.Single(p => p.Name == "forceVertical").ParameterType.MetadataType == MetadataType.Boolean,
            "native forceVertical is a by-value argument before Harmony ref injection");
        Check(sampler.Parameters.Single(p => p.Name == "maxGridSlope").ParameterType.IsByReference,
            "native maxGridSlope is ref");
        Console.WriteLine("Game signature: " + sampler);

        var inputGetter = game.MainModule.Types.Single(t => t.Name == "VFInput")
            .Methods.Single(m => m.Name == "get__switchBeltsPathForHeight");
        Check(inputGetter.ReturnType.MetadataType == MetadataType.Boolean, "Tab getter returns bool");
        Console.WriteLine("Input signature: " + inputGetter);
        Console.WriteLine("METADATA_PATCH_CHECK_PASSED");
    }

    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception("Failed: " + what);
    }
}
