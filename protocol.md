# Entwicklungsprotokoll: MRP (Media Rating Platform)

## Projektübersicht

**Projekt:** MRP - Media Rating Platform  
**Sprache:** C# 12.0  
**Framework:** .NET 8  
**Architektur:** REST API mit In-Memory und optionaler Datenbank-Persistierung

Das Projekt ist ein REST-API-Server für eine Medien-Bewertungsplattform. Benutzer können Medien (Filme, Serien, etc.) bewerten, zu Favoriten hinzufügen und Empfehlungen erhalten.

---

## Technische Architektur

### 1. Systemaufbau (Schichtenmodell)

```
┌─────────────────────────────────────────┐
│      HTTP-Layer (HttpListener)          │
├─────────────────────────────────────────┤
│      Router (HTTP-Request Routing)      │
├─────────────────────────────────────────┤
│      Controller-Layer (Business Logic)  │
│  ├─ AuthController                      │
│  ├─ MediaController                     │
│  ├─ RatingController                    │
│  ├─ UsersController                     │
│  ├─ LeaderboardController               │
│  └─ RecommendationController            │
├─────────────────────────────────────────┤
│      Service-Layer (Auth)               │
│  └─ AuthService                         │
├─────────────────────────────────────────┤
│      Storage-Layer (Daten-Zugriff)      │
│  ├─ IMrpRepository (Interface)          │
│  ├─ InMemoryStore (Standard)            │
│  └─ PostgresRepository (Optional)       │
├─────────────────────────────────────────┤
│      Models (Datenstrukturen)           │
│  ├─ User                                │
│  ├─ Media                               │
│  ├─ Rating                              │
│  └─ Token                               │
└─────────────────────────────────────────┘
```

### 2. Hauptkomponenten

#### **Program.cs** - Entry Point
- Initialisiert HTTP-Listener auf Port 8080
- Wählt Storage-Implementierung via Umgebungsvariable (InMemoryStore oder PostgresRepository)
- Erstellt AuthService und Router
- Startet asynchrone Request-Verarbeitung

#### **Router.cs** - HTTP-Request Dispatcher
- Verarbeitet alle eingehenden HTTP-Requests
- Routed basierend auf HTTP-Methode und URL-Pfad
- Validiert Bearer-Tokens für geschützte Endpoints
- Bietet Utility-Methoden für JSON-Serialisierung (ReadJsonAsync, WriteJsonAsync)
- Fehlerbehandlung mit 404/500 Responses

**Öffentliche Endpoints (ohne Authentifizierung):**
- `POST /api/users/register` - Benutzerregistrierung
- `POST /api/users/login` - Authentifizierung

**Geschützte Endpoints (mit Bearer-Token):**
- User: Profile und Favoriten abrufen
- Media: Erstellen, Abrufen, Aktualisieren, Löschen
- Ratings: Erstellen, Aktualisieren, Like-Counter, Bestätigung
- Favoriten: Hinzufügen, Entfernen
- Leaderboard und Empfehlungen

#### **Storage-Layer** - Datenpersistenz

**IMrpRepository (Interface)**
- Definiert alle Daten-Operationen
- Ermöglicht austauschbare Implementierungen

**InMemoryStore (Standard-Implementierung)**
- Speichert Daten im RAM (nicht persistent)
- Thread-sicher mit ConcurrentDictionary für Tokens und Interlocked für IDs
- Auto-Inkrementierung für User-, Media- und Rating-IDs
- Lazy Evaluation: Weitere Implementierung (PostgresRepository) existiert

**Daten-Strukturen:**
- `List<User>` - Benutzer
- `List<Media>` - Medien mit Bewertungsscore
- `List<Rating>` - Einzelne Bewertungen
- `HashSet<(int userId, int mediaId)>` - Favoriten als Tuple-Menge
- `ConcurrentDictionary<string, Token>` - Session-Tokens

---

## Funktionalität der Controller

### AuthController
**Verantwortung:** Registrierung und Authentifizierung

**Registrierung:**
- Validiert Benutzername und Passwort
- Prüft auf doppelte Benutzernamen (Case-insensitive)
- Speichert Passwort mit BCrypt gehashed (sicher)
- Gibt User-ID und Username zurück

**Login:**
- Prüft Benutzername und Passwort
- Verifiziert mit BCrypt
- Gibt Bearer-Token aus

### MediaController
**Verantwortung:** Media-Verwaltung

