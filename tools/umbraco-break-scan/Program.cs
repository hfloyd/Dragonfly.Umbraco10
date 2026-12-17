using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

var helperPath = args[0];
var targetDir = args[1];

var types = new Dictionary<string, (string? baseType, HashSet<string> members)>();
foreach (var f in Directory.GetFiles(targetDir, "*.dll"))
{
    using var pe = new PEReader(File.OpenRead(f));
    var md = pe.GetMetadataReader();
    var prov = new Prov(md);
    foreach (var th in md.TypeDefinitions)
    {
        var td = md.GetTypeDefinition(th);
        var name = DefName(md, th);
        string? bt = null;
        if (!td.BaseType.IsNil) bt = prov.TypeName(td.BaseType);
        var set = new HashSet<string>();
        foreach (var mh in td.GetMethods())
        {
            var m = md.GetMethodDefinition(mh);
            set.Add(md.GetString(m.Name) + MSig(m.DecodeSignature(prov, null)));
        }
        foreach (var fh in td.GetFields())
        {
            var fd = md.GetFieldDefinition(fh);
            set.Add(md.GetString(fd.Name) + ":" + fd.DecodeSignature(prov, null));
        }
        // A type can be defined in several assemblies (e.g. Umbraco.Extensions.PublishedElementExtensions
        // in Umbraco.Core, Umbraco.Infrastructure and Umbraco.Web.Common), so merge their members.
        if (types.TryGetValue(name, out var existing)) { existing.members.UnionWith(set); types[name] = (existing.baseType ?? bt, existing.members); }
        else types[name] = (bt, set);
    }
}

using var hpe = new PEReader(File.OpenRead(helperPath));
var h = hpe.GetMetadataReader();
var hp = new Prov(h);
bool IsUmb(string asm) => asm.StartsWith("Umbraco");

var missingRefs = new Dictionary<EntityHandle, string>();
foreach (var trh in h.TypeReferences)
{
    var tr = h.GetTypeReference(trh);
    if (Scope(h, tr) is string a && IsUmb(a))
    {
        var n = hp.TypeName(trh);
        if (!types.ContainsKey(n)) missingRefs[trh] = "TYPE " + n + "  [" + a + "]";
    }
}
foreach (var mrh in h.MemberReferences)
{
    var mr = h.GetMemberReference(mrh);
    string? parentName = null; string? asm = null;
    if (mr.Parent.Kind == HandleKind.TypeReference)
    {
        parentName = hp.TypeName(mr.Parent); asm = Scope(h, h.GetTypeReference((TypeReferenceHandle)mr.Parent));
    }
    else if (mr.Parent.Kind == HandleKind.TypeSpecification)
    {
        var ts = h.GetTypeSpecification((TypeSpecificationHandle)mr.Parent);
        var br = h.GetBlobReader(ts.Signature);
        if (br.ReadSignatureTypeCode() == SignatureTypeCode.GenericTypeInstance)
        {
            br.ReadSignatureTypeCode();
            var gt = br.ReadTypeHandle();
            if (gt.Kind == HandleKind.TypeReference)
            { parentName = hp.TypeName(gt); asm = Scope(h, h.GetTypeReference((TypeReferenceHandle)gt)); }
        }
    }
    if (parentName == null || asm == null || !IsUmb(asm)) continue;
    var name = h.GetString(mr.Name);
    string key = mr.GetKind() == MemberReferenceKind.Method
        ? name + MSig(mr.DecodeMethodSignature(hp, null))
        : name + ":" + mr.DecodeFieldSignature(hp, null);
    bool found = false; var t = parentName;
    while (t != null && types.TryGetValue(t, out var info))
    {
        if (info.members.Contains(key)) { found = true; break; }
        t = info.baseType;
    }
    if (!found) missingRefs[mrh] = "MEMBER " + parentName + "::" + key + (types.ContainsKey(parentName) ? "" : "  (type missing)");
}

Console.WriteLine("=== Missing in target ===");
foreach (var v in missingRefs.Values.Distinct().OrderBy(x => x)) Console.WriteLine(v);

