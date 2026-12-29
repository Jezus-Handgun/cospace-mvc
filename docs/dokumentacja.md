# CoSpace — dokumentacja projektu

**System rezerwacji sal konferencyjnych i przestrzeni coworkingowej**  
Projekt semestralny · ASP.NET Core MVC · .NET 10 · Entity Framework Core · SQLite

> Dokument przygotowano z myślą o eksporcie do PDF. Podział na rozdziały i znaczniki `\newpage`
> pomagają uzyskać dokument o objętości około 8 stron. Pola na zrzuty ekranu należy uzupełnić
> obrazami z uruchomionej aplikacji.

\newpage

## 1. Cel i zakres projektu

CoSpace jest aplikacją internetową, która obsługuje rezerwacje sal konferencyjnych, małych salek
spotkań, biurek coworkingowych i prywatnego biura. Łączy katalog przestrzeni, dostępność terminów,
obsługę rezerwacji i panel administracyjny. Użytkownik może znaleźć miejsce według typu, pojemności
i wyposażenia, zobaczyć jego cenę oraz dostępne godziny, a następnie poprosić o rezerwację.
Administrator zarządza katalogiem, oknami dostępności i decyzjami dotyczącymi rezerwacji.

Głównym celem jest pokazanie współpracy elementów typowej aplikacji ASP.NET Core MVC:
kontrolerów, modeli domenowych, widoków Razor i częściowych widoków, walidacji formularzy,
Entity Framework Core, SQLite oraz ASP.NET Core Identity. Doświadczenie użytkownika uzupełniają
JavaScript, Bootstrap, FullCalendar i wybrane wywołania AJAX. REST API udostępnia dane kalendarzy,
sal i rezerwacji, a kolejka decyzji administratora działa jak mały widok SPA.

Rezerwacja nie jest automatycznie potwierdzona. Po wysłaniu formularza otrzymuje status
`Pending` (oczekuje), blokuje termin przed innymi rezerwacjami, a administrator może ją zatwierdzić
lub odrzucić. Taki model pokazuje różnicę między zgłoszeniem użytkownika a decyzją operatora.
Statusy wraz z historią pozwalają też zachować ślad anulowań i decyzji.

**Zakres demonstracyjny:** aplikacja służy do prezentacji i nauki. Konta oraz przykładowe dane
powstają w środowisku `Development`; nie należy używać ich haseł w rzeczywistym wdrożeniu.
Obsługa SMTP jest konfigurowana poza repozytorium, a w trybie bez SMTP wiadomości zapisują się lokalnie.

**Miejsce na zrzut ekranu:** strona główna lub katalog sal.  
**Podpis:** _Rysunek 1. Strona startowa CoSpace z katalogiem dostępnych przestrzeni._

\newpage

## 2. Moduły i architektura MVC

Projekt jest podzielony według odpowiedzialności. `Models` zawiera encje, m.in. `Room`,
`Availability`, `Reservation` i `Amenity`. `Data` zawiera `ApplicationDbContext`, migracje i
`DbSeeder`. `Controllers` obsługuje publiczny katalog, logowanie i rezerwacje, a
`Areas/Admin/Controllers` oddziela funkcje administratora. `ViewModels` definiuje dane wejściowe
i wyjściowe widoków bez wiązania formularzy bezpośrednio z encjami bazy. `Services` skupia reguły
rezerwacji, decyzje administracyjne, generowanie dostępności i powiadomienia.

Typowe żądanie MVC przechodzi przez routing ASP.NET Core do akcji kontrolera. Kontroler otrzymuje
serwisy przez dependency injection, pobiera dane przez EF Core, sprawdza poprawność modelu i
zwraca widok Razor albo przekierowanie. Widok renderuje HTML z layoutem i partialami. Pliki
JavaScript w `wwwroot` obsługują m.in. walidację po stronie przeglądarki, wyliczenie ceny,
dynamiczny wybór godzin i pobieranie dostępności.

Wspólny `_Layout` prezentuje nawigację oraz komunikaty, a partiale współdzielą elementy takie jak
alerty, karty sal czy oznaczenia statusów. Panel administratora ma oddzielny layout i adresy
z prefiksem `/Admin`. Konwencjonalne trasy MVC obsługują strony, a routing atrybutowy `/api/...`
obsługuje JSON. Widoki kalendarza korzystają z FullCalendar; panel kolejki zatwierdzeń aktualizuje
listę przez `fetch`, bez pełnego przeładowania strony.

**Warstwy w skrócie:**

