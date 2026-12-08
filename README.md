# AufgabenWerk

Windows-Aufgabenmatrix mit A/B/C/D-Diagramm, Prioritätenliste, Desktop-Widget für heute und die laufende Woche sowie Datumsfiltern für abgeschlossene Aufgaben.

Der EXE-Installer und die portable Version stehen unter [Releases](https://github.com/RicF123/AufgabenWerk/releases). Die App speichert Aufgaben lokal im Windows-Benutzerkonto. Sie prüft beim Start und alle vier Stunden, solange sie läuft, ob ein öffentliches GitHub-Release verfügbar ist. Ein verfügbares Update meldet die App im Windows-Infobereich. Von dort lässt sich die Installation starten. Vor der Installation prüft die App Größe und SHA-256 des Installers gegen die Release-Metadaten.

## Windows-Build

Aus PowerShell zunächst `./Icon.ps1` und dann `./Build.ps1 -OutDir ./release` ausführen. Der Build verwendet den in Windows enthaltenen .NET-Framework-Compiler.

Für eine neue Version die Versionsnummer in `UpdateDienst.cs` und `Setup.cs` erhöhen und den passenden Tag im Format `vMAJOR.MINOR.PATCH` pushen. Der Workflow erstellt den Installer und veröffentlicht ihn zusammen mit der portablen App.
