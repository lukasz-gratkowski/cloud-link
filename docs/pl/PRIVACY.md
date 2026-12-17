English: [CloudLink privacy statement](../PRIVACY.md)

*To jest tłumaczenie. W razie rozbieżności rozstrzyga wersja angielska.*

# Oświadczenie o ochronie prywatności CloudLink

*Ostatnia aktualizacja: 17 grudnia 2026 r.*

CloudLink to program, który działa na Twoim własnym komputerze. Jego wydawca, AMG Cloud Engineering, nie
prowadzi dla niego żadnej usługi, a **CloudLink nie wysyła wydawcy niczego**: ani danych konta, ani nazw
plików, ani statystyk użycia.

CloudLink jest również publikowany w Microsoft Store jako AMG CloudLink. Jeśli zainstalujesz go z tego sklepu,
Microsoft Store instaluje i aktualizuje program zgodnie z własnym oświadczeniem firmy Microsoft o ochronie
prywatności, a Microsoft pokazuje wydawcy zbiorcze dane liczbowe o instalacjach, używaniu i awariach wersji
ze sklepu, w tym raporty o awariach zbierane przez funkcję raportowania błędów systemu Windows. O tym, czy
takie raporty są wysyłane, decyduje ustawienie danych diagnostycznych w systemie Windows. Wydawca
wykorzystuje je wyłącznie do wykrywania błędów. Sam CloudLink nadal niczego nie wysyła.

## Z czym komunikuje się CloudLink

Tylko z usługami, z których zlecasz mu pobieranie, i tylko z Twojego komputera:

| Usługa | Jakie dane są wymieniane |
|---|---|
| Microsoft (logowanie, Microsoft Graph, magazyn danych OneDrive i SharePoint) | Twoje logowanie, wykonywane w przeglądarce na stronach samej firmy Microsoft; wklejane przez Ciebie linki udostępniania; żądania odczytania listy plików, do których prowadzą te linki, i pobrania tych plików. Link służbowy lub szkolny (`...sharepoint.com`) jest najpierw otwierany bez logowania, bez względu na to, czy masz zalogowane konto: jest to wizyta gościa w witrynie SharePoint organizacji, taka sama jak w oknie przeglądania prywatnego (InPrivate), którą SharePoint widzi jako anonimowe użycie linku z Twojego adresu internetowego (IP). Jeśli link otworzy się w ten sposób, lista jego plików jest odczytywana, a pliki są pobierane bez użycia Twojego konta. Plik cookie gościa przekazany przez SharePoint jest przechowywany tylko w pamięci i zapominany po zamknięciu CloudLink. |
| Google (logowanie, Google Drive API) | To samo w przypadku linków Google Drive; jeśli zamiast logowania używasz klucza API, również ten klucz. |

Ta wymiana danych podlega własnym oświadczeniom o ochronie prywatności firm Microsoft i Google. CloudLink nie
zawiera telemetrii, analityki, reklam ani sprawdzania aktualizacji i nie łączy się z nikim innym. Przyciski
instrukcji i prywatności otwierają w Twojej przeglądarce strony w witrynach amgcloud.io i github.com oraz
strony firm Microsoft i Google.

Gdy okno CloudLink znajdzie się na pierwszym planie, a pole linku jest puste, CloudLink sprawdza, czy tekst
w schowku jest linkiem udostępniania, a jeśli tak, wstawia go do tego pola. Inny tekst jest ignorowany i nie
jest zachowywany. Nic ze schowka nie jest zapisywane na dysku ani nigdzie wysyłane.

## Co CloudLink może robić z Twoim kontem

| Usługa | Uprawnienie | Jak CloudLink z niego korzysta |
|---|---|---|
| Microsoft | Odczyt i zapis plików, do których masz dostęp (`Files.ReadWrite.All`), Twój podstawowy profil (`User.Read`) oraz utrzymywanie sesji logowania (`offline_access`) | Otwiera linki udostępniania i pobiera znajdujące się w nich pliki; pokazuje, które konto jest zalogowane. Microsoft wymaga uprawnienia do odczytu i zapisu, aby można było otwierać linki udostępniania, ale CloudLink nigdy nie przekazuje plików do chmury, nie zmienia ich ani nie usuwa. Otwarcie linku zostaje odnotowane jako otwarcie przez Twoje konto, dokładnie tak samo jak przy otwarciu go w przeglądarce. |
| Google | Dostęp tylko do odczytu do Google Drive (`drive.readonly`) | Odczytuje listę plików, do których prowadzą wklejane przez Ciebie linki, i pobiera te pliki. |

CloudLink nigdy nie widzi Twojego hasła.

## Co CloudLink przechowuje na Twoim komputerze

W jednym folderze, którego adres pokazuje okno **Pomoc**:

- `CloudLink.exe` z serwisu GitHub: `%LOCALAPPDATA%\CloudLink`;
- wersja zainstalowana ze sklepu Microsoft Store: folder o nazwie `CloudLink` w folderze danych samej
  aplikacji, `%LOCALAPPDATA%\Packages\AMGCloudEngineering.AMGCloudLink_zwcny3vzz9sd6\LocalCache\Local\CloudLink`.

Znajdują się w nim:

- Twoje ustawienia (niezaszyfrowane), w tym adres każdego zalogowanego konta, ostatni folder, do którego
  zapisywano pliki, oraz wybór języka (`en`, `pl` lub wartość pusta dla opcji **Jak w systemie Windows**);
- Twoje sesje logowania (tokeny odświeżania) oraz, jeśli zostały wprowadzone, Twój klucz API Google i klucz
  tajny klienta, wszystko zaszyfrowane za pomocą ochrony danych systemu Windows dla Twojego konta Windows;
- dziennik zawierający nazwy plików i komunikaty o błędach, pomocny, gdy coś pójdzie nie tak. Nie zawiera
  haseł, tokenów ani kluczy i nigdy nie jest nigdzie wysyłany.

Pobierane pliki są zapisywane w wybranym przez Ciebie miejscu.

## Usuwanie danych

- **Wyloguj się** za pomocą przycisków kont w CloudLink; spowoduje to usunięcie zapisanej sesji logowania.
  Zmiana identyfikatora aplikacji w oknie Ustawienia usuwa również sesję logowania nawiązaną za pośrednictwem
  poprzedniego identyfikatora.
- Usuń wymieniony wyżej folder, aby usunąć wszystko, co zapisał CloudLink. Odinstalowanie wersji ze sklepu
  Microsoft Store również usuwa jej folder; `CloudLink.exe` pozostawia swój folder, dopóki go nie usuniesz.
- Cofnij uprawnienie w samej usłudze: dla osobistych kont Microsoft na stronie
  <https://account.live.com/consent/Manage>, dla kont służbowych lub szkolnych na stronie
  <https://myapps.microsoft.com>, dla Google na stronie <https://myaccount.google.com/permissions>.

## Pytania

Utwórz zgłoszenie (issue) na stronie <https://github.com/lukasz-gratkowski/cloud-link/issues> albo skorzystaj
z danych kontaktowych na stronie <https://amgcloud.io/support/>. W sprawie problemu z bezpieczeństwem zobacz
[informacje o bezpieczeństwie](SECURITY.md).
