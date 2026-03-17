# MRP API - Testing Guide (Copy & Paste Ready)

## Setup
```
docker compose down
docker compose up --build -d
docker ps
```

## 1) User registrieren
```
curl -X POST http://localhost:8080/api/users/register -H "Content-Type: application/json" -d "{\"username\":\"demouser\",\"password\":\"Demo123!\"}"
```

## 2) User login (Token & userId holen)
```
curl -X POST http://localhost:8080/api/users/login -H "Content-Type: application/json" -d "{\"username\":\"demouser\",\"password\":\"Demo123!\"}"
```

**Dann Token und userId aus der Antwort kopieren und setzen:**
```
set TOKEN=demouser-75cf87df-1cab-4a81-8566-70996003f60b
set USER_ID=3
```

## 3) Media 1 erstellen (The Matrix)
```
curl -X POST http://localhost:8080/api/media -H "Authorization: Bearer %TOKEN%" -H "Content-Type: application/json" -d "{\"title\":\"The Matrix\",\"description\":\"Sci-Fi Klassiker\",\"mediaType\":\"movie\",\"releaseYear\":1999,\"genres\":[\"action\",\"sci-fi\"],\"ageRestriction\":16}"
```

## 4) Media 2 erstellen (Inception)
```
curl -X POST http://localhost:8080/api/media -H "Authorization: Bearer %TOKEN%" -H "Content-Type: application/json" -d "{\"title\":\"Inception\",\"description\":\"Dreams\",\"mediaType\":\"movie\",\"releaseYear\":2010,\"genres\":[\"action\",\"thriller\"],\"ageRestriction\":12}"
```

## 5) Alle Medien anzeigen
```
curl http://localhost:8080/api/media -H "Authorization: Bearer %TOKEN%"
```

## 6a) Media filtern nach Genre
```
curl "http://localhost:8080/api/media?genre=action" -H "Authorization: Bearer %TOKEN%"
```

## 6b) Media filtern nach Titel
```
curl "http://localhost:8080/api/media?title=matrix" -H "Authorization: Bearer %TOKEN%"
```

## 6c) Media filtern nach Release Year
```
curl "http://localhost:8080/api/media?releaseYear=1999" -H "Authorization: Bearer %TOKEN%"
```

## 7) Media by ID anzeigen (MEDIA_ID ersetzen, z.B. 1)
```
curl http://localhost:8080/api/media/1 -H "Authorization: Bearer %TOKEN%"
```

## 8) Media updaten (MEDIA_ID ersetzen, z.B. 1)
```
curl -X PUT http://localhost:8080/api/media/1 -H "Authorization: Bearer %TOKEN%" -H "Content-Type: application/json" -d "{\"title\":\"The Matrix Updated\",\"description\":\"Updated\",\"mediaType\":\"movie\",\"releaseYear\":1999,\"genres\":[\"action\",\"sci-fi\"],\"ageRestriction\":16}"
```

## 9) Media bewerten (Rate) (MEDIA_ID ersetzen, z.B. 1)
```
curl -X POST http://localhost:8080/api/media/1/rate -H "Authorization: Bearer %TOKEN%" -H "Content-Type: application/json" -d "{\"stars\":5,\"comment\":\"Great movie\"}"
```

**Dann RATING_ID aus der Antwort kopieren:**
```
set RATING_ID=HIER_RATING_ID_EINFUEGEN
```

## 10) Rating updaten (RATING_ID ersetzen, z.B. 1)
```
curl -X PUT http://localhost:8080/api/ratings/1 -H "Authorization: Bearer %TOKEN%" -H "Content-Type: application/json" -d "{\"stars\":4,\"comment\":\"Still very good\"}"
```

## 11) Rating liken (RATING_ID ersetzen, z.B. 1)
```
curl -X POST http://localhost:8080/api/ratings/1/like -H "Authorization: Bearer %TOKEN%"
```

## 12) Rating bestätigen/Confirm (RATING_ID ersetzen, z.B. 1)
```
curl -X POST http://localhost:8080/api/ratings/1/confirm -H "Authorization: Bearer %TOKEN%"
```

## 13) Favorit hinzufügen (MEDIA_ID ersetzen, z.B. 1)
```
curl -X POST http://localhost:8080/api/media/1/favorite -H "Authorization: Bearer %TOKEN%"
```

## 14) Favoriten anzeigen
```
curl http://localhost:8080/api/users/%USER_ID%/favorites -H "Authorization: Bearer %TOKEN%"
```

## 15) Favorit entfernen (MEDIA_ID ersetzen, z.B. 1)
```
curl -X DELETE http://localhost:8080/api/media/1/favorite -H "Authorization: Bearer %TOKEN%"
```

## 16) Rating History anzeigen
```
curl http://localhost:8080/api/users/%USER_ID%/ratings -H "Authorization: Bearer %TOKEN%"
```

## 17) Profil anzeigen
```
curl http://localhost:8080/api/users/%USER_ID%/profile -H "Authorization: Bearer %TOKEN%"
```

## 18) Leaderboard (Medien)
```
curl "http://localhost:8080/api/leaderboard?type=media" -H "Authorization: Bearer %TOKEN%"
```

## 19) Leaderboard (Benutzer)
```
curl "http://localhost:8080/api/leaderboard?type=users" -H "Authorization: Bearer %TOKEN%"
```

## 20) Empfehlungen
```
curl http://localhost:8080/api/recommendations -H "Authorization: Bearer %TOKEN%"
```

## 21) Media löschen (MEDIA_ID ersetzen, z.B. 1)
```
curl -X DELETE http://localhost:8080/api/media/1 -H "Authorization: Bearer %TOKEN%"
```

## 22) Prüfe: wurde Medium gelöscht?
```
curl http://localhost:8080/api/media/1 -H "Authorization: Bearer %TOKEN%"
```

## Tests ausführen
```
dotnet test Semesterprojekt.Test/Semesterprojekt.Test.csproj
```
