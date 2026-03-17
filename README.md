# Semesterprojekt - Media Rating Platform (MRP)

Diese Anwendung ist ein Backend-Service für eine Media Rating Plattform (MRP), die als Semesterprojekt entwickelt wurde. Benuzter können hier Filme, Serien und andere Medien eintragen, bewerten und verwalten. Zudem gibt es Leaderboards für Benutzer und Medien sowie ein einfaches Empfehlungssystem.

## Funktionen

Das Backend ist komplett in C# (.NET 8.0) geschrieben und stellt eine RESTful API zur Verfügung. Folgende Features sind implementiert:

- **Benutzerverwaltung**: Registrierung und Login inklusive JWT-basierter Authentifizierung und Passwort-Hashing per BCrypt.
- **Medienverwaltung**: Erstellen, Lesen, Aktualisieren und Löschen (CRUD) von Medien (z.B. Filme oder Serien).
- **Suchfunktion**: Medien können nach verschiedenen Parametern wie Titel, Genre, Altersfreigabe, Erscheinungsjahr oder Mindestbewertung gesucht und sortiert werden.
- **Bewertungssystem**: Benutzer können Sterne (1-5) sowie Kommentare zu Medien abgeben. 
- **Favoriten**: Medien können als Favoriten gespeichert werden.
- **Leaderboards**: Top 10 Listen der am besten bewerteten Medien sowie der aktivsten User (basierend auf erhaltenen Likes).
- **Empfehlungen**: Ein Recommendation-Algorithmus, der basierend auf den bisher bewerteten Medien des Nutzers fünf weitere Titel vorschlägt, die zum Lieblingsgenre passen.

## Voraussetzungen

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) installiert
- Eine laufende PostgreSQL Datenbank (Alternativ kann Docker Compose genutzt werden)
- [Docker](https://www.docker.com/) (für das schnelle Setup via Docker Compose)

## Setup & Ausführen

### Mit Docker Compose

Das Projekt beinhaltet die nötigen Dockerfiles und eine `docker-compose.yml`, was den Start extrem vereinfacht:

1. Repository klonen oder herunterladen
2. Im Stammverzeichnis der Anwendung den Command ausführen:
   ```bash
   docker-compose up -d --build
   ```
3. Das Backend ist nun standardmäßig unter `http://localhost:8080` (bzw. dem konfigurierten Port) erreichbar. Die Datenbank initialisiert sich über das beiliegende `init.sql` automatisch.

### Ohne Docker

Falls du das Projekt nativ ausführen möchtest, stelle sicher, dass eine PostgreSQL-Datenbank lokal läuft:

1. Passe die Verbindungsdaten in der `Program.cs` bzw. deiner Setup-Umgebung an.
2. Wechsle in den Projektordner `Semesterprojekt`.
3. Führe folgenden Command aus, um alles zu bauen und zu starten:
   ```bash
   dotnet run
   ```

## Tests

Dem Projekt liegen einige automatische Unit Tests im Projekt `Semesterprojekt.Test` bei, mit denen die Funktionalität der Controller und Services geprüft wird.

Um alle Tests auszuführen:

```bash
dotnet test
```

## Struktur

- `Controllers/`: Beinhaltet die Logik und Requests für Schnittstellen (z.B. `UsersController`, `MediaController`).
- `Models/`: Die Datenmodelle der App (User, Media, usw.).
- `Storage/`: Zugriff auf die genutzte Datenbank (`PostgresRepository.cs`, `init.sql`).

## Architektur \& Designentscheidungen

Es wird kein Entity Framework genutzt, sondern eine direkte Integration in PostgreSQL (Npgsql) zusammen mit einem hauseigenen `Router.cs` für das HTTP-Handling statt klassischem ASP.NET Core MVC Controller-Routing. Dieses Minimal-API-Design ermöglicht schnelle Ladezeiten und ein Verständnis über native Vorgänge unter der Haube.
