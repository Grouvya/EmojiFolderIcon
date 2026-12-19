param(
    [Parameter(Mandatory = $true)][string]$PublishDirectory,
    [Parameter(Mandatory = $true)][string]$OutputFile,
    [Parameter(Mandatory = $true)][string]$Compiler,
    [string]$ProductId = 'EmojiFolderIcon',
    [string]$MenuName = 'Emoji Folder Icon'
)

$ErrorActionPreference = 'Stop'
$publish = (Resolve-Path -LiteralPath $PublishDirectory).Path
$compilerPath = (Resolve-Path -LiteralPath $Compiler).Path
$output = [IO.Path]::GetFullPath($OutputFile)
if (Test-Path -LiteralPath $output) { throw "Output already exists: $output" }
foreach ($name in @('EmojiFolderIcon.UI.exe', 'EmojiFolderIcon.UI.dll', 'EmojiFolderIcon.UI.runtimeconfig.json')) {
    if (-not (Test-Path -LiteralPath (Join-Path $publish $name))) {
        throw "Missing standard deployment file: $name. Publish with PublishSingleFile=false."
    }
}
function ConvertTo-NsisLiteral([string]$text) {
    return $text.Replace('$', '$$').Replace('"', '$\"')
}
$manifest = Join-Path ([IO.Path]::GetTempPath()) ("EmojiFolderIcon-uninstall-" + [guid]::NewGuid().ToString('N') + '.nsh')
try {
    $lines = @()
    foreach ($file in Get-ChildItem -LiteralPath $publish -File -Recurse) {
        $relative = $file.FullName.Substring($publish.Length + 1)
        $lines += 'Delete "$INSTDIR\' + (ConvertTo-NsisLiteral $relative) + '"'
    }
    foreach ($directory in Get-ChildItem -LiteralPath $publish -Directory -Recurse | Sort-Object { $_.FullName.Length } -Descending) {
        $relative = $directory.FullName.Substring($publish.Length + 1)
        $lines += 'RMDir "$INSTDIR\' + (ConvertTo-NsisLiteral $relative) + '"'
    }
    [IO.File]::WriteAllLines($manifest, $lines, [Text.UTF8Encoding]::new($true))
    & $compilerPath '/V2' "/DPUBLISH_DIR=$publish" "/DOUTPUT_FILE=$output" "/DPAYLOAD_UNINSTALL=$manifest" "/DPRODUCT_ID=$ProductId" "/DMENU_NAME=$MenuName" (Join-Path $PSScriptRoot 'Installer.nsi')
    if ($LASTEXITCODE -ne 0) { throw "NSIS compilation failed: $LASTEXITCODE" }
} finally {
    if (Test-Path -LiteralPath $manifest) { Remove-Item -LiteralPath $manifest }
}
