<#
Takes the pictures of the website again, with an invented house.
pwsh docs\website\screenshots.ps1 -Exe <folder>\AnWa-E-Planer.exe
#>
param([Parameter(Mandatory)][string]$Exe, [string]$Work = "$PSScriptRoot\..\..\dist\website\work")
. "$PSScriptRoot\..\videos\program.ps1"

try {
    Start-Program 'Light'
    Open-House
    Select-Entry 'Küche'
    Save-Still 'main'
    Invoke-Button 'Verteiler und Stromkreise'
    Set-Size 'Verteiler und Stromkreise'
    Save-Still 'board' 'Verteiler und Stromkreise'
    Invoke-Button 'Schaltpläne'
    # This window keeps its own size of 1460 x 900: up to version 0.11.0, at 1440 x 900 its scroll bar comes and goes without end with this diagram.
    [void](Find-Window 'Übersichtsschaltpläne')
    Select-Entry 'F1 Licht Erdgeschoss'
    Save-Still 'diagram' 'Übersichtsschaltpläne'
    Select-Entry 'F2 Flur'
    Switch-Editor
    Save-Still 'wiring' 'Übersichtsschaltpläne'
    Close-Dialog 'Übersichtsschaltpläne'
    Close-Dialog 'Verteiler und Stromkreise'
    Invoke-Button 'Bestellliste'
    Set-Size 'Bestellliste – Musterhaus'
    Save-Still 'order' 'Bestellliste – Musterhaus'
    Close-Dialog 'Bestellliste – Musterhaus'
    Invoke-Button 'Gerätedatenbank'
    Set-Size 'Gerätedatenbank'
    Save-Still 'catalog' 'Gerätedatenbank'
    Close-Dialog 'Gerätedatenbank'
}
finally { Stop-Program }
try {
    Start-Program 'Dark'
    Open-House
    Select-Entry 'Wohnzimmer'
    Save-Still 'dark'
}
finally { Stop-Program }
foreach ($name in 'main', 'board', 'wiring', 'diagram', 'order', 'catalog', 'dark') { Copy-Item "$Work\clips\$name\0000.png" "$PSScriptRoot\screenshots\$name.png" }
