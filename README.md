# Einsatzkleidung-Datenbank

Desktop-App (WPF, .NET 10, SQLite) zur Verwaltung der Einsatzkleidung von 10 Feuerwehr-Einheiten.

## Funktionen
- **Stammdaten**: Einheiten, Kategorien, Artikeltypen mit fester Größenliste, Wartungsarten, Wartungspläne
- **Personen** je Einheit mit Kleidergröße je Artikeltyp
- **Artikel**: personalisiert (dauerhaft einer Person zugeordnet) oder Pool (zentral, wird geliehen)
- **Ausgabe/Rückgabe** mit Historie
- **Wartungsplan**: Intervall je Artikeltyp und Wartungsart (z. B. Wäsche alle 6 Monate). Die Startseite zeigt überfällige und in 30 Tagen fällige Wartungen, filterbar nach Einheit. Ein Artikel in der Wäsche kann nicht ausgegeben werden.

## Starten
```
dotnet run --project Einsatzkleidung
```
Die Datenbank liegt unter `%LocalAppData%\Einsatzkleidung\data.db` und wird beim ersten Start angelegt.

## Tests
```
dotnet test
```

## Aufbau
```
Einsatzkleidung/        App
  Models/               Datenobjekte
  Data/                 SQLite-Schema und Repositories
  Services/             Ausgabe- und Wartungsregeln, Fälligkeitsrechner
  ViewModels/ Views/    WPF-Oberfläche (MVVM)
  Localization/         Texte (Strings.de.xaml)
Einsatzkleidung.Tests/  xUnit-Tests
```
