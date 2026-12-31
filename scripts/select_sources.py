"""select_sources.py <config.json> <production_dir> <source_root> <selection.csv>
Compares the checksum of every source file recorded in the production PDBs with the file in the available source tree.
decision: keep (checksum match) or decompile (checksum differs, or the file is not in the tree)."""
import csv, hashlib, json, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pdb_reader import checksums
cfg, prod, src, out = json.load(open(sys.argv[1])), *sys.argv[2:5]
t0 = time.perf_counter(); pfx = cfg["path_prefix"].lower(); idx = {}
for d, _, fs in os.walk(src):
    for f in fs: idx[os.path.relpath(os.path.join(d, f), src).replace("/", "\\").lower()] = os.path.join(d, f)
rows = []
for a in cfg["assemblies"]:
    for path, (alg, h) in sorted(checksums(os.path.join(prod, a["name"] + ".pdb")).items()):
        rel = path[len(pfx):] if path.startswith(pfx) else path
        if rel not in idx: r = "not_in_source_tree"
        else: r = "match" if hashlib.new(alg.lower(), open(idx[rel], "rb").read()).hexdigest() == h else "differs"
        rows.append([a["name"], rel, alg, r, "keep" if r == "match" else "decompile"])
with open(out, "w", newline="") as f:
    w = csv.writer(f); w.writerow(["assembly", "file", "algorithm", "checksum_result", "decision"]); w.writerows(rows)
print(f"{len(rows)} files, {sum(r[4] == 'decompile' for r in rows)} to decompile, {time.perf_counter() - t0:.3f} s")
