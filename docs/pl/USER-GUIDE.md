English: [CloudLink user guide](../USER-GUIDE.md)

# Instrukcja obsługi CloudLink

**Spis treści**

- [Skąd pobrać CloudLink](#skąd-pobrać-cloudlink)
- [Okno programu](#okno-programu)
- [Język](#język)
- [Pobieranie](#pobieranie)
- [OneDrive i SharePoint](#onedrive-i-sharepoint)
- [Google Drive](#google-drive): jednorazowa konfiguracja krok po kroku
  - [Zanim zaczniesz: projekt z Drive API](#zanim-zaczniesz-projekt-z-drive-api)
  - [Sposób A: klucz API dla linków, które każdy może otworzyć](#sposób-a-klucz-api-dla-linków-które-każdy-może-otworzyć)
  - [Sposób B: logowanie dla linków prywatnych](#sposób-b-logowanie-dla-linków-prywatnych)
- [Sprawdzanie pobranego pliku](#sprawdzanie-pobranego-pliku)
- [Rozwiązywanie problemów](#rozwiązywanie-problemów)
- [Gdzie CloudLink przechowuje dane](#gdzie-cloudlink-przechowuje-dane)

## Skąd pobrać CloudLink

- **Microsoft Store**: zainstaluj aplikację [AMG CloudLink](https://apps.microsoft.com/detail/9NWN67GFKTF3). Sklep ją
  podpisuje i sam ją aktualizuje.
- **GitHub**: pobierz plik `CloudLink.exe` z
  [najnowszego wydania](https://github.com/lukasz-gratkowski/cloud-link/releases/latest). To jeden plik, którego
  nie trzeba instalować; zobacz też [Sprawdzanie pobranego pliku](#sprawdzanie-pobranego-pliku). Przy pierwszym
  uruchomieniu nowej wersji program rozpakowuje się do folderu plików tymczasowych (około 150 MB), dlatego to
  uruchomienie trwa około 5 sekund, a każde kolejne około sekundy. Zobacz
  [Gdzie CloudLink przechowuje dane](#gdzie-cloudlink-przechowuje-dane).

## Okno programu

<img src="images/downloading-light.png" width="720" alt="Okno CloudLink">

Od góry do dołu:

1. **Konta, Pomoc i Ustawienia** (w prawym górnym rogu). Zielona kropka oznacza zalogowane konto. Kliknij przycisk
   konta, aby się zalogować albo wylogować. Przycisk **?** lub klawisz <kbd>F1</kbd> otwiera okno **Pomoc**.
2. **Link udostępniania** i **Zapisz w**: co pobrać i gdzie to zapisać. Przycisk **Pobierz** rozpoczyna
   pobieranie, a dopóki ono trwa, w tym samym miejscu jest przycisk **Zatrzymaj**.
3. **Stan**: co się teraz dzieje, czyli postęp ogólny, szybkość, pozostały czas oraz liczba plików gotowych,
   pozostałych do pobrania i z problemami.
4. **Pliki**: wszystkie pliki, każdy z własnym postępem i stanem. Filtry **W toku** i **Problemy** zawężają listę.

Tekst w oknie ma rozmiar ustawiony w systemie Windows (Ustawienia → Ułatwienia dostępu → Rozmiar tekstu). Przy
większym tekście kolumny Rozmiar i Postęp stają się szersze, a pole na link powiększa się tak, żeby tekst się
w nim zmieścił.

## Język

CloudLink używa języka wyświetlania systemu Windows: w polskim systemie Windows działa po polsku, a w każdym innym
po angielsku. Aby wybrać język samodzielnie, otwórz **Ustawienia**, na liście **Język** wybierz
**Jak w systemie Windows**, **English** albo **Polski** i kliknij **Zapisz**. Język zmieni się przy następnym
uruchomieniu CloudLink. Aby zmienić go od razu, zamknij CloudLink i uruchom go ponownie.

CloudLink prowadzi dziennik po angielsku, żeby każdy, kto Ci pomaga, mógł go przeczytać. Komunikaty o błędach, które
pojawiają się też w oknie, trafiają do dziennika w języku okna.

## Pobieranie

1. Wklej link udostępniania. Jeśli linków jest kilka, umieść każdy w osobnym wierszu. Link możesz też upuścić na
   okno.
2. Sprawdź folder w polu **Zapisz w**. Udostępniony folder o nazwie *Wakacje* trafi do
   `<Zapisz w>\Wakacje\...`.
3. Kliknij **Pobierz**.

CloudLink najpierw wyszukuje wszystkie pliki, do których prowadzi link, a potem pobiera je po cztery naraz (tę
liczbę zmienisz w oknie **Ustawienia**).

### Zatrzymywanie i wznawianie

W dowolnej chwili możesz kliknąć **Zatrzymaj**. Ukończone pliki zostają na dysku, niedokończone też, ale
z rozszerzeniem `.part`. Gdy klikniesz **Wznów** (albo **Pobierz** z tym samym linkiem i folderem, nawet po kilku
dniach), CloudLink wznowi pobieranie tam, gdzie je przerwał. Plików, które są już kompletne, nie pobiera drugi raz.

Tak samo jest po zerwaniu połączenia, awarii, uśpieniu albo ponownym uruchomieniu komputera.

### Co oznaczają stany

| Stan | Znaczenie |
|---|---|
| Oczekuje | Plik czeka w kolejce. |
| wartość procentowa | Trwa pobieranie. |
| Sprawdzanie | Plik jest już pobrany, a CloudLink porównuje go z sumą kontrolną podaną przez usługę. |
| *przyczyna*. Ponowna próba za *n* s | Coś poszło nie tak, a CloudLink sam ponawia próbę. |
| Oczekiwanie na przywrócenie połączenia z siecią | Komputer nie ma dostępu do sieci. Nic nie przepadło: CloudLink wznowi pobieranie, gdy sieć wróci. |
| Gotowe | Plik jest kompletny i sprawdzony. |
| Pobrano wcześniej | Plik był już na dysku po wcześniejszym pobieraniu. |
| Pominięto: *przyczyna* | Element, na przykład formularz Google, nie zawiera pliku do pobrania. |
| Błąd: *przyczyna* | CloudLink zrezygnował po wielu nieudanych próbach. Kliknij **Spróbuj ponownie**. |
| Zatrzymano | W trakcie pobierania tego pliku kliknięto **Zatrzymaj**. |

## Konta

### OneDrive i SharePoint

**Linki firmowe i szkolne udostępnione każdemu działają bez konta.** Jeśli link z OneDrive lub SharePoint firmy
albo szkoły (`...sharepoint.com`) jest udostępniony *każdemu, kto ma link*, po prostu kliknij **Pobierz**.
CloudLink otwiera go jako gość, tak jak okno przeglądania prywatnego (InPrivate), i nie pojawia się żadna prośba
o zalogowanie. Jeśli link nie otworzy się w ten sposób, na przykład dlatego, że jest udostępniony tylko określonym
osobom albo tylko osobom z organizacji, CloudLink wyświetli komunikat *Ten link nie otworzył się bez konta, więc
wymaga zalogowania do konta Microsoft* i dalej postąpi tak, jak opisano poniżej.

Przy każdym innym linku OneDrive kliknij **Pobierz** albo **Microsoft: zaloguj się**. Otworzy się przeglądarka:
zaloguj się w niej na konto Microsoft, które może otworzyć ten link. Poza tym kontem nie potrzebujesz od firmy
Microsoft niczego więcej: ani konta Azure, ani dzierżawy (tenant).

Rodzaj konta musi pasować do linku: do linków z osobistego OneDrive (`1drv.ms`, `onedrive.live.com`) służy osobiste
konto Microsoft, a do linków z organizacji (`...sharepoint.com`) konto służbowe lub szkolne. Link z osobistego
OneDrive udostępniony *każdemu* można otworzyć z dowolnego konta osobistego. Link organizacji, który nie otwiera się
bez konta, otworzy się tylko dla kont, które ta organizacja dopuszcza, a konto osobiste zwykle do nich nie należy.
CloudLink wyświetla wtedy komunikat *Microsoft nie otwiera tego linku służbowego lub szkolnego dla zalogowanego
konta*. Poproś nadawcę o link z ustawieniem *Anyone with the link* (każdy, kto ma link) albo zaloguj się na konto
z tej organizacji.

Na stronie uprawnień Microsoft przeczytasz, że aplikacja może *edytować* Twoje pliki. Microsoft Graph otwiera linki
udostępniania tylko tym aplikacjom, które mają uprawnienie do odczytu i zapisu, więc prośby o to uprawnienie nie da
się uniknąć. CloudLink tylko pobiera: nigdy niczego nie przekazuje do chmury, nie zmienia ani nie usuwa plików.
(Otwarcie linku zostaje odnotowane na Twoim koncie, tak samo jak otwarcie go w przeglądarce.) Ta sama strona nazywa
aplikację *niezweryfikowaną*, ale to określenie dotyczy programu biznesowego firmy Microsoft, a nie samej aplikacji.

Jeśli zamiast tego przycisk ma etykietę **Microsoft: skonfiguruj**, ta kopia CloudLink nie ma wbudowanego
identyfikatora aplikacji i trzeba go wpisać w oknie **Ustawienia**; zobacz
[APP-REGISTRATION.md](../APP-REGISTRATION.md#creating-a-registration) (po angielsku).

**Konta służbowe lub szkolne.** Organizacje domyślnie nie pozwalają swoim użytkownikom samodzielnie zatwierdzać
takich aplikacji. Jeśli strona Microsoft pokazuje komunikat **Need admin approval** (wymagane zatwierdzenie przez
administratora), administrator musi jednorazowo zatwierdzić CloudLink dla całej organizacji. Link, który trzeba mu
wysłać, i inne rozwiązania znajdziesz w pliku
[APP-REGISTRATION.md](../APP-REGISTRATION.md#work-and-school-accounts) (po angielsku).

### Google Drive

CloudLink nie ma własnej rejestracji w Google, dlatego zanim zacznie odczytywać Google Drive, musisz samodzielnie
utworzyć dla niego dostęp w konsoli Google Cloud. Robisz to tylko raz. Korzystanie w ten sposób z Drive API jest
obecnie bezpłatne, a cała konfiguracja zajmuje od dziesięciu do piętnastu minut.

Są dwa sposoby, a wybór zależy od rodzaju linków, które chcesz pobierać. Możesz skonfigurować oba.

| Co chcesz pobrać | Sposób | Co tworzysz w konsoli |
|---|---|---|
| Linki, które może otworzyć każdy, kto ma link | [A: klucz API](#sposób-a-klucz-api-dla-linków-które-każdy-może-otworzyć) | Klucz API |
| Linki prywatne: pliki udostępnione Twojemu kontu Google albo Twoje własne | [B: logowanie](#sposób-b-logowanie-dla-linków-prywatnych), jeszcze nieprzetestowane z Google | Ekran zgody i klient typu „Desktop app”; potem logujesz się na swoje konto Google |

Gdy się zalogujesz (sposób B), CloudLink będzie otwierać każdy link Google na zalogowanym koncie, a klucza przestanie
używać.

#### Zanim zaczniesz: projekt z Drive API

Oba sposoby zaczynają się tak samo. Potrzebujesz konta Google z włączoną weryfikacją dwuetapową: bez niej Google nie
otworzy konsoli Cloud.

1. Otwórz <https://console.cloud.google.com> i zaloguj się. Jeśli Google o to poprosi, zaakceptuj warunki
   korzystania z usług Google. Do żadnego kroku tej instrukcji nie potrzebujesz bezpłatnego okresu próbnego, konta
   rozliczeniowego ani karty płatniczej; jeśli Google je zaproponuje, zamknij ofertę.
2. **Utwórz projekt.** Otwórz menu (☰) → **IAM & Admin** → **Create a Project** (utwórz projekt). Wpisz nazwę
   w polu **Project name**, na przykład `CloudLink`, i kliknij **Create**. Gdy Google powiadomi, że projekt został
   utworzony, otwórz go z tego powiadomienia albo wybierz z listy projektów u góry strony. Przejdź dalej dopiero
   wtedy, gdy zobaczysz tam jego nazwę.
3. **Włącz Drive API.** Otwórz menu → **APIs & Services** (interfejsy API i usługi) → **Library** (biblioteka), znajdź
   **Google Drive API**, otwórz je i kliknij **Enable** (włącz). Ten adres prowadzi prosto do tej strony:
   <https://console.cloud.google.com/flows/enableapi?apiid=drive.googleapis.com>.

Google co jakiś czas zmienia nazwy. Jeśli etykieta w tej instrukcji trochę różni się od tej na ekranie, wybierz
najbardziej podobną. Nazwy z konsoli Google Cloud i ze stron Google są tu podane po angielsku, czasem z objaśnieniem
w nawiasie; jeśli widzisz je po polsku, szukaj polskich odpowiedników.

#### Sposób A: klucz API dla linków, które każdy może otworzyć

Dla Google klucz API identyfikuje Twój projekt, a nie Ciebie. Klucz pozwala CloudLink odczytać tylko to, co
udostępniono jako *Anyone with the link* (każdy, kto ma link). Najpierw wykonaj kroki z sekcji
[Zanim zaczniesz](#zanim-zaczniesz-projekt-z-drive-api).

1. W konsoli Cloud otwórz menu → **APIs & Services** → **Credentials** (dane logowania), a potem wybierz
   **Create credentials** → **API key** (klucz API).
2. Wypełnij panel tak, jak pokazują znaczniki na ilustracji.

    <img src="../images/google-key-console.png" width="416" alt="Panel Create API key w konsoli Google Cloud z czterema ponumerowanymi znacznikami">

    - Znacznik **1**, **Name**: dowolna nazwa, która przypomni Ci, do czego służy klucz, na przykład `CloudLink`.
    - Znacznik **2**, **Select API restrictions**: otwórz listę i zaznacz tylko **Google Drive API**.
      Na liście są wyłącznie interfejsy API włączone w projekcie; jeśli brakuje na niej Google Drive API, wróć do
      kroku 3 sekcji *Zanim zaczniesz*.
    - Znacznik **3**, **Application restrictions**: zostaw **None** (brak). Pozostałe opcje są przeznaczone dla
      witryn internetowych, aplikacji na telefon i serwerów o stałym adresie. Przy dwóch pierwszych Google odrzuci
      żądania CloudLink, a przy trzeciej przyjmie je tylko z adresów wpisanych na listę klucza.
    - Znacznik **4**: kliknij **Create**.

    Informacja o koncie usługi (service account), widoczna w tym panelu, dotyczy innych usług Google i tutaj nie ma
    znaczenia.
3. Google pokaże nowy klucz. Skopiuj go i traktuj jak hasło: nigdzie go nie publikuj i nikomu nie wysyłaj.
4. W CloudLink kliknij przycisk **Ustawienia**, czyli ikonę koła zębatego w prawym górnym rogu.

    <img src="images/google-key-1-settings.png" width="720" alt="Okno CloudLink z zaznaczonym przyciskiem Ustawienia">
5. Wklej klucz do pola **Klucz API (linki publiczne)** i kliknij **Zapisz**.

    <img src="images/google-key-2-paste-key.png" width="480" alt="Ustawienia CloudLink z zaznaczonym polem klucza API i przyciskiem Zapisz">

    Na przycisku Google w prawym górnym rogu widać teraz napis **Google: tylko linki publiczne**.
6. Wklej link Google Drive i kliknij **Pobierz**.

    <img src="images/google-key-3-paste-link.png" width="720" alt="Okno CloudLink z wklejonym linkiem Google Drive i zaznaczonym przyciskiem Pobierz">

    CloudLink wyświetli listę plików, do których prowadzi link, i pobierze je.

    <img src="images/google-key-4-done.png" width="720" alt="CloudLink po zakończonym pobieraniu z Google Drive">

Zanim nowy klucz albo zmiana jego ograniczeń zacznie działać, może minąć do pięciu minut.

Czego klucz nie potrafi:

- Otwiera tylko to, co jest publiczne. Pobieranie z linku prywatnego kończy się komunikatem *Nie znaleziono*; do
  takich linków użyj sposobu B.
- Elementy folderu publicznego, które same nie są dostępne dla każdego, kto ma link, mogą nie trafić na listę
  plików i wtedy nie zostaną pobrane.
- Dokument Google większy niż 10 MB da się wyeksportować tylko po zalogowaniu, a nie z kluczem.

Jeśli klucz kiedykolwiek wycieknie, usuń go na stronie **Credentials** i utwórz nowy.

#### Sposób B: logowanie dla linków prywatnych

Tu logujesz się w CloudLink do konta Google, a program może pobrać wszystko, do czego to konto ma dostęp.
W konsoli tworzysz tak zwanego *klienta OAuth*. Należy on do Twojego projektu, a logować się przez niego mogą tylko
konta, które wpiszesz na listę.

> Te kroki są zgodne z aktualną dokumentacją Google i z kodem CloudLink, ale logowania do Google w CloudLink nie
> wypróbowano jeszcze z prawdziwą usługą Google. Na razie przeszło ono tylko testy automatyczne z lokalnym serwerem,
> który zastępuje Google, a zrzuty ekranu CloudLink poniżej pokazują przykładowe dane. Jeśli któryś krok nie zgadza
> się z tym, co widzisz, albo logowanie nie działa, [zgłoś problem](https://github.com/lukasz-gratkowski/cloud-link/issues).

**W konsoli Google Cloud**, w projekcie z sekcji [Zanim zaczniesz](#zanim-zaczniesz-projekt-z-drive-api):

1. Otwórz menu → **Google Auth platform**. W nowym projekcie zobaczysz informację, że platforma nie jest jeszcze
   skonfigurowana; kliknij **Get started** (rozpocznij).
2. Wypełnij cztery części, klikając **Next** (dalej) po każdej z pierwszych trzech:
    - **App Information**: nazwa w polu **App name**, na przykład `My CloudLink` (Google nie przyjmuje nazw, które
      naśladują jego własne produkty), oraz Twój adres e-mail w polu **User support email**.
    - **Audience**: **External** (zewnętrzni).
    - **Contact Information**: Twój adres e-mail.
    - **Finish**: zaznacz zgodę na zasady Google dotyczące danych użytkowników, kliknij **Continue**, a potem
      **Create**.
3. **Dopisz się do użytkowników testowych.** Otwórz **Audience** i w sekcji **Test users** kliknij **Add users**.
   Wpisz adres konta Google, na które będziesz się logować, oraz adresy innych kont, które mają mieć taką
   możliwość, a potem kliknij **Save**. Google odrzuca każde konto spoza tej listy.
4. **Określ, o co aplikacja może prosić.** Otwórz **Data Access** → **Add or remove scopes**. Zaznacz wiersz,
   w którym zakres kończy się na `/auth/drive.readonly` (z opisem *See and download all your Google Drive files*,
   czyli wyświetlanie i pobieranie wszystkich Twoich plików z Google Drive), albo wklej
   `https://www.googleapis.com/auth/drive.readonly` do pola **Manually add scopes**. Kliknij **Update**, a potem
   **Save**.
5. **Utwórz klienta.** Otwórz **Clients** → **Create client**. W polu **Application type** wybierz **Desktop app**,
   w polu **Name** wpisz dowolną nazwę, nie zaznaczaj pola wyboru dotyczącego agenta opartego na AI i kliknij
   **Create**.
6. **Od razu skopiuj identyfikator klienta i klucz tajny klienta** z okna, które pokaże Google, albo pobierz
   udostępniony tam plik JSON: obie wartości są w nim zapisane jako `client_id` i `client_secret` (plik otworzysz
   w Notatniku). Cały klucz tajny Google pokazuje tylko ten jeden raz. Jeśli go nie skopiujesz, otwórz klienta
   na stronie **Clients**, kliknij **Add secret** i skopiuj nowy klucz. Klucz tajny i plik traktuj jak hasło: nie publikuj ich
   i pilnuj, żeby nie trafiły do niczego, co dołączasz do zgłoszenia problemu.

Strona przeglądu może ostrzegać, że aplikacja nie jest zweryfikowana albo że brakuje konta rozliczeniowego. Jeśli
korzystasz z aplikacji tylko na własny użytek, możesz te ostrzeżenia zignorować.

**W CloudLink:**

1. Kliknij przycisk Google w prawym górnym rogu. Widnieje na nim **Google: skonfiguruj** albo, jeśli masz już
   zapisany klucz API, **Google: tylko linki publiczne**.

    <img src="images/google-signin-1-google-button.png" width="720" alt="Okno CloudLink z zaznaczonym przyciskiem Google">
2. Otworzy się okno **Ustawienia**, bo nie zapisano jeszcze żadnego klienta. Wklej identyfikator do pola
   **Identyfikator klienta OAuth (logowanie)**, klucz tajny do pola **Klucz tajny klienta OAuth** i kliknij **Zapisz**.

    <img src="images/google-signin-2-paste-client.png" width="448" alt="Ustawienia CloudLink z zaznaczonymi polami identyfikatora klienta i klucza tajnego klienta oraz przyciskiem Zapisz">
3. Przeglądarka otworzy strony Google, a CloudLink będzie czekać, aż się zalogujesz.

    <img src="images/google-signin-3-waiting.png" width="720" alt="CloudLink czeka na logowanie do konta Google">

    W przeglądarce:

    - Wybierz konto Google, które jest na liście użytkowników testowych. Jeśli Google nie zapyta o konto, użyje
      konta zalogowanego w przeglądarce.
    - Google wyświetli komunikat **Google hasn't verified this app** (Google nie zweryfikował tej aplikacji). Tak
      ma być: to Twoja własna aplikacja w fazie testów. Kliknij **Continue**.
    - Google zapyta, czy aplikacja może *see and download all your Google Drive files* (wyświetlać i pobierać
      wszystkie Twoje pliki z Google Drive). Kliknij **Continue** (przycisk może się nazywać **Allow**).
    - Gdy strona pokaże komunikat *Zalogowano*, wróć do CloudLink.
4. Na przycisku Google widać teraz Twój adres e-mail i zieloną kropkę. Wklej link prywatny i kliknij **Pobierz**.

    <img src="images/google-signin-4-done.png" width="720" alt="CloudLink zalogowany do Google po zakończonym pobieraniu folderu prywatnego">

Jeśli zamiast tego otworzysz **Ustawienia** ikoną koła zębatego i tam zapiszesz klienta, nic więcej nie stanie się
samo: aby się zalogować, kliknij przycisk Google.

**Co siedem dni.** Po tych krokach aplikacja zostaje w Google w stanie *Testing* (testowanie), a w tym stanie Google
unieważnia logowanie siedem dni po udzieleniu zgody. CloudLink nie sygnalizuje tego aż do następnego pobierania;
wtedy przeglądarka otworzy się ponownie i zalogujesz się tak jak w kroku 3 w CloudLink.

**W organizacji Google Workspace**, jeśli projekt należy do organizacji, możesz w kroku 2 w konsoli wybrać
**Internal** (wewnętrzni) zamiast **External**. Logować się mogą wtedy tylko członkowie organizacji, a użytkownicy
testowi nie są potrzebni.

**Jeśli przeglądarka pokaże błąd, zamiast odesłać Cię do CloudLink**, program tego nie widzi i dalej czeka.
Kliknij **Zatrzymaj**, usuń przyczynę błędu i jeszcze raz kliknij przycisk Google.

| Komunikat Google | Typowa przyczyna |
|---|---|
| Access blocked (dostęp zablokowany), error 403 `access_denied` | Konta nie ma na liście użytkowników testowych (krok 3 w konsoli) albo przeglądarka użyła innego konta Google. |
| Error 401 `invalid_client` albo `deleted_client` | Identyfikator klienta w Ustawieniach różni się od tego w konsoli albo klienta tam usunięto. Google sam usuwa też klienta, którego nikt nie używał przez sześć miesięcy. Utwórz nowego klienta i wklej jego identyfikator i klucz tajny. |
| Error 400 `redirect_uri_mismatch` | Klienta utworzono z innym typem niż **Desktop app**. |
| Error 400 `admin_policy_enforced` albo `policy_enforced` | Administrator w firmie lub szkole albo Program ochrony zaawansowanej Google nie pozwala na to temu kontu. |

**Cofanie dostępu.** W CloudLink kliknij przycisk Google i potwierdź wylogowanie. Aby cofnąć uprawnienie po stronie
Google, otwórz <https://myaccount.google.com/linkedapps>. W konsoli możesz usunąć klienta na stronie **Clients**,
a klucz na stronie **Credentials**. Google sam usuwa klienta, którego nikt nie używał przez sześć miesięcy.

## Sprawdzanie pobranego pliku

Ta sekcja opisuje plik `CloudLink.exe` pobrany z serwisu GitHub. Kopię zainstalowaną ze sklepu Microsoft Store
(AMG CloudLink) sprawdza i podpisuje sam sklep, więc nic z tego jej nie dotyczy.

Plik exe CloudLink jest podpisany, ale certyfikatem z podpisem własnym. Dlatego przy pierwszym uruchomieniu Windows
pokaże komunikat *System Windows ochronił ten komputer* (w angielskiej wersji systemu: *Windows protected your PC*)
i poda, że wydawca jest nieznany. Wybierz wtedy **Więcej informacji → Uruchom mimo to**. Przeglądarka może też
poprosić o potwierdzenie, że chcesz zachować pobrany plik. Jeśli w systemie Windows 11 jest włączona Inteligentna
kontrola aplikacji (Smart App Control), może ona zablokować program i nie zaproponować opcji **Uruchom mimo to**.

Aby sprawdzić, czy masz dokładnie ten plik, który opublikowano, porównaj jego sumę kontrolną z sumą zapisaną
w pliku `SHA256SUMS.txt` z tego samego [wydania w serwisie GitHub](https://github.com/lukasz-gratkowski/cloud-link/releases):

```powershell
Get-FileHash .\CloudLink.exe -Algorithm SHA256
```

Obie sumy muszą być identyczne. Wielkość liter nie ma znaczenia: `Get-FileHash` wypisuje sumę wielkimi literami,
a w pliku jest zapisana małymi. Więcej o podpisie przeczytasz w dokumencie
[Weryfikacja i podpisywanie](../SIGNING.md) (po angielsku).

## Rozwiązywanie problemów

| Co widzisz | Co zrobić |
|---|---|
| *Nie znaleziono albo link już nie działa* | Link jest niekompletny, został wycofany albo zalogowane konto nie ma prawa go otworzyć. Sprawdź to, otwierając link w przeglądarce na tym samym koncie. |
| *Nie znaleziono* przy linku Google Drive, gdy na przycisku Google widnieje **Google: tylko linki publiczne** | Link jest prywatny, a klucz API otwiera tylko linki publiczne. Kliknij przycisk Google i zaloguj się; zobacz [sposób B](#sposób-b-logowanie-dla-linków-prywatnych). |
| *Odmowa dostępu* | Zaloguj się na konto, któremu udostępniono ten element. |
| *SharePoint odpowiedział stroną zamiast udostępnionego elementu* albo inna odpowiedź SharePoint, która nie jest odmową | SharePoint nie otworzył tego linku gościowi bez konta tak, jak oczekuje tego CloudLink. Jeśli masz konto, które może otworzyć ten link, kliknij przycisk Microsoft, zaloguj się i jeszcze raz kliknij **Pobierz**: CloudLink otworzy wtedy link po zalogowaniu. |
| *SharePoint nie rozpoznaje tego linku* | Link wygasł, nie został skopiowany w całości albo usunęła go osoba, która go udostępniła. W oknie przeglądania prywatnego (InPrivate) zobaczysz to samo (*This link has been removed*, czyli link został usunięty). Poproś nadawcę o nowy link. |
| *Microsoft nie otwiera tego linku służbowego lub szkolnego dla zalogowanego konta* | Link nie otworzył się bez konta, a zalogowane konto nie należy do kont, które dopuszcza organizacja tego linku. Otwórz link w oknie przeglądania prywatnego (InPrivate): jeśli i tam trzeba się zalogować, poproś nadawcę o link z ustawieniem *Anyone with the link* (każdy, kto ma link) albo zaloguj się na konto z tej organizacji. |
| *Link nie otwiera się już bez konta* albo *SharePoint przestał wpuszczać CloudLink jako gościa* w trakcie pobierania | Gdy CloudLink pobierał pliki, link został wyłączony, ograniczony do określonych osób albo wygasł. Pliki, które już mają stan Gotowe, są kompletne. Poproś nadawcę o nowy link. |
| *SharePoint nie podał adresu pobierania tego pliku* | Link prawdopodobnie pozwala tylko oglądać pliki, bez pobierania (ustawienie *Block download*, czyli blokowanie pobierania). Poproś nadawcę o link, który pozwala pobierać pliki. |
| *Odmowa dostępu* przy linku Google Drive, gdy używasz klucza API | Słowa *Odmowa dostępu* CloudLink umieszcza przed kilkoma różnymi odpowiedziami Google, więc najpierw przeczytaj resztę wiersza. Jeśli jest w niej mowa, że plik jest za duży do wyeksportowania, zobacz niżej wiersz o dokumentach Google. Jeśli wspomina o limicie liczby żądań (rate limit), a wiersz kończy się słowami *Ponowna próba za n s*, CloudLink sam ponawia próby i nie musisz nic robić. W pozostałych przypadkach klucz prawdopodobnie nie ma prawa korzystać z Drive API: sprawdź, czy jego ograniczenie API to **Google Drive API**, czy w **Application restrictions** wybrano **None** i czy w projekcie jest włączone Drive API. Potem odczekaj pięć minut. Zobacz [sposób A](#sposób-a-klucz-api-dla-linków-które-każdy-może-otworzyć). |
| *API key not valid* | Klucz wpisano z błędem albo usunięto go w konsoli. Skopiuj go ponownie do Ustawień. |
| *Twoja organizacja wymaga, aby administrator zatwierdził aplikację CloudLink* / **Need admin approval** w przeglądarce | Twoja firma lub szkoła nie pozwala samodzielnie zatwierdzać aplikacji. Zamknij stronę, a jeśli CloudLink nadal czeka, kliknij w nim **Zatrzymaj**. Potem zobacz [Konta służbowe i szkolne](../APP-REGISTRATION.md#work-and-school-accounts) (po angielsku). |
| Strona Microsoft pokazuje błąd zamiast formularza logowania | Błąd tkwi w rejestracji aplikacji, przez którą loguje się CloudLink, a nie w Twoim koncie. Kliknij **Zatrzymaj** i [zgłoś problem](https://github.com/lukasz-gratkowski/cloud-link/issues). Dopóki nie zostanie naprawiony, możesz wpisać w Ustawieniach własny identyfikator aplikacji; zobacz [APP-REGISTRATION.md](../APP-REGISTRATION.md#creating-a-registration) (po angielsku). |
| Komunikat *Oczekiwanie na logowanie do konta Google* nie znika | Google pokazuje błąd w przeglądarce; najczęstsze wymienia tabela w opisie [sposobu B](#sposób-b-logowanie-dla-linków-prywatnych). Kliknij **Zatrzymaj**, usuń przyczynę i jeszcze raz kliknij przycisk Google. |
| *Nie udało się zalogować* zaraz po tym, jak przeglądarka pokazała *Zalogowano* (Google) | Klucz tajny klienta w Ustawieniach jest błędny. Skopiuj go jeszcze raz albo dodaj w konsoli nowy klucz tajny i wklej go. |
| Po zalogowaniu przeglądarka informuje, że nie może połączyć się ze stroną pod adresem `127.0.0.1` | Logowanie dokończono dopiero wtedy, gdy CloudLink przestał już czekać (kliknięto **Zatrzymaj** albo minęło dziesięć minut). Kliknij przycisk Google i zaloguj się ponownie. |
| *Upłynął czas na zalogowanie się do konta Microsoft* albo *Upłynął czas na zalogowanie się do konta Google* | Stronę w przeglądarce zamknięto albo przez ponad dziesięć minut nie dokończono na niej logowania. Kliknij przycisk Microsoft lub Google w prawym górnym rogu i zaloguj się ponownie. Jeśli strona Microsoft pokazała **Need admin approval**, zobacz wiersz o tym komunikacie wyżej. |
| *Anulowano logowanie do konta Microsoft albo nie udzielono uprawnienia* (lub ten sam komunikat z nazwą *Google*) | Kliknij przycisk Microsoft lub Google w prawym górnym rogu, zaloguj się ponownie i na stronie uprawnień wyraź zgodę: bez tego uprawnienia CloudLink nie zadziała. |
| *Usługa poprosiła o zwolnienie tempa* albo, przy Google Drive, *Odmowa dostępu* ze wzmianką o limicie liczby żądań, a po nich *Ponowna próba za n s* | Nic. CloudLink odczeka i będzie pobierać dalej. Jeśli zdarza się to często, zmniejsz w Ustawieniach wartość **Pliki pobierane jednocześnie**. |
| *Za mało wolnego miejsca* | Wybierz inny folder albo zwolnij trochę miejsca, a potem ponownie kliknij **Pobierz**. |
| **Google hasn't verified this app** w przeglądarce | To normalne przy własnym projekcie w stanie *Testing*. Kliknij **Continue**. |
| Przeglądarka otwiera logowanie do Google, choć CloudLink był już zalogowany | W stanie *Testing* logowanie w Google jest ważne siedem dni. Zaloguj się ponownie. |
| Pobieranie dokumentu Google kończy się błędem *too large to be exported* (za duży do wyeksportowania) | Dokumenty większe niż 10 MB da się wyeksportować tylko po zalogowaniu, a nie z kluczem API. |
| `CloudLink.exe` pokazuje okno dopiero po kilku sekundach | To normalne przy pierwszym uruchomieniu nowej wersji: program najpierw się rozpakowuje (zobacz [Gdzie CloudLink przechowuje dane](#gdzie-cloudlink-przechowuje-dane)). Każde kolejne uruchomienie trwa około sekundy. |
| Przy uruchamianiu CloudLink Windows pokazuje *Nieznany wydawca* (*Unknown publisher*) | Zobacz [Sprawdzanie pobranego pliku](#sprawdzanie-pobranego-pliku). |
| Windows blokuje CloudLink i nie proponuje opcji **Uruchom mimo to** | W systemie Windows 11 jest włączona Inteligentna kontrola aplikacji (Smart App Control). Zobacz [Sprawdzanie pobranego pliku](#sprawdzanie-pobranego-pliku). |
| Coś innego | Kliknij **Pomoc → Otwórz dziennik**. Dziennik pokazuje, co się stało, razem z treścią błędu zwróconą przez usługę. |

## Gdzie CloudLink przechowuje dane

CloudLink przechowuje ustawienia, sesje logowania i dziennik w jednym folderze. Okno **Pomoc** pokazuje jego ścieżkę
i pozwala go otworzyć.

- `CloudLink.exe` z serwisu GitHub: `%LOCALAPPDATA%\CloudLink`. Folder zostaje na dysku, dopóki go nie usuniesz.
- Wersja zainstalowana ze sklepu Microsoft Store:
  `%LOCALAPPDATA%\Packages\AMGCloudEngineering.AMGCloudLink_zwcny3vzz9sd6\LocalCache\Local\CloudLink`. Windows usuwa
  ten folder, gdy odinstalujesz CloudLink.

Obie wersje mają osobne ustawienia i sesje logowania, a naraz może działać tylko jedna z nich: gdy uruchomisz drugą,
na wierzch wysunie się okno pierwszej.

W folderze są:

- `settings.json`: Twoje ustawienia, w tym adres każdego zalogowanego konta i ostatnio używany folder. Klucz API
  Google i klucz tajny klienta są w nim zaszyfrowane dla Twojego konta Windows.
- `microsoft.token`, `google.token`: sesje logowania, zaszyfrowane dla Twojego konta Windows.
- `cloudlink.log`: dziennik.

Usunięcie folderu przywraca CloudLink do stanu początkowego. CloudLink oznacza pobrane pliki jako pochodzące
z internetu, tak samo jak robią to przeglądarki, więc Windows i Office stosują przy ich otwieraniu zwykłe środki
ostrożności.

### Rozpakowany program (`CloudLink.exe` z serwisu GitHub)

Plik `CloudLink.exe` zawiera cały program. Przy pierwszym uruchomieniu danej wersji rozpakowuje się do folderu
`%TEMP%\.net\CloudLink`, a dokładniej do jego podfolderu o nazwie złożonej z 12 znaków, i stamtąd działa. Każda
wersja ma osobny podfolder (około 150 MB). Kopia, której nazwę zmieniła przeglądarka, na przykład
`CloudLink (1).exe`, rozpakowuje się zamiast tego do folderu `%TEMP%\.net\CloudLink (1)`. W tych folderach nie
ma ustawień ani sesji logowania.

Kilka sekund po uruchomieniu CloudLink usuwa foldery, które zostawiły tam inne wersje. Folder, który jest
w użyciu albo w którym coś zapisano w ciągu ostatnich dziesięciu minut, zostaje do któregoś z kolejnych
uruchomień.

Aby samodzielnie usunąć rozpakowany program, zamknij CloudLink i usuń folder `%TEMP%\.net\CloudLink` (oraz
folder `CloudLink (1)` obok niego, jeśli taki jest). Przy następnym uruchomieniu program rozpakuje się ponownie.
Wersja ze sklepu Microsoft Store niczego nie rozpakowuje: instaluje ją Windows, a gdy odinstalujesz CloudLink,
Windows ją usuwa.
