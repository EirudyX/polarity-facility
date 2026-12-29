# Run after -flipReview and -trainReview with -southHud -southFilm.
# Only the rendered proof frames are used. No external media or live save.
[CmdletBinding()]
param(
    [ValidateSet('flip','train','both','journey')][string]$Review='both',
    [switch]$Replace
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$logs = Join-Path $root 'Logs'
$frames = [Collections.Generic.List[string]]::new()

function Add-Still([string]$Name,[int]$Hold) {
    $leaf = "$prefix-$Name.png"
    if (!(Test-Path -LiteralPath (Join-Path $logs $leaf) -PathType Leaf)) {
        throw "Missing $leaf. Capture the 1280x720 proof with -southHud -southFilm first."
    }
    for ($index=0; $index -lt $Hold; $index++) { $frames.Add("file '$leaf'") }
}

function Add-Sequence([string]$Name,[int]$Count) {
    for ($index=0; $index -lt $Count; $index++) {
        Add-Still ('{0}-{1:D3}' -f $Name,$index) 1
    }
}

function Export-Review([string]$Name,[int]$Rate=24) {
    $out = Join-Path $root "Build/$Name-replay.mp4"
    if (!$Replace -and (Test-Path -LiteralPath $out)) { throw "Already exists. Use -Replace to update $out" }
    $list = Join-Path $logs "$Name-frames.txt"
    $frames | Set-Content -LiteralPath $list -Encoding ascii
    & ffmpeg -v error -y -r $Rate -f concat -safe 1 -i $list -an -pix_fmt yuv420p -c:v libx264 -threads 5 -preset fast -crf 16 -movflags +faststart $out
    if ($LASTEXITCODE) { throw "Encoding failed for $out" }
    $count = & ffprobe -v error -select_streams v:0 -count_frames -show_entries stream=nb_read_frames -of csv=p=0 $out
    if ($LASTEXITCODE -or [int]$count -ne $frames.Count) { throw "Invalid frame count in $out" }
    Write-Output ("{0}  {1} frames at {2} fps" -f $out,$count,$Rate)
    $frames.Clear()
}

if ($Review -eq 'journey') {
    $prefix = 'journey-a'
    $ticks = [int](Get-Content -LiteralPath (Join-Path $logs "$prefix-frames.txt") -Raw)
    if ($ticks -lt 1) { throw "No complete journey capture" }
    for ($i=0; $i -lt $ticks; $i++) { Add-Still ($i.ToString("D4")) 1 }
    Export-Review 'QA01' 25
    return
}
if ($Review -ne 'train') {
    $prefix = 'flip-1280x720'
    Add-Still 'need-north' 36
    Add-Still 'unlocked' 36
    Add-Sequence 'frame' 96
    Add-Still 'released' 48
    Add-Still 'resumed' 48
    Export-Review 'FLIP01'
}
if ($Review -ne 'flip') {
    $prefix = 'train-1280x720'
    Add-Sequence 'hub' 144
    Add-Still 'hub-stop' 36
    $railFrames = [int](Get-Content -LiteralPath (Join-Path $logs "$prefix-tow-frames.txt") -Raw)
    if ($railFrames -lt 1) { throw "No complete rail capture" }
    Add-Sequence 'tow' $railFrames
    Add-Sequence 'south' 144
    Add-Still 'south-stop' 36
    foreach ($step in 'wrong','first','windows','row','aligned') { Add-Still $step 36 }
    Add-Sequence 'punch' 34
    Add-Still 'solo' 36
    Add-Sequence 'door' 30
    Add-Sequence 'end' 108
    Add-Still 'end-108' 36
    Add-Still 'explore' 36
    Export-Review 'TRAIN01'
}
