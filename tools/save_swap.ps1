# Test-save swap (2026-12-23, Regabond's OK): play on copies so your own saves are never overwritten.
#
#   save_swap.ps1 store <name>   copy the current save files into E:\Dev\FFT\test-saves\<name> (a test state)
#   save_swap.ps1 use <name>     put your own files aside, then put test state <name> in place
#   save_swap.ps1 restore        put your own files back (the test files are dropped unless you 'store' them first)
#   save_swap.ps1 status         show which state is in place and the stored test states
#
# Only enhanced.png and autoenhanced.png (all save slots, incl. the autosave) are swapped; system.png (settings)
# stays. Refuses to run while the game or Reloaded-II is open. Steam Cloud: if Steam asks which files to keep after
# a swap or a restore, choose the files on THIS PC ("Local"), never the cloud copy.
param([Parameter(Mandatory)][ValidateSet('store','use','restore','status')][string]$Action, [string]$Name)
$ErrorActionPreference = 'Stop'
$Save = Join-Path $env:USERPROFILE 'OneDrive\Documents\My Games\FINAL FANTASY TACTICS - The Ivalice Chronicles\Steam\76561197972325582'
$Root = 'E:\Dev\FFT\test-saves'
$Mine = Join-Path $Root '_yours'          # your own files while a test state is in place
$Marker = Join-Path $Root '_in-place.txt' # name of the test state in place
$Files = 'enhanced.png', 'autoenhanced.png'

function Test-Closed {
    if (Get-Process -Name 'FFT_enhanced', 'Reloaded-II' -ErrorAction SilentlyContinue) { throw 'Close the game and Reloaded-II first.' }
}
function Copy-Set($from, $to) {
    New-Item -ItemType Directory -Force $to | Out-Null
    foreach ($f in $Files) {
        $s = Join-Path $from $f
        if (Test-Path $s) {
            Copy-Item $s (Join-Path $to $f) -Force
            if ((Get-FileHash $s).Hash -ne (Get-FileHash (Join-Path $to $f)).Hash) { throw "copy of $f doesn't match" }
        }
    }
}
New-Item -ItemType Directory -Force $Root | Out-Null
switch ($Action) {
    'status' {
        if (Test-Path $Marker) { "In place: test state '$(Get-Content $Marker)' (your files are in $Mine)" } else { 'In place: your own saves' }
        'Stored test states: ' + ((Get-ChildItem $Root -Directory | Where-Object Name -notlike '_*' | ForEach-Object Name) -join ', ')
    }
    'store' {
        if (-not $Name -or $Name -like '_*') { throw 'Give a name (not starting with _).' }
        Test-Closed; Copy-Set $Save (Join-Path $Root $Name); "Stored the current save files as '$Name'."
    }
    'use' {
        Test-Closed
        $src = Join-Path $Root $Name
        if (-not (Test-Path $src)) { throw "No test state '$Name'." }
        if (-not (Test-Path $Marker)) { Copy-Set $Save $Mine }   # keep your files only once, before the first swap
        Copy-Set $src $Save; Set-Content $Marker $Name
        "Test state '$Name' is in place. Run 'restore' when done. If Steam asks, keep the files on this PC."
    }
    'restore' {
        Test-Closed
        if (-not (Test-Path $Marker)) { 'Your own saves are already in place.'; break }
        Copy-Set $Mine $Save; Remove-Item $Marker
        "Your own saves are back. If Steam asks, keep the files on this PC."
    }
}
