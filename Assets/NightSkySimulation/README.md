Etap 1: środowisko symulacji poświaty nieba

Otwórz `Scenes/Simulation.unity` i włącz Play Mode. Scena jest pierwszym wpisem na liście scen kompilacji. Dotychczasowa SampleScene pozostaje dostępna. Po zmianie jasnego interfejsu i skali mapy sprawdzono kompilację skryptów C# kompilatorem dołączonym do Unity, z referencjami projektu. Nie zweryfikowano wyglądu w Play Mode ani kompilacji aplikacji; uruchomienie Unity w trybie wsadowym zablokowała inna instancja z otwartym projektem.

Scenariusz początkowy znajduje się w `Scenarios/InitialScenario.asset`. Zawiera miasto w (0, 0), 100 000 mieszkańców, oraz trzy strefy: (12, 5), 1 km²; (-20, 15), 0,5 km²; (30, -10), 2 km². Wszystkie źródła mają emisję 1.

Parametry edytuje się w Inspectorze zasobu scenariusza, najlepiej poza Play Mode. Zapisz projekt przez File > Save Project. Dane ScriptableObject zmienione podczas Play Mode również mogą pozostać zmienione po jego zakończeniu. Aplikacja nie zapisuje osobnych plików użytkownika. Obiekty utworzone w hierarchii podczas Play Mode są wyłącznie prezentacją, nie miejscem przechowywania danych.

Inspector pokazuje błędy pozycji, emisji, populacji, powierzchni oraz brakujących i powtórzonych identyfikatorów. Wielkości populacji i powierzchni nie są automatycznie obcinane. Niepoprawny scenariusz blokuje tworzenie mapy i wyświetla komunikat w Console. Przycisk Odśwież mapę na komponencie SimulationMapView pozwala ponownie utworzyć prezentację podczas Play Mode; zmiany nie są odświeżane automatycznie.

Mapa obejmuje x, y od -75 do 75 km. Siatka pomocnicza ma adaptacyjny odstęp z szeregu 1/2/5 × potęga 10 (np. 20, 10, 5, 2, 1 km), dobierany do przybliżenia i skali interfejsu. Bieżący odstęp można odczytać z podziałek mapy. Linie i liczby korzystają z tego samego podziału, zakotwiczonego w (0, 0). Grubość linii wynosi około 1 piksela ekranu niezależnie od zoomu; osie i granice mają 1,5 piksela. Koło oznacza miasto, romb strefę. Rozmiary znaczników są umowne. Powierzchnia strefy oznacza oświetlone place, parkingi i drogi, nie powierzchnię hal. Emisja nie zmienia koloru znacznika, ponieważ ten etap nie oblicza poświaty.

Interfejs ma jasny styl: białą mapę i nagłówek, jasnoszare tło obszaru roboczego, delikatną siatkę oraz ciemne napisy. Miasta są oznaczone stonowanym niebieskim kolorem, a strefy brązowym. Opis po najechaniu ma białe tło z cienką szarą ramką i pokazuje nazwę, wielkość źródła, emisję oraz współrzędne w kilometrach. Kolory prezentacji są zdefiniowane w `SimulationMapView`.

Warstwa Model przechowuje dane bez odwołań do kamery, materiałów i znaczników. MapCoordinates odwzorowuje modelowe (x, y) na Unity (X, Z), domyślnie 1 jednostka = 1 km, z wysokością na osi Y. Pozwala także dokonać przeliczenia odwrotnego i ustalić inną skalę prezentacji. Położenie źródła nie jest odczytywane z Transform znacznika.

Warstwa Validation sprawdza dane. Presentation tworzy płaskie siatki, znaczniki i Canvas z opisami. Wykorzystuje istniejący shader URP Unlit przez jawnie przypisany materiał, bez symulowania emisji komponentami Light. Generowane siatki i kopie materiałów są zwalniane przy wyłączeniu widoku. Skrypty edytora pozostają w folderze Editor.

W Scene View podgląd granic i źródeł jest dostępny przy włączonym Gizmos. Pełna mapa powstaje w Play Mode. Kółko myszy przybliża i oddala wokół punktu pod kursorem. Przeciąganie lewym lub środkowym przyciskiem przesuwa mapę. R przywraca widok całej mapy. Obsługa myszy rozpoczyna się tylko w obszarze mapy, poza nagłówkiem. Granice przesuwania i zoomu zapobiegają zgubieniu mapy. Kamera zachowuje względne przybliżenie przy zmianie proporcji okna.

