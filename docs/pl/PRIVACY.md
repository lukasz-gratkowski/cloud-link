English: [CloudLink privacy statement](../PRIVACY.md)

*To jest tłumaczenie. W razie rozbieżności rozstrzyga wersja angielska.*

# Oświadczenie o ochronie prywatności CloudLink

*Ostatnia aktualizacja: <data publikacji> r.*

CloudLink to program, który działa na Twoim własnym komputerze. Jego wydawca, AMG Cloud Engineering, nie
utrzymuje dla niego żadnej usługi, a **CloudLink niczego wydawcy nie wysyła**: ani danych konta, ani nazw
plików, ani statystyk użycia.

CloudLink jest publikowany także w sklepie Microsoft Store pod nazwą AMG CloudLink. Wersję ze sklepu instaluje
i aktualizuje Microsoft Store na zasadach opisanych w oświadczeniu o ochronie prywatności firmy Microsoft.
Microsoft udostępnia też wydawcy zbiorcze dane liczbowe o instalacjach, użyciu i awariach tej wersji, w tym
raporty o awariach zbierane przez mechanizm raportowania błędów systemu Windows. O tym, czy takie raporty są
wysyłane, decyduje ustawienie danych diagnostycznych w systemie Windows. Wydawca wykorzystuje je wyłącznie do
wykrywania błędów. Sam CloudLink nadal niczego nie wysyła.

## Z czym komunikuje się CloudLink

Tylko z usługami, z których na Twoje polecenie pobiera pliki, i tylko z Twojego komputera:

| Usługa | Co jest przesyłane |
|---|---|
| Microsoft (logowanie, Microsoft Graph, magazyn danych OneDrive i SharePoint) | Twoje logowanie, które odbywa się w Twojej przeglądarce na stronach samej firmy Microsoft; wklejone przez Ciebie linki udostępniania; żądania pobrania listy plików, do których prowadzą te linki, i samych tych plików. CloudLink najpierw otwiera link służbowy lub szkolny (`...sharepoint.com`) bez logowania, niezależnie od tego, czy masz zalogowane konto. Jest to wizyta gościa w witrynie SharePoint organizacji, taka jak w oknie przeglądania prywatnego (InPrivate); SharePoint widzi ją jako anonimowe użycie linku z Twojego adresu IP. Jeśli link otworzy się w ten sposób, CloudLink odczyta listę plików i pobierze je bez użycia Twojego konta. Plik cookie gościa otrzymany od SharePoint jest przechowywany tylko w pamięci i przepada po zamknięciu CloudLink. |
| Google (logowanie, Google Drive API) | To samo w przypadku linków Google Drive, a jeśli zamiast logowania używasz klucza API, także ten klucz. |

Wymiana tych danych podlega oświadczeniom o ochronie prywatności firm Microsoft i Google. Własny kod CloudLink
nie zawiera telemetrii, narzędzi analitycznych, reklam ani funkcji sprawdzania aktualizacji i nie łączy się
z żadnym innym podmiotem. Przyciski prowadzące do instrukcji i do informacji o prywatności otwierają
w Twojej przeglądarce strony w witrynach amgcloud.io i github.com oraz w witrynach firm Microsoft i Google.

Gdy okno CloudLink znajdzie się na pierwszym planie, a pole na link jest puste, CloudLink sprawdza, czy tekst
w schowku jest linkiem udostępniania, i jeśli tak, wstawia go do tego pola. Inny tekst pomija i go nie zachowuje.
Niczego ze schowka nie zapisuje na dysku ani nigdzie nie wysyła.

## Składniki firmy Microsoft w CloudLink

