# trial_compile.ps1 -Config config.json -Source <source_root> -Production <production_dir> -Out <output_dir>
# Recompile-and-compare selector: compiles each source file on its own against the production assemblies, including its own assembly.
param([string]$Config, [string]$Source, [string]$Production, [string]$Out, [string]$Csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe')
New-Item -ItemType Directory -Force $Out | Out-Null; $n = 0; $rows = @('no,assembly,file,exit_code,seconds')
$asm = (Get-Content $Config -Raw | ConvertFrom-Json).assemblies; $refs = @($asm | % { "/reference:$Production\$($_.name).dll" })
foreach ($a in $asm) { foreach ($f in Get-ChildItem "$Source\$($a.name)" -Recurse -Filter *.cs | Sort-Object FullName) {
  $n++; $d = "$Out\$n"; New-Item -ItemType Directory -Force $d | Out-Null; $w = [Diagnostics.Stopwatch]::StartNew()
  & $Csc /nologo /noconfig /nowarn:436 /target:library /debug:full /optimize- /define:DEBUG /reference:System.dll /reference:System.Core.dll $refs "/out:$d\$($a.name).dll" $f.FullName | Out-Null
  $rows += "$n,$($a.name),$($f.FullName.Substring($Source.Length + 1)),$LASTEXITCODE,$($w.Elapsed.TotalSeconds.ToString('F3', [cultureinfo]::InvariantCulture))" } }
Set-Content "$Out\trial.csv" $rows -Encoding ASCII; "$n files"
