"""compare_trial.py <config.json> <il_production_dir> <trial_dir> <production_dir> <selection.csv> <output.csv>
Compares two selectors, file by file: PDB checksum, and trial compilation (keep the file if its IL is identical to production)."""
import csv, json, os, sys
import collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pdb_reader import file_types
cfg = json.load(open(sys.argv[1])); P, T, prod, sel, out = sys.argv[2:7]
def load(f):
    d = collections.defaultdict(list)
    for l in open(f, encoding="utf-8"): t, r = l.rstrip("\n").split("\t", 1); d[t].append(r)
    return {t: sorted(v) for t, v in d.items()}
trial = {r["file"].lower(): r for r in csv.DictReader(open(os.path.join(T, "trial.csv"), encoding="utf-8-sig"))}
rows = []
for r in csv.DictReader(open(sel)):
    p = load(f"{P}/{r['assembly']}.tsv"); x = trial.get(r["file"])
    top = [t for t in p if any(m == t or m.startswith(t + ".") for m in file_types(os.path.join(prod, r["assembly"] + ".pdb"))[cfg["path_prefix"].lower() + r["file"]])]
    if x is None: v = "no_candidate"
    elif x["exit_code"] != "0": v = "does_not_compile"
    else:
        q = load(os.path.join(T, "il", x["no"] + ".tsv")); v = "il_identical" if all(p[t] == q.get(t) for t in top) else "il_different"
    d = "keep" if v == "il_identical" else "decompile"
    rows.append([r["assembly"], r["file"], r["checksum_result"], v, r["decision"], d, int(d != r["decision"])])
with open(out, "w", newline="") as f:
    w = csv.writer(f); w.writerow(["assembly", "file", "checksum_result", "trial_result", "decision_checksum", "decision_trial", "discordant"]); w.writerows(rows)
print(len(rows), "files,", sum(r[-1] for r in rows), "discordant")
