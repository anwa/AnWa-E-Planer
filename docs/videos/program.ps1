<#
Starts AnWa-E-Planer with an invented house for the pictures of the website and the films. Dot-source it; the caller sets $Exe and $Work.
The program gets a data folder of its own through ANWA_E_PLANER_DATA and never sees the projects of the user. A dead proxy keeps the
product pictures of the supplier out of the pictures.
#>
. "$PSScriptRoot\..\..\..\video-kit\capture.ps1"
# The start dialog shows the path, so the folder must not lie in the profile of the user.
$script:data = "$env:PUBLIC\AnWa-E-Planer-Beispiel"

function Start-Program([string]$theme) {
    [void](New-Item -ItemType Directory -Force "$data\Projects", "$data\Catalog")
    Copy-Item "$PSScriptRoot\house.json" "$data\Projects\Musterhaus.json"
    Set-Content "$data\Catalog\inventory.json" '{ "02.2CKA002011A6232": 6, "02.2CKA001725A1558": 2 }'
    Set-Content "$data\settings.json" "{ `"Theme`": `"$theme`" }"
    $variables = @{ ANWA_E_PLANER_DATA = $data; HTTP_PROXY = 'http://127.0.0.1:9'; HTTPS_PROXY = 'http://127.0.0.1:9' }
    $old = @{}
    foreach ($name in $variables.Keys) { $old[$name] = [Environment]::GetEnvironmentVariable($name); [Environment]::SetEnvironmentVariable($name, $variables[$name]) }
    try { Start-Recording -Exe $Exe -Work $Work } finally { foreach ($name in $old.Keys) { [Environment]::SetEnvironmentVariable($name, $old[$name]) } }
}

function Open-House {
    Invoke-Button 'Öffnen'
    Set-RecordingWindow 'AnWa-E-Planer – Musterhaus'
    Start-Sleep 1
}

function Stop-Program {
    Stop-Recording
    Remove-Item $data -Recurse -Force -ErrorAction SilentlyContinue
}

# Presses a button whose text is a TextBlock inside it.
function Invoke-TextButton([string]$text) {
    $e = Find-Element $text 'TextBlock'
    while ($e -and $e.Current.ClassName -ne 'Button') { $e = [Windows.Automation.TreeWalker]::RawViewWalker.GetParent($e) }
    if (!$e) { throw "No button: $text" }
    $null = Start-ThreadJob { param($b) $b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() } -ArgumentList $e
    Start-Sleep -Milliseconds 700
}

function Set-Size([string]$title, [int]$width = 1440, [int]$height = 900) {
    (Get-Pattern (Find-Window $title) Transform).Resize($width, $height)
    Start-Sleep -Milliseconds 500
}

function Close-Dialog([string]$title) {
    (Get-Pattern (Find-Window $title) Window).Close()
    Start-Sleep -Milliseconds 500
}

function Switch-Editor { (Get-Pattern (Find-Element 'Verdrahtung bearbeiten' 'Button') Toggle).Toggle(); Start-Sleep -Milliseconds 700 }
