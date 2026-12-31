// iltool - normalized IL dump, one row per method (Mono.Cecil).
// Usage: iltool <assembly.dll> <reference_dir> <output.tsv>
// Output: top-level type, method key, normalized IL (instructions separated by " ; ").
// The environment variable IL_OFF=N1,N2,... disables rules (ablation).
//  N1 no metadata tokens or offsets: operands are full names, branches are relative instruction indexes counted without nop
//  N2 no nop
//  N3 short forms rewritten as long forms
//  N4 member order ignored (key = name + signature, sorted output)
//  N5 compiler-generated names without their numeric suffix; generated methods are compared as a multiset within the top-level type
//  N6 local variables: only types, in index order (IL holds no names, so this rule cannot be disabled)
//  N7 <PrivateImplementationDetails>{GUID} and $$method0x<token>-n without GUID and token
//  N8 attributes compared as a sorted set, with the lists of properties and events
//  N9 generic parameters written by position (!n, !!n)
using System; using System.IO; using System.Linq; using System.Text; using System.Text.RegularExpressions; using System.Collections.Generic;
using Mono.Cecil; using Mono.Cecil.Cil;
static class P {
  static readonly Regex Gen = new Regex(@"(<[^<>]*>[0-9a-z]?__[A-Za-z]*?)[0-9a-f]+(?![0-9A-Za-z_])", RegexOptions.Compiled);
  static readonly Regex Priv = new Regex(@"<PrivateImplementationDetails>\{[0-9A-Fa-f-]+\}", RegexOptions.Compiled);
  static readonly Regex Tok = new Regex(@"\$\$method0x[0-9a-fA-F]+-(\d+)", RegexOptions.Compiled);
  static readonly HashSet<string> OFF = new HashSet<string>((Environment.GetEnvironmentVariable("IL_OFF") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries));
  static bool On(string r) => !OFF.Contains(r);
  static string N(string s) { if (s == null) return ""; if (On("N5")) s = Gen.Replace(s, m => m.Groups[1].Value); if (On("N7")) s = Tok.Replace(Priv.Replace(s, "<PrivateImplementationDetails>"), "$$$$method-$1"); return s; }
  static string T(MemberReference m) => On("N1") ? "" : "#" + m.MetadataToken.ToUInt32().ToString("x");
  static bool IsGen(string s) => s.Contains("<") || s.Contains("$");
  static TypeDefinition Top(TypeDefinition t) { while (t.DeclaringType != null) t = t.DeclaringType; return t; }
  static string TN(TypeReference t) {
    if (t != null && !On("N9")) return t.FullName;
    switch (t) {
      case null: return "";
      case GenericParameter g: return (g.Type == GenericParameterType.Method ? "!!" : "!") + g.Position;
      case GenericInstanceType gi: return gi.ElementType.FullName + "<" + string.Join(",", gi.GenericArguments.Select(TN)) + ">";
      case ArrayType a: return TN(a.ElementType) + "[" + new string(',', a.Rank - 1) + "]";
      case ByReferenceType b: return TN(b.ElementType) + "&";
      case PointerType q: return TN(q.ElementType) + "*";
      case RequiredModifierType r: return TN(r.ElementType) + " modreq(" + r.ModifierType.FullName + ")";
      case OptionalModifierType o: return TN(o.ElementType) + " modopt(" + o.ModifierType.FullName + ")";
      default: return t.FullName;
    }
  }
  static string MN(MethodReference m) => !On("N9") ? m.FullName : TN(m.ReturnType) + " " + TN(m.DeclaringType) + "::" + m.Name + (m is GenericInstanceMethod g ? "<" + string.Join(",", g.GenericArguments.Select(TN)) + ">" : "") + "(" + string.Join(",", m.Parameters.Select(p => TN(p.ParameterType))) + ")";
  static string Op(Instruction i, MethodBody b) {
    var o = i.Operand;
    switch (o) {
      case null: return "";
      case Instruction t: return On("N1") ? "@" + (Idx(b, t) - Idx(b, i)).ToString() : "@" + t.Offset;
      case Instruction[] ts: return "[" + string.Join(",", ts.Select(t => On("N1") ? (Idx(b, t) - Idx(b, i)).ToString() : t.Offset.ToString())) + "]";
      case VariableDefinition v: return v.Index.ToString();
      case ParameterDefinition p: return p.Sequence.ToString();
      case MethodReference m: return N(MN(m)) + T(m);
      case FieldReference f: return N(On("N9") ? TN(f.FieldType) + " " + TN(f.DeclaringType) + "::" + f.Name : f.FullName) + T(f);
      case TypeReference tr: return N(TN(tr)) + T(tr);
      case string s: return "\"" + s.Replace("\t", "\\t").Replace("\r", "\\r").Replace("\n", "\\n") + "\"";
      case CallSite cs: return N(cs.FullName);
      default: return Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture);
    }
  }
  static string OpName(Instruction i) {
    var c = i.OpCode.Code; string n = i.OpCode.Name; if (!On("N3")) return n;
    if (n.EndsWith(".s") && i.OpCode.OperandType != OperandType.InlineNone) n = n.Substring(0, n.Length - 2);
    var m = Regex.Match(n, @"^(ldloc|stloc|ldarg|starg|ldc\.i4)\.(m1|M1|\d)$");
    if (m.Success) return m.Groups[1].Value + " " + (m.Groups[2].Value.ToLower() == "m1" ? "-1" : m.Groups[2].Value);
    return n;
  }
  static string Body(MethodDefinition md) {
    var sb = new StringBuilder();
    sb.Append("sig=").Append(N(md.FullName)).Append(" attrs=").Append(md.Attributes).Append(" impl=").Append(md.ImplAttributes);
    if (!md.HasBody) return sb.Append(" ; <no body>").ToString();
    var b = md.Body;
    sb.Append(" ; locals=[").Append(string.Join(",", b.Variables.Select(v => N(TN(v.VariableType))))).Append("] initlocals=").Append(b.InitLocals);
    foreach (var h in b.ExceptionHandlers)
      sb.Append(" ; eh ").Append(h.HandlerType).Append(" ").Append(h.CatchType == null ? "" : N(h.CatchType.FullName))
        .Append(" try=").Append(Idx(b, h.TryStart)).Append("-").Append(Idx(b, h.TryEnd)).Append(" h=").Append(Idx(b, h.HandlerStart)).Append("-").Append(Idx(b, h.HandlerEnd));
    foreach (var i in b.Instructions) {
      if (On("N2") && i.OpCode.Code == Mono.Cecil.Cil.Code.Nop) continue;
      sb.Append(" ; ").Append(OpName(i)); var o = Op(i, b); if (o != "") sb.Append(" ").Append(o);
    }
    return sb.ToString();
  }
  static int Idx(MethodBody b, Instruction t) => t == null ? -1 : b.Instructions.TakeWhile(x => x != t).Count(x => !On("N2") || x.OpCode.Code != Mono.Cecil.Cil.Code.Nop);
  static int Main(string[] a) {
    var rr = new DefaultAssemblyResolver(); rr.AddSearchDirectory(a[1]); rr.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(a[0])));
    var asm = AssemblyDefinition.ReadAssembly(a[0], new ReaderParameters { AssemblyResolver = rr, ReadSymbols = false });
    var rows = new List<string>();
    foreach (var t in asm.MainModule.GetTypes()) {
      var top = Top(t); if (top.Name == "<Module>") continue;
      bool genType = t != top && IsGen(t.Name);
      int pos = 0;
      foreach (var md in t.Methods) {
        pos++;
        bool gen = genType || IsGen(md.Name);
        string key = gen ? "GEN" : N(t.FullName) + "::" + md.Name + "(" + string.Join(",", md.Parameters.Select(p => N(p.ParameterType.FullName))) + ")" + N(md.ReturnType.FullName) + (md.HasGenericParameters ? "`" + md.GenericParameters.Count : "");
        rows.Add(N(top.FullName) + "\t" + key + "\t" + (On("N4") ? "" : "pos=" + pos + " ; ") + Body(md));
      }
      if (!genType) {
        var at = new List<string>();
        void Add(string who, Mono.Collections.Generic.Collection<CustomAttribute> ca) { foreach (var c in ca) at.Add(who + ":" + N(c.AttributeType.FullName) + "(" + string.Join(",", c.ConstructorArguments.Select(x => N(Convert.ToString(x.Value, System.Globalization.CultureInfo.InvariantCulture)))) + ")" + string.Join(",", c.Properties.Select(x => x.Name + "=" + N(Convert.ToString(x.Argument.Value, System.Globalization.CultureInfo.InvariantCulture))))); }
        Add("T", t.CustomAttributes);
        foreach (var m in t.Methods) if (!IsGen(m.Name)) Add("M " + m.Name, m.CustomAttributes);
        foreach (var f in t.Fields) Add("F " + N(f.Name), f.CustomAttributes);
        foreach (var pr in t.Properties) Add("P " + pr.Name, pr.CustomAttributes);
        foreach (var ev in t.Events) Add("E " + ev.Name, ev.CustomAttributes);
        if (On("N8")) at.Sort(StringComparer.Ordinal);
        rows.Add(N(top.FullName) + "\t" + N(t.FullName) + "::<attributes>\t" + string.Join(" ; ", at)
          + " | properties=" + string.Join(",", t.Properties.Select(x => x.Name + ":" + N(x.PropertyType.FullName)).OrderBy(x => x, StringComparer.Ordinal))
          + " | events=" + string.Join(",", t.Events.Select(x => x.Name).OrderBy(x => x, StringComparer.Ordinal)));
      }
      if (!genType) rows.Add(N(top.FullName) + "\t" + N(t.FullName) + "::<fields>\t" + string.Join(" ; ", (On("N4") ? t.Fields.Select(f => N(f.FieldType.FullName) + " " + N(f.Name) + " " + f.Attributes).OrderBy(x => x, StringComparer.Ordinal) : t.Fields.Select(f => N(f.FieldType.FullName) + " " + N(f.Name) + " " + f.Attributes)))
        + " | base=" + N(t.BaseType?.FullName) + " | if=" + string.Join(",", t.Interfaces.Select(x => N(x.InterfaceType.FullName)).OrderBy(x => x, StringComparer.Ordinal)) + " | attrs=" + t.Attributes);
    }
    rows.Sort(StringComparer.Ordinal);
    File.WriteAllLines(a[2], rows);
    Console.WriteLine($"{Path.GetFileName(a[0])}: {rows.Count} rows");
    return 0;
  }
}
