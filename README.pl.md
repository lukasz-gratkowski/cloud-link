English: [CloudLink in English](README.md)

<p align="center">
  <img src="src/CloudLink/Assets/CloudLink.png" width="96" alt="Logo CloudLink">
</p>
<h1 align="center">CloudLink</h1>
<p align="center">
  Pobieraj na komputer udostępnione foldery z OneDrive i Google Drive.<br>
  Wklej link, kliknij <b>Pobierz</b>, a dostaniesz każdy plik, sprawdzony i kompletny.
</p>

<p align="center">
  <img src="docs/pl/images/downloading-dark.png" width="760" alt="CloudLink pobiera udostępniony folder">
</p>

## Dlaczego

Przeglądarka słabo nadaje się do pobierania dużego udostępnionego folderu. OneDrive i Google Drive najpierw
pakują go do archiwum ZIP, a przy dużych folderach kończy się to błędem albo przekroczeniem limitu czasu.
Wystarczy też jedno zerwane połączenie, by trzeba było zaczynać od nowa. CloudLink pobiera same pliki, jeden
po drugim, wznawia wszystko, co zostało przerwane, i sprawdza każdy plik, zanim uzna go za gotowy.

## Funkcje

| | |
|---|---|
| **Wklej i gotowe** | Wklej jeden link udostępniania lub kilka (albo upuść je na okno). CloudLink sam wychwytuje link ze schowka. |
| **Całe foldery** | Udostępniony folder zostaje odtworzony na dysku ze wszystkimi podfolderami. Działają też linki do pojedynczych plików. |
| **Wznawianie** | Przerwane pliki są pobierane dalej od miejsca, w którym się zatrzymały: po zerwaniu połączenia, po kliknięciu **Zatrzymaj**, po ponownym uruchomieniu programu lub komputera. |
| **Weryfikacja** | CloudLink porównuje rozmiar i sumę kontrolną każdego pliku z wartościami podanymi przez usługę (SHA-256 lub QuickXorHash w OneDrive, MD5 w Google Drive). Plik, który się nie zgadza, pobiera ponownie. |
| **Odporność na błędy** | Gdy wystąpi błąd sieci lub serwera, pobieranie utknie albo usługa poprosi o zwolnienie tempa, CloudLink ponawia próby z coraz dłuższymi przerwami. Jeśli zniknie sieć, czeka, aż wróci. Na koniec jeszcze raz próbuje pobrać pliki, przy których wystąpił błąd. |
| **Przejrzystość** | Jeden pasek postępu dla całego zadania, z szybkością i pozostałym czasem, stan każdego pliku oraz filtr, który pokazuje tylko to, co wymaga uwagi. |
| **Linki prywatne** | CloudLink pobiera pliki nie tylko z linków publicznych, ale też z linków udostępnionych zalogowanemu kontu (zobacz [Ograniczenia](#ograniczenia)). |
| **Dokumenty Google** | Dokumenty, Arkusze i Prezentacje Google są eksportowane do plików `.docx`, `.xlsx` i `.pptx`. |
| **Jasny i ciemny motyw** | Wygląd jest zgodny z motywem systemu Windows, a animacje z ustawieniem animacji w systemie Windows. |
| **Polski i angielski** | CloudLink działa po polsku i po angielsku, zgodnie z językiem wyświetlania systemu Windows. Język możesz wybrać w oknie **Ustawienia**, na liście **Język**. |

## Pierwsze kroki

1. Zainstaluj **AMG CloudLink** ze sklepu [Microsoft Store](https://apps.microsoft.com/detail/9NWN67GFKTF3).
   Microsoft Store podpisuje program i dba o jego aktualizacje. Możesz też pobrać plik `CloudLink.exe`
   z [najnowszego wydania](../../releases/latest) albo [skompilować go samodzielnie](#kompilowanie). To jeden
   plik, którego nie trzeba instalować; o jego podpisie i sumie kontrolnej przeczytasz w dokumencie
   [Weryfikacja i podpisywanie](docs/SIGNING.md) (po angielsku). Przy pierwszym uruchomieniu każdej wersji plik
   exe rozpakowuje się do folderu `%TEMP%\.net\CloudLink` (około 150 MB), co trwa około pięciu sekund; każde
   kolejne uruchomienie zajmuje około sekundy.
2. Uruchom program i wklej link udostępniania.
3. Wybierz folder, w którym chcesz zapisać pliki, i kliknij **Pobierz**.

Przy pierwszym pobieraniu z OneDrive otworzy się przeglądarka, a w niej zalogujesz się do konta Microsoft,
które już masz; w Azure nie trzeba niczego konfigurować. Google Drive wymaga jednorazowej konfiguracji, przez
którą krok po kroku, z ilustracjami, prowadzi [instrukcja obsługi](docs/pl/USER-GUIDE.md#google-drive).
Ta sama instrukcja jest też opublikowana pod adresem <https://amgcloud.io/pl/apps/cloudlink/guide/>.

<p align="center">
  <img src="docs/pl/images/done-dark.png" width="48%" alt="Zakończone pobieranie">
  <img src="docs/pl/images/empty-light.png" width="48%" alt="CloudLink w jasnym motywie">
</p>

## Obsługiwane linki

| Usługa | Postać linku |
|---|---|
| OneDrive (konto osobiste) | `1drv.ms/...`, `onedrive.live.com/...` |
| OneDrive (konto służbowe lub szkolne), SharePoint | `*.sharepoint.com/...` |
| Google Drive | `drive.google.com/drive/folders/...`, `drive.google.com/file/d/...`, `open?id=`, `uc?id=` |
| Dokumenty, Arkusze i Prezentacje Google | `docs.google.com/document/d/...` i podobne |

## Jak to działa

CloudLink korzysta z oficjalnych interfejsów API tych usług: z API *shares* w Microsoft Graph i z Google
Drive API w wersji 3. Loguje się przez Twoją przeglądarkę za pomocą OAuth (kod autoryzacji z PKCE), więc
nigdy nie widzi hasła. Nie szuka list plików ani adresów pobierania na stronach internetowych.

Jedynym wyjątkiem od logowania jest link służbowy lub szkolny (`...sharepoint.com`) udostępniony *każdemu,
kto ma link*. CloudLink otwiera taki link tak jak okno przeglądania prywatnego (InPrivate): jako gość, bez
konta. Następnie podczas tej wizyty korzysta z API OneDrive pod adresem SharePoint samej organizacji.
W ten sposób CloudLink najpierw próbuje otworzyć każdy link służbowy lub szkolny, a link, który nie otwiera
się dla gościa, otwiera po zalogowaniu. Microsoft nie dokumentuje tej drogi, więc zmiana po jego stronie
mogłaby ją zamknąć; link, którego SharePoint odmówi wtedy gościowi, CloudLink otworzy po zalogowaniu, jak
każdy inny.

Każdy plik jest najpierw zapisywany jako `nazwa.part`. Po każdej przerwie CloudLink pobiera go dalej za pomocą
żądań zakresowych HTTP (Range), potem go sprawdza i dopiero wtedy nadaje mu właściwą nazwę. Przy każdej
próbie prosi o nowy adres pobierania, więc nic nie wygasa w trakcie pracy. Więcej szczegółów zawiera
dokument [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) (po angielsku).

## Dokumentacja

- [Instrukcja obsługi](docs/pl/USER-GUIDE.md): pobieranie, konta, konfiguracja Google Drive krok po kroku,
  rozwiązywanie problemów (także pod adresem <https://amgcloud.io/pl/apps/cloudlink/guide/>)
- [Weryfikacja i podpisywanie](docs/SIGNING.md) (po angielsku): podpis, sumy kontrolne i podpisywanie własnej
  kompilacji
- [Microsoft Store](docs/STORE.md) (po angielsku): tworzenie pakietu dla sklepu, wpis w sklepie i przesłanie
  aplikacji krok po kroku
- [Rejestracja aplikacji Microsoft](docs/APP-REGISTRATION.md) (po angielsku): czego potrzebują użytkownicy
  (niczego) i czego potrzebuje fork projektu
- [Architektura](docs/ARCHITECTURE.md) (po angielsku): jak jest zorganizowany kod i dlaczego właśnie tak
- [Marka](docs/BRAND.md) (po angielsku): logo, kolory i zasady projektowania interfejsu
- [Bezpieczeństwo](docs/pl/SECURITY.md): co jest przechowywane, co i dokąd jest wysyłane, jak zgłosić problem
- [Oświadczenie o ochronie prywatności](docs/pl/PRIVACY.md) i [warunki użytkowania](docs/pl/TERMS.md)
- [Historia zmian](CHANGELOG.md) (po angielsku)

## Kompilowanie

Potrzebujesz systemu Windows i zestawu .NET 10 SDK. Wystarczy narzędzie wiersza polecenia `dotnet`; program
Visual Studio nie jest wymagany.

Pierwsza kompilacja pobiera pakiety NuGet zestawu Windows App SDK. Mają one około 124 MB, a po rozpakowaniu
zajmują około 500 MB. NuGet przechowuje je w folderze `%USERPROFILE%\.nuget\packages`, a jeśli ustawiono
zmienną środowiskową `NUGET_PACKAGES`, w folderze, który ona wskazuje. W ten sposób można je na przykład
umieścić na innym dysku, gdy na dysku C: brakuje miejsca.

```powershell
.\build.ps1
```

Ten skrypt uruchamia testy i tworzy jeden samodzielny (self-contained) plik `publish\CloudLink.exe` podpisany
Twoim certyfikatem podpisywania kodu, a obok niego pliki `SHA256SUMS.txt` i `THIRD-PARTY-NOTICES.txt` (teksty
licencji składników firmy Microsoft, skopiowane z pakietów użytych w kompilacji). Plik exe ma około 65 MB
i zawiera platformę .NET oraz zestaw Windows App SDK. Konkretny certyfikat wskazuje parametr `-CertThumbprint`.
Bez certyfikatu skrypt zatrzymuje się, zanim cokolwiek skompiluje: pierwszą kompilację podpisaną certyfikatem
z podpisem własnym utworzysz poleceniem `.\build.ps1 -CreateSelfSignedCert`, a kompilację niepodpisaną
parametrem `-NoSign`. Zobacz [docs/SIGNING.md](docs/SIGNING.md) (po angielsku).

Testy uruchamiają prawdziwy mechanizm pobierania i moduły obu usług, łącząc je z lokalnym serwerem, który
zrywa połączenia, wstrzymuje transfer, ogranicza przepustowość i uszkadza dane. Same testy uruchomisz
poleceniem `dotnet test -c Release`. Aby wypróbować zmianę bez pakowania programu w jeden plik, skompiluj go
poleceniem `dotnet build src\CloudLink -c Release`. Program trafi do folderu
`src\CloudLink\bin\Release\net10.0-windows10.0.19041.0\win-x64\`; uruchom stamtąd plik `CloudLink.exe`, nie
zmieniając jego nazwy ([dlaczego](docs/ARCHITECTURE.md#the-exe-and-the-store-package), po angielsku).

```powershell
.\build-msix.ps1
```

Ten skrypt tworzy zamiast tego pakiet dla sklepu Microsoft Store
(`publish-store\CloudLink_<version>.0_x64.msix`, niepodpisany: podpisuje go Microsoft Store). Potrzebuje
plików `makeappx.exe` i `makepri.exe` z zestawu Windows SDK albo ich kopii z pakietu NuGet
`Microsoft.Windows.SDK.BuildTools`, pobieranego podczas kompilacji. Potrzebuje też tożsamości pakietu z Partner
Center zapisanej w pliku `store\identity.json` oraz drzewa roboczego, w którym wszystkie zmiany są
zatwierdzone (commit). Parametr `-DryRun` pozwala wypróbować kompilację z wymyśloną tożsamością. Zobacz
[docs/STORE.md](docs/STORE.md) (po angielsku).

## Licencja

[MIT](LICENSE) (po angielsku). Copyright (c) 2026 AMG Cloud Engineering.

Licencja MIT obejmuje własny kod CloudLink. Plik `CloudLink.exe` i pakiet ze sklepu Microsoft Store zawierają
też oprogramowanie firmy Microsoft, między innymi platformę .NET i zestaw Windows App SDK. Każdy z tych
składników jest objęty własną licencją; zobacz [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) (po angielsku).

## Ograniczenia

- Windows 11, wersja 64-bitowa.
- Formularze Google, Witryny Google i Moje mapy nie zawierają pliku do pobrania, więc na liście mają stan
  „Pominięto”.
- Dokument Google większy niż 10 MB można wyeksportować tylko po zalogowaniu (klucz API nie wystarczy).
- Google Drive wymaga danych uwierzytelniających, które tworzysz samodzielnie; bez nich Google nie daje
  dostępu.
- Przy kontach służbowych i szkolnych Microsoft administrator zwykle musi raz zatwierdzić CloudLink dla
  organizacji; tak Microsoft domyślnie traktuje aplikacje od wydawcy, którego nie zweryfikował
  ([szczegóły](docs/APP-REGISTRATION.md#work-and-school-accounts), po angielsku). Osobiste konta Microsoft
  tego nie wymagają. Link służbowy lub szkolny udostępniony każdemu, kto ma link, w ogóle nie wymaga konta.
- Link służbowy lub szkolny, który nie otwiera się bez konta, po zalogowaniu otwiera się tylko dla kont
  dopuszczonych przez jego organizację, a osobiste konto Microsoft zwykle do nich nie należy. Microsoft Graph
  odpowiada wtedy przekierowaniem zamiast plików, a CloudLink wyjaśnia, co to oznacza.
- Przetestowano: logowanie do OneDrive i pobieranie przy użyciu osobistego konta Microsoft; link służbowy lub
  szkolny do folderu w OneDrive konkretnej osoby, udostępniony każdemu i pobrany bez konta (link tego samego
  rodzaju do pojedynczego pliku działał we wcześniejszej kompilacji tej wersji i od tamtej pory obejmują go
  testy automatyczne); linki Google Drive, które może otworzyć każdy, z kluczem API. Nie
  przetestowano: służbowych i szkolnych kont Microsoft; linku do witryny zespołu SharePoint; osobistego konta
  przy osobistym linku udostępnionym tylko określonym osobom; logowania Google dla linków prywatnych, które na
  razie jest objęte tylko testami automatycznymi z lokalnym serwerem zastępczym.
