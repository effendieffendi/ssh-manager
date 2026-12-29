# Bezpieczeństwo i prywatność

## Granice zaufania

SSH Manager uruchamia `BvSsh.exe` z argumentami zbudowanymi z pól wpisu lub ścieżki profilu. Nie zapisuje hasła ani zawartości prywatnego klucza. Nazwa konta we wpisie ręcznym może być widoczna w XML i argumentach procesu. Profil Bitvise może nadal zawierać wcześniej zapamiętane dane po zmianie metody logowania.

- Chroń katalog programu i listę przed zapisem przez osoby trzecie. Pliki `Urzadzenia.xml` i `.bak` zawierają metadane połączeń, ścieżki oraz decyzje o zaufaniu. Nie pobieraj gotowej listy od obcych osób.
- Używaj zaufanych profili. Manager rozpoznaje wybrane nagłówki, ale nie kontroluje pełnej zawartości pliku. Może wykryć zmianę hosta lub portu, natomiast zmiana pozostałych ustawień pod tą samą ścieżką może nie wywołać kolejnego pytania. Profil może uruchamiać polecenia lub konfigurować przekierowania.
- Weryfikuj klucz serwera w Bitvise. Przy nieoczekiwanej zmianie odcisku wstrzymaj logowanie.
- Dostęp do odblokowanego agenta pozwala aplikacjom w sesji użytkownika zlecać podpisy. Blokuj Windows, kiedy odchodzisz. W razie potrzeby użyj **Re-encrypt** w Pageant. Zostaw przekazywanie agenta wyłączone, jeśli go nie potrzebujesz.
- Używaj testu portów wyłącznie dla własnych lub powierzonych urządzeń. Test działa bezpośrednio, poza ustawieniami proxy w Bitvise.

## Zgłaszanie błędów

Podaj wersję Windows, SSH Managera i Bitvise, kroki odtworzenia oraz oczekiwany i faktyczny wynik. Używaj fikcyjnych danych, np. `demo@example.org`. Sprawdź obrazy, logi i ścieżki. Nie załączaj list urządzeń, plików profili, kluczy, haseł ani zawartości `--check` z rzeczywistej instalacji.

Jeżeli luka umożliwia nieuprawniony dostęp, użyj prywatnego zgłoszenia w zakładce **Security**, o ile właściciel włączył tę funkcję. W przeciwnym razie poproś o prywatny kanał kontaktu bez publikowania szczegółów. W przypadku ujawnienia sekretu wycofaj go i zastąp nowym. Samo usunięcie pliku z bieżącej wersji Git nie usuwa starszych kopii.
