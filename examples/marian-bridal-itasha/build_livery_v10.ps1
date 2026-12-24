$ErrorActionPreference = 'Stop'
$proj = 'C:\Users\MoonByul\.gemini\antigravity\scratch\firefly-marian-livery'
$src = Get-Content -Path "$proj\render_livery_v10.cs" -Raw -Encoding UTF8
Add-Type -TypeDefinition $src -ReferencedAssemblies System.Drawing
[FireflyLiveryV10]::Main(@())