1. **Przeglądarka:** formularz HTML, Bootstrap, JavaScript i token anty-CSRF.
2. **ASP.NET Core:** routing, Identity, autoryzacja, wiązanie i walidacja danych.
3. **Logika aplikacji:** `ReservationService`, `ReservationDecisionService` oraz powiadomienia.
4. **Dane:** `ApplicationDbContext`, EF Core, migracje i baza SQLite.

**Miejsce na zrzut ekranu:** formularz rezerwacji z kalendarzem i dynamiczną ceną.  
**Podpis:** _Rysunek 2. Formularz MVC korzystający z danych o dostępności pobieranych przez AJAX._

\newpage

## 3. Model danych

Encje aplikacyjne uzupełniają tabele Identity. Jedna sala ma wiele okien dostępności i wiele
rezerwacji. Użytkownik może utworzyć wiele rezerwacji. Sale i udogodnienia łączy relacja wiele-do-wielu
przez tabelę `RoomAmenities`. Rejestr `EmailLogs` zapisuje kanał i wynik próby wysłania powiadomienia.
Klucze obce i indeksy są deklarowane w modelu EF Core, a ich schemat tworzy migracja `InitialCreate`.

```mermaid
erDiagram
    AspNetUsers ||--o{ Reservations : "składa"
    Rooms ||--o{ Reservations : "dotyczy"
    Rooms ||--o{ Availabilities : "ma"
    Rooms ||--o{ RoomAmenities : "łączy"
    Amenities ||--o{ RoomAmenities : "łączy"
    AspNetRoles ||--o{ AspNetUserRoles : "przypisuje"
    AspNetUsers ||--o{ AspNetUserRoles : "posiada"

    AspNetUsers {
        string Id PK
        string Email
        string FirstName
        string LastName
        string Company
    }
    AspNetRoles {
        string Id PK
        string Name
    }
    Rooms {
        int Id PK
        string Name UK
        string Description
        int Type
        int Capacity
        decimal PricePerHour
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
        string Status
        decimal TotalPrice
    }
    EmailLogs {
        int Id PK
        string To
        string Subject
        datetime CreatedAt
        string Channel
        bool Success
    }
```

Ważne reguły relacji: usunięcie sali z historią rezerwacji jest blokowane (`Restrict`), natomiast
jej dostępność jest usuwana kaskadowo razem z salą. Usunięcie użytkownika usuwa jego rezerwacje.
Unikalne indeksy chronią przed powtórzeniem nazwy sali i udogodnienia.

Przy pierwszym uruchomieniu `DbSeeder` stosuje migracje. Role `Admin` i `User` tworzone są w każdej
instancji. Konta demonstracyjne oraz przykładowe sale, dostępności i rezerwacje są dodawane tylko
w środowisku deweloperskim i tylko przy pustym katalogu sal.

**Miejsce na zrzut ekranu:** diagram ERD wygenerowany z Mermaid lub narzędzia bazodanowego.  
**Podpis:** _Rysunek 3. Relacje pomiędzy użytkownikami, salami, dostępnością i rezerwacjami._

\newpage

## 4. Przepływ tworzenia rezerwacji

Poniższy opis można wykorzystać podczas obrony projektu.

1. Zalogowany użytkownik otwiera szczegóły sali i wybiera dzień. JavaScript pobiera dostępne,
   zajęte i wolne przedziały z `/api/rooms/{id}/day`. Kalendarz pomaga wybrać termin, ale nie jest
   źródłem prawdy — reguły są sprawdzane ponownie na serwerze.
2. Formularz wysyła `POST /Reservations/Create`. ASP.NET Core wiąże pola z
   `ReservationFormViewModel`. Atrybuty DataAnnotations i `IValidatableObject` kontrolują m.in.
   wymagane pola, format godziny i logiczną kolejność początku oraz końca. Globalny filtr sprawdza
   token antyforgery.
3. `ReservationsController.Create` odrzuca formularz, jeśli `ModelState` jest niepoprawny. W
   przeciwnym razie wywołuje `ReservationService.ValidateAsync`. Serwis sprawdza aktywność sali,
   przyszłość terminu, limit 90 dni, sloty 30-minutowe, czas trwania, pojemność, jedno okno
   dostępności oraz konflikt z rezerwacją `Pending` lub `Approved`.
4. Po przejściu walidacji kontroler wylicza koszt po stronie serwera jako stawkę godzinową razy
   długość terminu. Nie ufa kwocie z przeglądarki. Ustawia identyfikator bieżącego użytkownika,
   status `Pending` i czas utworzenia.
5. EF Core śledzi nową encję i `SaveChangesAsync` zapisuje ją do SQLite. Kontroler uruchamia
   `NotificationService`, a następnie przekierowuje do szczegółów utworzonej rezerwacji.
