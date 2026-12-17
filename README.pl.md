English: [CloudLink in English](README.md)

<p align="center">
  <img src="src/CloudLink/Assets/CloudLink.png" width="96" alt="Logo CloudLink">
</p>
<h1 align="center">CloudLink</h1>
<p align="center">
  Pobieraj udostępnione foldery z usług OneDrive i Google Drive na swój komputer.<br>
  Wklej link, kliknij <b>Pobierz</b> i otrzymaj wszystkie pliki, sprawdzone i kompletne.
</p>

<p align="center">
  <img src="docs/pl/images/downloading-dark.png" width="760" alt="CloudLink pobiera udostępniony folder">
</p>

## Dlaczego

Przeglądarka słabo nadaje się do pobierania dużego udostępnionego folderu. OneDrive i Google Drive najpierw
pakują go do archiwum ZIP, przy dużych folderach pobieranie tego archiwum kończy się niepowodzeniem lub
przekroczeniem limitu czasu, a jedno zerwane połączenie oznacza zaczynanie od nowa. CloudLink pobiera same
pliki, jeden po drugim, wznawia wszystko, co zostało przerwane, i sprawdza każdy plik, zanim uzna go za gotowy.

## Funkcje

| | |
|---|---|
| **Wklej i gotowe** | Wklej jeden lub więcej linków udostępniania (albo upuść je na okno). Link znajdujący się w schowku jest wykrywany automatycznie. |
| **Całe foldery** | Udostępniony folder zostaje odtworzony na dysku ze wszystkimi podfolderami. Działają też linki do pojedynczych plików. |
| **Wznawianie** | Przerwane pliki są pobierane dalej od miejsca, w którym się zatrzymały: po zerwaniu połączenia, po użyciu przycisku **Zatrzymaj**, po ponownym uruchomieniu programu lub komputera. |
| **Weryfikacja** | Każdy plik jest porównywany z rozmiarem i sumą kontrolną podanymi przez usługę (SHA-256 lub QuickXorHash w OneDrive, MD5 w Google Drive). Plik, który się nie zgadza, jest pobierany ponownie. |
| **Odporność na błędy** | Po błędach sieci, zastojach, ograniczaniu przepustowości i błędach serwera próby są ponawiane z coraz dłuższymi przerwami. Jeśli sieć zniknie, CloudLink czeka, aż wróci. Pliki zakończone błędem są na końcu pobierane w drugiej rundzie. |
| **Przejrzystość** | Jeden pasek postępu dla całego zadania z prędkością i pozostałym czasem, stan każdego pliku oraz filtr, który pokazuje tylko to, co wymaga uwagi. |
| **Linki prywatne** | Można pobierać nie tylko linki publiczne, ale też linki udostępnione zalogowanemu kontu (zobacz [Ograniczenia](#ograniczenia)). |
| **Dokumenty Google** | Dokumenty, Arkusze i Prezentacje Google są eksportowane do plików `.docx`, `.xlsx` i `.pptx`. |
| **Jasny i ciemny motyw** | Wygląd jest zgodny z motywem systemu Windows, a animacje z ustawieniem animacji w systemie Windows. |
| **Polski i angielski** | CloudLink działa po polsku i po angielsku, zgodnie z językiem wyświetlania systemu Windows. Język możesz wybrać w oknie **Ustawienia**, na liście **Język**. |

## Pierwsze kroki

1. Zainstaluj **AMG CloudLink** ze sklepu [Microsoft Store](https://apps.microsoft.com/detail/9NWN67GFKTF3).
   Microsoft Store podpisuje program i dba o jego aktualizacje. Możesz też pobrać plik `CloudLink.exe`
   z [najnowszego wydania](../../releases/latest) albo [skompilować go samodzielnie](#kompilowanie): to jeden
   plik, niczego nie trzeba instalować; jego podpis i sumę kontrolną opisuje dokument
   [Weryfikacja pobranego pliku](docs/SIGNING.md) (po angielsku).
2. Uruchom program i wklej link udostępniania.
3. Wybierz folder, w którym mają zostać zapisane pliki, i kliknij **Pobierz**.

Przy pierwszym pobieraniu z OneDrive otwiera się przeglądarka, w której logujesz się do konta Microsoft, które
już masz; w Azure nie trzeba niczego konfigurować. Google Drive wymaga jednorazowej konfiguracji, którą krok po
kroku, z ilustracjami, opisuje [instrukcja obsługi](docs/pl/USER-GUIDE.md#google-drive). Angielska wersja tej
instrukcji jest też opublikowana pod adresem <https://amgcloud.io/apps/cloudlink/guide/>.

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

CloudLink korzysta z oficjalnych interfejsów API tych usług: interfejsu API *shares* usługi Microsoft Graph
oraz interfejsu API Google Drive w wersji 3. Loguje się przez Twoją przeglądarkę przy użyciu protokołu OAuth
(kod autoryzacji z PKCE), więc nigdy nie widzi hasła. Nie odczytuje żadnych stron internetowych, aby uzyskać
listy plików lub adresy pobierania.

Jedynym wyjątkiem od logowania jest link służbowy lub szkolny (`...sharepoint.com`) udostępniony *każdemu,
kto ma link*. CloudLink otwiera taki link tak, jak robi to okno przeglądania prywatnego (InPrivate): jako
gość, bez konta. Następnie, w ramach tej wizyty gościa, korzysta z interfejsu API OneDrive pod własnym
adresem SharePoint organizacji. CloudLink najpierw próbuje otworzyć w ten sposób każdy link służbowy lub
szkolny, a jeśli nie da się go otworzyć jako gość, otwiera go przez logowanie. Microsoft nie dokumentuje tej drogi
dostępu, więc zmiana po jego stronie mogłaby ją zamknąć; link, którego SharePoint odmówi wtedy gościowi,
jest otwierany przez logowanie, tak jak każdy inny.

Każdy plik jest zapisywany jako `nazwa.part`, po każdej przerwie pobierany dalej za pomocą żądań zakresu HTTP
(Range), weryfikowany i dopiero wtedy otrzymuje docelową nazwę. Przy każdej próbie żądany jest nowy adres
pobierania, więc nic nie wygasa w trakcie pobierania. Więcej szczegółów zawiera
[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) (po angielsku).

## Dokumentacja

- [Instrukcja obsługi](docs/pl/USER-GUIDE.md): pobieranie, konta, konfiguracja Google Drive krok po kroku,
  rozwiązywanie problemów (wersja angielska także pod adresem <https://amgcloud.io/apps/cloudlink/guide/>)
- [Weryfikacja i podpisywanie](docs/SIGNING.md) (po angielsku): podpis, sumy kontrolne i podpisywanie własnej
  kompilacji
- [Microsoft Store](docs/STORE.md) (po angielsku): tworzenie pakietu dla sklepu, wpis w sklepie i przesłanie
  aplikacji krok po kroku
- [Rejestracja aplikacji Microsoft](docs/APP-REGISTRATION.md) (po angielsku): czego potrzebują użytkownicy
  (niczego) i czego potrzebuje fork projektu
- [Architektura](docs/ARCHITECTURE.md) (po angielsku): jak zorganizowany jest kod i dlaczego właśnie tak
- [Marka](docs/BRAND.md) (po angielsku): logo, kolory i zasady projektowania interfejsu
- [Bezpieczeństwo](docs/pl/SECURITY.md): co jest przechowywane, co i dokąd jest wysyłane, jak zgłosić problem
- [Oświadczenie o ochronie prywatności](docs/pl/PRIVACY.md) i [warunki użytkowania](docs/pl/TERMS.md)
- [Historia zmian](CHANGELOG.md) (po angielsku)

## Kompilowanie

Wymaga systemu Windows i zestawu .NET 10 SDK.

```powershell
.\build.ps1
```

Ten skrypt uruchamia testy i tworzy jeden samodzielny (self-contained) plik `publish\CloudLink.exe`,
podpisany Twoim certyfikatem podpisywania kodu (konkretny certyfikat wskazuje parametr `-CertThumbprint`),
wraz z plikiem `SHA256SUMS.txt`. Bez certyfikatu skrypt zatrzymuje się, zanim cokolwiek skompiluje: użyj
polecenia `.\build.ps1 -CreateSelfSignedCert`, aby utworzyć pierwszą kompilację podpisaną certyfikatem
z podpisem własnym, albo parametru `-NoSign`, aby utworzyć kompilację niepodpisaną. Zobacz
[docs/SIGNING.md](docs/SIGNING.md) (po angielsku).

Testy uruchamiają rzeczywisty mechanizm pobierania i obu dostawców usług, łącząc je z lokalnym serwerem, który
zrywa połączenia, wstrzymuje transfer, ogranicza przepustowość i uszkadza dane.

```powershell
.\build-msix.ps1
```

Ten skrypt zamiast tego tworzy pakiet dla sklepu Microsoft Store
(`publish-store\CloudLink_<version>.0_x64.msix`, niepodpisany: podpisuje go Microsoft Store). Wymaga plików
`makeappx.exe` i `makepri.exe` z zestawu Windows SDK, tożsamości pakietu z Partner Center w pliku
`store\identity.json` oraz drzewa roboczego, w którym wszystkie zmiany są zatwierdzone (commit); parametr
`-DryRun` próbuje wykonać kompilację z wymyśloną tożsamością. Zobacz [docs/STORE.md](docs/STORE.md)
(po angielsku).

## Licencja

[MIT](LICENSE) (po angielsku). Copyright (c) 2026 AMG Cloud Engineering.

## Ograniczenia

- Windows 10 lub 11, wersja 64-bitowa.
- Formularze Google, Witryny Google i Moje mapy nie mają zawartości w postaci pliku i są wyświetlane jako
  pominięte.
- Dokument Google większy niż 10 MB można wyeksportować tylko po zalogowaniu (klucz API nie wystarczy).
- Google Drive wymaga danych dostępowych, które tworzysz samodzielnie; Google nie pozwala na dostęp bez nich.
- Konta służbowe i szkolne Microsoft zwykle wymagają, aby administrator jednorazowo zatwierdził CloudLink dla
  organizacji; tak Microsoft domyślnie postępuje z aplikacjami od wydawcy, którego nie zweryfikował
  ([szczegóły](docs/APP-REGISTRATION.md#work-and-school-accounts), po angielsku). Osobiste konta Microsoft
  tego nie wymagają. Link służbowy lub szkolny udostępniony każdemu, kto ma link, w ogóle nie wymaga konta.
- Link służbowy lub szkolny, który nie otwiera się bez konta, otwiera się przez logowanie tylko dla kont
  dopuszczonych przez jego organizację, a osobiste konto Microsoft zwykle do nich nie należy. Microsoft Graph
  odpowiada wtedy przekierowaniem zamiast plików, a CloudLink wyjaśnia, co to oznacza.
- Co zostało przetestowane: logowanie do OneDrive i pobieranie przy użyciu osobistego konta Microsoft; link
  do folderu służbowego lub szkolnego udostępniony każdemu, pochodzący z usługi OneDrive konkretnej osoby,
  pobrany bez konta (link tego samego rodzaju do pojedynczego pliku działał we wcześniejszej kompilacji tej
  wersji i od tamtej pory jest objęty testami automatycznymi); oraz linki Google Drive, które może otworzyć
  każdy, z kluczem API. Nie przetestowano: służbowych i szkolnych kont Microsoft; linku do witryny zespołu
  SharePoint; osobistego konta przy osobistym linku udostępnionym tylko określonym osobom; oraz logowania
  Google dla linków prywatnych, które na razie jest objęte tylko testami automatycznymi z lokalnym serwerem
  zastępczym.
