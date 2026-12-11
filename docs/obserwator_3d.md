# Obserwator 3D

W Play Mode wskaż punkt na mapie prawym przyciskiem myszy i kliknij **Niebo z tego miejsca**. Przeciągaj niebo lewym przyciskiem, żeby zmienić azymut i wysokość patrzenia. **A · 0%**, **B · 50%** i **C · 100%** ustawiają emisję stref w tym samym scenariuszu, z którego korzysta mapa. Przycisk **Powrót** lub klawisz **Esc** przywraca widok mapy.

## Model

Dla każdego źródła model mapy daje wkład w zenicie `R_i = c × emisja_i × K(d_i)`, w jednostkach naturalnego tła. Przepuszczamy widmo lampy przez kierunkowy model radiancji z równania 2 pracy Kocifaja, Bará i Falchiego. Wkłady pasm sumujemy w CIE XYZ i mnożymy całe widmo przez `R_i / Y_i(zenit)`. Po zsumowaniu źródeł składowa Y sztucznej łuny jest równa odczytowi R mapy w zenicie. Magnituda kierunkowa korzysta ze stałego naturalnego tła `μ₀`. [Publikacja Kocifaja, Bará i Falchiego](https://arxiv.org/html/2203.09322)

Przyjmujemy bezksiężycowe i bezchmurne niebo. Przy 550 nm grubość optyczna aerozolu wynosi 0,088, a molekularna 0,10. Skalujemy je odpowiednio przez `(550 nm / λ)^1,3` i `(550 nm / λ)^4`. Zależność współczynnika asymetrii od grubości aerozolu, dopasowaną w pracy dla 550 nm, stosujemy w pozostałych pasmach jako przybliżenie. Masa optyczna jest liczona wzorem Kastena i Younga. Źródła leżą na horyzoncie. Odległość w równaniu rozpraszania ograniczamy do 1,3–81,3 km. Współczynnik `R_i` nadal korzysta z rzeczywistej odległości. [Model widmowej grubości optycznej](https://doi.org/10.1093/MNRAS/STZ3260)

Blisko miasta lub strefy wkład rozkładamy na osiem próbek w obrębie źródła. Promień strefy wynika z jej oświetlonej powierzchni. Promień miasta wynika z populacji i przyjętej gęstości 3000 osób/km².

## Widma i renderowanie

Miasta korzystają z referencyjnego widma białej LED-B3, a dla każdej strefy można przełączyć widmo między lampą sodową HP1 a LED-B3. Wartości `γ` w scenariuszu nadal opisują siłę emisji stref. [Widma LED CIE](https://cie.co.at/datatable/relative-spectral-power-distributions-illuminants-representing-typical-led-lamps) · [Widma lamp wyładowczych CIE](https://doi.org/10.25039/CIE.DS.f6rvvnev)

Współczynniki w `LampSpectralBands.cs` pochodzą z sumy `SPD(λ) × (x̄(λ), ȳ(λ), z̄(λ)) × Δλ` od 380 do 780 nm co 1 nm. Widmo HP1 interpolujemy liniowo z próbek co 5 nm. Sumujemy próbki w sześciu przedziałach o granicach 380, 440, 470, 510, 550, 590 i 781 nm (bez prawego końca). Długość fali reprezentująca pasmo to średnia ważona przez `SPD(λ) × (x̄ + ȳ + z̄)`. Wagi wszystkich pasm dzielimy przez wspólną sumę Y danego widma. Dla przekrojów w odległościach 1,3, 6,7, 15, 35,3 i 81,3 km maksymalna różnica względem obliczeń co 1 nm wyniosła około 1% dla kierunkowego Y po skalibrowaniu zenitu i 0,0057 w chromatyczności CIE xy. Porównanie sprawdza przybliżenie numeryczne modelu. [Funkcje CIE 1931 XYZ](https://doi.org/10.25039/CIE.DS.xvudnb9b)

Shader dodaje naturalne tło o `Y = 1` i konwertuje sumę z XYZ na liniowy sRGB. Stała krzywa jasności ustawia tło na 0,4% liniowej bieli ekranu i kompresuje jaśniejsze obszary. Współdzielona ekspozycja pozwala porównywać A/B/C. Wszystkie kanały otrzymują ten sam mnożnik kompresji. Gdy kolor wykracza poza gamę ekranu przez ujemny kanał, shader przesuwa go ku neutralnemu RGB z zachowaniem Y. Sylwetka gruntu i proceduralne gwiazdy służą prezentacji, a wygaszanie gwiazd przybliża kontrast na tle łuny. [Macierz XYZ do liniowego sRGB](https://www.w3.org/Graphics/Color/srgb)

**Średnia R półsfery** to średnia sztucznej jasności przed renderowaniem. Każda próbka ma wagę `Δazymut × (sin(h_górna) − sin(h_dolna))`. Brzegi komórek są w połowie między sąsiednimi próbkami i są ograniczone do 0–90°. Suma wag wynosi `2π` sr. Odczyt jest wyliczany dla aktywnego scenariusza.

## Przypadek odniesienia

Test `CityAt15Km_MatchesReferenceProfileAndRotatesWithCity` porównuje wartości z obliczeniem referencyjnym dla pojedynczego miasta 100 tys. mieszkańców i pełnej emisji w odległości 15 km. Profil LED-B3 przy wysokości 45° daje około 4,932 jasności zenitalnej w stronę źródła i 0,717 po przeciwnej stronie. Średnia R półsfery wynosi około 6,898. Kalibracja rzeczywistego nieba wymaga obserwacji, w szczególności blisko horyzontu. Poniższy wykres pokazuje wcześniejszy profil jednobarwny dla 550 nm.

![Profil poświaty dla źródła oddalonego o 15 km](profil_poswiaty_15km.svg)

## Odbiór w Unity

1. Wybierz obserwatora pomiędzy miastem a strefą. Otwórz widok i sprawdź, czy łuny wskazują odpowiednie strony kompasu. Spójrz pionowo w górę i porównaj odczyty R i μ z mapą.
2. Przy nieruchomej kamerze przełącz C, B, A. Odczyty R w kierunku patrzenia i średnia R półsfery dla B powinny wypaść w połowie między A i C, z dokładnością do zaokrąglenia odczytu. Jasność obrazu i magnituda zmieniają się nieliniowo.
3. Wróć klawiszem Esc. Sprawdź punkt obserwacji, zoom i aktualny scenariusz. Przesuń źródło, otwórz ponownie podgląd i sprawdź nowy kierunek łuny.
4. Umieść obserwatora w centrum źródła, potem usuń wszystkie źródła. W środku miasta niebo powinno być rozjaśnione dookoła. Po usunięciu źródeł odczyt R i średnia półsfery mają wynosić 0.
5. W Unity Test Runner uruchom testy Edit Mode, w tym `DirectionalSkyTests`.
