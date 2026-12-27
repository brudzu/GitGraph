# Git Graph

Uruchom GitGraph.exe na Windows z Git for Windows dostępnym przez PATH. Możesz przenieść sam EXE albo przekazać mu ścieżkę do katalogu jako pierwszy argument. Nie wymaga serwera ani dostępu do GitHuba.

- Otwórz… (Ctrl+O) lub przeciągnij katalog repozytorium na okno. Lista po lewej pamięta 12 ostatnich folderów w %LOCALAPPDATA%\GitGraphBart\folders.txt. Opcjonalny folders.txt obok programu ustawia pierwszy zestaw.
- Wybierz wszystkie gałęzie lokalne i zdalne, HEAD albo jedną gałąź. Wpisz początek nazwy lub pełną nazwę i naciśnij Enter. Wybór ogranicza historię do przodków wskazanego końca, bez zmiany gałęzi na dysku.
- Czytaj od góry w dół. Kropki oznaczają commity. Linie biegną do rodziców. Kolor oznacza kolumnę, która może zostać ponownie użyta. Nazwy wskazują aktualne końce gałęzi. Git nie zapisuje na stałe nazwy gałęzi źródłowej.
- Każdy commit zajmuje jeden wiersz. Kliknij go, żeby po prawej przeczytać pełną wiadomość, sprawdzić autora, datę, etykiety, identyfikator i rodziców. Panel ma osobny pasek przewijania. Przeciągnij jego krawędź albo ukryj go przyciskiem Szczegóły.
- Przeciągnij nagłówek, aby przestawić kolumnę, lub jego prawą krawędź, żeby ją poszerzyć. Podwójne kliknięcie prawej krawędzi Grafu lub Opisu przywraca automatyczne dopasowanie. Układ zapisuje się przy zamknięciu w %LOCALAPPDATA%\\GitGraphBart\\folders.layout.
- Wybierz kolejność topologiczną lub według daty zatwierdzenia. W obu trybach potomkowie pozostają przed rodzicami, żeby zachować połączenia grafu. Data w tabeli jest datą autora.
- Skrót zwija liniowe odcinki. Kliknij Rozwiń lub Zwiń. Odznacz Skrót, żeby zobaczyć każdy commit.
- Ctrl+F i Enter szukają we wczytanych commitach po autorze, dacie, tytule, nazwie lub identyfikatorze. Enter przechodzi do następnego wyniku.
- Start obejmuje maksymalnie 3000 commitów w kolejności topologicznej. Wczytaj więcej dodaje 5000, ponownie odczytując historię. F5 przywraca początkowy limit. Przy częściowej historii starsze rozgałęzienia mogą znajdować się poza widokiem.
- Program czyta lokalne dane Git. Stan origin zależy od ostatniej synchronizacji. Nie wykonuje fetch, checkout ani zmian w repozytorium.

Do ponownego zbudowania zamknij program i uruchom build.cmd (.NET Framework 4.5+ x64). Check.cs zawiera test modelu grafu. Można go skompilować razem z History.cs jako aplikację konsolową i podać ścieżki repozytoriów jako argumenty.
