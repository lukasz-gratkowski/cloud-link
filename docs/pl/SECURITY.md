English: [Security](../../SECURITY.md)

# Bezpieczeństwo

## Co CloudLink robi, a czego nie robi

- CloudLink tylko pobiera pliki z OneDrive i Google Drive. Nigdy nie przekazuje tam plików, nie zmienia ich
  ani nie usuwa. Otwarcie linku OneDrive zostaje odnotowane jako otwarcie przez zalogowane konto, tak samo
  jak w przeglądarce.
- Nigdy nie uruchamia, nie otwiera ani nie rozpakowuje pobranych plików.
- Łączy się wyłącznie z hostami logowania i hostami API firm Microsoft i Google, z hostem SharePoint, na
  który wskazuje link służbowy lub szkolny, oraz z adresami magazynu danych, które te hosty podają albo na
  które przekierowują. Własny kod CloudLink nie zawiera telemetrii i nie sprawdza aktualizacji. Składniki firmy
  Microsoft, które zawiera CloudLink (zestaw Windows App SDK), mogą wysyłać firmie Microsoft dane
  diagnostyczne; wyjaśnia to [oświadczenie o ochronie prywatności](PRIVACY.md). (Wersję ze sklepu Microsoft
  Store, AMG CloudLink, aktualizuje Microsoft Store.)

## Logowanie i przechowywane dane

- Logowanie odbywa się w Twojej przeglądarce, w przepływie kodu autoryzacji OAuth 2.0 z PKCE. CloudLink nigdy
  nie widzi hasła. Przekierowanie odbiera na losowym porcie pętli zwrotnej (tylko `127.0.0.1` lub `::1`)
  i przyjmuje je wyłącznie wtedy, gdy zgadza się wartość `state`.
- Tokeny odświeżania, klucz API Google i klucz tajny klienta Google są przechowywane w folderze danych
  CloudLink, zaszyfrowane za pomocą DPAPI systemu Windows dla bieżącego użytkownika. Tokeny dostępu
  pozostają wyłącznie w pamięci. Folder danych to `%LOCALAPPDATA%\CloudLink`, a w wersji ze sklepu
  Microsoft Store folder o tej samej nazwie we własnym folderze danych pakietu
  (`%LOCALAPPDATA%\Packages\AMGCloudEngineering.AMGCloudLink_zwcny3vzz9sd6\LocalCache\Local\CloudLink`), który
  Windows usuwa przy odinstalowywaniu aplikacji. Okno **Pomoc** pokazuje ten adres i pozwala otworzyć folder.
- W tym samym folderze plik `settings.json` przechowuje też, bez szyfrowania, adres każdego zalogowanego
  konta, folder, w którym ostatnio zapisano pliki, oraz identyfikatory aplikacji i klienta.
- Tokeny dostępu trafiają wyłącznie do hosta API. CloudLink nie przekazuje ich dalej przy przekierowaniach do
  hostów magazynu danych i odrzuca strony listy plików oraz linki eksportu, które wskazują inny host.
- Dziennik (`cloudlink.log`) zapisuje nazwy plików i komunikaty o błędach, ale nie zapisuje tokenów ani
  kluczy.

## Linki służbowe lub szkolne otwierane bez konta

- CloudLink najpierw odwiedza link służbowy lub szkolny (`...sharepoint.com`) bez logowania, tak jak okno
  przeglądania prywatnego (InPrivate), niezależnie od tego, czy jakieś konto jest zalogowane. Dla SharePoint
  jest to anonimowe użycie linku z Twojego adresu IP.
- Podczas tej wizyty CloudLink sam obsługuje każde przekierowanie i łączy się przez HTTPS wyłącznie
  z hostami SharePoint. Jeśli link prowadzi gdzie indziej, na przykład na stronę logowania Microsoft,
  CloudLink tam nie przechodzi, tylko otwiera link po zalogowaniu.
- Plik cookie gościa, który ustawia SharePoint, jest przechowywany w pamięci, w magazynie plików cookie
  używanym tylko dla tego linku, i nigdy nie trafia na dysk. Nie jest wysyłany przy pobieraniu plików: pliki
  pochodzą z adresów pobierania podanych przez SharePoint, które zawierają własny krótkotrwały klucz, i na te
  adresy nie trafia też żaden token dostępu.