6. Szczegóły są pobierane dla właściciela albo administratora. W razie błędu użytkownik dostaje
   formularz z komunikatem walidacyjnym zamiast zapisu.

Walidacja w przeglądarce ułatwia korzystanie z formularza, ale o bezpieczeństwie i spójności
decyduje walidacja serwerowa. `ReservationService` jest współdzielony przez interfejs MVC i API,
dzięki czemu dostępność oraz logika rezerwacji nie zależą od konkretnego widoku.

**Miejsce na zrzut ekranu:** wynik wysłania rezerwacji ze statusem „Oczekuje”.  
**Podpis:** _Rysunek 4. Szczegóły rezerwacji po zapisie i przekazaniu do decyzji administratora._

\newpage

## 5. Funkcje użytkownika i administratora

**Użytkownik** może przeglądać aktywne sale, filtrować je i czytać ich opisy, ceny oraz wyposażenie.
Po zalogowaniu może wysłać rezerwację, przeglądać własną listę, sprawdzać szczegóły, edytować
przyszłe aktywne rezerwacje i je anulować. Zmiana sali lub terminu ponownie ustawia status na
`Pending`, ponieważ administrator musi ocenić nowy termin. Cudze rezerwacje nie pojawiają się w
liście użytkownika; wejście po identyfikatorze do szczegółów jest zabronione.

**Administrator** pracuje w obszarze `/Admin`, chronionym atrybutem
`[Authorize(Roles = Roles.Admin)]` na wspólnej klasie bazowej kontrolerów. Dashboard pokazuje
podstawowe statystyki. Panel umożliwia CRUD sal i udogodnień, dodawanie pojedynczych okien oraz
hurtowe generowanie dostępności, podgląd kalendarza, decyzje o rezerwacji, listę użytkowników
i rejestr powiadomień. Usunięcie sali z historią jest blokowane, dlatego można ją dezaktywować.

Rezerwacje mają cztery statusy: `Pending`, `Approved`, `Rejected` i `Cancelled`. W oczekiwaniu
oraz po zatwierdzeniu termin jest zajęty. Administrator może zatwierdzić tylko oczekującą,
przyszłą rezerwację i nie może zatwierdzić konfliktu z inną zatwierdzoną rezerwacją.
Decyzję można uzupełnić komentarzem, który jest pokazany użytkownikowi i uwzględniony w e-mailu.

Powiadomienia używają `IEmailService`. Przy pustym hoście SMTP usługa zapisuje pliki `.eml` do
`App_Data/mail` i tworzy wpis `EmailLogs`. Jeśli wystąpi błąd wysyłki, jest logowany, a rezerwacja
pozostaje zapisana; status wiadomości jest dostępny w logu.

**Miejsce na zrzut ekranu:** panel administratora z kolejką oczekujących.  
**Podpis:** _Rysunek 5. Administrator przegląda zgłoszenia i podejmuje decyzję bez opuszczania kolejki._

\newpage

## 6. API, walidacja i bezpieczeństwo dostępu

Publiczne `GET /api/rooms` udostępnia aktywne sale, a endpoint dnia zwraca jedynie przedziały
czasowe i parametry potrzebne formularzowi. `/api/calendar/mine` oraz `/api/my/reservations`
wymagają logowania i filtrują rekordy po identyfikatorze zalogowanego użytkownika. Endpointy
`/api/admin/...` i `/api/calendar/all` wymagają roli `Admin`. API zwraca kody 401 i 403 zamiast
przekierowań HTML.

Zmiany przez `POST` są chronione tokenem antyforgeryjnym w nagłówku
`RequestVerificationToken`; widoki pobierają go i wysyłają w żądaniach `fetch`. Dane wejściowe
wiążą się do ViewModeli, a nie do encji, a pola właściciela i ceny są ustawiane po stronie serwera.
Adres powrotu po logowaniu i powrocie do panelu jest sprawdzany funkcją `Url.IsLocalUrl`.

Każda akcja szczegółów użytkownika sprawdza właściciela rezerwacji. API użytkownika używa
identyfikatora bieżącego użytkownika również w zapytaniu pobierającym rezerwację do anulowania.
Panel administratora jest chroniony na poziomie klasy bazowej, a endpointy REST administratora
mają osobną deklarację roli. Publiczne wykluczenie rezerwacji w API dostępności respektuje tylko
identyfikator rezerwacji należący do bieżącego użytkownika.

Hasła SMTP nie mogą być zapisane w repozytorium. Projekt ma skonfigurowany `UserSecretsId`. Poświadczenia konfiguruje się przez
`dotnet user-secrets` w środowisku lokalnym albo przez bezpieczny magazyn sekretów wdrożenia.
Pliki bazy i skrzynki e-mail są pod `App_Data`, które jest wykluczone z Git. Domyślne konta
demonstracyjne są ograniczone do `Development`.

