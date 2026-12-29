# SSH Manager

**Terminal SSH i SFTP z jednej listy urządzeń w Windows.** Wpisz fragment nazwy, wybierz serwer i naciśnij Enter. SSH Manager uruchomi Bitvise SSH Client z właściwym profilem. Przycisk **SFTP** obok tego samego wpisu otworzy okno transferu plików.

[Instalacja i obsługa](docs/obsluga.md) · [Klucze SSH i Pageant](docs/pageant.md) · [Budowanie i testy](docs/rozwoj.md) · [Bezpieczeństwo](SECURITY.md)

![Polski interfejs SSH Managera. Po lewej są grupy, a przy każdym serwerze przyciski SSH i SFTP.](docs/preview.png)

*Widok demonstracyjny z fikcyjnymi urządzeniami. Paczka do uruchomienia nie zawiera gotowej listy serwerów.*

## Pierwsze połączenie

1. Zainstaluj [Bitvise SSH Client](https://bitvise.com/ssh-client-download) w domyślnym katalogu. Środowisko sprawdzone z aplikacją to Windows 11 x64, .NET Framework 4.8 i Bitvise 9.69.
2. W sekcji **Releases** pobierz archiwum kończące się na `-windows.zip`. Rozpakuj je do własnego katalogu z prawem zapisu i otwórz `SSH-Manager.exe`. Jeśli masz tylko kod źródłowy, skorzystaj z [instrukcji kompilacji](#kompilacja).
3. Masz profil Bitvise? Wybierz **Wczytaj profil** i wskaż własny plik `.tlp` lub `.bscp`. Część profili z Dokumentów pojawi się automatycznie.
4. Bez profilu wybierz **Dodaj urządzenie**, wpisz nazwę, host, port i login, po czym kliknij **Zapisz**.
5. Otwórz **SSH**. Przy pierwszym połączeniu porównaj odcisk klucza serwera z wartością uzyskaną od administratora niezależnym kanałem. Uwierzytelnienie obsługuje Bitvise.

## Codzienna praca

| Cel | Jak to zrobić |
| --- | --- |
| Znajdź serwer | Ctrl+F, potem nazwa, adres, grupa lub nazwa pliku profilu |
| Uruchom terminal | Enter, dwuklik lub przycisk **SSH** |
| Prześlij plik | **SFTP** przy wybranym urządzeniu |
| Sprawdź dostępność | F5 sprawdza porty TCP widocznych wpisów bez logowania |
| Wróć do serwera | **Ostatnie** lub menu ikony obok zegara |
| Otwieraj sesje bez wielokrotnego wpisywania hasła konta | [Skonfiguruj klucz i Pageant](docs/pageant.md) |

## Gdzie trafiają dane

Aplikacja zapisuje listę w `Urzadzenia.xml` obok programu. Wpisy ręczne mogą zawierać jawne loginy. Przy profilach zapisywane są m.in. ścieżki do plików, adresy i historia uruchomień. Hasła i klucze obsługują Bitvise oraz wybrany agent.

**Trzymaj katalog roboczy aplikacji poza repozytorium.** Nie wysyłaj plików XML z urządzeniami, kopii, profili ani kluczy do publicznych zgłoszeń. Otwieraj tylko zaufane profile, bo mogą uruchamiać polecenia po zalogowaniu.

## Kompilacja

Uruchom PowerShell 7 w katalogu repozytorium na Windows x64 z kompilatorem .NET Framework 4.x.

```powershell
.\build.ps1 -Test
.\bin\SSH-Manager.exe
```

Skrypt używa systemowego kompilatora C# i bibliotek WPF. Nie pobiera pakietów NuGet. Polecenie `.\build.ps1 -Package` sprawdza projekt i tworzy w `dist` archiwum wydania oraz plik SHA-256. [Instrukcja publikacji na GitHubie](docs/publikacja.md).

## Licencja

[MIT](LICENSE) © 2026 effendi. SSH Manager jest niezależnym projektem. Bitvise SSH Client i PuTTY są instalowane oddzielnie i mają własne licencje.
