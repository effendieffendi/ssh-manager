# Budowanie i sprawdzanie projektu

## Narzędzia

Użyj PowerShell 7 na Windows x64 z .NET Framework 4.8 i WPF. Plik `build.ps1` korzysta z `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`. Do kompilacji i testów nie potrzebujesz Bitvise, PuTTY, serwera SSH, kluczy ani konfiguracji kont. Do rzeczywistego połączenia potrzebny jest Bitvise.

Uruchom polecenia w katalogu z `build.ps1`. Przed wykonaniem pobranych skryptów przejrzyj ich treść. Jeśli zasady komputera blokują skrypty, skorzystaj z procedury zatwierdzania w swojej organizacji.

| Polecenie | Wynik |
| --- | --- |
| `.\build.ps1` | Kompilacja do `bin\SSH-Manager.exe` |
| `.\build.ps1 -Test` | Kompilacja i testy w oddzielnym katalogu tymczasowym |
| `.\build.ps1 -Preview` | Jak wyżej, z aktualizacją obrazu `docs\preview.png` |
| `.\build.ps1 -Package` | Kompilacja, testy i paczka ZIP z sumą SHA-256 w `dist` |

Wersja archiwum pochodzi z pierwszych trzech pól `AssemblyVersion` w `src/Manager.cs`. Przed kolejnym wydaniem zaktualizuj również `docs/START.txt` oraz [historię zmian](../CHANGELOG.md). Kompilator i znaczniki czasu ZIP mogą zmienić sumy kolejnych kompilacji. Udostępniaj sumę dla dokładnie tego archiwum, które publikujesz.

## Struktura

| Plik | Rola |
| --- | --- |
| `src/Manager.cs` | Modele Device i Book, XML, odczyt nagłówka, uruchamianie Bitvise, test TCP i zdarzenia WPF |
| `src/Main.xaml`, `src/Edit.xaml` | Lista urządzeń i edytor |
| `src/Styles.xaml`, `src/terminal.ico` | Style i ikona |
| `examples/Urzadzenia.example.xml` | Dwa fikcyjne wpisy do testów. Nie zastępuj nimi własnej listy. |
| `tests/Tests.cs` | Testy kompilowane względem gotowego EXE |
| `scripts/New-PageantShortcut.ps1` | Opcjonalne tworzenie skrótu Pageanta |
| `.github/workflows/windows.yml` | Sprawdzenie kompilacji, testów i pakowania po push, w pull request oraz ręcznie |

## Co sprawdzają testy

Testy otwierają wyłącznie gniazdo TCP na pętli lokalnej. Sprawdzają argumenty SSH, SFTP i edytora, walidację, syntetyczny nagłówek 9.x, zapis XML z kopią, ładowanie widoków, filtrowanie i historię. Renderują widok WPF z danymi demonstracyjnymi bez otwierania sesji SSH. Nie wywołują automatycznego wyszukiwania profili. Prawidłowy wynik tej wersji kończy się komunikatem `PASS: 27`.

Aplikacja ma również tryb diagnostyczny `--check`. Korzysta on z lokalnej listy i wyszukuje profile, więc nie publikuj jego wyjścia. Workflow używa izolowanych testów.

## Kontrola ręczna przed wydaniem

1. Rozpakuj ZIP do pustego katalogu i sprawdź start oraz możliwość zapisania własnego wpisu.
2. Na swoim koncie testowym potwierdź host, port i login. Sprawdź osobno SSH i SFTP, a potem brak automatycznego logowania w edytorze profilu.
3. Dla Pageanta sprawdź faktyczną metodę w logu nowej sesji Bitvise. Samo otwarcie okna nie potwierdza użycia klucza.
4. Odśwież listę po zmianie profilu, sprawdź filtrowanie, menu zasobnika i zachowanie danych po ponownym uruchomieniu.
5. Obejrzyj podgląd przed zatwierdzeniem. Nie zastępuj go obrazem z prywatną listą urządzeń.
