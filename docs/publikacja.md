# Publikacja na GitHubie

Proponowana nazwa repozytorium to `ssh-manager`. Krótki opis do pola **About** możesz skopiować poniżej.

> Menedżer połączeń SSH i SFTP dla Windows. Profile Bitvise, grupy urządzeń, wyszukiwarka i obsługa kluczy przez Pageant.

Tematy — `windows`, `wpf`, `csharp`, `ssh`, `sftp`, `bitvise`, `pageant`.

## Pierwsze wysłanie kodu

1. Rozpakuj archiwum ze źródłami w nowym folderze. Otwórz PowerShell 7 w katalogu, w którym są `README.md` i `build.ps1`. Nie używaj katalogu z własną listą urządzeń.
2. Utwórz na GitHubie puste repozytorium. Wybierz widoczność. Pomiń automatyczne dodawanie README, licencji i pliku .gitignore, bo są w zestawie.
3. Jeśli chcesz sprawdzić wydanie lokalnie, wykonaj `.\build.ps1 -Package`. Do repozytorium dodaj tylko pliki z listy poniżej. Użycie Git pozwala uwzględnić ukryty katalog workflow.

```powershell
git init -b main
git add -- .gitattributes .gitignore .github README.md LICENSE CHANGELOG.md SECURITY.md build.ps1 docs examples scripts src tests
git status --short
git diff --cached --stat
git diff --cached --check
```

Przejrzyj listę i zawartość zmian. Nie powinno być żadnego prywatnego XML, profilu, pliku klucza, skrótu, EXE, ZIP ani katalogów bin i dist. Jeśli wszystko się zgadza, wykonaj poniższe polecenia. Wklej adres HTTPS pustego repozytorium, gdy pojawi się pytanie. Nie umieszczaj tokenu w adresie.

```powershell
$remote = Read-Host 'Adres HTTPS repozytorium z GitHuba'
git commit -m "SSH Manager 1.0.0"
git remote add origin $remote
git push -u origin main
```

Sprawdź widok README, obraz interfejsu i wynik zadania **Windows** w zakładce **Actions**. Workflow wykonuje testy i sprawdza pakowanie. Publikacja wydania pozostaje ręczna.

## Wydanie v1.0.0

1. Przejdź do **Releases → Draft a new release**. Utwórz tag `v1.0.0` dla sprawdzonego commitu i ustaw tytuł `SSH Manager 1.0.0`.
2. Skopiuj opis z [CHANGELOG.md](../CHANGELOG.md). Dołącz jako zasoby parę `SSH-Manager-1.0.0-windows.zip` i `SSH-Manager-1.0.0-windows.zip.sha256`. Użyj gotowej pary albo dwóch plików z jednego uruchomienia skryptu.
3. Zapisz szkic, sprawdź pliki, a następnie opublikuj wydanie. GitHub przygotowuje dodatkowe archiwa kodu źródłowego automatycznie.

### Kontrola pobranego wydania

W katalogu z pobranym archiwum i odpowiadającą mu sumą wykonaj w PowerShell

```powershell
$zip = 'SSH-Manager-1.0.0-windows.zip'
$expected = ((Get-Content -LiteralPath "$zip.sha256" -Raw).Trim() -split '\s+')[0]
$actual = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
if ($actual -ne $expected) { throw 'Błędna suma SHA-256' }
'Zgodna suma SHA-256'
```

Ta kontrola wykrywa różnicę względem dołączonej sumy. Wydanie nie ma podpisu cyfrowego. Pobieraj pliki z zaufanego repozytorium.

Dokumentacja GitHub — [dodawanie plików](https://docs.github.com/en/repositories/working-with-files/managing-files/adding-a-file-to-a-repository) · [tworzenie wydań](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository).
