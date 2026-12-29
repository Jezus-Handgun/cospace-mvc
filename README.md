# CoSpace – rezerwacja sal konferencyjnych i coworkingu

Aplikacja webowa w architekturze **MVC** (ASP.NET Core MVC, .NET 10), która pozwala rezerwować sale konferencyjne,
salki spotkań, biurka coworkingowe i biura prywatne. Projekt semestralny z przedmiotu
*Programowanie aplikacji internetowych MVC*.

Rozszerzona dokumentacja projektu (wraz ze scenariuszem demonstracji) znajduje się w
[`docs/dokumentacja.md`](docs/dokumentacja.md).

## Funkcje

**Użytkownik**
- rejestracja i logowanie (ASP.NET Core Identity, rola `User`),
- katalog sal z filtrowaniem (typ, liczba osób, udogodnienia, wyszukiwanie, sortowanie),
- strona sali z kalendarzem dostępności (FullCalendar) – zaznaczenie wolnego przedziału przenosi do formularza,
- formularz rezerwacji: AJAX pobiera wolne godziny, oś czasu dnia, wybór godzin co 30 min, koszt liczony na żywo,
- „Moje rezerwacje”: nadchodzące, historia, kalendarz; edycja i anulowanie (CRUD),
- e-mail przy utworzeniu, zmianie i anulowaniu rezerwacji oraz przy decyzji administratora.

**Administrator** (osobny panel – Area `Admin`, rola `Admin`)
- dashboard: aktywne i oczekujące rezerwacje, przychód, obłożenie sal, wykresy (Chart.js), liczniki odświeżane przez API,
- zarządzanie salami (usługami) i słownikiem udogodnień – CRUD,
- terminy dostępności: dodawanie pojedynczo i generowanie hurtowe (zakres dat, dni tygodnia, godziny),
- zatwierdzanie / odrzucanie / anulowanie rezerwacji z komentarzem (zmiana statusu),
- **kolejka zatwierdzeń jako widok SPA** (JavaScript `fetch` + REST API, bez przeładowania strony),
- kalendarz wszystkich rezerwacji, lista użytkowników, rejestr wysłanych e-maili z podglądem.

## Technologie

| Obszar | Wykorzystanie |
|---|---|
| Wzorzec MVC | modele (`Models`), kontrolery (`Controllers`, `Areas/Admin/Controllers`), widoki Razor (`Views`) |
| ASP.NET Core MVC | routing konwencjonalny + obszary (Area), routing atrybutowy w API, filtry, ViewComponent |
| Entity Framework Core 10 | SQLite, relacje 1-N i N-N, migracje, dane startowe (seed) |
| Identity | logowanie, rejestracja, role `Admin` / `User`, blokada konta po 5 błędnych próbach |
| HTML + CSS | Bootstrap 5 + własny motyw (`wwwroot/css/site.css`), Bootstrap Icons |
| JavaScript | walidacja (jQuery Validation + własna), AJAX, oś czasu, podgląd na żywo, modale, SPA |
| Rozszerzenia | AJAX, FullCalendar, powiadomienia e-mail (SMTP), REST API + widok SPA |

## Uruchomienie

