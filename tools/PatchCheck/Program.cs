using System;
using System.Linq;
using Mono.Cecil;

class Program {
 static void Main(string[] args) {
  var asm = AssemblyDefinition.ReadAssembly(args[0]);
  var game = AssemblyDefinition.ReadAssembly(args[1]);
  var plugin = asm.MainModule.Types.Single(t => t.FullName == "TatVerticalLogistics.Plugin");
  var attr = plugin.CustomAttributes.Single(a => a.AttributeType.Name == "BepInPlugin");
  Console.WriteLine("BepInPlugin: " + string.Join(", ", attr.ConstructorArguments.Select(a => a.Value)));
  Check((string)attr.ConstructorArguments[0].Value == "io.github.tat-akat-153.tatverticallogistics", "GUID");
  Check((string)attr.ConstructorArguments[2].Value == "2.0.0", "version");
  Check(asm.Name.Version.ToString() == "2.0.0.0", "assembly version");
  Check(!asm.MainModule.Types.Any(t => t.FullName.Contains("LoadBank") || t.FullName.Contains("PowerRegistry")), "old content removed");
  var targets = new (string type,string method,string patch)[] {
   ("BuildTool_Path","DeterminePreviews","VerticalBeltPreviewPatch"),
   ("PlanetAuxData","SnapLineNonAlloc","VerticalBeltSamplerPatch"),
   ("BuildTool_Path","_OnClose","VerticalBeltClosePatch") };
  foreach(var target in targets) {
   var gt = game.MainModule.Types.FirstOrDefault(t => t.Name == target.type);
   Check(gt != null, "game type " + target.type);
   var gm = gt.Methods.FirstOrDefault(m => m.Name == target.method);
   Check(gm != null, "game method " + target.type + "." + target.method);
   var pt = asm.MainModule.Types.Single(t => t.Name == target.patch);
   foreach(var patchMethod in pt.Methods.Where(m => m.Name is "Prefix" or "Postfix")) {
    foreach(var p in patchMethod.Parameters) {
     if(p.Name == "__instance") Check(gm.HasThis, "__instance requires instance target");
     else if(p.Name == "forceVertical") Check(gm.Parameters.Any(x=>x.Name=="forceVertical" && x.ParameterType.MetadataType==Mono.Cecil.MetadataType.Boolean), "forceVertical binding");
     else if(p.Name=="begin" || p.Name=="end") Check(gm.Parameters.Any(x=>x.Name==p.Name && x.ParameterType.Name=="Vector3"), p.Name+" binding");
     else if(p.Name=="__result" || p.Name=="__state") throw new Exception("unexpected special parameter");
    }
    Console.WriteLine($"{target.patch}.{patchMethod.Name}: binds to {target.type}.{target.method}");
   }
  }
  var sampler = game.MainModule.Types.Single(t=>t.Name=="PlanetAuxData").Methods.Single(m=>m.Name=="SnapLineNonAlloc");
  var fv = sampler.Parameters.Single(p=>p.Name=="forceVertical");
  Check(!fv.IsOut && !fv.ParameterType.IsByReference, "native forceVertical is by value");
  Console.WriteLine("Game signature: " + sampler);
  Console.WriteLine("METADATA_PATCH_CHECK_PASSED");
 }
 static void Check(bool ok,string what){if(!ok)throw new Exception("Failed: "+what);}
}
