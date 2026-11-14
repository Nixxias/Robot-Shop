# Robot-Shop – „Zlecenie dla warsztatu R-1”

## 1. Dokumentacja wstępna

### Koncepcja projektu
Robot-Shop to gra 3D w wirtualnym warsztacie. Gracz pomaga robotowi R-1 wykonać zlecenie na pięć mechanizmów. Szuka wskazanych części, odkłada je do koszyka i obsługuje maszynę. Po wyprodukowaniu trzeciego mechanizmu dochodzi do awarii prądu. Aby dokończyć zlecenie, gracz znajduje zapasowy bezpiecznik i przekazuje go robotowi. Projekt przewiduje rozgrywkę w goglach VR oraz na komputerze z myszą i klawiaturą.

### Uzasadnienie wyboru technologii

1. **Unity i C#** to sprawdzony stos do tworzenia gier 3D, z wbudowaną fizyką, obszerną dokumentacją i licznymi przykładami implementacji.
2. **XR Interaction Toolkit i OpenXR** dostarczają potrzebną w tym projekcie obsługę kontrolerów i gotowe komponenty chwytania, dzięki czemu prace nad trybem VR skupiają się na interakcjach warsztatu.

### Cele projektu

- Stworzenie krótkiej gry zadaniowej, w której współpraca z robotem obejmuje produkcję i usunięcie awarii.
- Udostępnienie tego samego scenariusza w VR oraz na komputerze, aby można było go rozegrać, testować i prezentować także na stanowiskach bez gogli.

### Potencjalni odbiorcy

- Gracze zainteresowani krótkimi grami zadaniowymi i symulatorami warsztatowymi.
- Studenci i prowadzący zajęcia z projektowania oraz programowania aplikacji VR.

### Wartość projektu dla odbiorców · priorytet krytyczny

- **Gracze** mogą ćwiczyć planowanie kolejnych działań i dostosowywanie planu, gdy sytuacja się zmienia. Prosty scenariusz w znajomym otoczeniu warsztatu może być pierwszym kontaktem z grami VR dla osób, które wcześniej z nich nie korzystały.
- **Studenci i prowadzący** mogą podczas targów edukacyjnych lub dni otwartych dać kandydatom samodzielnie wypróbować projekt i opowiedzieć, jak podobne aplikacje powstają na zajęciach. Taki pokaz daje kandydatom konkretny obraz tego, czego mogą się nauczyć, i może zachęcić ich do wyboru uczelni.

## 2. Zarys specyfikacji

### Wymagania funkcjonalne

| ID | Wymaganie | Kryterium akceptacji | Priorytet |
|---|---|---|---|
| F1 | Gracz może uruchomić zlecenie. | Po interakcji z R-1 tablica poleca uruchomić maszynę. Naciśnięcie START/STOP rozpoczyna etap produkcji i pomiar czasu. | Wysoki |
| F2 | Gra pomaga odnaleźć i rozpoznać wymaganą część. | Gdy robot czeka na część, tablica podaje jej nazwę, a zielona strzałka wskazuje jej egzemplarz. W trybie komputerowym po wycelowaniu w przedmiot jego nazwa pojawia się pod celownikiem. | **Krytyczny** |
| F3 | Robot przyjmuje właściwą część i uruchamia produkcję mechanizmu. | Po odłożeniu wymaganej części do koszyka robot zanosi ją do maszyny. Gotowy mechanizm trafia na taśmociąg, a licznik rośnie o jeden. Przy pierwszej próbie z błędną częścią licznik produkcji pozostaje bez zmian, a licznik pomyłek rośnie o jeden. | **Krytyczny** |
| F4 | Gracz może przywrócić zasilanie po awarii. | Po trzecim mechanizmie oświetlenie gaśnie, maszyna traci zasilanie, a tablica prosi o bezpiecznik. Po dostarczeniu bezpiecznika do koszyka robot montuje go w skrzynce, zasilanie wraca, a zlecenie jest kontynuowane od wyniku 3/5. | **Krytyczny** |
| F5 | Gra podsumowuje zakończone zlecenie. | Po piątym mechanizmie tablica wyświetla komunikat o ukończeniu zlecenia, czas rozgrywki, ocenę i liczbę pomyłek. | Wysoki |

### Wymagania niefunkcjonalne

| ID | Wymaganie | Metoda weryfikacji | Priorytet |
|---|---|---|---|
| NF1 | Komunikat o awarii pojawia się na tablicy w ciągu 0,5 s od zgaśnięcia oświetlenia. | Zmierzyć czas między tymi zdarzeniami na nagraniu z rozgrywki w trybie komputerowym. Wykonać trzy próby. | Wysoki |
| NF2 | Co najmniej 4 z 5 osób bez doświadczenia w grach VR rozpoznają minimum 4 z 5 modeli, każdy w ciągu 10 s. | Pokazać kolejno modele zębatki, puszki z olejem, taśmy izolacyjnej, klucza płaskiego i nakrętki w scenie warsztatu, z ukrytą nazwą wyświetlaną po wskazaniu. Zmierzyć czas pierwszej odpowiedzi dla każdego modelu i uznać poprawne nazwy potoczne. | **Krytyczny** |