- **Create:** Neue Medien erstellen (nur authentifizierte User)
- **GetById:** Media nach ID abrufen (öffentlich)
- **Search:** Filtert nach Title, Genre, MediaType, ReleaseYear, AgeRestriction, MinScore
- **Update:** Nur der Creator kann sein Medium aktualisieren
- **Delete:** Nur der Creator kann löschen (entfernt auch Favoriten und Ratings)
- **Favorite/Unfavorite:** Zu Favoriten hinzufügen/entfernen

### RatingController
**Verantwortung:** Bewertungsverwaltung

- **Rate:** Neue oder Update bestehende Bewertung (1 pro User pro Medium)
- **Update:** Nur der Autor kann seine Bewertung ändern
- **Like:** Erhöht Like-Counter
- **Confirm:** Nur Media-Creator kann Bewertungen bestätigen
- **GetUserRatings:** Gibt alle Bewertungen eines Users zurück (Ownership-Check)

**Automatismus:** Nach jeder Bewertungsänderung wird der Media-Score neu berechnet (Durchschnitt aller Stern-Bewertungen)

### UsersController
**Verantwortung:** User-Daten

- **GetProfile:** Gibt User-Profil mit Stats zurück (nur der User selbst)
- **GetFavorites:** Gibt alle favorisierten Medien zurück (nur der User selbst)

### LeaderboardController
**Verantwortung:** Ranking

- Gibt Top 10 Medien sortiert nach:
  1. Score (absteigend)
  2. Anzahl Ratings (absteigend)
  3. Titel (aufsteigend)

### RecommendationController
**Verantwortung:** Personalisierte Empfehlungen

- Analysiert Lieblingsgenre des Users basierend auf Bewertungshistorie
- Empfiehlt Top 5 Medien im Lieblingsgenre (exkl. bereits bewertete)
- Fallback: Top 5 beste Medien wenn noch keine Bewertungen

---

## Sicherheitskonzept

### Authentifizierung
- **Bearer Token Schema:** `Authorization: Bearer {token}`
- **Token Format:** `{username}-mrpToken` (einfach, Token-Blacklisting nicht vorhanden)
- **Speicherung:** ConcurrentDictionary mit Nutzer-Zuordnung

### Autorisierung
- **Ownership-Checks:**
  - Media: Nur Creator kann aktualisieren/löschen
  - Ratings: Nur Autor kann aktualisieren
  - Profile/Favoriten: Nur der User selbst
  - Rating-Bestätigung: Nur Media-Creator
  
- **Visibility:**
  - Media-Suche: Öffentlich
  - Leaderboard: Öffentlich
  - User-Profile: Nur dem User selbst sichtbar

### Passwort-Sicherheit
- BCrypt mit Standard-Config
- Hash wird in User.PasswordHash gespeichert

---

## Datenschema

### User
```csharp
- Id (int) - Auto-Inkrement
- Username (string) - Eindeutig
- PasswordHash (string) - BCrypt
- Email (string?) - Optional
```

### Media
```csharp
- Id (int) - Auto-Inkrement
- CreatorUserId (int) - Fremdschlüssel auf User
- Title (string)
- Description (string)
- MediaType (string) - z.B. "film", "serie" (lowercase)
- ReleaseYear (int)
- AgeRestriction (int)
- Genres (List<string>) - Normalisiert lowercase
- Score (double) - Berechnet: Durchschnitt aller Ratings
```

### Rating
```csharp
- Id (int) - Auto-Inkrement
- MediaId (int) - Fremdschlüssel
- UserId (int) - Fremdschlüssel
- Stars (int) - 1..5
- Comment (string?)
- IsConfirmed (bool) - Bestätigung durch Media-Creator
- LikesCount (int) - Counter für Likes
- CreatedAt (DateTime)
- UpdatedAt (DateTime?)
```

### Token
```csharp
- Value (string) - Token-String
- UserId (int) - Zugehöriger User
- IssuedAt (DateTime)
```

---

## Unit-Test-Abdeckung (Planung)

Folgende Bereiche sollten getestet werden:

### AuthService Tests
```
✓ ValidateBearer mit gültigem Token
✓ ValidateBearer mit ungültigem Token
✓ ValidateBearer mit null/leerem Header
✓ ValidateBearer mit falschem Schema
```

### Media-Geschäftslogik
```
✓ Media erstellen mit validen Daten
✓ Media erstellen mit ungültigen Daten (BadRequest)
✓ Media mit Owner-Check aktualisieren
✓ Media von Nicht-Owner aktualisieren (Forbidden)
✓ Media löschen mit Kaskadenlöschung (Ratings, Favorites)
✓ Media-Suche mit verschiedenen Filtern
```

