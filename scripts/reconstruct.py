"""reconstruct.py <config.json> <production_dir> <source_root> <decompiled_dir> <selection.csv> <output_dir>
Copies the available source tree and replaces every file marked "decompile" with the decompiled types that the production PDB assigns to it.
decompiled_dir/<assembly>/<namespace>/<Type>.cs is the output of: ilspycmd -p -lv CSharp5 -usepdb
Limits of this generic version: partial types and types without a source file in the PDB are not handled."""
import csv, json, os, re, shutil, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pdb_reader import file_types
cfg = json.load(open(sys.argv[1])); prod, src, dec, sel, out = sys.argv[2:7]
shutil.rmtree(out, ignore_errors=True); shutil.copytree(src, out)
have = {os.path.relpath(os.path.join(d, f), out).replace("/", "\\").lower(): os.path.join(d, f) for d, _, fs in os.walk(out) for f in fs}
ft = {a["name"]: file_types(os.path.join(prod, a["name"] + ".pdb")) for a in cfg["assemblies"]}
for r in csv.DictReader(open(sel)):
    if r["decision"] == "keep": continue
    files = {}
    for t in ft[r["assembly"]][cfg["path_prefix"].lower() + r["file"]]:
        parts = re.sub(r"`\d+", "", t).split(".")
        for n in range(len(parts), 0, -1):
            p = os.path.join(dec, r["assembly"], ".".join(parts[:n - 1]), parts[n - 1] + ".cs")
            if os.path.exists(p): files[p] = 1; break
        else: sys.exit(f"no decompiled type for {t}")
    us, body = set(), []
    for p in sorted(files):
        for l in open(p, encoding="utf-8-sig").read().splitlines():
            if re.match(r"using [\w.]+;$", l): us.add(l)
            else: body.append(l)
    dst = have.get(r["file"]) or os.path.join(out, r["assembly"], os.path.basename(sorted(files)[0]))
    open(dst, "w", encoding="utf-8", newline="\r\n").write("\n".join(sorted(us) + body) + "\n")
    print(r["checksum_result"], r["file"], len(files), "type(s)")