Console.WriteLine("\n=== Helper methods that touch a missing member/type ===");
foreach (var th in h.TypeDefinitions)
{
    var td = h.GetTypeDefinition(th);
    foreach (var mh in td.GetMethods())
    {
        var m = h.GetMethodDefinition(mh);
        var hits = new HashSet<string>();
        try
        {
            var s = MSig(m.DecodeSignature(hp, null));
            foreach (var kv in missingRefs.Where(k => k.Key.Kind == HandleKind.TypeReference))
                if (s.Contains(hp.TypeName(kv.Key))) hits.Add(kv.Value);
        } catch { }
        if (m.RelativeVirtualAddress != 0)
        {
            var body = hpe.GetMethodBody(m.RelativeVirtualAddress);
            var il = body.GetILReader();
            while (il.RemainingBytes > 0)
            {
                var op = ReadOp(ref il);
                var operand = OperandSize(op);
                if (operand == -1) { int n = il.ReadInt32(); il.Offset += 4 * n; continue; }
                if (operand == 4 && IsTokenOp(op))
                {
                    var tok = il.ReadInt32();
                    var eh = MetadataTokens.EntityHandle(tok);
                    if (missingRefs.TryGetValue(eh, out var desc)) hits.Add(desc);
                    if (eh.Kind == HandleKind.MethodSpecification)
                    {
                        var ms = h.GetMethodSpecification((MethodSpecificationHandle)eh);
                        if (missingRefs.TryGetValue(ms.Method, out var d2)) hits.Add(d2);
                    }
                }
                else il.Offset += operand;
            }
        }
        if (hits.Count > 0)
        {
            Console.WriteLine(DefName(h, th) + "." + h.GetString(m.Name) + MSig(m.DecodeSignature(hp, null)));
            foreach (var x in hits) Console.WriteLine("    -> " + x);
        }
    }
}

static string? Scope(MetadataReader md, TypeReference tr)
{
    var rs = tr.ResolutionScope;
    while (rs.Kind == HandleKind.TypeReference) rs = md.GetTypeReference((TypeReferenceHandle)rs).ResolutionScope;
    if (rs.Kind == HandleKind.AssemblyReference) return md.GetString(md.GetAssemblyReference((AssemblyReferenceHandle)rs).Name);
    return null;
}
static string DefName(MetadataReader md, TypeDefinitionHandle th)
{
    var td = md.GetTypeDefinition(th);
    var n = md.GetString(td.Name);
    var dt = td.GetDeclaringType();
    if (!dt.IsNil) return DefName(md, dt) + "/" + n;
    var ns = md.GetString(td.Namespace);
    return ns.Length > 0 ? ns + "." + n : n;
}
static string MSig(MethodSignature<string> s) => (s.GenericParameterCount > 0 ? "``" + s.GenericParameterCount : "") + "(" + string.Join(",", s.ParameterTypes) + "):" + s.ReturnType;