Powyższe wartości są kryteriami weryfikacji. Wyniki pomiarów należy uzupełnić po wykonaniu prób.

### Uzasadnienie wymagań krytycznych

Te cztery wymagania obejmują podstawowy przebieg gry, od odnalezienia pierwszej części po wznowienie produkcji po awarii.

- **F2 i NF2 – odnalezienie i rozpoznanie części.** Osoba bez doświadczenia w VR powinna móc samodzielnie ustalić, czego szuka i jak rozpoznać właściwy przedmiot. Czytelne modele i wskazówki pozwalają jej skupić się na zleceniu już podczas pierwszej próby lub pokazu.
- **F3 – produkcja mechanizmu.** Dostarczenie części musi prowadzić do gotowego mechanizmu i widocznego wzrostu postępu, bo na tym opiera się współpraca gracza z robotem.
- **F4 – przywrócenie zasilania.** Awaria przerywa dotychczasowy plan, a jej usunięcie umożliwia wznowienie produkcji i dokończenie zlecenia.

## 3. Zarys implementacji

### F3 – produkcja mechanizmu

**Warstwa widoku.** Tablica podaje oczekiwaną część i bieżący postęp. Gracz widzi niebieski koszyk, transport części przez robota oraz gotowy mechanizm na taśmociągu.

**Przykład z kodu widoku.** Tablica pobiera aktualny cel oraz liczbę wyprodukowanych mechanizmów z `GameManager`. Fragment metody `Build` w pliku [GameBoard.cs](Assets/Warsztat/Scripts/Game/GameBoard.cs).

```csharp
string color = game.Stage == GameStage.Blackout ? Red : Amber;
_sb.Append("<color=").Append(color).Append("><b>CEL:</b> ").Append(game.Objective).Append("</color>\n\n");

// pasek postępu
_sb.Append("Postęp: <b>[");
for (int i = 0; i < game.targetMechanisms; i++) _sb.Append(i < game.Produced ? "#" : "-");
_sb.Append("] ").Append(game.Produced).Append("/").Append(game.targetMechanisms).Append("</b>");
```

**Warstwa logiki.** Robot sprawdza przedmiot odłożony w koszyku. Przy zgodności z żądaniem rozpoczyna dostawę do maszyny albo montaż bezpiecznika. Maszyna generuje mechanizm i zgłasza zakończenie cyklu do `GameManager`. Błędny przedmiot wywołuje komunikat i zdarzenie `WrongPart`. [MachineController.cs](Assets/Warsztat/Scripts/Machine/MachineController.cs) · [GameManager.cs](Assets/Warsztat/Scripts/Game/GameManager.cs)

**Przykład z kodu logiki.** Fragment obsługi koszyka w pliku [RobotController.cs](Assets/Warsztat/Scripts/Robot/RobotController.cs).

```csharp
var item = tray != null ? tray.GetSettledItem() : null;
if (item != null && !string.IsNullOrEmpty(CurrentRequest))
{
    if (item.displayName == CurrentRequest)
    {
        bool fuse = item.displayName == fuseItemName && fuseBox != null;
        Run(fuse ? FuseRoutine(item) : DeliverRoutine(item), false);
        return;
    }
    if (item != _lastComplained)
    {
        _lastComplained = item;
        Say($"To jest: {item.displayName}. A ja potrzebuję: {CurrentRequest}.");
        WrongPart?.Invoke(item);
    }
}
```

### F4 – awaria i przywrócenie zasilania

**Warstwa widoku.** Gaśnie oświetlenie warsztatu, tablica pokazuje czerwony komunikat, a gracz dostaje wskazówkę, gdzie szukać bezpiecznika. Po dostarczeniu go widać, jak robot montuje część w skrzynce elektrycznej. Powrót oświetlenia sygnalizuje naprawę.

**Przykład z kodu widoku.** Treść celu używana przez tablicę podczas awarii. Fragment właściwości `Objective` w pliku [GameManager.cs](Assets/Warsztat/Scripts/Game/GameManager.cs).

```csharp
case GameStage.Blackout:
    return "AWARIA PRĄDU! Znajdź zapasowy bezpiecznik w szufladzie stołu i połóż go na koszyku.";
```

**Warstwa logiki.** Po trzecim mechanizmie `GameManager` uruchamia awarię. Przełącza etap gry, odłącza zasilanie i ustawia żądanie bezpiecznika. Po zamontowaniu części robot zgłasza zdarzenie `FuseInstalled`, na które menedżer reaguje przywróceniem zasilania i wyznaczeniem kolejnego zadania. [RobotController.cs](Assets/Warsztat/Scripts/Robot/RobotController.cs) · [GameManager.cs](Assets/Warsztat/Scripts/Game/GameManager.cs)

**Przykład z kodu logiki.** Obsługa zdarzenia po zamontowaniu bezpiecznika w pliku [GameManager.cs](Assets/Warsztat/Scripts/Game/GameManager.cs).

```csharp
void OnFuseInstalled()
{
    if (Stage != GameStage.Blackout) return;
    if (lights != null) lights.SetPowered(true);
    machine.SetPowered(true);
    SetStage(GameStage.Production);
    NextRequest(3f, "Wracamy do pracy! ");
}
```
