"""mutate.py <source_root> <output_dir> <edits.csv> <seed>
Copies a source tree and applies at most one semantic mutation per file (first applicable operator, in random order)."""
import csv, os, random, re, shutil, sys
src, out, log, seed = sys.argv[1:5]; random.seed(int(seed))
shutil.rmtree(out, ignore_errors=True); shutil.copytree(src, out)
OPS = [("relational_equality", r"(\bif \(.*?) == (?!null)", r"\1 != "), ("relational_less_than", r"(\bif \(.*?[\w\)]) < ", r"\1 <= "),
       ("logical_and", r"(\breturn .*?) && ", r"\1 || "), ("return_value", r"\breturn true;", "return false;"),
       ("string_literal", r'"([A-Za-z][^"\\]{2,})"', r'"\1_m"')]
rows = []
for d, ds, fs in os.walk(out):
    ds.sort()
    for f in sorted(fs):
        p = os.path.join(d, f); L = open(p, encoding="utf-8", newline="").read().split("\n"); ops = OPS[:]; random.shuffle(ops)
        for name, pat, rep in ops:
            c = [i for i, l in enumerate(L) if re.search(pat, l) and not l.strip().startswith("//")]
            if not c: continue
            i = random.choice(c); L[i] = re.sub(pat, rep, L[i], count=1); open(p, "w", encoding="utf-8", newline="").write("\n".join(L))
            rows.append([os.path.relpath(p, out).replace("/", "\\").lower(), name, i + 1]); break
with open(log, "w", newline="") as f:
    w = csv.writer(f); w.writerow(["file", "operator", "line"]); w.writerows(rows)
print(len(rows), "files mutated")