- CloudLink odrzuca stronę listy plików, która wskazuje inny host.
- Te żądania mają nagłówek User-Agent, który zaczyna się tak jak w przeglądarce działającej w systemie
  Windows, a dalej podaje nazwę CloudLink i jego wersję. Bez takiego nagłówka SharePoint nie obsługuje gościa.
- Dziennik zapisuje hosty i wynik wizyty, ale nie zapisuje linku, pliku cookie ani adresu pobierania.

## Pobrane pliki

- Zanim CloudLink użyje nazwy podanej przez usługę, oczyszcza ją: zastępuje separatory ścieżek i inne znaki,
  których Windows nie dopuszcza, dodaje przedrostek do zastrzeżonych nazw urządzeń i nie pozwala, by powstała
  nazwa `.` lub `..`. Dzięki temu złośliwie spreparowana nazwa nie może umieścić pliku poza folderem
  docelowym.
- Ukończone pliki CloudLink oznacza jako pochodzące ze strefy internetu (`Zone.Identifier`), tak jak robią to
  przeglądarki, więc przy otwieraniu pobranego pliku nadal działają SmartScreen i Widok chroniony pakietu
  Office.
- CloudLink sprawdza zawartość za pomocą sumy kontrolnej, którą podaje usługa.

## Rozpakowany program

- Plik `CloudLink.exe` z serwisu GitHub przy pierwszym uruchomieniu rozpakowuje się do folderu
  `%TEMP%\.net\CloudLink\<identyfikator kompilacji>` i stamtąd działa. Które z rozpakowanych plików są
  podpisane, opisuje dokument [docs/SIGNING.md](../SIGNING.md) (po angielsku). Wersja ze sklepu Microsoft Store
  niczego nie rozpakowuje.
- CloudLink kilka sekund po uruchomieniu usuwa foldery, do których rozpakowały się inne kompilacje. Usuwa
  tylko te foldery w `%TEMP%\.net\CloudLink` (albo w `CloudLink (1)` i podobnych folderach kopii o zmienionej
  nazwie), których nazwa wygląda jak identyfikator kompilacji i które zawierają pliki kompilacji CloudLink.
  Nie usuwa żadnego folderu, który jest w użyciu albo w którym coś zapisano w ciągu ostatnich dziesięciu
  minut. Jeśli zmienna `DOTNET_BUNDLE_EXTRACT_BASE_DIR` każe platformie .NET rozpakowywać program gdzie
  indziej, CloudLink niczego nie usuwa.

## Żądane uprawnienia

| Usługa | Zakres | Po co |
|---|---|---|
| Microsoft | `Files.ReadWrite.All`, `User.Read`, `offline_access` | Graph otwiera linki udostępniania tylko aplikacjom z uprawnieniem do odczytu i zapisu plików. `User.Read` pozwala pokazać, które konto jest zalogowane. |
| Google | `drive.readonly` | Odczyt plików i folderów, które udostępniono zalogowanemu kontu lub które to konto widzi. |

Identyfikator aplikacji (klienta) Microsoft wbudowany w CloudLink wskazuje rejestrację aplikacji CloudLink.
Nie jest tajny: aplikacje klasyczne logują się bez klucza tajnego. Zamiast rejestracji CloudLink możesz
używać do logowania własnej: wystarczy wpisać jej identyfikator w oknie **Ustawienia**. Zobacz
[docs/APP-REGISTRATION.md](../APP-REGISTRATION.md) (po angielsku).

## Integralność wydań

Wydania w serwisie GitHub mają podpis Authenticode i plik `SHA256SUMS.txt`; zobacz
[docs/SIGNING.md](../SIGNING.md) (po angielsku). Wersja ze sklepu Microsoft Store to pakiet, który
Microsoft Store sprawdza i podpisuje.

## Zgłaszanie luki w zabezpieczeniach

Zamiast publicznego zgłoszenia (issue) otwórz w repozytorium prywatne zgłoszenie dotyczące bezpieczeństwa
(security advisory): **Security → Report a vulnerability**. Podaj wersję widoczną w nagłówku okna i kroki,
które pozwalają odtworzyć problem.
