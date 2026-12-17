English: [Security](../../SECURITY.md)

# Bezpieczeństwo

## Co CloudLink robi, a czego nie robi

- CloudLink tylko pobiera pliki z usług OneDrive i Google Drive. Nigdy niczego tam nie przekazuje, nie
  zmienia ani nie usuwa. Otwarcie linku OneDrive zostaje odnotowane jako otwarcie przez zalogowane konto, tak
  jak przy otwarciu go w przeglądarce.
- Nigdy nie uruchamia, nie otwiera ani nie rozpakowuje tego, co pobiera.
- Komunikuje się wyłącznie z hostami logowania i hostami API firm Microsoft i Google, z hostem SharePoint
  linku służbowego lub szkolnego oraz z adresami magazynu danych, które te hosty przekazują lub do których
  przekierowują. Nie ma telemetrii ani sprawdzania aktualizacji. (Wersję ze sklepu Microsoft Store,
  AMG CloudLink, aktualizuje Microsoft Store.)

## Logowanie i przechowywane dane

- Logowanie odbywa się w Twojej przeglądarce przy użyciu przepływu kodu autoryzacji OAuth 2.0 z PKCE.
  CloudLink nigdy nie widzi hasła. Przekierowanie jest odbierane na losowym porcie pętli zwrotnej (tylko
  `127.0.0.1` lub `::1`) i jest akceptowane wyłącznie z pasującą wartością `state`.
- Tokeny odświeżania, klucz API Google i klucz tajny klienta Google są przechowywane w folderze danych
  CloudLink, zaszyfrowane za pomocą interfejsu DPAPI systemu Windows dla bieżącego użytkownika. Tokeny dostępu
  są przechowywane tylko w pamięci. Ten folder to `%LOCALAPPDATA%\CloudLink`; w przypadku wersji ze sklepu
  Microsoft Store jest to folder o tej nazwie w folderze danych samego pakietu
  (`%LOCALAPPDATA%\Packages\AMGCloudEngineering.AMGCloudLink_zwcny3vzz9sd6\LocalCache\Local\CloudLink`), który
  Windows usuwa po odinstalowaniu aplikacji. Okno **Pomoc** pokazuje ten adres i pozwala otworzyć folder.
- Plik `settings.json` w tym samym folderze zawiera ponadto, w postaci niezaszyfrowanej, adres każdego
  zalogowanego konta, ostatni folder, do którego zapisywano pliki, oraz identyfikatory aplikacji i klienta.
- Tokeny dostępu są wysyłane wyłącznie do hosta API. Nie są przekazywane dalej przy przekierowaniach do hostów
  magazynu danych, a strony listy plików lub linki eksportu wskazujące inny host są odrzucane.
- Dziennik (`cloudlink.log`) zapisuje nazwy plików i komunikaty o błędach. Nie zapisuje tokenów ani kluczy.

## Linki służbowe lub szkolne otwierane bez konta

- Link służbowy lub szkolny (`...sharepoint.com`) jest najpierw odwiedzany bez logowania, tak jak odwiedza go
  okno przeglądania prywatnego (InPrivate), bez względu na to, czy jakieś konto jest zalogowane. Dla
  SharePoint jest to anonimowe użycie linku z Twojego adresu internetowego (IP).
- Podczas tej wizyty CloudLink sam obsługuje każde przekierowanie i łączy się wyłącznie z hostami SharePoint,
  przez HTTPS. Jeśli link prowadzi gdziekolwiek indziej, na przykład na stronę logowania Microsoft, CloudLink
  nie podąża tam za nim; zamiast tego otwiera go przy użyciu logowania.
- Plik cookie gościa ustawiany przez SharePoint jest przechowywany w pamięci, w magazynie plików cookie
  używanym tylko dla tego jednego linku, i nigdy nie jest zapisywany na dysku. Nie jest wysyłany podczas
  pobierania: pliki pochodzą z adresów pobierania przekazywanych przez SharePoint, które zawierają własny,
  krótkotrwały klucz, i do nich również nie jest wysyłany żaden token dostępu.
- Strona listy plików wskazująca inny host jest odrzucana.
- Te żądania zawierają nagłówek User-Agent, który zaczyna się tak jak w przeglądarce w systemie Windows, a
  następnie podaje nazwę CloudLink i jego wersję. Bez tego SharePoint nie obsługuje gościa.
- Dziennik zapisuje hosty i wynik wizyty, ale nie link, plik cookie ani adres pobierania.

## Pobrane pliki

- Nazwy pochodzące z usługi są przed użyciem oczyszczane: separatory ścieżek i inne znaki niedozwolone
  w systemie Windows są zastępowane, zastrzeżone nazwy urządzeń otrzymują prefiks, a nazwy `.` i `..` nie
  mogą powstać, więc złośliwie przygotowana nazwa nie może umieścić pliku poza folderem docelowym.
- Ukończone pliki są oznaczane jako pochodzące ze strefy internetu (`Zone.Identifier`), tak jak robią to
  przeglądarki, więc przy otwieraniu pobranego pliku nadal działają funkcja SmartScreen i Widok chroniony
  pakietu Office.
- Zawartość jest weryfikowana na podstawie sumy kontrolnej podanej przez usługę.

## Żądane uprawnienia

| Usługa | Zakres | Dlaczego |
|---|---|---|
| Microsoft | `Files.ReadWrite.All`, `User.Read`, `offline_access` | Graph otwiera linki udostępniania tylko aplikacjom z uprawnieniem do odczytu i zapisu plików. `User.Read` pozwala pokazać, które konto jest zalogowane. |
| Google | `drive.readonly` | Odczyt plików i folderów udostępnionych zalogowanemu kontu lub dla niego widocznych. |

Wbudowany w CloudLink identyfikator aplikacji (klienta) Microsoft identyfikuje rejestrację aplikacji
CloudLink. Nie jest on tajny: aplikacje klasyczne logują się bez klucza tajnego. Zamiast tego możesz logować
się przez własną rejestrację, wpisując jej identyfikator w oknie **Ustawienia**; zobacz
[docs/APP-REGISTRATION.md](../APP-REGISTRATION.md) (po angielsku).

## Integralność wydań

Wydania w serwisie GitHub mają podpis Authenticode i plik `SHA256SUMS.txt`. Zobacz
[docs/SIGNING.md](../SIGNING.md) (po angielsku). Wersja ze sklepu Microsoft Store jest pakietem, który
Microsoft Store sprawdza i podpisuje.

## Zgłaszanie luki w zabezpieczeniach

Prosimy o otwarcie w repozytorium prywatnego zgłoszenia typu security advisory (**Security → Report a
vulnerability**) zamiast publicznego zgłoszenia (issue). Podaj wersję widoczną w nagłówku okna oraz kroki,
które pozwalają odtworzyć problem.