Wymagany **.NET SDK 10** (https://dotnet.microsoft.com/download).

```bash
cd CoSpace
dotnet restore
dotnet run
```

Aplikacja startuje pod adresem **http://localhost:5044**. Przy pierwszym uruchomieniu automatycznie:
1. tworzy bazę `CoSpace/App_Data/cospace.db` i stosuje migracje,
2. dodaje role `Admin` i `User`,
3. w środowisku `Development` dodaje konta demonstracyjne, sale, udogodnienia, terminy i przykładowe rezerwacje.

Konta demonstracyjne są przeznaczone wyłącznie do lokalnego środowiska deweloperskiego. W innych środowiskach aplikacja
nie tworzy domyślnego administratora ani użytkowników demonstracyjnych.

W Visual Studio 2026: otwórz `CoSpace.sln` i uruchom profil **http** (F5).

Aby zacząć od czystej bazy, usuń folder `CoSpace/App_Data` i uruchom aplikację ponownie.

### Konta demonstracyjne

| Rola | E-mail | Hasło |
|---|---|---|
| Administrator | `admin@cospace.pl` | `Admin123!` |
| Użytkownik | `jan.kowalski@example.com` | `User1234!` |
| Użytkownik | `anna.nowak@example.com` | `User1234!` |
| Użytkownik | `piotr.wisniewski@example.com` | `User1234!` |

### Migracje

Migracja `InitialCreate` jest w katalogu `CoSpace/Data/Migrations` i stosuje się automatycznie przy starcie.
Po zmianie modelu:

```bash
dotnet tool install --global dotnet-ef --version 10.0.16
dotnet ef migrations add NazwaZmiany --output-dir Data/Migrations
dotnet ef database update
dotnet ef migrations has-pending-model-changes
```

`InitialCreate` jest zgodna z bieżącym modelem EF Core — sprawdzenie `has-pending-model-changes` nie wykazuje zmian.

### E-maile

Domyślnie (pusty `Email:Smtp:Host` w `appsettings.json`) wiadomości zapisują się jako pliki `.eml`
w `CoSpace/App_Data/mail`, a ich podgląd jest w panelu admina → *Wysłane e-maile*.
Aby wysyłać prawdziwe e-maile, trzymaj konfigurację SMTP poza repozytorium w *User Secrets*:

```bash
cd CoSpace
dotnet user-secrets set "Email:Smtp:Host" "smtp.example.com"
dotnet user-secrets set "Email:Smtp:User" "login"
dotnet user-secrets set "Email:Smtp:Password" "haslo"
```

Projekt ma skonfigurowany `UserSecretsId`; wartości są zapisywane poza repozytorium, w magazynie
sekretów bieżącego użytkownika systemu.
Nie zapisuj poświadczeń SMTP w `appsettings.json`, plikach projektu ani w repozytorium. Bez konfiguracji SMTP
wiadomości trafiają do lokalnego katalogu `App_Data/mail`.

## Model danych

```mermaid
erDiagram
    AspNetUsers ||--o{ Reservations : "składa"
    Rooms ||--o{ Reservations : "dotyczy"
    Rooms ||--o{ Availabilities : "ma terminy"
    Rooms ||--o{ RoomAmenities : ""
    Amenities ||--o{ RoomAmenities : ""
    AspNetUsers ||--o{ AspNetUserRoles : ""
    AspNetRoles ||--o{ AspNetUserRoles : ""

    AspNetUsers {
        string Id PK
        string Email
        string FirstName
        string LastName
        string Company
        datetime CreatedAt
    }
    Rooms {
        int Id PK
        string Name UK
        string Description
        int Type "0 sala konf., 1 salka, 2 biurko, 3 biuro"
        int Capacity
        decimal PricePerHour
        string Location
        string Color
        bool IsActive
    }
    Amenities {
        int Id PK
        string Name UK
        string Icon
    }
    RoomAmenities {
        int AmenitiesId PK, FK
        int RoomsId PK, FK
    }
    Availabilities {
        int Id PK
        int RoomId FK
        datetime Start
        datetime End
    }
    Reservations {
        int Id PK
        int RoomId FK
        string UserId FK
        datetime Start
        datetime End
        int Attendees
        string Title
        string Notes
        string Status "Pending, Approved, Rejected, Cancelled"
        decimal TotalPrice
        string AdminComment
        datetime CreatedAt
        datetime UpdatedAt
    }
    EmailLogs {
        int Id PK
        string To
        string Subject
        string HtmlBody
        datetime CreatedAt
        string Channel
        bool Success
    }
```

Reguły biznesowe (`Services/ReservationService.cs`):
- rezerwacja musi mieścić się w jednym oknie dostępności sali i nie może nachodzić na rezerwację oczekującą lub zatwierdzoną,
- godziny co 30 min, od 30 min do 12 godz., najwyżej 90 dni do przodu, nie w przeszłości,
- liczba osób nie większa niż pojemność sali,
- zmiana terminu zatwierdzonej rezerwacji przywraca status *Oczekuje*,
- sali z historią rezerwacji nie można usunąć (relacja `Restrict`) – można ją dezaktywować.

## REST API

| Metoda | Adres | Opis | Dostęp |
|---|---|---|---|
| GET | `/api/rooms` | lista aktywnych sal | publiczny |
| GET | `/api/rooms/{id}/day?date=RRRR-MM-DD` | okna, zajęte i wolne przedziały w danym dniu | publiczny |
| GET | `/api/rooms/{id}/calendar` | zdarzenia FullCalendar dla sali | publiczny |
| GET | `/api/calendar/mine` | rezerwacje zalogowanego użytkownika | User |
| GET | `/api/my/reservations?scope=upcoming` | moje rezerwacje (JSON) | User |
| POST | `/api/my/reservations/{id}/cancel` | anulowanie | User |
| GET | `/api/calendar/all?roomId=` | wszystkie rezerwacje | Admin |
| GET | `/api/admin/reservations?status=Pending` | rezerwacje do kolejki | Admin |
| POST | `/api/admin/reservations/{id}/approve` | zatwierdzenie `{ "comment": "..." }` | Admin |
| POST | `/api/admin/reservations/{id}/reject` | odrzucenie `{ "comment": "..." }` | Admin |
| GET | `/api/admin/stats` | liczniki dashboardu | Admin |

Żądania POST wymagają nagłówka `RequestVerificationToken` (ochrona CSRF). Bez logowania API zwraca 401, a bez uprawnień 403.

## Struktura projektu

```
CoSpace/
├─ Areas/Admin/            panel administratora (kontrolery + widoki)
├─ Controllers/            Home, Account, Rooms, Reservations
│  └─ Api/                 kontrolery REST API
├─ Data/                   ApplicationDbContext, DbSeeder, Migrations
├─ Infrastructure/         formatowanie, rozszerzenia enumów, atrybuty walidacji
├─ Models/                 encje: AppUser, Room, Amenity, Availability, Reservation, EmailLog
├─ Services/               logika rezerwacji, decyzje admina, e-maile
├─ ViewComponents/         licznik oczekujących rezerwacji
├─ ViewModels/             modele formularzy i widoków
├─ Views/                  widoki Razor (layout, partiale, formularze)
└─ wwwroot/                CSS, JS, biblioteki (Bootstrap, FullCalendar, Chart.js, Bootstrap Icons)
```
