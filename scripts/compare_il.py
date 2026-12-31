"""compare_il.py <config.json> <il_production_dir> <il_other_dir> <production_dir> <per_file.csv>
Compares normalized IL per top-level type and per method, and reports the result for each source file listed in the production PDBs."""
import collections, csv, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pdb_reader import file_types
cfg = json.load(open(sys.argv[1])); P, Q, prod, out = sys.argv[2:6]
def load(f):
    d = collections.defaultdict(lambda: collections.defaultdict(list))
    if os.path.exists(f):
        for l in open(f, encoding="utf-8"):
            t, k, b = l.rstrip("\n").split("\t", 2); d[t][k].append(b)
    return {t: {k: sorted(v) for k, v in x.items()} for t, x in d.items()}
rows = []; tot = collections.Counter()
for a in cfg["assemblies"]:
    n = a["name"]; p, q = load(f"{P}/{n}.tsv"), load(f"{Q}/{n}.tsv")
    for t in p:
        tot["types"] += 1; tot["types_identical"] += p[t] == q.get(t)
        for k in p[t]:
            if k == "GEN" or k.endswith(("::<fields>", "::<attributes>")): continue
            tot["methods"] += 1; tot["methods_identical"] += p[t][k] == q.get(t, {}).get(k)
    for f, mods in sorted(file_types(os.path.join(prod, n + ".pdb")).items()):
        top = set()
        for m in mods:
            s = m.split(".")
            for i in range(len(s), 0, -1):
                if ".".join(s[:i]) in p: top.add(".".join(s[:i])); break
        r = "type_missing" if any(t not in q for t in top) else "identical" if all(p[t] == q[t] for t in top) else "different"
        rows.append([n, f[len(cfg["path_prefix"]):], len(top), r])
with open(out, "w", newline="") as f:
    w = csv.writer(f); w.writerow(["assembly", "file", "types", "il_vs_production"]); w.writerows(rows)
print(dict(tot)); print(dict(collections.Counter(r[3] for r in rows)))
