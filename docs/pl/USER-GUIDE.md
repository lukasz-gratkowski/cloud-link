English: [CloudLink user guide](../USER-GUIDE.md)

# Instrukcja obsługi CloudLink

**Spis treści**

- [Jak uzyskać CloudLink](#jak-uzyskać-cloudlink)
- [Okno](#okno)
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

## Jak uzyskać CloudLink

- **Microsoft Store**: zainstaluj aplikację [AMG CloudLink](https://apps.microsoft.com/detail/9NWN67GFKTF3). Microsoft Store
  podpisuje ją i dba o jej aktualizacje.
- **GitHub**: pobierz plik `CloudLink.exe` z
  [najnowszego wydania](https://github.com/lukasz-gratkowski/cloud-link/releases/latest). To pojedynczy plik, który
  nie wymaga instalowania; zobacz [Sprawdzanie pobranego pliku](#sprawdzanie-pobranego-pliku).

## Okno

<img src="images/downloading-light.png" width="720" alt="Okno CloudLink">

Od góry do dołu:

1. **Konta, Pomoc i Ustawienia** (w prawym górnym rogu). Zielona kropka oznacza, że konto jest zalogowane.
   Kliknij konto, aby się zalogować lub wylogować. Przycisk **?** lub klawisz <kbd>F1</kbd> otwiera okno **Pomoc**.
2. **Link udostępniania** i **Zapisz w**. Co pobrać i dokąd. Przycisk **Pobierz** rozpoczyna pobieranie; w trakcie
   pobierania w tym samym miejscu jest przycisk **Zatrzymaj**.
3. **Stan**. Co dzieje się w tej chwili: postęp ogólny, szybkość, pozostały czas oraz liczba plików gotowych,
   pozostałych do pobrania i z problemami.
4. **Pliki**. Każdy plik z własnym postępem i stanem. Przyciski **W toku** i **Problemy** zawężają
   listę.

## Język

CloudLink używa języka wyświetlania systemu Windows: w polskim systemie Windows działa po polsku, a w każdym innym
po angielsku. Aby wybrać język samodzielnie, otwórz **Ustawienia**, w polu **Język** wybierz **Jak w systemie Windows**,
**English** albo **Polski** i kliknij **Zapisz**. Zmiana zacznie obowiązywać po ponownym uruchomieniu CloudLink; aby
przełączyć język od razu, zamknij CloudLink i uruchom go ponownie.

Dziennik pozostaje w języku angielskim, aby każdy, kto Ci pomaga, mógł go przeczytać. Komunikaty o błędach, które
widać także w oknie, są w nim zapisywane w języku okna.

## Pobieranie

1. Wklej link udostępniania. Kilka linków umieść w osobnych wierszach. Link możesz też upuścić na okno.
2. Sprawdź folder w polu **Zapisz w**. Udostępniony folder o nazwie *Wakacje* zostanie zapisany jako
   `<Zapisz w>\Wakacje\...`.
3. Kliknij **Pobierz**.

CloudLink najpierw przegląda link, aby znaleźć wszystkie pliki, a potem pobiera po cztery pliki jednocześnie (tę
liczbę można zmienić w oknie **Ustawienia**).

### Zatrzymywanie i wznawianie

W dowolnej chwili możesz kliknąć **Zatrzymaj**. Ukończone pliki zostają, a nieukończone są zachowywane
z rozszerzeniem `.part`. Kliknij **Wznów** (albo **Pobierz** z tym samym linkiem i folderem, nawet po kilku dniach),
a CloudLink będzie kontynuować od miejsca, w którym się zatrzymał. Pliki, które są już kompletne, nie są pobierane
ponownie.

Tak samo jest po zerwaniu połączenia, uśpieniu komputera, awarii lub ponownym uruchomieniu komputera.

### Co oznaczają stany

| Stan | Znaczenie |
|---|---|
| Oczekuje | Plik czeka w kolejce. |
| wartość procentowa | Trwa pobieranie. |
| Sprawdzanie | Plik został pobrany i jest porównywany z sumą kontrolną podaną przez usługę. |
| *przyczyna*. Ponowna próba za *n* s | Coś poszło nie tak i CloudLink samodzielnie ponawia próbę. |
| Oczekiwanie na przywrócenie połączenia z siecią | Komputer jest offline. Nic nie zostało utracone; pobieranie będzie kontynuowane, gdy sieć wróci. |
| Gotowe | Plik jest kompletny i sprawdzony. |
| Pobrano wcześniej | Plik był już na miejscu po wcześniejszym pobieraniu. |
| Pominięto: *przyczyna* | Element nie ma zawartości w postaci pliku, na przykład formularz Google. |
| Błąd: *przyczyna* | CloudLink zrezygnował po wielokrotnych próbach. Kliknij **Spróbuj ponownie**. |
| Zatrzymano | W trakcie pobierania tego pliku kliknięto **Zatrzymaj**. |

## Konta

### OneDrive i SharePoint

**Linki organizacji udostępnione każdemu nie wymagają konta.** Jeśli link z usługi OneDrive lub SharePoint firmy
albo szkoły (`...sharepoint.com`) jest udostępniony *każdemu, kto ma link*, po prostu kliknij **Pobierz**.
CloudLink otwiera go tak jak okno przeglądania prywatnego (InPrivate), jako gość, i nic nie prosi o zalogowanie.
Jeśli link nie otwiera się w ten sposób, na przykład dlatego, że jest udostępniony tylko określonym osobom albo
tylko osobom w organizacji, CloudLink wyświetla komunikat *Ten link nie otworzył się bez konta, więc wymaga
zalogowania do konta Microsoft* i postępuje tak, jak opisano poniżej.

W przypadku każdego innego linku OneDrive kliknij **Pobierz** albo **Microsoft: zaloguj się**. Otworzy się
przeglądarka; zaloguj się w niej przy użyciu konta Microsoft, które może otworzyć link. Nie potrzebujesz konta Azure,
dzierżawy (tenant) ani niczego innego od firmy Microsoft poza tym kontem.

Użyj rodzaju konta zgodnego z linkiem: osobistego konta Microsoft dla linków z osobistego konta OneDrive
(`1drv.ms`, `onedrive.live.com`), a konta służbowego lub szkolnego dla linków z organizacji (`...sharepoint.com`).
Link z osobistego konta OneDrive udostępniony *każdemu* można otworzyć przy użyciu dowolnego osobistego konta. Link
organizacji, który nie otwiera się bez konta, otwiera się tylko dla kont dopuszczonych przez tę organizację, a konto
osobiste zwykle do nich nie należy; CloudLink wyświetla wtedy komunikat *Microsoft nie otwiera tego linku służbowego
lub szkolnego dla zalogowanego konta*. Poproś nadawcę o link typu *Anyone with the link* (każdy, kto ma link) albo
zaloguj się przy użyciu konta tej organizacji.

Strona uprawnień Microsoft informuje, że aplikacja może *edytować* Twoje pliki. Microsoft Graph otwiera linki
udostępniania tylko aplikacjom z uprawnieniem do odczytu i zapisu, więc nie da się uniknąć prośby o to uprawnienie.
CloudLink tylko pobiera: nigdy niczego nie przekazuje do chmury, nie zmienia ani nie usuwa plików. (Otwarcie linku
zostaje odnotowane jako otwarcie przez Twoje konto, tak samo jak przy otwarciu go w przeglądarce.) Strona nazywa też
aplikację *niezweryfikowaną*, co dotyczy programu biznesowego Microsoft, a nie samej aplikacji.

Jeśli przycisk ma zamiast tego etykietę **Microsoft: skonfiguruj**, ta kopia CloudLink została zbudowana bez
identyfikatora aplikacji i trzeba go wpisać w oknie **Ustawienia**; zobacz
[APP-REGISTRATION.md](../APP-REGISTRATION.md#creating-a-registration) (po angielsku).

**Konta służbowe lub szkolne.** Domyślnie organizacje nie pozwalają swoim użytkownikom samodzielnie zatwierdzać
aplikacji takich jak ta. Jeśli strona Microsoft wyświetla komunikat **Need admin approval** (wymagane zatwierdzenie
przez administratora), administrator musi raz zatwierdzić CloudLink dla całej organizacji; w pliku
[APP-REGISTRATION.md](../APP-REGISTRATION.md#work-and-school-accounts) (po angielsku) znajdziesz link, który należy mu
wysłać, oraz inne możliwości.

### Google Drive

CloudLink nie ma własnej rejestracji w Google, więc zanim będzie mógł odczytywać Google Drive, musisz samodzielnie
utworzyć dla niego dostęp w konsoli Google Cloud. Robi się to raz. Korzystanie w ten sposób z Drive API jest obecnie
bezpłatne, a cała konfiguracja zajmuje od dziesięciu do piętnastu minut.

Są dwa sposoby. Wybierz sposób według rodzaju linku, który chcesz pobrać; możesz skonfigurować oba.

| Co chcesz pobrać | Sposób | Co tworzysz w konsoli |
|---|---|---|
| Linki, które może otworzyć każdy, kto ma link | [A: klucz API](#sposób-a-klucz-api-dla-linków-które-każdy-może-otworzyć) | Klucz API |
| Linki prywatne: pliki udostępnione Twojemu kontu Google lub Twoje własne | [B: logowanie](#sposób-b-logowanie-dla-linków-prywatnych), jeszcze niesprawdzony z Google | Ekran zgody i klient typu „Desktop app”; następnie logujesz się kontem Google |

Po zalogowaniu (sposób B) CloudLink używa logowania dla każdego linku Google, a klucz nie jest już używany.

#### Zanim zaczniesz: projekt z Drive API

Oba sposoby zaczynają się tak samo. Potrzebujesz konta Google z włączoną weryfikacją dwuetapową; Google wymaga jej,
zanim otworzy konsolę Cloud.

1. Otwórz <https://console.cloud.google.com> i zaloguj się. Jeśli Google o to poprosi, zaakceptuj warunki korzystania
   z usług Google. Do niczego w tej instrukcji nie potrzebujesz bezpłatnego okresu próbnego, konta rozliczeniowego
   ani karty płatniczej; jeśli Google je zaproponuje, zamknij ofertę.
2. **Utwórz projekt.** Otwórz menu (☰) → **IAM & Admin** → **Create a Project** (utwórz projekt). Wpisz nazwę
   w polu **Project name**, na przykład `CloudLink`, i kliknij **Create**. Gdy powiadomienie Google poinformuje
   o utworzeniu projektu, otwórz projekt z tego powiadomienia albo wybierz go z listy projektów u góry strony.
   Przejdź dalej dopiero wtedy, gdy jego nazwa będzie tam widoczna.
3. **Włącz Drive API.** Menu → **APIs & Services** (interfejsy API i usługi) → **Library** (biblioteka), znajdź
   **Google Drive API**, otwórz je i kliknij **Enable** (włącz). Ten adres prowadzi bezpośrednio tam:
   <https://console.cloud.google.com/flows/enableapi?apiid=drive.googleapis.com>.

Google od czasu do czasu zmienia nazwy. Jeśli etykieta podana tutaj nieco różni się od tego, co widzisz, wybierz
najbliższy odpowiednik. Nazwy z konsoli Google Cloud i ze stron Google podano po angielsku, czasem z objaśnieniem
w nawiasie; jeśli widzisz je po polsku, szukaj ich polskich odpowiedników.

#### Sposób A: klucz API dla linków, które każdy może otworzyć

Klucz API identyfikuje wobec Google Twój projekt, a nie Ciebie. Dzięki niemu CloudLink może odczytać tylko to, co
jest udostępnione jako *Anyone with the link* (każdy, kto ma link). Najpierw wykonaj kroki z sekcji
[Zanim zaczniesz](#zanim-zaczniesz-projekt-z-drive-api).

1. W konsoli Cloud otwórz menu → **APIs & Services** → **Credentials** (dane logowania), a następnie
   **Create credentials** → **API key** (klucz API).
2. Wypełnij panel tak, jak zaznaczono na obrazku.

    <img src="../images/google-key-console.png" width="416" alt="Panel Create API key w konsoli Google Cloud z czterema zaznaczonymi miejscami">

    - Znacznik **1**, **Name**: dowolna nazwa, która przypomni Ci, do czego służy klucz, na przykład `CloudLink`.
    - Znacznik **2**, **Select API restrictions**: otwórz listę i zaznacz **Google Drive API**, nic więcej.
      Lista pokazuje tylko interfejsy API włączone w projekcie; jeśli brakuje na niej Google Drive API, wróć do
      kroku 3 sekcji *Zanim zaczniesz*.
    - Znacznik **3**, **Application restrictions**: pozostaw **None** (brak). Pozostałe opcje są przeznaczone dla
      witryn internetowych, aplikacji na telefony i serwerów o stałym adresie. Przy dwóch pierwszych Google odrzuca
      żądania CloudLink, a przy trzeciej przyjmuje je tylko z adresów znajdujących się na liście klucza.
    - Znacznik **4**: kliknij **Create**.

    Uwaga o koncie usługi (service account) w tym panelu dotyczy innych usług Google i nie ma tu zastosowania.
3. Google wyświetli nowy klucz. Skopiuj go. Traktuj go jak hasło: nie publikuj go ani nikomu nie wysyłaj.
4. W CloudLink kliknij przycisk **Ustawienia**, czyli ikonę koła zębatego w prawym górnym rogu.

    <img src="images/google-key-1-settings.png" width="720" alt="Okno CloudLink z zaznaczonym przyciskiem Ustawienia">
5. Wklej klucz w polu **Klucz API (linki publiczne)** i kliknij **Zapisz**.

    <img src="images/google-key-2-paste-key.png" width="480" alt="Ustawienia CloudLink z zaznaczonym polem klucza API i przyciskiem Zapisz">

    Przycisk Google w prawym górnym rogu ma teraz etykietę **Google: tylko linki publiczne**.
6. Wklej link Google Drive i kliknij **Pobierz**.

    <img src="images/google-key-3-paste-link.png" width="720" alt="Okno CloudLink z wklejonym linkiem Google Drive i zaznaczonym przyciskiem Pobierz">

    CloudLink wyświetli listę plików, do których prowadzi link, i pobierze je.

    <img src="images/google-key-4-done.png" width="720" alt="CloudLink po zakończonym pobieraniu z Google Drive">

Zanim nowy klucz albo zmiana jego ograniczeń zacznie działać, może minąć do pięciu minut.

Czego klucz nie potrafi:

- Otwiera tylko to, co jest publiczne. Pobieranie z linku prywatnego kończy się komunikatem *Nie znaleziono*; do
  takich linków użyj sposobu B.
- Elementy w folderze publicznym, które same nie są dostępne dla każdego, kto ma link, mogą zostać pominięte na
  liście, więc nie zostaną pobrane.
- Dokumentu Google większego niż 10 MB nie można wyeksportować przy użyciu klucza, tylko po zalogowaniu.

Jeśli klucz kiedykolwiek wycieknie, usuń go na stronie **Credentials** i utwórz nowy.

#### Sposób B: logowanie dla linków prywatnych

W tym sposobie logujesz się do Google z poziomu CloudLink, a CloudLink może pobrać wszystko, co może otworzyć to
konto Google. To, co tworzysz w konsoli, nazywa się *klientem OAuth*. Należy on do Twojego projektu i logować się
przez niego mogą tylko konta, które wpiszesz na listę.

> Te kroki są zgodne z aktualną dokumentacją Google i z kodem CloudLink, ale logowania do Google w CloudLink nie
> wypróbowano jeszcze z samym Google. Dotąd przeszło ono tylko testy automatyczne z lokalnym serwerem zastępczym,
> a poniższe obrazy CloudLink pokazują przykładowe dane. Jeśli któryś krok nie zgadza się z tym, co widzisz, albo
> logowanie nie działa, [zgłoś problem](https://github.com/lukasz-gratkowski/cloud-link/issues).

**W konsoli Google Cloud**, w projekcie z sekcji [Zanim zaczniesz](#zanim-zaczniesz-projekt-z-drive-api):

1. Otwórz menu → **Google Auth platform**. W nowym projekcie pojawi się informacja, że platforma nie jest jeszcze
   skonfigurowana; kliknij **Get started** (rozpocznij).
2. Wypełnij cztery części, klikając **Next** (dalej) po każdej z pierwszych trzech:
    - **App Information**: nazwa w polu **App name**, na przykład `My CloudLink` (Google nie przyjmuje nazw
      naśladujących jego własne produkty), oraz Twój adres w polu **User support email**.
    - **Audience**: **External** (zewnętrzni).
    - **Contact Information**: Twój adres e-mail.
    - **Finish**: zaznacz zgodę na zasady Google dotyczące danych użytkowników, kliknij **Continue**, a następnie
      **Create**.
3. **Dodaj siebie jako użytkownika testowego.** Otwórz **Audience** i w sekcji **Test users** kliknij **Add users**.
   Wpisz adres Google, którym będziesz się logować, oraz każdy inny, który ma mieć taką możliwość, i kliknij **Save**.
   Google odrzuca każde konto, którego nie ma na tej liście.
4. **Określ, o co aplikacja może prosić.** Otwórz **Data Access** → **Add or remove scopes**. Zaznacz wiersz,
   którego zakres kończy się na `/auth/drive.readonly` (opisany jako *See and download all your Google Drive files*,
   czyli wyświetlanie i pobieranie wszystkich Twoich plików z Google Drive), albo wklej
   `https://www.googleapis.com/auth/drive.readonly` w polu **Manually add scopes**. Kliknij **Update**, a następnie
   **Save**.
5. **Utwórz klienta.** Otwórz **Clients** → **Create client**. W polu **Application type** wybierz **Desktop app**,
   wpisz dowolną nazwę w polu **Name**, pozostaw niezaznaczone pole dotyczące agenta opartego na AI i kliknij
   **Create**.
6. **Od razu skopiuj identyfikator klienta i klucz tajny klienta** z okna dialogowego, które wyświetli Google, albo
   pobierz oferowany tam plik JSON; w tym pliku są to wartości `client_id` i `client_secret` (otwórz go w Notatniku).
   Google pokazuje cały klucz tajny tylko ten jeden raz. Jeśli nie udało się go skopiować, otwórz klienta na stronie
   **Clients**, kliknij **Add secret** i skopiuj nowy. Traktuj klucz tajny i plik jak hasło: nie publikuj ich i nie
   dołączaj ich do niczego, co załączasz do zgłoszenia problemu.

Strona przeglądu może ostrzegać, że aplikacja nie jest zweryfikowana albo że nie ma konta rozliczeniowego. Przy
użytku własnym można te ostrzeżenia zignorować.

**W CloudLink:**

1. Kliknij przycisk Google w prawym górnym rogu. Ma on etykietę **Google: skonfiguruj** albo
   **Google: tylko linki publiczne**, jeśli zapisano klucz API.

    <img src="images/google-signin-1-google-button.png" width="720" alt="Okno CloudLink z zaznaczonym przyciskiem Google">
2. Otworzy się okno **Ustawienia**, ponieważ żaden klient nie jest jeszcze zapisany. Wklej wartości w polach
   **Identyfikator klienta OAuth** i **Klucz tajny klienta OAuth**, a następnie kliknij **Zapisz**.

    <img src="images/google-signin-2-paste-client.png" width="448" alt="Ustawienia CloudLink z zaznaczonymi polami identyfikatora klienta i klucza tajnego klienta oraz przyciskiem Zapisz">
3. Otworzy się przeglądarka ze stronami Google, a CloudLink będzie na Ciebie czekać.

    <img src="images/google-signin-3-waiting.png" width="720" alt="CloudLink czeka na logowanie do konta Google">

    W przeglądarce:

    - Wybierz konto Google dodane jako użytkownik testowy. Jeśli Google nie zapyta o konto, użyje tego, na które
      jest zalogowana przeglądarka.
    - Google wyświetli komunikat **Google hasn't verified this app** (Google nie zweryfikował tej aplikacji). Tak
      ma być: to Twoja własna aplikacja w fazie testów. Kliknij **Continue**.
    - Google zapyta, czy aplikacja może *see and download all your Google Drive files* (wyświetlać i pobierać
      wszystkie Twoje pliki z Google Drive). Kliknij **Continue** (przycisk może mieć etykietę **Allow**).
    - Strona wyświetli komunikat *Zalogowano*. Wróć do CloudLink.
4. Przycisk Google pokazuje teraz Twój adres i zieloną kropkę. Wklej link prywatny i kliknij **Pobierz**.

    <img src="images/google-signin-4-done.png" width="720" alt="CloudLink zalogowany do Google po zakończonym pobieraniu folderu prywatnego">

Jeśli zamiast tego otwarto okno **Ustawienia** ikoną koła zębatego i tam zapisano klienta, nic więcej nie dzieje się
samo: kliknij przycisk Google, aby się zalogować.

**Co siedem dni.** Po wykonaniu tych kroków aplikacja pozostaje w Google w stanie *Testing* (testowanie), a w tym
stanie Google kończy logowanie siedem dni po udzieleniu zgody. CloudLink nic nie pokazuje aż do następnego
pobierania; wtedy przeglądarka otwiera się ponownie i logujesz się tak jak w kroku 3 w CloudLink.

**W organizacji Google Workspace** projekt należący do organizacji może w kroku 2 w konsoli wybrać **Internal**
zamiast **External**. Wtedy logować się mogą tylko członkowie organizacji i użytkownicy testowi nie są potrzebni.

**Jeśli zamiast powrotu do CloudLink przeglądarka wyświetla błąd**, CloudLink go nie widzi i nadal czeka. Kliknij
**Zatrzymaj**, usuń przyczynę i ponownie kliknij przycisk Google.

| Komunikat Google | Typowa przyczyna |
|---|---|
| Access blocked (dostęp zablokowany), error 403 `access_denied` | Konta nie ma na liście użytkowników testowych (krok 3 w konsoli) albo przeglądarka użyła innego konta Google. |
| Error 401 `invalid_client` albo `deleted_client` | Identyfikator klienta w Ustawieniach nie jest tym z konsoli albo klient został tam usunięty. Google sam usuwa też klienta po sześciu miesiącach nieużywania; utwórz nowego klienta i wklej nowy identyfikator i klucz tajny. |
| Error 400 `redirect_uri_mismatch` | Klient nie został utworzony z typem **Desktop app**. |
| Error 400 `admin_policy_enforced` albo `policy_enforced` | Administrator służbowy lub szkolny albo Program ochrony zaawansowanej Google nie zezwala na to w przypadku tego konta. |

**Cofanie dostępu.** W CloudLink kliknij przycisk Google i potwierdź wylogowanie. Aby cofnąć uprawnienie po stronie
Google, otwórz <https://myaccount.google.com/linkedapps>. W konsoli możesz usunąć klienta na stronie **Clients**,
a klucz na stronie **Credentials**. Google sam usuwa klienta, który nie był używany przez sześć miesięcy.

## Sprawdzanie pobranego pliku

Ta sekcja dotyczy pliku `CloudLink.exe` pobranego z serwisu GitHub. Kopia zainstalowana ze sklepu Microsoft Store
(AMG CloudLink) jest sprawdzana i podpisywana przez Microsoft Store i nic z tego jej nie dotyczy.

Plik exe CloudLink jest podpisany, ale certyfikatem z podpisem własnym. Dlatego przy pierwszym uruchomieniu Windows
wyświetla komunikat *System Windows ochronił ten komputer* (w angielskim systemie Windows: *Windows protected your
PC*) i podaje, że wydawca jest nieznany; wybierz wtedy **Więcej informacji → Uruchom mimo to**. Przeglądarka może też
poprosić o potwierdzenie, że pobrany plik ma zostać zachowany. Jeśli w systemie Windows 11 jest włączona funkcja
Inteligentna kontrola aplikacji (Smart App Control), może ona zablokować program bez oferowania opcji
**Uruchom mimo to**.

Aby potwierdzić, że plik jest tym, który został opublikowany, porównaj jego sumę kontrolną z plikiem
`SHA256SUMS.txt` z tego samego [wydania w serwisie GitHub](https://github.com/lukasz-gratkowski/cloud-link/releases):

```powershell
Get-FileHash .\CloudLink.exe -Algorithm SHA256
```

Obie wartości muszą być takie same. Wielkość liter nie ma znaczenia: `Get-FileHash` wypisuje wielkie litery, a plik
zawiera małe. Dokument [Verifying and signing](../SIGNING.md) (po angielsku) wyjaśnia także podpis.

## Rozwiązywanie problemów

| Co widzisz | Co zrobić |
|---|---|
| *Nie znaleziono albo link już nie działa* | Link jest niekompletny, został wycofany albo zalogowane konto nie może go otworzyć. Aby to sprawdzić, otwórz go w przeglądarce przy użyciu tego samego konta. |
| *Nie znaleziono* dla linku Google Drive, gdy przycisk Google ma etykietę **Google: tylko linki publiczne** | Link jest prywatny, a klucz API otwiera tylko linki publiczne. Kliknij przycisk Google i zaloguj się; zobacz [sposób B](#sposób-b-logowanie-dla-linków-prywatnych). |
| *Odmowa dostępu* | Zaloguj się przy użyciu konta, któremu udostępniono element. |
| *SharePoint odpowiedział stroną zamiast udostępnionego elementu* albo inna odpowiedź SharePoint, która nie jest odmową | SharePoint nie udostępnił linku odwiedzającemu bez konta w sposób, jakiego oczekuje CloudLink. Jeśli masz konto, które może otworzyć link, kliknij przycisk Microsoft, zaloguj się i ponownie kliknij **Pobierz**; link zostanie wtedy otwarty po zalogowaniu. |
| *SharePoint nie rozpoznaje tego linku* | Link został usunięty przez osobę, która go udostępniła, wygasł albo nie został skopiowany w całości. Okno przeglądania prywatnego (InPrivate) pokazuje to samo (*This link has been removed*, czyli link został usunięty). Poproś nadawcę o nowy link. |
| *Microsoft nie otwiera tego linku służbowego lub szkolnego dla zalogowanego konta* | Link nie otworzył się bez konta, a konto, na które się zalogowano, nie należy do kont dopuszczonych przez jego organizację. Otwórz link w oknie przeglądania prywatnego (InPrivate): jeśli i tam pojawi się prośba o zalogowanie, poproś nadawcę o link typu *Anyone with the link* (każdy, kto ma link) albo zaloguj się przy użyciu konta tej organizacji. |
| *Link nie otwiera się już bez konta* albo *SharePoint przestał wpuszczać CloudLink jako gościa* w trakcie pobierania | Link został wyłączony, ograniczony do określonych osób albo wygasł, gdy CloudLink pobierał pliki. Pliki oznaczone już jako Gotowe są kompletne. Poproś nadawcę o nowy link. |
| *SharePoint nie podał adresu pobierania tego pliku* | Link prawdopodobnie pozwala oglądać pliki bez ich pobierania (*Block download*, czyli blokowanie pobierania). Poproś nadawcę o link, który pozwala na pobieranie. |
| *Odmowa dostępu* dla linku Google Drive, gdy używasz klucza API | CloudLink umieszcza tekst *Odmowa dostępu* przed kilkoma różnymi odpowiedziami Google, więc najpierw przeczytaj resztę wiersza. Jeśli jest w niej informacja, że plik jest za duży do wyeksportowania, zobacz wiersz o dokumentach Google poniżej. Jeśli jest w niej mowa o limicie liczby żądań (rate limit), a wiersz kończy się tekstem *Ponowna próba za n s*, CloudLink sam ponawia próby i nie trzeba nic robić. W przeciwnym razie klucz prawdopodobnie nie ma prawa wywoływać Drive API: sprawdź, czy jego ograniczenie API to **Google Drive API**, czy w polu **Application restrictions** wybrano **None** i czy Drive API jest włączone w projekcie; potem odczekaj pięć minut. Zobacz [sposób A](#sposób-a-klucz-api-dla-linków-które-każdy-może-otworzyć). |
| *API key not valid* | Klucz został błędnie wpisany albo usunięty w konsoli. Skopiuj go ponownie do Ustawień. |
| *Twoja organizacja wymaga, aby administrator zatwierdził aplikację CloudLink* / **Need admin approval** w przeglądarce | Twoja szkoła lub firma nie pozwala na samodzielne zatwierdzanie aplikacji. Zamknij stronę, kliknij **Zatrzymaj** w CloudLink, jeśli nadal czeka, i zobacz [Work and school accounts](../APP-REGISTRATION.md#work-and-school-accounts) (po angielsku). |
| Strona Microsoft wyświetla błąd zamiast formularza logowania | Usterka dotyczy rejestracji aplikacji, przez którą loguje się CloudLink, a nie Twojego konta. Kliknij **Zatrzymaj** i [zgłoś problem](https://github.com/lukasz-gratkowski/cloud-link/issues). Do czasu naprawy możesz wpisać w Ustawieniach własny identyfikator aplikacji; zobacz [APP-REGISTRATION.md](../APP-REGISTRATION.md#creating-a-registration) (po angielsku). |
| *Oczekiwanie na logowanie do konta Google* nie kończy się | Google wyświetla błąd w przeglądarce; najczęstsze z nich wymienia tabela w sekcji [sposób B](#sposób-b-logowanie-dla-linków-prywatnych). Kliknij **Zatrzymaj**, usuń przyczynę i ponownie kliknij przycisk Google. |
| *Nie udało się zalogować* zaraz po tym, jak przeglądarka wyświetliła *Zalogowano* (Google) | Klucz tajny klienta w Ustawieniach jest nieprawidłowy. Skopiuj go ponownie albo dodaj nowy klucz tajny w konsoli i wklej go. |
| Po zalogowaniu przeglądarka informuje, że nie można połączyć się ze stroną pod adresem `127.0.0.1` | Logowanie zakończono, gdy CloudLink już nie czekał (kliknięto **Zatrzymaj** albo minęło dziesięć minut). Kliknij przycisk Google i zaloguj się ponownie. |
| *Logowanie do konta Microsoft nie zostało ukończone w wyznaczonym czasie* albo *Logowanie do konta Google nie zostało ukończone w wyznaczonym czasie* | Strona w przeglądarce została zamknięta albo była otwarta dłużej niż dziesięć minut bez dokończenia logowania. Kliknij przycisk Microsoft lub Google w prawym górnym rogu, aby zalogować się ponownie. Jeśli strona Microsoft wyświetliła **Need admin approval**, zobacz wiersz o tym komunikacie wyżej. |
| *Logowanie do konta Microsoft zostało anulowane albo nie udzielono uprawnienia* (lub to samo z *Google*) | Kliknij przycisk Microsoft lub Google w prawym górnym rogu, aby zalogować się ponownie, i zaakceptuj stronę uprawnień; bez tego uprawnienia CloudLink nie może działać. |
| *Usługa poprosiła o zwolnienie tempa* albo w przypadku Google Drive *Odmowa dostępu* ze wzmianką o limicie liczby żądań, a potem *Ponowna próba za n s* | Nic; CloudLink czeka i kontynuuje. Jeśli zdarza się to często, zmniejsz wartość **Pliki pobierane jednocześnie** w Ustawieniach. |
| *Za mało wolnego miejsca* | Wybierz inny folder albo zwolnij trochę miejsca, a następnie ponownie kliknij **Pobierz**. |
| **Google hasn't verified this app** w przeglądarce | Tak ma być w przypadku własnego projektu w stanie *Testing*. Kliknij **Continue**. |
| Przeglądarka otwiera się w celu zalogowania do Google, mimo że logowanie zostało już wykonane | W stanie *Testing* w Google logowanie jest ważne przez siedem dni. Zaloguj się ponownie. |
| Pobieranie dokumentu Google kończy się błędem z informacją, że jest on *too large to be exported* (za duży do wyeksportowania) | Dokumenty większe niż 10 MB można wyeksportować tylko po zalogowaniu, a nie przy użyciu klucza API. |
| Windows wyświetla *Nieznany wydawca* (*Unknown publisher*) przy uruchamianiu CloudLink | Zobacz [Sprawdzanie pobranego pliku](#sprawdzanie-pobranego-pliku). |
| Windows blokuje CloudLink i nie oferuje opcji **Uruchom mimo to** | W systemie Windows 11 jest włączona funkcja Inteligentna kontrola aplikacji. Zobacz [Sprawdzanie pobranego pliku](#sprawdzanie-pobranego-pliku). |
| Coś innego | **Pomoc → Otwórz dziennik** pokazuje, co się stało, wraz z tekstem błędu podanym przez samą usługę. |

## Gdzie CloudLink przechowuje dane

CloudLink przechowuje ustawienia, sesje logowania i dziennik w jednym folderze. Okno **Pomoc** pokazuje jego adres
i umożliwia jego otwarcie.

- `CloudLink.exe` z serwisu GitHub: `%LOCALAPPDATA%\CloudLink`. Folder pozostaje, dopóki go nie usuniesz.
- Wersja zainstalowana ze sklepu Microsoft Store:
  `%LOCALAPPDATA%\Packages\AMGCloudEngineering.AMGCloudLink_zwcny3vzz9sd6\LocalCache\Local\CloudLink`. Windows usuwa
  ten folder podczas odinstalowywania CloudLink.

Obie wersje nie współdzielą ustawień ani sesji logowania i jednocześnie może działać tylko jedna z nich: uruchomienie
drugiej wysuwa na wierzch okno pierwszej.

Folder zawiera:

- `settings.json`: Twoje ustawienia, w tym adres każdego zalogowanego konta i ostatnio używany folder. Klucz API
  Google i klucz tajny klienta są w nim zaszyfrowane dla Twojego konta Windows.
- `microsoft.token`, `google.token`: sesje logowania, zaszyfrowane dla Twojego konta Windows.
- `cloudlink.log`: dziennik.

Usunięcie folderu przywraca CloudLink do stanu początkowego. Pobrane pliki są oznaczane jako pochodzące z internetu,
tak samo jak oznaczają je przeglądarki, więc Windows i Office stosują przy ich otwieraniu zwykłe środki ostrożności.
