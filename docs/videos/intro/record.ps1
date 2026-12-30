<#
Captures the views of the introduction with the invented house of docs\videos\house.json.
pwsh docs\videos\intro\record.ps1 -Exe <folder>\AnWa-E-Planer.exe
#>
param([Parameter(Mandatory)][string]$Exe, [string]$Work = "$PSScriptRoot\..\..\..\dist\videos\work\intro")
. "$PSScriptRoot\..\program.ps1"

try {
    Start-Program 'Dark'
    Save-Still 'start' 'Projekt öffnen'
    Save-Point 'oeffnen' 'Öffnen' 'Button' 0 'Projekt öffnen'
    Open-House
    Save-Point 'verteiler' 'Verteiler und Stromkreise' 'Button'
    Save-Point 'bestellliste' 'Bestellliste' 'Button'
    Select-Entry 'Küche'; Save-Still 'kueche'
    Select-Entry 'Wohnzimmer'; Save-Still 'wohnzimmer'
    Set-Scroll 100; Save-Still 'wohnzimmer-unten'

    Invoke-Button 'Mindestausstattung'; Save-Still 'mindest' 'Mindestausstattung (DIN 18015-2)'; Close-Dialog 'Mindestausstattung (DIN 18015-2)'
    Invoke-Button 'Verteiler und Stromkreise'; Set-Size 'Verteiler und Stromkreise'; Save-Still 'verteiler' 'Verteiler und Stromkreise'
    Invoke-TextButton 'Kabeltabelle…'; Save-Still 'kabel' 'Kabeltabelle'; Close-Dialog 'Kabeltabelle'
    # The window of the diagrams keeps its own size, see docs\website\screenshots.ps1.
    Invoke-Button 'Schaltpläne'
    Select-Entry 'F1 Licht Erdgeschoss'; Save-Still 'plan' 'Übersichtsschaltpläne'
    Select-Entry 'F2 Flur'; Switch-Editor; Save-Still 'verdrahtung' 'Übersichtsschaltpläne'
    Close-Dialog 'Übersichtsschaltpläne'
    Close-Dialog 'Verteiler und Stromkreise'
    Invoke-Button 'Bestellliste'; Set-Size 'Bestellliste – Musterhaus'; Save-Still 'bestellung' 'Bestellliste – Musterhaus'; Close-Dialog 'Bestellliste – Musterhaus'
    Invoke-Button 'Gerätedatenbank'; Set-Size 'Gerätedatenbank'; Save-Still 'datenbank' 'Gerätedatenbank'; Close-Dialog 'Gerätedatenbank'
    Invoke-Button 'Daten exportieren und importieren'; Save-Still 'umzug' 'Daten exportieren und importieren'; Close-Dialog 'Daten exportieren und importieren'

    # Areas that are framed in the film
    Set-Point 'm-raeume' 25 95 260 440
    Set-Point 'm-kombi' 302 453 571 376
    Set-Point 'm-hinweis' 326 755 470 46
    Set-Point 'm-ausstattung' 300 562 575 280
    Set-Point 'm-mindest' 302 177 573 218
    Set-Point 'm-technik' 455 715 940 88
    Set-Point 'm-material' 916 95 499 753
}
finally { Stop-Program }
