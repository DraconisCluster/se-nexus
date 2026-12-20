# Removes the setup junctions without touching their targets.
# Run before checkout/clean so git clean never follows a junction into the Torch install.
param([string] $RepoRoot = (Get-Location).Path)

foreach ($rel in 'TorchBinaries', 'SeamlessClient\GameBinaries', 'SeamlessClient\packages') {
    $p = Join-Path $RepoRoot $rel
    $item = Get-Item -LiteralPath $p -Force -ErrorAction SilentlyContinue
    if ($item -and ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        cmd /c rmdir "$p"
        Write-Host "Removed junction $rel"
    }
}
exit 0