Okna CloudLink są zbudowane przy użyciu zestawu Windows App SDK firmy Microsoft, a jego składniki znajdują się
w pliku `CloudLink.exe` i w pakiecie ze sklepu Microsoft Store. Warunki licencji, na których Microsoft
udostępnia Windows App SDK, przewidują, że zestaw ten może zbierać informacje o tym, jak jest używany,
i wysyłać je do firmy Microsoft. Według firmy Microsoft te składniki, tak jak części samego systemu Windows,
stosują się do ustawienia danych diagnostycznych w systemie Windows (Ustawienia → Prywatność i zabezpieczenia
→ Diagnostyka i opinie). W systemach Windows 11 Home i Windows 11 Pro to ustawienie pozwala ograniczyć dane
diagnostyczne do wymaganego minimum, ale nie pozwala ich całkowicie wyłączyć. To, co wysyłają te składniki,
trafia do firmy Microsoft, a nie do wydawcy, i podlega
[oświadczeniu firmy Microsoft o ochronie prywatności](https://privacy.microsoft.com). Własny kod CloudLink
niczego za ich pośrednictwem nie wysyła.

## Co CloudLink może robić z Twoim kontem

| Usługa | Uprawnienie | Jak CloudLink z niego korzysta |
|---|---|---|
| Microsoft | Odczyt i zapis plików, do których masz dostęp (`Files.ReadWrite.All`), dostęp do Twojego podstawowego profilu (`User.Read`) oraz utrzymywanie sesji logowania (`offline_access`) | Otwiera linki udostępniania i pobiera pliki, do których prowadzą; pokazuje, które konto jest zalogowane. Do otwierania linków udostępniania Microsoft wymaga uprawnienia do odczytu i zapisu, ale CloudLink nigdy nie przekazuje plików do chmury, nie zmienia ich ani nie usuwa. Zostaje przy tym odnotowane, że link otworzyło Twoje konto, dokładnie tak jak przy otwarciu go w przeglądarce. |
| Google | Dostęp do Google Drive tylko do odczytu (`drive.readonly`) | Odczytuje listę plików, do których prowadzą wklejone przez Ciebie linki, i pobiera te pliki. |

CloudLink nigdy nie widzi Twojego hasła.

## Co CloudLink przechowuje na Twoim komputerze

W jednym folderze, którego adres pokazuje okno **Pomoc**:

- `CloudLink.exe` z serwisu GitHub: `%LOCALAPPDATA%\CloudLink`;
- wersja zainstalowana ze sklepu Microsoft Store: folder o nazwie `CloudLink` we własnym folderze danych
  aplikacji, `%LOCALAPPDATA%\Packages\AMGCloudEngineering.AMGCloudLink_zwcny3vzz9sd6\LocalCache\Local\CloudLink`.

Znajdują się w nim:

- Twoje ustawienia (niezaszyfrowane), w tym adres każdego zalogowanego konta, folder, w którym ostatnio
  zapisano pliki, oraz wybrany język (`en`, `pl` albo wartość pusta dla opcji **Jak w systemie Windows**);
- Twoje sesje logowania (tokeny odświeżania) oraz, jeśli je wpisano, Twój klucz API Google i klucz tajny
  klienta; całość jest zaszyfrowana mechanizmem ochrony danych systemu Windows dla Twojego konta Windows;
- dziennik z nazwami plików i komunikatami o błędach, przydatny, gdy coś pójdzie nie tak. Nie ma w nim haseł,
  tokenów ani kluczy i nigdy nie jest nigdzie wysyłany.

Pobrane pliki CloudLink zapisuje w miejscu, które wybierzesz.

Plik `CloudLink.exe` z serwisu GitHub przy pierwszym uruchomieniu każdej wersji rozpakowuje też sam program
(około 150 MB) do folderu `%TEMP%\.net\CloudLink`. Są tam wyłącznie pliki programu, bez żadnych informacji
o Tobie ani o pobieranych plikach. Foldery, które zostawiły tam inne wersje, CloudLink usuwa sam, a cały
folder możesz usunąć w dowolnej chwili, gdy CloudLink jest zamknięty. Wersja ze sklepu Microsoft Store
niczego nie rozpakowuje.

## Usuwanie danych

- **Wyloguj się**, klikając przycisk konta w CloudLink; program usunie wtedy zapisaną sesję logowania.
  Zmiana identyfikatora aplikacji w oknie Ustawienia usuwa też sesję logowania nawiązaną przy użyciu
  poprzedniego identyfikatora.
- Aby pozbyć się wszystkiego, co zapisał CloudLink, usuń wymieniony wyżej folder. Odinstalowanie wersji ze
  sklepu Microsoft Store usuwa także jej folder; folder wersji `CloudLink.exe` pozostaje, dopóki go nie usuniesz.
- Cofnij uprawnienie po stronie usługi: dla osobistych kont Microsoft na stronie
  <https://account.live.com/consent/Manage>, dla kont służbowych lub szkolnych na stronie
  <https://myapps.microsoft.com>, dla Google na stronie <https://myaccount.google.com/permissions>.

## Pytania

Utwórz zgłoszenie (issue) na stronie <https://github.com/lukasz-gratkowski/cloud-link/issues> albo skorzystaj
z danych kontaktowych na stronie <https://amgcloud.io/support/>. Jeśli problem dotyczy bezpieczeństwa,
zajrzyj do dokumentu [Bezpieczeństwo](SECURITY.md).