static ILOpCode ReadOp(ref BlobReader r)
{
    byte b = r.ReadByte();
    if (b == 0xFE) return (ILOpCode)(0xFE00 | r.ReadByte());
    return (ILOpCode)b;
}
static bool IsTokenOp(ILOpCode op) => op is ILOpCode.Call or ILOpCode.Callvirt or ILOpCode.Newobj or ILOpCode.Ldfld or ILOpCode.Ldsfld or ILOpCode.Stfld or ILOpCode.Stsfld or ILOpCode.Ldflda or ILOpCode.Ldsflda or ILOpCode.Ldftn or ILOpCode.Ldvirtftn or ILOpCode.Ldtoken or ILOpCode.Castclass or ILOpCode.Isinst or ILOpCode.Box or ILOpCode.Unbox or ILOpCode.Unbox_any or ILOpCode.Newarr or ILOpCode.Ldelema or ILOpCode.Ldelem or ILOpCode.Stelem or ILOpCode.Initobj or ILOpCode.Constrained or ILOpCode.Sizeof or ILOpCode.Ldobj or ILOpCode.Stobj or ILOpCode.Cpobj or ILOpCode.Mkrefany or ILOpCode.Refanyval or ILOpCode.Jmp;
static int OperandSize(ILOpCode op)
{
    switch (op)
    {
        case ILOpCode.Switch: return -1;
        case ILOpCode.Ldarg_s: case ILOpCode.Ldarga_s: case ILOpCode.Starg_s: case ILOpCode.Ldloc_s: case ILOpCode.Ldloca_s: case ILOpCode.Stloc_s:
        case ILOpCode.Ldc_i4_s: case ILOpCode.Br_s: case ILOpCode.Brfalse_s: case ILOpCode.Brtrue_s: case ILOpCode.Beq_s: case ILOpCode.Bge_s:
        case ILOpCode.Bgt_s: case ILOpCode.Ble_s: case ILOpCode.Blt_s: case ILOpCode.Bne_un_s: case ILOpCode.Bge_un_s: case ILOpCode.Bgt_un_s:
        case ILOpCode.Ble_un_s: case ILOpCode.Blt_un_s: case ILOpCode.Leave_s: case ILOpCode.Unaligned: return 1;
        case ILOpCode.Ldarg: case ILOpCode.Ldarga: case ILOpCode.Starg: case ILOpCode.Ldloc: case ILOpCode.Ldloca: case ILOpCode.Stloc: return 2;
        case ILOpCode.Ldc_i8: case ILOpCode.Ldc_r8: return 8;
        case ILOpCode.Ldc_i4: case ILOpCode.Ldc_r4: case ILOpCode.Br: case ILOpCode.Brfalse: case ILOpCode.Brtrue: case ILOpCode.Beq: case ILOpCode.Bge:
        case ILOpCode.Bgt: case ILOpCode.Ble: case ILOpCode.Blt: case ILOpCode.Bne_un: case ILOpCode.Bge_un: case ILOpCode.Bgt_un: case ILOpCode.Ble_un:
        case ILOpCode.Blt_un: case ILOpCode.Leave: case ILOpCode.Ldstr: case ILOpCode.Calli: return 4;
    }
    return IsTokenOp(op) ? 4 : 0;
}

class Prov : ISignatureTypeProvider<string, object?>
{
    readonly MetadataReader md;
    public Prov(MetadataReader m) { md = m; }
    public string TypeName(EntityHandle h) => h.Kind switch
    {
        HandleKind.TypeReference => RefName((TypeReferenceHandle)h),
        HandleKind.TypeDefinition => GetTypeFromDefinition(md, (TypeDefinitionHandle)h, 0),
        HandleKind.TypeSpecification => GetTypeFromSpecification(md, null, (TypeSpecificationHandle)h, 0),
        _ => "?"
    };
    string RefName(TypeReferenceHandle h)
    {
        var tr = md.GetTypeReference(h);
        var n = md.GetString(tr.Name);
        if (tr.ResolutionScope.Kind == HandleKind.TypeReference) return RefName((TypeReferenceHandle)tr.ResolutionScope) + "/" + n;
        var ns = md.GetString(tr.Namespace);
        return ns.Length > 0 ? ns + "." + n : n;
    }
    public string GetArrayType(string e, ArrayShape s) => e + "[" + new string(',', s.Rank - 1) + "]";
    public string GetByReferenceType(string e) => e + "&";
    public string GetFunctionPointerType(MethodSignature<string> s) => "fnptr";
    public string GetGenericInstantiation(string g, ImmutableArray<string> a) => g + "<" + string.Join(",", a) + ">";
    public string GetGenericMethodParameter(object? c, int i) => "!!" + i;
    public string GetGenericTypeParameter(object? c, int i) => "!" + i;
    public string GetModifiedType(string m, string u, bool r) => u;
    public string GetPinnedType(string e) => e;
    public string GetPointerType(string e) => e + "*";
    public string GetPrimitiveType(PrimitiveTypeCode t) => t.ToString();
    public string GetSZArrayType(string e) => e + "[]";
    public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte k)
    {
        var td = r.GetTypeDefinition(h); var n = r.GetString(td.Name); var dt = td.GetDeclaringType();
        if (!dt.IsNil) return GetTypeFromDefinition(r, dt, k) + "/" + n;
        var ns = r.GetString(td.Namespace); return ns.Length > 0 ? ns + "." + n : n;
    }
    public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte k) => RefName(h);
    public string GetTypeFromSpecification(MetadataReader r, object? c, TypeSpecificationHandle h, byte k)
        => r.GetTypeSpecification(h).DecodeSignature(this, c);
}
