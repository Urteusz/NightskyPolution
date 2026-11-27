# Sztuczna poświata nieba

Symulacja w Unity, która liczy, jak bardzo miasta i strefy przemysłowo-logistyczne rozjaśniają nocne niebo w okolicy. Na mapie 150 × 150 km rozmieszczasz źródła światła, zmieniasz ich parametry i od razu widzisz rozkład poświaty. Z dowolnego punktu mapy możesz też spojrzeć w niebo i porównać, jak wygląda łuna przy różnych poziomach emisji stref.

Projekt powstał jako praca studencka.

## Spis treści

- [Możliwości](#możliwości)
- [Wymagania](#wymagania)
- [Uruchomienie](#uruchomienie)
- [Sterowanie](#sterowanie)
- [Model](#model)
- [Struktura projektu](#struktura-projektu)
- [Testy](#testy)
- [Dokumentacja](#dokumentacja)
- [Ograniczenia](#ograniczenia)
- [Licencja](#licencja)

## Możliwości

Mapa pokazuje sztuczną poświatę R (wielokrotność naturalnego tła) w skali logarytmicznej od 0,01 do 10, liczoną na siatce 151 × 151 punktów co 1 km. Źródła można dodawać, usuwać i edytować w panelu bocznym: miastu ustawia się populację, strefie oświetloną powierzchnię i typ oświetlenia. Każde źródło ma też położenie i emisję.

Przyciski A, B i C ustawiają emisję wszystkich stref na 0%, 50% i 100%, co pozwala porównać trzy warianty tego samego scenariusza. Miasta zachowują swoje ustawienia.

Widok z ziemi renderuje półsferę nieba nad wybranym punktem. Łuna od każdego źródła ma kierunek i barwę wynikającą z widma lamp: białe LED w miastach, wysokoprężne lampy sodowe w strefach. Panel podaje R i jasność μ w kierunku patrzenia oraz średnią R z całej półsfery.

## Wymagania

- Unity 6000.3.10f1 (inne wersje Unity 6 mogą działać, ale nie były sprawdzane)
- Universal Render Pipeline 17.3 i Input System 1.18, instalowane automatycznie z `Packages/manifest.json`

## Uruchomienie

```powershell
git clone https://github.com/Urteusz/NightskyPolution.git
```

1. Dodaj sklonowany folder w Unity Hub (Add > Add project from disk) i otwórz go w wersji 6000.3.10f1.
2. Otwórz scenę `Assets/NightSkySimulation/Scenes/Simulation.unity`.
3. Włącz Play Mode.

Scenariusz startowy jest w `Assets/NightSkySimulation/Scenarios/InitialScenario.asset`: jedno miasto i trzy strefy. Zmiany wprowadzone w panelu podczas gry dotyczą kopii scenariusza i znikają po wyjściu z Play Mode. Żeby zmienić dane na stałe, edytuj zasób scenariusza w Inspectorze poza Play Mode i zapisz projekt. Inspector oznacza błędne wartości, a niepoprawny scenariusz nie zbuduje mapy.

## Sterowanie

| Akcja | Mapa | Widok z ziemi |
|---|---|---|
| Lewy przycisk myszy | wybór źródła, przeciąganie mapy | rozglądanie się |
| Środkowy przycisk myszy | przeciąganie mapy | |
| Prawy przycisk myszy | wybór punktu obserwacji | |
| Kółko myszy | przybliżanie wokół kursora | |
| R | widok całej mapy | |
| Esc | | powrót do mapy |

Po wybraniu punktu prawym przyciskiem kliknij Niebo z tego miejsca, żeby przejść do widoku z ziemi.

## Model

Wkład pojedynczego źródła maleje z odległością d według jądra

```
K(d) = (1 + d² / r0²)^(-α/2)
```

Sztuczna poświata w punkcie to suma wkładów wszystkich źródeł:

```
R = c × Σ E_i × K(d_i)
E_miasto = (P / P_ref) × emisja
E_strefa = γ × (A / A_ref) × emisja
μ = μ0 − 2,5 × log10(1 + R)
```

| Parametr | Wartość | Pochodzenie |
|---|---|---|
| α | 2,5 | prawo Walkera wg Garstanga |
| r0 | 4,85 km | dopasowanie Garstanga do Denver |
| c | 15,54 | dopasowanie Garstanga do Boulder |
| μ0 | 22 mag/arcsec² | Falchi (2016), Garstang |
| P_ref | 100 000 osób | skala odniesienia Garstanga |
| A_ref | 1 km² | założenie projektu |
| γ | 0,144 / 0,325 / 1 | szacunek dla typu oświetlenia strefy: przemysł przeciętny / węzeł całonocny, jak lotnisko / bardzo intensywne oświetlenie |

Wartości są zdefiniowane w `GlowModelParameters.cs`. Widok z ziemi rozkłada tę samą wartość R na kierunki według modelu Kocifaja, Bará i Falchiego, tak że jasność w zenicie zgadza się z mapą. Założenia, źródła danych widmowych i sposób renderowania opisuje [docs/obserwator_3d.md](docs/obserwator_3d.md).

## Struktura projektu

```
Assets/NightSkySimulation/
├── Scenes/         scena Simulation
├── Scenarios/      zasób scenariusza startowego
├── Resources/      shader nieba dla widoku z ziemi
├── Scripts/
│   ├── Model/          dane scenariusza i układ współrzędnych mapy
│   ├── Simulation/     model poświaty, siatka 151 × 151, niebo kierunkowe, widma lamp
│   ├── Validation/     sprawdzanie poprawności scenariusza
│   ├── Presentation/   mapa, nawigacja, interfejs, widok z ziemi
│   └── Editor/         Inspector scenariusza
└── Tests/EditMode/ testy modelu i edycji scenariusza
```

Warstwy `Model` i `Simulation` nie zależą od sceny ani kamery, więc obliczenia można testować bez uruchamiania gry.

## Testy

W Unity otwórz Window > General > Test Runner, przejdź na zakładkę EditMode i kliknij Run All.

Z wiersza poleceń (przy zamkniętym edytorze z tym projektem):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults TestResults.xml
```

Ścieżka do `Unity.exe` zależy od miejsca instalacji edytora.

## Dokumentacja

- [docs/obserwator_3d.md](docs/obserwator_3d.md): model kierunkowy, widma lamp, renderowanie nieba i przypadek odniesienia dla miasta w odległości 15 km
- [Assets/NightSkySimulation/README.md](Assets/NightSkySimulation/README.md): notatki z pierwszego etapu (mapa, scenariusz, walidacja) i lista kontroli ręcznej

## Ograniczenia

Model zakłada bezksiężycowe i bezchmurne niebo bez terenu: źródła leżą na horyzoncie, a rzeźba terenu ani zasłanianie nie są uwzględniane. Stałe pochodzą z dopasowań dla miast w USA i nie były kalibrowane na pomiarach z konkretnego obszaru. Gwiazdy i sylwetka gruntu w widoku z ziemi służą tylko prezentacji.

## Licencja

Repozytorium nie ma jeszcze pliku licencji. Do czasu jego dodania obowiązują domyślne prawa autorskie właściciela repozytorium.