**Miejsce na zrzut ekranu:** komunikat odmowy dostępu dla użytkownika bez roli Admin.  
**Podpis:** _Rysunek 6. Panel administratora jest niedostępny dla zwykłego użytkownika._

\newpage

## 7. Uruchomienie i scenariusz demo (do 5 minut)

Wymagany jest .NET SDK 10. W katalogu głównym repozytorium:

```powershell
dotnet restore CoSpace.sln
dotnet build CoSpace.sln
dotnet run --project CoSpace\CoSpace.csproj
```

Profil `http` uruchamia aplikację na `http://localhost:5044` w środowisku `Development`.
Pierwsze uruchomienie tworzy bazę, stosuje migracje i dodaje dane demo. Przykładowe konta są
wymienione w README i nie są tworzone w innym środowisku. Dla prawdziwego SMTP ustaw w projekcie
`CoSpace` wartości `Email:Smtp:Host`, `Email:Smtp:User` i
`Email:Smtp:Password`.

**Scenariusz prezentacji — 4 min 45 s:**

| Czas      | Działanie                                                                                       |
| --------- | ----------------------------------------------------------------------------------------------- |
| 0:00–0:35 | Pokaż stronę startową, opisz cel: rezerwacja sal i przestrzeni coworkingowej.                   |
| 0:35–1:15 | Otwórz katalog, pokaż filtrowanie sal według typu, pojemności lub wyposażenia.                  |
| 1:15–2:15 | Zaloguj się jako użytkownik, wybierz salę, termin i liczbę osób; pokaż dostępne godziny i cenę. |
| 2:15–2:50 | Wyślij rezerwację, pokaż status „Oczekuje” oraz stronę „Moje rezerwacje”.                       |
| 2:50–3:50 | Zaloguj się jako administrator, otwórz kolejkę, zatwierdź lub odrzuć oczekującą rezerwację.     |
| 3:50–4:20 | Pokaż dashboard lub kalendarz i wyjaśnij CRUD sal oraz zarządzanie dostępnością.                |
| 4:20–4:45 | Podsumuj walidację konfliktów, role Identity i zapis do SQLite.                                 |

Przed demonstracją warto wybrać salę i wolny termin z wyprzedzeniem. Gdy seedowane dane są już
zmienione, można odtworzyć bazę demonstracyjną po wcześniejszym zachowaniu potrzebnych danych;
lokalny plik bazy znajduje się w ignorowanym przez Git `CoSpace/App_Data`.

\newpage

## 8. Weryfikacja i miejsca na zrzuty

Poniższe wyniki zebrano po uruchomieniu projektu na SDK 10.0.405, z bazami SQLite testowymi
utworzonymi poza repozytorium. EF CLI 10.0.16 zgłosił: **No changes have been made to the model
since the last migration.** Migracja `InitialCreate` została zastosowana na pustej bazie i nie
wymagała regenerowania.

| Sprawdzenie                                      | Wynik                                                                                                    |
| ------------------------------------------------ | -------------------------------------------------------------------------------------------------------- |
| `dotnet restore CoSpace.sln`                     | powodzenie, bez ostrzeżeń                                                                                |
| `dotnet build CoSpace.sln --no-restore`          | powodzenie, 0 ostrzeżeń i błędów                                                                         |
| `dotnet ef migrations has-pending-model-changes` | model zgodny z `InitialCreate`                                                                           |
| Start na pustej bazie w Development              | migracja zastosowana, 7 sal w danych demo, API zwróciło HTTP 200                                         |
| Start na pustej bazie poza Development           | migracja zastosowana, API sal zwróciło pustą listę; brak kont demo i ich haseł na ekranie logowania      |
| Tworzenie i nakładanie rezerwacji                | pierwsza rezerwacja została zapisana, ponowna próba tego samego terminu została odrzucona                |
| Termin z przeszłości                             | formularz rezerwacji zwrócił komunikat walidacyjny, zapis nie nastąpił                                   |
| User: rejestracja, edycja i anulowanie           | rejestracja utworzyła konto roli User; edycja i anulowanie własnej rezerwacji zakończyły się powodzeniem |
| Dostęp User do Admin i cudzej rezerwacji         | API Admin zwróciło HTTP 403; strony pokazały „Brak dostępu”, bez danych rezerwacji                       |
| Panel Admin i decyzje                            | dashboard i kolejka działały; zatwierdzenie i odrzucenie zwróciły HTTP 200                               |
| Wykryte podatne pakiety NuGet                    | brak po aktualizacji do wersji 10.0.16                                                                   |
