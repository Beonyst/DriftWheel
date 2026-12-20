param([string]$Compiler = 'ISCC.exe')
$ErrorActionPreference = 'Stop'
Push-Location "$PSScriptRoot\.."
try {
    $runtime = '8.0.34'
    $payload = 'dist\setup\payload'
    dotnet publish Windows -c Release -r win-x64 --self-contained true "-p:RuntimeFrameworkVersion=$runtime" -p:DebugType=None -o $payload
    if ($LASTEXITCODE) { throw 'Publish failed' }
    $packages = (Get-Content Windows\obj\project.assets.json -Raw | ConvertFrom-Json).project.restore.packagesPath
    $core = "$packages\microsoft.netcore.app.runtime.win-x64\$runtime"
    Copy-Item "$core\LICENSE.TXT" "$payload\NET-LICENSE.txt"
    Copy-Item "$core\THIRD-PARTY-NOTICES.TXT" $payload
    Copy-Item "$packages\microsoft.windowsdesktop.app.runtime.win-x64\$runtime\LICENSE" "$payload\Desktop-LICENSE.txt"
    & $Compiler /Q installer\DriftWheel.iss
    if ($LASTEXITCODE) { throw 'Inno Setup failed' }
} finally {
    Pop-Location
}
