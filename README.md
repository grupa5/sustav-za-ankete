# e-Glasanje – sustav za studentske ankete

Web aplikacija u kojoj se studenti registriraju i prijavljuju, a kasnije sudjeluju u anketama koje kreiraju članovi studentske udruge.
Projekt Grupe 5 iz kolegija Programsko inženjerstvo.

**Sprint 1 (trenutno):** registracija, prijava (s blokadom računa nakon 5 neuspjelih pokušaja) i odjava, uz pokretanje cijele aplikacije jednom naredbom.

| Dio | Tehnologija |
|---|---|
| Backend | .NET 10, ASP.NET Core Web API, Mediator, FluentValidation |
| Baza | PostgreSQL 17, EF Core 10 (migracije) |
| Autentikacija | JWT access token (15 min) + refresh token (7 dana), lozinke hashirane `PasswordHasher`-om (PBKDF2) |
| Frontend | React 19, Vite, TypeScript, React Router |
| Testovi | xUnit + Testcontainers (backend), Vitest + React Testing Library (frontend) |
| Pokretanje | Docker ili Podman (Compose) |

---

## Sadržaj
1. [Preduvjeti](#1-preduvjeti)
2. [Brzi početak](#2-brzi-početak)
3. [Konfiguracija (.env)](#3-konfiguracija-env)
4. [Testni korisnici](#4-testni-korisnici)
5. [Ručna provjera](#5-ručna-provjera)
6. [Testovi](#6-testovi)
7. [Razvoj bez kontejnera](#7-razvoj-bez-kontejnera)
8. [Podman](#8-podman)
9. [Struktura repozitorija](#9-struktura-repozitorija)
10. [API](#10-api)
11. [Česti problemi](#11-česti-problemi)
12. [Način rada (Git, Jira, PR)](#12-način-rada-git-jira-pr)
13. [Oblikovni obrasci](#13-oblikovni-obrasci)

---

## 1. Preduvjeti

Za **pokretanje aplikacije** dovoljni su Git i Docker (ili Podman):

| Alat | Verzija | Provjera |
|---|---|---|
| Git | bilo koja novija | `git --version` |
| Docker Desktop **ili** Podman | Docker Compose ≥ 2.20 / Podman ≥ 5 | `docker compose version` / `podman --version` |
| (samo uz Podman) compose provider | `docker-compose` ili `podman-compose` | `podman compose version` |

Za **testove i razvoj** dodatno:

| Alat | Verzija | Provjera |
|---|---|---|
| .NET SDK | 10.x | `dotnet --list-sdks` |
| Node.js | 24 LTS | `node -v` |

## 2. Brzi početak

```bash
git clone https://github.com/grupa5/sustav-za-ankete.git
cd sustav-za-ankete

cp backend/.env.example backend/.env
cp frontend/.env.example frontend/.env
```

Windows (PowerShell):
```powershell
Copy-Item backend/.env.example backend/.env
Copy-Item frontend/.env.example frontend/.env
```

U `backend/.env` obavezno promijeni `JWT_SIGNING_KEY` (najmanje 32 znaka) i lozinke testnih korisnika (`SEED_*_PASSWORD`), vidi [§3](#3-konfiguracija-env).

Pokreni aplikaciju **iz korijena repozitorija** (gdje je `compose.yaml`):

```bash
docker compose up --build -d
# ili
podman compose up --build -d
```

| Što | Adresa |
|---|---|
| Aplikacija | http://localhost:3000 |
| API (provjera) | http://localhost:8080/health → `{"status":"healthy"}` |
| Baza | `localhost:5433`, baza `student_surveys` |

Pri pokretanju API sam primijeni migracije baze i stvori testne korisnike.

Korisne naredbe:
```bash
docker compose ps              # stanje kontejnera
docker compose logs -f api     # logovi (api, web, db)
docker compose down            # zaustavi
docker compose down -v         # zaustavi i obriši bazu
```

## 3. Konfiguracija (.env)

Svaki dio ima svoj `.env`. Datoteke `.env` se **ne commitaju**, a commitaju se samo `.env.example` predlošci.

**`backend/.env`**

| Varijabla | Opis | Primjer |
|---|---|---|
| `POSTGRES_DB` / `POSTGRES_USER` / `POSTGRES_PASSWORD` | baza u kontejneru | `student_surveys` / `postgres` / `postgres` |
| `POSTGRES_PORT` | port baze na tvom računalu | `5433` |
| `API_PORT` | port API-ja na tvom računalu | `8080` |
| `ASPNETCORE_ENVIRONMENT` | `Development` primjenjuje migracije i seed pri pokretanju | `Development` |
| `JWT_SIGNING_KEY` | tajni ključ za potpis tokena, **min. 32 znaka** (`openssl rand -base64 48`) | – |
| `CORS_ALLOWED_ORIGINS` | adrese s kojih preglednik smije zvati API | `http://localhost:3000,http://localhost:5173` |
| `SEED_ADMIN_EMAIL` / `SEED_ADMIN_PASSWORD` | testni administrator | `admin@algebra.hr` / – |
| `SEED_MEMBER_EMAIL` / `SEED_MEMBER_PASSWORD` | testni član studentske udruge | `clan.udruge@algebra.hr` / – |
| `SEED_STUDENT_EMAIL` / `SEED_STUDENT_PASSWORD` | testni student | `student@algebra.hr` / – |

**`frontend/.env`**

| Varijabla | Opis | Primjer |
|---|---|---|
| `FRONTEND_PORT` | port aplikacije na tvom računalu | `3000` |
| `VITE_API_URL` | adresa API-ja kako je vidi **preglednik** (ugrađuje se pri buildu) | `http://localhost:8080` |

Nakon promjene `.env` pokreni ponovno `docker compose up --build -d`.

## 4. Testni korisnici

Stvaraju se pri prvom pokretanju, ali samo ako je u `backend/.env` postavljena njihova lozinka:

| Uloga | Email | Lozinka |
|---|---|---|
| Student | `student@algebra.hr` | `SEED_STUDENT_PASSWORD` |
| Član studentske udruge | `clan.udruge@algebra.hr` | `SEED_MEMBER_PASSWORD` |
| Administrator | `admin@algebra.hr` | `SEED_ADMIN_PASSWORD` |

Ako lozinku promijeniš nakon prvog pokretanja, obriši bazu (`docker compose down -v`) i pokreni ponovno.

## 5. Ručna provjera

Glavni scenarij na http://localhost:3000:

1. **Registracija**: klikni „Registrirajte se" i unesi ime, prezime, email, korisničko ime, JMBAG (10 znamenki) i lozinku (najmanje 5 znakova). Nakon registracije otvara se prijava.
   - Neispravan email, lozinka kraća od 5 znakova ili JMBAG koji nema 10 znamenki daju poruku uz polje.
   - Već korišten email, korisničko ime ili JMBAG daju poruku o duplikatu.
2. **Prijava**: otvara se početna stranica „Prijavljeni ste kao Ime Prezime (Student)". Prijava ostaje i nakon osvježavanja stranice.
3. **Blokada**: nakon 5 krivih lozinki račun je zaključan 15 minuta, a poruka prikazuje vrijeme otključavanja.
4. **Odjava**: gumb „Odjava" u zaglavlju vraća na prijavu s porukom „Odjavljeni ste". Početna stranica više nije dostupna bez ponovne prijave.

Isto preko API-ja:
```bash
curl -X POST http://localhost:8080/api/auth/register -H "Content-Type: application/json" \
  -d '{"email":"ana@algebra.hr","username":"ana","password":"12345","firstName":"Ana","lastName":"Anic","jmbag":"0123456789"}'

curl -X POST http://localhost:8080/api/auth/login -H "Content-Type: application/json" \
  -d '{"email":"ana@algebra.hr","password":"12345"}'

curl http://localhost:8080/api/users/me -H "Authorization: Bearer <accessToken>"            # 200

curl -X POST http://localhost:8080/api/auth/logout -H "Content-Type: application/json" \
  -d '{"refreshToken":"<refreshToken>"}'                                                     # 204

curl http://localhost:8080/api/users/me -H "Authorization: Bearer <accessToken>"            # 401
```

## 6. Testovi

**Backend** (unit + integracijski). Integracijski testovi sami pokreću PostgreSQL u kontejneru (Testcontainers), pa Docker ili Podman mora biti pokrenut:
```bash
dotnet test backend/StudentSurveys.slnx
```
Uz Podman prvo postavi varijable iz [§8](#8-podman).

**Frontend:**
```bash
cd frontend
npm ci
npm test          # Vitest
npm run lint      # oxlint
npm run build     # TypeScript + Vite build
```

## 7. Razvoj bez kontejnera

Samo baza (i po želji API) u kontejneru, ostalo lokalno:

```bash
docker compose up -d db
dotnet run --project backend/src/StudentSurveys.Api        # http://localhost:5142
```
Lokalni API čita `backend/src/StudentSurveys.Api/appsettings.Development.json`, koji očekuje bazu na `localhost:5433` s korisnikom i lozinkom `postgres` / `postgres`. Zato u `backend/.env` postavi `POSTGRES_PASSWORD=postgres`.

Frontend s trenutnim osvježavanjem:
```bash
docker compose up -d db api
cd frontend && npm install && npm run dev                  # http://localhost:5173
```

Nova migracija baze (iz foldera `backend/`):
```bash
dotnet ef migrations add <NazivMigracije> -p src/StudentSurveys.Infrastructure -s src/StudentSurveys.Api -o Persistence/Migrations
```

## 8. Podman

- macOS i Windows: jednom `podman machine init`, a nakon svakog restarta računala `podman machine start`.
- `podman compose` koristi vanjski provider (`docker-compose` ili `podman-compose`) koji mora biti instaliran.
- Iz bilo kojeg podfoldera repozitorija:
  ```bash
  podman compose -f "$(git rev-parse --show-toplevel)/compose.yaml" up --build -d
  ```
- Backend testovi (Testcontainers) uz Podman:
  ```bash
  # macOS
  export DOCKER_HOST="unix://$(podman machine inspect --format '{{.ConnectionInfo.PodmanSocket.Path}}')"
  # Linux
  # systemctl --user enable --now podman.socket
  # export DOCKER_HOST="unix://$XDG_RUNTIME_DIR/podman/podman.sock"

  export TESTCONTAINERS_RYUK_DISABLED=true
  dotnet test backend/StudentSurveys.slnx
  ```

## 9. Struktura repozitorija

```
├── compose.yaml                      # pokreće sve; uključuje backend/ i frontend/ compose
├── backend/
│   ├── compose.yaml                  # db (PostgreSQL) + api
│   ├── .env.example
│   ├── StudentSurveys.slnx
│   ├── src/
│   │   ├── StudentSurveys.Core/              # domena: User, RefreshToken, pravila
│   │   ├── StudentSuerverys.Application/     # slučajevi upotrebe: Auth (Register, Login, Refresh, Logout), Users
│   │   ├── StudentSurveys.Infrastructure/    # EF Core, migracije, seed, JWT, hashiranje lozinki
│   │   └── StudentSurveys.Api/               # kontroleri, autentikacija, dozvole, CORS, obrada grešaka
│   └── tests/
│       ├── StudentSurveys.UnitTests/
│       └── StudentSurveys.IntegrationTests/
├── frontend/
│   ├── compose.yaml                  # web (nginx)
│   ├── .env.example
│   └── src/
│       ├── api/                      # pozivi API-ju
│       ├── auth/                     # prijavljeni korisnik, tokeni, zaštićene rute
│       ├── pages/                    # registracija, prijava, početna
│       ├── components/
│       └── __tests__/
└── prototip/                         # prototip sučelja (uzor stila)
```

## 10. API

Sve greške vraćaju se kao ProblemDetails: `title` (poruka na hrvatskom) i `code` (npr. `Auth.EmailTaken`).

| Metoda | Ruta | Tijelo | Odgovori |
|---|---|---|---|
| GET | `/health` | – | `200` |
| POST | `/api/auth/register` | `email, username, password, firstName, lastName, jmbag` | `201` · `400` · `409` |
| POST | `/api/auth/login` | `email, password` | `200` tokeni · `401` krivi podaci · `403` račun blokiran ili deaktiviran |
| POST | `/api/auth/refresh` | `refreshToken` | `200` novi tokeni · `401` |
| POST | `/api/auth/logout` | `refreshToken` | `204` |
| GET | `/api/users/me` | – (Bearer token) | `200` korisnik i dozvole · `401` |
| PUT | `/api/users/me` | `firstName, lastName, username` (Bearer token) | `200` korisnik · `400` · `401` · `409` korisničko ime zauzeto |
| GET | `/api/users` | – (Bearer token, Admin) | `200` · `401` · `403` |
| PUT | `/api/users/{id}/role` | `role` (Bearer token, Admin) | `200` korisnik · `400` nepoznata uloga ili korisnik bez JMBAG-a · `401` · `403` (i za vlastitu ulogu) · `404` |
| POST | `/api/users/import` | `content` – tekst CSV datoteke (Bearer token, Admin) | `200` sažetak uvoza (uvezeni s privremenim lozinkama, odbijeni s brojem retka i razlogom) · `400` prazna datoteka ili nedostaju stupci · `401` · `403` |

Pravila: lozinka 5–128 znakova, korisničko ime 3–50 znakova (slova, brojke, `. _ -`), JMBAG točno 10 znamenki, email jedinstven (velika i mala slova se ne razlikuju).
Uloge: `Student`, `StudentAssociationMember`, `Admin`. Nova uloga vrijedi od sljedećeg access tokena (prijava ili refresh, najkasnije za 15 min). Admin ne može promijeniti vlastitu ulogu, a korisnik bez JMBAG-a može biti samo admin.
Na profilu se mijenjaju samo ime, prezime i korisničko ime. Email i JMBAG su fiksni.

## 11. Česti problemi

| Problem | Rješenje |
|---|---|
| `no configuration file provided: not found` | naredba nije pokrenuta u korijenu repozitorija; `cd` u folder s `compose.yaml` |
| `Cannot connect to the Docker daemon` | pokreni Docker Desktop, odnosno `podman machine start` |
| `port is already allocated` | promijeni `API_PORT` / `POSTGRES_PORT` u `backend/.env` ili `FRONTEND_PORT` u `frontend/.env` |
| `Postavi JWT_SIGNING_KEY u backend/.env` | nedostaje `backend/.env` ili je varijabla prazna (§2) |
| Aplikacija javlja „Poslužitelj nije dostupan" | API ne radi (`docker compose logs api`) ili `CORS_ALLOWED_ORIGINS` ne sadrži adresu aplikacije |
| Promjena `VITE_API_URL` nema učinka | vrijednost se ugrađuje pri buildu; pokreni `up --build` |
| Testni korisnik se ne može prijaviti | lozinka je ona iz `backend/.env` u trenutku prvog pokretanja; `docker compose down -v` pa ponovno |
| `include` nije podržan | potreban je Docker Compose ≥ 2.20 |
| Podman javlja „short-name" grešku za sliku | prijavi kao Bug; privremeno postavi puno ime slike (`docker.io/library/postgres:17-alpine`) |

## 12. Način rada (Git, Jira, PR)

- Grane: `feature/SCRUM-<broj>-short-description`, za popravke `fix/SCRUM-<broj>-…`
- Commit poruke na engleskom: `SCRUM-<broj>: short description`
- Smart commits pomiču karticu u Jiri kad se pusha: `#in-progress`, `#in-review`, `#testing`, `#done`
  (npr. `SCRUM-552: add registration form #in-review`). Email u `git config user.email` mora biti isti kao u Jiri.
- Po ploči se miču sub-taskovi. Priča ide u Done kad su gotovi svi njeni sub-taskovi.
- Nema direktnog pusha na `main`: svaka promjena ide kroz pull request s barem jednim odobrenjem.
- Kod, komentari i baza su na engleskom, a sučelje i poruke korisniku na hrvatskom.
- Prije PR-a lokalno moraju prolaziti `dotnet test backend/StudentSurveys.slnx`, `npm test`, `npm run lint` i `npm run build`.

U Sprintu 2 vlastitu prijavu zamjenjuje **Keycloak** (SCRUM-644).

## 13. Oblikovni obrasci

**Uvoz korisnika iz CSV-a (SCRUM-561)** – administrator na stranici „Uvoz korisnika” učita CSV sa stupcima `email, ime, prezime, jmbag, uloga`. Svaki ispravan redak postaje korisnik s privremenom lozinkom, a neispravni redovi se odbijaju s brojem retka i razlogom.

| Obrazac | Klasa | Problem koji rješava |
|---|---|---|
| Adapter (strukturni) | `Infrastructure/Import/CsvUserImportReader` | Ugrađeni .NET `TextFieldParser` vraća retke kao nizove teksta, a uloge su u datoteci napisane hrvatski („Organizator”). Adapter to prevodi u naše `UserImportRow` objekte, pa ostatak koda ne zna ništa o CSV-u. |
| Builder (kreacijski) | `Application/Users/Import/UserImportReportBuilder` | Sažetak uvoza nastaje redak po redak (`AddImported`, `AddRejected`), a `Build()` na kraju daje gotov, sortiran sažetak. |
| Observer (ponašajni) | `Application/Users/Import/UserImportNotifier`, `IUserImportObserver` | Handler samo objavi „redak uvezen” ili „redak odbijen”. Pretplatnici reagiraju: sažetak (builder) i zapisnik aktivnosti (`AuditUserImportObserver`). Nova reakcija ne mijenja kod uvoza. |
