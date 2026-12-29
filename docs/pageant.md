# Logowanie kluczem przez Pageant

**Cel** — po zalogowaniu do Windows Pageant wczytuje zaszyfrowany plik PPK. Przy pierwszym użyciu klucza podajesz frazę w oknie Pageanta. Agent może później podpisywać kolejne logowania do czasu zamknięcia procesu, usunięcia klucza lub ponownego zablokowania. Polityka serwera może wymagać dodatkowego uwierzytelnienia.

SSH Manager otwiera profil Bitvise. To Bitvise korzysta z Pageanta. Autostart ponownie wczytuje istniejący klucz przy logowaniu do Windows. Nie generuje kolejnych kluczy, nie zmienia serwera ani nie uruchamia ponownie zamkniętego agenta w trakcie sesji.

## 1. Przygotuj swój klucz

- Zainstaluj [PuTTY z Pageant i PuTTYgen](https://www.chiark.greenend.org.uk/~sgtatham/putty/latest.html). Użyj wersji obsługującej `--encrypted`.
- Jeśli masz już zaszyfrowany plik PPK i odpowiadający mu klucz publiczny zaakceptowany na serwerze, przejdź do punktu 2.
- W PuTTYgen możesz wygenerować klucz Ed25519, nadać mu rozpoznawalny komentarz i silną frazę. Zapisz prywatny plik `.ppk` w prywatnym katalogu poza repozytorium i zabezpiecz kopię zapasową.
- Administratorowi przekaż wyłącznie pojedynczy wiersz z pola **Public key for pasting into OpenSSH authorized_keys file**. Na własnym serwerze OpenSSH dopisz tę linię do `~/.ssh/authorized_keys` właściwego konta, zachowując istniejące wpisy. Sprawdź właściciela plików i uprawnienia. Typowo katalog `.ssh` ma tryb `700`, a plik `600`.
- Pozostaw działającą sesję otwartą do czasu sprawdzenia nowego logowania. Nie wyłączaj awaryjnego dostępu w ramach tego testu.

## 2. Połącz Pageant i Bitvise

1. Uruchom Pageant. W menu ikony obok zegara wybierz **Add Key (encrypted)** i własny zaszyfrowany PPK.
2. Uruchom Bitvise i otwórz swój profil. W **Login → Client key manager** odszukaj klucz po komentarzu i odcisku. Numer pozycji PuTTY może się zmienić po zmianie kolejności kluczy.
3. W **Login** ustaw **Initial method → publickey** i w **Client key** wybierz odpowiedni wpis **PuTTY**. Do zwykłego logowania nie potrzeba przekazywać agenta na serwer.
4. Kliknij **Log in** i sprawdź odcisk klucza serwera. Jeśli Pageant pyta o frazę, najpierw kliknij jego okno i dopiero wtedy ją wpisz.
5. Sprawdź w logu akceptację właściwego klucza, podpis i komunikat `Authentication completed`. Zapisz profil przez **Save profile**. Przy pytaniu o ochronę poufnych danych wybierz **The current Windows user only**.
6. Uruchom nową sesję z listy SSH Managera i osobno sprawdź **SFTP**. Jeśli Bitvise ostrzega o istniejącej sesji, upewnij się, że testujesz nowe logowanie.

## 3. Opcjonalny start po zalogowaniu do Windows

Pomiń ten krok, jeśli masz już działający skrót do tego klucza. W PowerShell 7 przejdź do katalogu rozpakowanego wydania lub repozytorium. Dostosuj nazwę pliku. Pierwsze polecenie skryptu pokazuje plan bez zapisu, drugie tworzy skrót dla bieżącego użytkownika.

```powershell
$key = Join-Path $HOME '.ssh\demo.ppk'
.\scripts\New-PageantShortcut.ps1 -KeyPath $key -WhatIf
.\scripts\New-PageantShortcut.ps1 -KeyPath $key
```

Dla niestandardowej instalacji podaj parametr `-PageantPath` ze ścieżką do zaufanego `pageant.exe`. Skrypt nie sprawdza, czy plik jest zaszyfrowany. Sprawdź to wcześniej w PuTTYgen. Skrypt tworzy tylko `SSH Manager - Pageant.lnk` i odmawia nadpisania istniejącego skrótu. Użyj parametru `-Destination`, jeśli chcesz najpierw utworzyć go w innym istniejącym folderze.

**Wariant ręczny** — naciśnij Win+R, wpisz `shell:startup` i utwórz skrót do Pageanta. Przykładowy element docelowy po dostosowaniu obu ścieżek wygląda tak

```text
"C:\Program Files\PuTTY\pageant.exe" --encrypted "D:\Klucze\demo.ppk"
```

Po następnym zalogowaniu sprawdź w Pageant listę kluczy. Aby cofnąć autostart, usuń wyłącznie utworzony skrót z `shell:startup`. Usunięcie skrótu nie wyładowuje klucza z działającego agenta.

## Gdy nadal pojawia się pytanie o hasło

- **Pageant prosi o frazę** — to oczekiwane przy pierwszym użyciu po uruchomieniu lub ponownym zaszyfrowaniu w pamięci. Sprawdź, czy Pageant nadal działa i widzi klucz.
- **Bitvise prosi o hasło konta** — sprawdź login, profil przypisany w managerze, metodę `publickey`, pozycję PuTTY i wpis klucza publicznego na serwerze. Jeśli serwer wymaga drugiego składnika, zachowaj tę konfigurację.
- **Timeout przed logowaniem** — najpierw sprawdź dostępność serwera. Zmiana klucza nie pomoże, dopóki klient nie nawiąże połączenia TCP.
- **Utrata klucza prywatnego** — usuń odpowiadający mu wpis publiczny ze wszystkich właściwych kont i skonfiguruj nową parę.

Źródła producentów — [Bitvise i agenty uwierzytelniania](https://bitvise.com/ssh-client-putty-openssh-auth-agents) · [Pageant, opcje wiersza poleceń i odroczone odszyfrowanie](https://the.earth.li/~sgtatham/putty/latest/htmldoc/Chapter9.html).