### Rating-Logik
```
✓ Erste Bewertung erstellen
✓ Bestehende Bewertung aktualisieren
✓ Score-Neuberechnung nach Rating-Änderung
✓ Nur Author kann Rating aktualisieren
✓ Nur Media-Creator kann Rating bestätigen
```

### Favorite-Operations
```
✓ Favorite hinzufügen/entfernen
✓ Favoriten eines Users abrufen
✓ Favoriten bei Media-Löschung entfernen
```

### Recommendations
```
✓ Lieblingsgenre korrekt erkannt
✓ Genre-basierte Empfehlungen
✓ Fallback bei fehlender Historie
```

**Grund für diese Tests:**
- Authentifizierung ist kritisch für Sicherheit
- Ownership-Checks verhindern unerlaubte Zugriffe
- Score-Berechnung für Leaderboard-Korrektheit
- Kaskadenlöschungen verhindern Daten-Inkonsistenzen
- Genre-Logik für Empfehlungsqualität

---

## Architektur-Entscheidungen

### 1. **Repository Pattern mit Interface**
**Entscheidung:** IMrpRepository als Abstraktionslayer
**Grund:** 
- Ermöglicht Austausch von In-Memory zu PostgreSQL ohne Code-Änderungen
- Testbarkeit: Mocks einfach möglich
- Separation of Concerns

### 2. **Stateless Authentication**
**Entscheidung:** Bearer Tokens statt Sessions
**Grund:**
- Gut skalierbar für REST-APIs
- Kein Server-State nötig
- Einfache Client-Integration

### 3. **Ownership-Checks in jedem Controller**
**Entscheidung:** Explizite Ownership-Validierung statt Middleware
**Grund:**
- Klarheit: Business-Logic sichtbar
- Granulare Kontrolle pro Endpoint
- Unterschiedliche Regeln pro Ressource (z.B. Rating-Confirm)

### 4. **Auto-Inkrementierung mit Interlocked**
**Entscheidung:** Atomare Operationen für ID-Generation
**Grund:**
- Thread-Sicherheit in Multi-Request-Umgebung
- Keine Doppelvergabe von IDs

### 5. **Lazy Loading für PostgresRepository**
**Entscheidung:** Interface definiert, aber Implementierung vorhanden
**Grund:**
- Ermöglicht einfacher Datenbankwechsel via Env-Variable
- InMemoryStore als Default für schnelle Entwicklung

---

## Zeitaufwand (Schätzung)

| Komponente | Aufwand | Bemerkung |
|-----------|---------|----------|
| **Projektsetup** | 1h | .NET 8 Projekt, Struktur, NuGet-Pakete |
| **Models & Interfaces** | 1,5h | User, Media, Rating, Token, IMrpRepository |
| **InMemoryStore** | 2h | ID-Verwaltung, Thread-Sicherheit |
| **AuthService & AuthController** | 2h | BCrypt-Integration, Token-Logik |
| **MediaController** | 2,5h | CRUD, Search mit Filtern, Favorites |
| **RatingController** | 2h | Rating-Logik, Score-Berechnung, Confirming |
| **UsersController** | 1h | Profile, Favoriten-Abrufen |
| **LeaderboardController** | 0,5h | Top 10 Sortierung |
| **RecommendationController** | 1,5h | Genre-Analyse, Empfehlungs-Logik |
| **Router & Routing** | 2h | HTTP-Handling, Regex-Matching, Error-Handling |
| **Testing & Debugging** | 3h | Endpoint-Tests, Fehlersuche |
| **Dokumentation** | 1h | Code-Kommentare, dieses Protokoll |
| **GESAMT** | ~20h | |

---

## Deployment-Hinweise

### Umgebungsvariablen
```bash
# In-Memory (Standard)
dotnet run

# Mit PostgreSQL
set MRP_DB=Host=localhost;Username=user;Password=pass;Database=mrp
dotnet run
```

### Port-Konfiguration
Aktuell: `http://localhost:8080/`  
Anpassung in `Program.cs` möglich

### Dependencies
- System.Net (eingebaut)
- System.Text.Json (eingebaut)
- BCrypt.Net-Next (NuGet)
- Optional: Npgsql für PostgreSQL

---

## Fazit

Das Projekt implementiert eine funktionierende REST-API für eine Medien-Bewertungsplattform mit:
- ✅ Benutzer-Authentifizierung (BCrypt)
- ✅ Ownership-basierte Autorisierung
- ✅ Media-Verwaltung mit Favoriten
- ✅ Bewertungssystem mit Like-Counter
- ✅ Personalisierte Empfehlungen
- ✅ Leaderboard-Ranking
- ✅ Austauschbare Datenspeicher-Implementierung
