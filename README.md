# PDB-guided source selection: generic scripts and synthetic example

This package shows the method on a small invented application (two assemblies, nine compiled source files plus one enum). It contains no code, names or data from the industrial system studied in the article.

## Contents

| Path | Content |
|---|---|
| `config.json` | Assemblies, their references and the source path prefix recorded in the PDBs |
| `scripts/pdb_reader.py` | Reads source checksums and the file-to-type map from Windows PDBs |
| `scripts/select_sources.py` | Keeps files whose checksum matches production; marks the others for decompilation |
| `scripts/reconstruct.py` | Replaces the marked files with decompiled code |
| `scripts/iltool/`, `scripts/compare_il.py` | Normalized IL dump (rules N1–N9) and comparison with production |
| `scripts/trial_compile.ps1`, `scripts/compare_trial.py` | Recompile-and-compare selector, compared with the checksum selector |
| `scripts/mutate.py` | Fault injection |
| `scripts/build.ps1`, `scripts/run_linux.sh` | Compilation (Windows) and the other steps (Linux) |
| `synthetic/source_old` | The available, outdated source tree |
| `synthetic/source_production` | The true production source, known here because the example is synthetic |
| `synthetic/source_rebuilt`, `synthetic/source_mutated` | Output of the reconstruction and of the fault injection |
| `synthetic/bin`, `synthetic/results` | Compiled assemblies and result tables |

## Expected results

| Build | Files with IL identical to production | Types | Methods |
|---|---|---|---|
| Reconstructed | 9 of 9 | 10 of 10 | 33 of 33 |
| Old tree, unchanged | 5 of 9 (3 different, 1 missing) | 6 of 10 | 27 of 33 |
| Reconstructed, with 5 mutations | 4 of 9 (the 5 mutated files are flagged) | 5 of 10 | 28 of 33 |

The checksum selects 4 of 9 files for decompilation. The two selectors disagree on one file, `TextTools.cs`: only a comment changed, so its checksum differs and its IL does not. `OrderPrinter.cs` has the same checksum in both trees, but its IL differs when the old tree is compiled, because an optional parameter was added in another file.

## Running it

Windows steps need the .NET Framework 4.x compiler (tested with csc 4.8.9232.0). Linux steps need Python 3, the .NET 8 SDK and `ilspycmd` 8.2; set `REFS` to a folder with the .NET Framework 4.x versions of `mscorlib.dll`, `System.dll` and `System.Core.dll`. The PDB stores absolute paths, so the production source must be compiled from the folder given by `path_prefix` in `config.json` (here `X:\src`, with the package root mapped to `X:`).

1. Windows, from `X:\`: `Copy-Item synthetic\source_production X:\src -Recurse`, then
   - `scripts\build.ps1 -Config X:\config.json -Source X:\src -Out X:\synthetic\bin\production`
   - `scripts\build.ps1 -Config X:\config.json -Source X:\synthetic\source_old -Out X:\synthetic\bin\old_tree`
   - `scripts\trial_compile.ps1 -Config X:\config.json -Source X:\synthetic\source_old -Production X:\synthetic\bin\production -Out X:\synthetic\bin\trial`
2. Linux: `sh scripts/run_linux.sh reconstruct`
3. Windows: `scripts\build.ps1` with `-Source X:\synthetic\source_rebuilt -Out X:\synthetic\bin\rebuilt`, then with `source_mutated` and `bin\mutated`
4. Linux: `sh scripts/run_linux.sh verify`

The compiled assemblies are included, so step 4 can be run alone.

## Limits

The generic `reconstruct.py` does not handle partial types, types without a source file in the PDB, project files or resources. The example shows how the method works; it is not evidence for the results in the article.