Etykieta źródła pojawia się dopiero po najechaniu kursorem na koło miasta lub romb strefy. Widoczny jest jeden opis, znika on po odsunięciu kursora i na czas przeciągania mapy. Opisy źródeł poza kadrem pozostają ukryte. Podziałki współrzędnych przylegają do dolnej i lewej krawędzi kwadratu mapy, gdy mieści się on w oknie. Gdy brzeg mapy wychodzi poza kadr, odpowiednia podziałka zatrzymuje się przy krawędzi widoku. Długość podziałek odpowiada widocznemu obszarowi mapy; nie są rozciągane przez puste marginesy okna. Liczby przesuwają się dokładnie z odpowiadającymi im liniami; przy narożnikach i oznaczeniach jednostek są ukrywane zamiast przesuwane. Widok nie tworzy opisów dla współrzędnych poza zakresem mapy. MapNavigation na kamerze obsługuje nawigację przez Unity Input System; nie zmienia danych scenariusza.

Do ręcznej weryfikacji w Unity:

1. Otwórz Simulation i sprawdź Console po imporcie skryptów.
2. Włącz Play Mode. Sprawdź granice mapy, siatkę, legendę, jedno koło i trzy romby. Najedź na każdy znacznik: powinien pojawić się jego opis i zniknąć po odsunięciu kursora.
3. Sprawdź Game View w proporcjach 16:9, 4:3 i 9:16. Mapa powinna zachować proporcje i mieścić się w oknie.
4. Wyłącz Play Mode. Zmień położenie źródła, zapisz projekt, ponownie otwórz scenę i włącz Play Mode. Sprawdź nowe położenie i zachowanie danych.
5. Ustaw tymczasowo populację 4999 lub powierzchnię 0,01. Inspector powinien zgłosić błąd, a Play Mode nie powinien tworzyć mapy. Przywróć poprawne wartości.
6. Sprawdź emisję 0 i 1, położenia na granicach -75 i 75 oraz powtórzony identyfikator miasta i strefy. Po próbie przywróć scenariusz początkowy.
7. W Play Mode użyj Odśwież mapę kilka razy i sprawdź, czy w hierarchii pozostaje jeden aktywny Generated map.
8. Przybliż i oddal mapę kółkiem nad źródłem. Punkt pod kursorem powinien zachować położenie, poza sytuacją osiągnięcia granic przesuwania. Sprawdź minimalny i maksymalny zoom. Odstęp siatki powinien przechodzić przez czytelne wartości, a liczby przy krawędziach muszą odpowiadać liniom. Linie nie powinny grubieć po przybliżeniu. Przesuń widok przez (0, 0) oraz przy granicach ±75 km; podział nie powinien zmieniać położenia względem źródeł.
9. Po przybliżeniu przeciągnij mapę lewym oraz środkowym przyciskiem. Opis powinien być ukryty na czas przeciągania. Sprawdź granice ruchu, puszczenie przycisku poza mapą oraz brak reakcji na kółko nad nagłówkiem.
10. Zmień proporcje Game View podczas przybliżenia, następnie naciśnij R. Widok powinien wrócić do całej mapy bez deformacji. Zmiany widoku nie powinny zmieniać pozycji zapisanych w scenariuszu.

Kolejne etapy mogą dodać niezależny silnik obliczeń na siatce 151 × 151, mapę cieplną oraz interfejs scenariuszy A/B/C. Stałe przyjęte w sprawozdaniu 2 to Pref = 100 000 osób, Aref = 1 km², gamma = 1, alfa = 2,5, r0 = 5 km, c = 10 i mu0 = 21,7 mag/arcsec². Ich użycie należy do etapu obliczeń.

Opcjonalny widok obserwatora powinien korzystać z tych samych danych i wyników. Obecny model opisuje jasność w zenicie, nie rozkład poświaty po kierunkach. Kierunkowe łuny wymagają osobnych, jawnych założeń. Ten etap nie dodaje terenu, lamp ani modelu atmosfery.
