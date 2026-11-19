# Obserwator 3D

W Play Mode wskaż punkt na mapie prawym przyciskiem myszy i kliknij **Niebo z tego miejsca**. Przeciągaj niebo lewym przyciskiem, żeby zmienić azymut i wysokość patrzenia. **A · 0%**, **B · 100%** i **C · 50%** ustawiają emisję stref w tym samym scenariuszu, z którego korzysta mapa. Przycisk **Powrót** lub klawisz **Esc** przywraca widok mapy.

## Model

Dla każdego źródła obecny model daje wkład w zenicie `R_i = c × emisja_i × K(d_i)`, w jednostkach naturalnego tła. Kierunkowy rozkład `L_i` pochodzi z równania 2 pracy Kocifaja, Bará i Falchiego. W każdej próbce nieba sumujemy `R_i × L_i(kierunek) / L_i(zenit)`. W zenicie wszystkie ilorazy wynoszą 1, więc suma jest zgodna z odczytem mapy. Magnituda kierunkowa używa tego samego przybliżenia stałego naturalnego tła `μ₀`. [Publikacja Kocifaja, Bará i Falchiego](https://academic.oup.com/mnrasl/article/513/1/L25/6551316)

Przyjmujemy bezksiężycowe i bezchmurne niebo, długość fali 550 nm oraz optyczną grubość aerozolu 0,088. Masa optyczna jest liczona wzorem Kastena i Younga. Model przyjmuje źródła na horyzoncie. Odległość do obliczenia kształtu ograniczamy do zakresu 1,3–81,3 km z opublikowanej serii porównań. W obliczeniu wkładu zenitalnego nadal występuje rzeczywista odległość na mapie. [Zakres publikacji, sekcja 4](https://academic.oup.com/mnrasl/article/513/1/L25/6551316)

Blisko miasta lub strefy wkład rozkładamy na osiem próbek w obrębie źródła. Promień strefy wynika z jej oświetlonej powierzchni. Promień miasta wynika z populacji i przyjętej gęstości 3000 osób/km². Sylwetka gruntu, barwy oraz proceduralne gwiazdy służą do prezentacji wyniku. Wygaszanie widoczności gwiazd jest przybliżeniem ich kontrastu na tle łuny.

## Przypadek odniesienia

Poniższy profil został obliczony osobno z opublikowanego równania dla źródła 15 km od obserwatora i założeń wymienionych wyżej. Wartość 1 odpowiada zenitowi. Przy wysokości 45° model daje około 4,968 w stronę źródła i 0,716 po przeciwnej stronie. Test `CityAt15Km_MatchesReferenceProfileAndRotatesWithCity` porównuje te wartości z implementacją w Unity. Jest to weryfikacja rachunku dla przyjętych warunków, a ocena zgodności z rzeczywistym niebem wymaga danych obserwacyjnych.

![Profil poświaty dla źródła oddalonego o 15 km](profil_poswiaty_15km.svg)

## Odbiór w Unity

1. Wybierz obserwatora pomiędzy miastem a strefą. Otwórz widok i sprawdź, czy łuny wskazują odpowiednie strony kompasu. Spójrz pionowo w górę i porównaj odczyty R i μ z mapą.
2. Przy nieruchomej kamerze przełącz B, C, A. Przy C wkład stref w jasność liniową powinien wynosić połowę B. Zmiana jasności obrazu i magnitudy jest nieliniowa.
3. Wróć klawiszem Esc. Sprawdź punkt obserwacji, zoom i aktualny scenariusz. Przesuń źródło, otwórz ponownie podgląd i sprawdź nowy kierunek łuny.
4. Umieść obserwatora w centrum źródła, potem usuń wszystkie źródła. W środku miasta niebo powinno być rozjaśnione dookoła. Po usunięciu źródeł odczyt R ma wynosić 0.
5. W Unity Test Runner uruchom testy Edit Mode, w tym `DirectionalSkyTests`.
