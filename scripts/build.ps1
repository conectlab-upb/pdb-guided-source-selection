# build.ps1 -Config config.json -Source <source_root> -Out <output_dir>
# Compiles the assemblies with the native .NET Framework C# compiler (Debug, full PDB).
param([string]$Config, [string]$Source, [string]$Out, [string]$Csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe')
New-Item -ItemType Directory -Force $Out | Out-Null; $bad = 0
foreach ($a in (Get-Content $Config -Raw | ConvertFrom-Json).assemblies) {
  $files = @(Get-ChildItem "$Source\$($a.name)" -Recurse -Filter *.cs | Sort-Object FullName | % { $_.FullName })
  $refs = @($a.references | ? { $_ } | % { "/reference:$Out\$_.dll" })
  & $Csc /nologo /noconfig /target:library /debug:full /optimize- /define:DEBUG /reference:System.dll /reference:System.Core.dll $refs "/out:$Out\$($a.name).dll" $files
  if ($LASTEXITCODE) { $bad = 1 }; "$($a.name): $($files.Count) files, exit code $LASTEXITCODE" }
exit $bad
