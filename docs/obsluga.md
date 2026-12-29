# Instalacja i obsługa

## Przygotowanie

SSH Manager to aplikacja WPF dla Windows. Do logowania wymaga [Bitvise SSH Client](https://bitvise.com/ssh-client-download). Sprawdzona konfiguracja to Windows 11 x64 z .NET Framework 4.8 i Bitvise 9.69. Pageant jest opcjonalny.

Rozpakuj wydanie do prywatnego katalogu z prawem zapisu, np. `%LOCALAPPDATA%\SSH-Manager`. Otwórz `SSH-Manager.exe` jako zwykły użytkownik. Przy instalacji z wydania nie trzeba uruchamiać skryptu kompilacji. Przy pierwszym starcie aplikacja tworzy `Urzadzenia.xml` i szuka lokalnych profili. Nie loguje się samodzielnie do znalezionych hostów.

## Dwa sposoby dodawania urządzeń

### Mam profil Bitvise

1. Sprawdź, czy serwer jest na liście. W razie potrzeby kliknij ikonę odświeżania obok wyszukiwarki.
2. Użyj **Wczytaj profil**, jeśli plik znajduje się gdzie indziej. Można wskazać kilka plików `.tlp` i `.bscp`.
3. Wybierz **⋯ → Edytuj urządzenie**, aby zmienić nazwę lub grupę. Host, port i login należą do profilu. Zmienisz je przez **⋯ → Edytuj profil w Bitvise…** i **Save profile**.
4. Po powrocie do listy użyj odświeżania. Przed potwierdzeniem otwarcia sprawdź ścieżkę i adres. Potwierdzenie nie weryfikuje tożsamości serwera.

Program sprawdza bez podkatalogów folder systemowy Dokumenty, jego podfolder `SSH`, folder `C:\SSH` i katalog `Profile` obok pliku EXE. Automatycznie dodaje tylko rozpoznane nagłówki Bitvise 9.x. Ręcznie wskazany profil z nierozpoznanym nagłówkiem może działać w Bitvise. Wtedy zobaczysz „Według profilu”, pytanie przy każdym uruchomieniu i brak testu TCP.

### Znam tylko adres i login

1. Wybierz **Dodaj urządzenie**. Podaj własną nazwę i grupę, adres IP lub nazwę DNS bez prefiksu `ssh://`, port od 1 do 65535 i login.
2. Wybierz **Zapisz**, potem **SSH**. Hasło wpisz w oknie Bitvise.
3. Aby zapisać ustawienia klienta, wybierz **⋯ → Skonfiguruj w Bitvise…**. Ustaw metodę logowania i użyj **Save profile as** w Bitvise.
4. W managerze wybierz **⋯ → Edytuj urządzenie → Wybierz…** i przypisz nowy profil. Jeśli powstał drugi wpis, sprawdź nazwy przed połączeniem wpisów.

Przycisk **×** w edytorze odłącza profil. Uzupełnij wtedy login ręcznie. **Usuń z listy** pozostawia plik na dysku i zapamiętuje ukrytą ścieżkę. Ponownie dodasz ją przez **Wczytaj profil**.

## Nawigacja

| Akcja | Wynik |
| --- | --- |
| Ctrl+F | Przejście do wyszukiwarki |
| Strzałka w dół w polu wyszukiwania | Przejście do wybranego wyniku |
| Esc | Wyczyszczenie tekstu wyszukiwania |
| Enter lub dwuklik wiersza | Terminal SSH |
| F5 | Bezpośredni test TCP dla widocznych adresów |
| ⋯ → Kopiuj adres | Kopia hosta bez numeru portu |
| Ukryj obok zegara | Dwuklik ikony przywraca okno, prawy przycisk pokazuje do 12 wpisów |

**Ostatnie** pokazuje uruchomienia Bitvise, również gdy logowanie się nie powiodło. Zakończenie managera pozostawia otwarte sesje Bitvise. Drugi egzemplarz managera w tej samej sesji Windows nie otworzy dodatkowego okna.

## Aktualizacja i przywracanie danych

Zamknij program, również w zasobniku. Zachowaj osobną kopię `Urzadzenia.xml`, `Urzadzenia.xml.bak` i własnych profili. Podmień program, pozostawiając listę i profile na miejscu. W razie uszkodzenia XML zachowaj uszkodzony plik pod inną nazwą i skopiuj poprawny `Urzadzenia.xml.bak` jako `Urzadzenia.xml`. Kopia zawiera poprzedni zapis i może zostać zastąpiona przy kolejnym starcie.

XML przechowuje ścieżki do profili. Po zmianie komputera przypisz je ponownie i sprawdź dostępność kluczy. Dane chronione dla konkretnego użytkownika Windows mogą wymagać ponownego ustawienia.

## Rozwiązywanie problemów

| Objaw | Co sprawdzić |
| --- | --- |
| Nie znaleziono Bitvise | Aplikacja szuka `Bitvise SSH Client\BvSsh.exe` w Program Files (x86) oraz Program Files. Sprawdź instalację i ponownie uruchom manager. |
| Błąd zapisu listy | Przenieś program z listą do własnego katalogu z prawem zapisu. |
| Brak dostępu lub 10060 | Sprawdź adres, port, zasilanie serwera, trasę lub VPN i dostęp do usługi SSH. Test TCP omija proxy z profilu. |
| Port otwarty, ale brak logowania | Test potwierdza tylko odpowiedź TCP. Sprawdź konto, klucz i log Bitvise. |
| Bitvise zgłasza aktywne połączenie | Sprawdź wcześniejszą sesję w zasobniku. Przed wylogowaniem zakończ transfery. |
| Ponowne pytanie o hasło | Rozróżnij hasło konta i frazę klucza. Zobacz [diagnostykę Pageanta](pageant.md). |
| Odcisk serwera się zmienił | Przerwij połączenie i potwierdź zmianę niezależnym kanałem u administratora. |
