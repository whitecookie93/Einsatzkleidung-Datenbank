using System.IO;

using Microsoft.Data.Sqlite;

namespace Einsatzkleidung.Data;


/// <summary>
/// Stellt SQLite-Verbindungen bereit und legt beim ersten Start das Schema an.
/// </summary>
public class Database
{
    private const string SchemaSql = """
        CREATE TABLE IF NOT EXISTS Einheit (
            Id   INTEGER PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL UNIQUE
        );

        CREATE TABLE IF NOT EXISTS Person (
            Id             INTEGER PRIMARY KEY AUTOINCREMENT,
            EinheitId      INTEGER NOT NULL REFERENCES Einheit(Id),
            Name           TEXT NOT NULL,
            Personalnummer TEXT NOT NULL DEFAULT '',
            Aktiv          INTEGER NOT NULL DEFAULT 1
        );

        CREATE TABLE IF NOT EXISTS Kategorie (
            Id   INTEGER PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL UNIQUE
        );

        CREATE TABLE IF NOT EXISTS Artikeltyp (
            Id          INTEGER PRIMARY KEY AUTOINCREMENT,
            KategorieId INTEGER NOT NULL REFERENCES Kategorie(Id),
            Bezeichnung TEXT NOT NULL UNIQUE
        );

        CREATE TABLE IF NOT EXISTS Groesse (
            Id          INTEGER PRIMARY KEY AUTOINCREMENT,
            ArtikeltypId INTEGER NOT NULL REFERENCES Artikeltyp(Id),
            Wert        TEXT NOT NULL,
            Sortierung  INTEGER NOT NULL DEFAULT 0,
            UNIQUE (ArtikeltypId, Wert)
        );

        CREATE TABLE IF NOT EXISTS PersonGroesse (
            PersonId     INTEGER NOT NULL REFERENCES Person(Id),
            ArtikeltypId INTEGER NOT NULL REFERENCES Artikeltyp(Id),
            GroesseId    INTEGER NOT NULL REFERENCES Groesse(Id),
            PRIMARY KEY (PersonId, ArtikeltypId)
        );

        CREATE TABLE IF NOT EXISTS Artikel (
            Id                INTEGER PRIMARY KEY AUTOINCREMENT,
            ArtikeltypId      INTEGER NOT NULL REFERENCES Artikeltyp(Id),
            Inventarnummer    TEXT NOT NULL UNIQUE,
            GroesseId         INTEGER NULL REFERENCES Groesse(Id),
            Besitzmodus       INTEGER NOT NULL,
            Zustand           INTEGER NOT NULL,
            Anschaffungsdatum TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS Ausgabe (
            Id        INTEGER PRIMARY KEY AUTOINCREMENT,
            ArtikelId INTEGER NOT NULL REFERENCES Artikel(Id),
            PersonId  INTEGER NOT NULL REFERENCES Person(Id),
            Von       TEXT NOT NULL,
            Bis       TEXT NULL
        );

        -- Pro Artikel höchstens eine offene Ausgabe
        CREATE UNIQUE INDEX IF NOT EXISTS IX_Ausgabe_Offen ON Ausgabe(ArtikelId) WHERE Bis IS NULL;

        CREATE TABLE IF NOT EXISTS Wartungsart (
            Id   INTEGER PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL UNIQUE
        );

        CREATE TABLE IF NOT EXISTS Wartungsplan (
            Id              INTEGER PRIMARY KEY AUTOINCREMENT,
            ArtikeltypId    INTEGER NOT NULL REFERENCES Artikeltyp(Id),
            WartungsartId   INTEGER NOT NULL REFERENCES Wartungsart(Id),
            IntervallMonate INTEGER NOT NULL CHECK (IntervallMonate > 0),
            UNIQUE (ArtikeltypId, WartungsartId)
        );

        CREATE TABLE IF NOT EXISTS Wartung (
            Id            INTEGER PRIMARY KEY AUTOINCREMENT,
            ArtikelId     INTEGER NOT NULL REFERENCES Artikel(Id),
            WartungsartId INTEGER NOT NULL REFERENCES Wartungsart(Id),
            Beginn        TEXT NOT NULL,
            Ende          TEXT NULL,
            Notiz         TEXT NOT NULL DEFAULT ''
        );

        -- Pro Artikel höchstens eine offene Wartung
        CREATE UNIQUE INDEX IF NOT EXISTS IX_Wartung_Offen ON Wartung(ArtikelId) WHERE Ende IS NULL;
        """;

    private readonly string _connectionString;

    /// <summary>
    /// Erstellt eine Datenbank-Instanz für die angegebene SQLite-Datei.
    /// </summary>
    /// <param name="filePath">Pfad zur Datenbankdatei.</param>
    public Database(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Dateipfad fehlt.", nameof(filePath));

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = filePath,
            Pooling = false,
        }.ToString();
    }

    /// <summary>
    /// Standardpfad der Datenbank unter %LocalAppData%.
    /// </summary>
    public static string DefaultFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Einsatzkleidung",
        "data.db");

    /// <summary>
    /// Öffnet eine Verbindung mit aktiven Fremdschlüsseln.
    /// </summary>
    public async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        await pragma.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        return connection;
    }

    /// <summary>
    /// Legt Verzeichnis und Tabellen an, falls sie noch fehlen.
    /// </summary>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(new SqliteConnectionStringBuilder(_connectionString).DataSource));
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = SchemaSql;
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
