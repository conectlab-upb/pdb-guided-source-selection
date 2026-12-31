#!/bin/sh
# run_linux.sh <step> - the Linux steps of the demo; run from the package root. Needs Python 3, the .NET 8 SDK and ilspycmd 8.2 (REFS = folder with .NET Framework 4.x reference assemblies).
# Steps: reconstruct (after the first Windows step), verify (after the second Windows step).
set -e; B=synthetic/bin; R=synthetic/results; REFS=${REFS:-refs}; ILSPY=${ILSPY:-ilspycmd}; mkdir -p $R
case "$1" in
reconstruct)
  python3 scripts/select_sources.py config.json $B/production synthetic/source_old $R/selection.csv
  for a in Demo.Core Demo.Service; do rm -rf work/decompiled/$a; mkdir -p work/decompiled; $ILSPY -p -lv CSharp5 -usepdb --disable-updatecheck -o work/decompiled/$a -r $REFS -r $B/production $B/production/$a.dll; done
  python3 scripts/reconstruct.py config.json $B/production synthetic/source_old work/decompiled $R/selection.csv synthetic/source_rebuilt
  python3 scripts/mutate.py synthetic/source_rebuilt synthetic/source_mutated $R/mutations.csv 20261222 ;;
verify)
  [ -n "$ILTOOL" ] || { dotnet build -c Release -o work/iltool scripts/iltool/iltool.csproj >/dev/null; ILTOOL=work/iltool/iltool.dll; }
  for v in production old_tree rebuilt mutated; do mkdir -p work/il/$v; for a in Demo.Core Demo.Service; do dotnet $ILTOOL $B/$v/$a.dll $REFS work/il/$v/$a.tsv >/dev/null; done; done
  mkdir -p $B/trial/il; for d in $B/trial/[0-9]*; do dotnet $ILTOOL $d/*.dll $REFS $B/trial/il/$(basename $d).tsv >/dev/null; done
  for v in rebuilt old_tree mutated; do echo "== $v"; python3 scripts/compare_il.py config.json work/il/production work/il/$v $B/production $R/per_file_$v.csv; done
  echo "== trial compilation"; python3 scripts/compare_trial.py config.json work/il/production $B/trial $B/production $R/selection.csv $R/selectors.csv ;;
*) echo "step: reconstruct | verify"; exit 1 ;;
esac
