# Warsztat VR – „Zlecenie dla warsztatu R-1” (Unity 6.3 LTS, wariant II)

Gra VR (działa też bez gogli) w małym warsztacie z robotem R-1.

## Cel gry
Robot dostał zlecenie: **wyprodukować 5 mechanizmów** – jak najszybciej.
1. **Poznaj robota** – podejdź do niego (albo kliknij go).
2. **Uruchom maszynę** czerwonym przyciskiem START / STOP.
3. **Zlecenie**: robot prosi o część (np. Zębatka, Bateria, Silniczek, Klucz, Śrubka, Puszka z olejem,
   Młotek, Taśma izolacyjna). Znajdź ją (stół, regał, szuflada) i **połóż na niebieskim koszyku** na stole.
   Robot sam ją podniesie, zaniesie do maszyny i wyprodukuje mechanizm – gotowy mechanizm jedzie taśmociągiem do pojemnika.
   Pokrętło **MOC** skraca czas produkcji (5 s → 1,5 s).
4. **Awaria!** Po 3. mechanizmie gaśnie prąd: maszyna staje, robot włącza latarkę.
   Znajdź **zapasowy bezpiecznik w szufladzie stołu** i połóż go na koszyku – robot zaniesie go do skrzynki elektrycznej.
5. **Wygrana**: tablica pokazuje czas, ocenę (3/3 < 4 min, 2/3 < 7 min), pomyłki i rekord (zapisywany).
   START na maszynie = nowa gra.

Tablica zadań na ścianie pokazuje bieżący cel, a **zielona strzałka** porusza się w górę i w dół nad wskazanym obiektem.
Gdy wskażesz przedmiot, jego nazwa pojawia się pod celownikiem na komputerze lub nad przedmiotem w VR.

Dodatkowo: radio (robot tańczy w rytm), włącznik światła (robot włącza latarkę), wentylator,
zegar z prawdziwą godziną, robot spaceruje i komentuje, reaguje na trafienie rzuconym przedmiotem, można go „zaczepić”.

## Uruchomienie
1. Unity Hub → **Add → Add project from disk** → folder `WarsztatVR` (ten z `Assets`, `Packages`, `ProjectSettings`).
   Wersja edytora: **6000.3.28f1 (6.3 LTS)**.
2. Okno o Input System → **Yes / Enable Restart**.
3. **Window → TextMeshPro → Import TMP Essential Resources**.
4. (dla VR, również symulatora bez gogli) **Window → Package Manager → XR Interaction Toolkit → Samples → Starter Assets → Import**.
   Dla gogli dodatkowo **Edit → Project Settings → XR Plug-in Management → OpenXR** + profil kontrolerów (np. Oculus Touch).
5. **Warsztat → Zbuduj scenę warsztatu** (po każdej aktualizacji skryptów zbuduj scenę ponownie).
6. **Play** w edytorze, następnie **Play** w menu startowym gry. **Quit Game** zamyka grę (w edytorze kończy Play Mode).

### Testowanie VR bez gogli (klawiatura i mysz)

Samo ustawienie **Tryb gracza → Mode → VR** włącza rig VR, ale nie uruchamia symulacji gogli i kontrolerów.
Po zbudowaniu sceny w kroku 5, przed uruchomieniem Play Mode:

1. **Window → Package Manager → XR Interaction Toolkit → Samples → XR Device Simulator → Import**.
2. W oknie **Project** otwórz `Assets/Samples/XR Interaction Toolkit/3.7.0/XR Device Simulator`
   i przeciągnij prefab **XR Device Simulator** do **Hierarchy**, obok obiektu `XR Origin (XR Rig)`.
3. Zaznacz **Tryb gracza**, ustaw **Mode → VR** i sprawdź, czy pole **Xr Rig** wskazuje `XR Origin (XR Rig)`.
4. Zapisz scenę, uruchom **Play** i kliknij okno **Game**, aby otrzymywało wejście z klawiatury i myszy.
   Panel symulatora pokazuje sterowanie goglami i kontrolerami. Następnie wybierz **Play** w menu gry.

**Po każdym ponownym użyciu „Warsztat → Zbuduj scenę warsztatu” dodaj prefab symulatora ponownie,
ustaw Mode → VR i zapisz scenę** — generator sceny nie dodaje symulatora i przywraca tryb Auto.

## Sterowanie
| Akcja | VR | Desktop |
|---|---|---|
| Ruch | lewa gałka | WASD + mysz |
| Podnieś / upuść / rzuć | grip | LPM / LPM / PPM |
| Przesuń skrzynkę | chwyć gripem i ciągnij | LPM i chodź |
| Przycisk, włączniki, radio, robot | grip / trigger na obiekcie | LPM |
| Szuflada | chwyć uchwyt i pociągnij | LPM |
| Pokrętło MOC | chwyć i obróć nadgarstek | kółko myszy (celując) |
| Reset przedmiotów | – | R |
| Menu pauzy / wznowienie | Menu lub B / Y | Esc (Resume / Quit Game) |
| Wybór Play / Resume / Quit Game | wskaż promieniem kontrolera i naciśnij trigger | LPM |

W symulatorze VR klawisz **G** również aktywuje wskazany promieniem przycisk menu (Play / Resume / Quit Game).
Jeśli jeden kontroler wskazuje **Play / Resume**, a drugi **Quit Game**, klawisz **G wybiera Play / Resume**.
Quit Game zostanie wybrane klawiszem G tylko wtedy, gdy żaden kontroler nie wskazuje Play / Resume.
Menu VR wypełnia cały widok i dopasowuje się do proporcji obrazu.

## Skrypty (`Assets/Warsztat/Scripts`)
- `Game/GameManager.cs` – etapy gry, zadania, awaria, czas, rekord, wygrana
- `Game/GameBoard.cs` – tablica zadań (widok), `Game/ObjectiveMarker.cs` – znacznik celu
- `Robot/RobotController.cs` – mózg robota: sekwencje (dostarczenie części, naprawa, spacer, powitanie, „ała”)
- `Robot/RobotProceduralAnimator.cs` – animacje: Idle, Walk, Carry, Pick up, Wave, Work, Inspect, Celebrate, Dance, Hurt + mruganie
- `Robot/RobotHeadLook.cs`, `Robot/RobotSpeech.cs`, `Robot/WanderPoint.cs`
- `Interaction/GrabbableItem.cs` – podnoszenie / upuszczanie / rzut + fizyka; `ItemTray.cs` – koszyk
- `Interaction/PushableCrate.cs`, `Drawer.cs`, `ConveyorBelt.cs`, `WallSwitch.cs`, `LightGroup.cs`,
  `FanController.cs`, `RadioController.cs`, `WallClock.cs`, `HoverHighlight.cs`, `IDesktopClickable.cs`
- `Machine/MachineController.cs` (produkcja, prąd), `MachineButton.cs`, `MachineDial.cs`, `FuseBox.cs`
- `Player/DesktopPlayerController.cs`, `Player/PlayerModeSelector.cs`
- `Audio/SoundFactory.cs` – wszystkie dźwięki i muzyka generowane w kodzie
- `Editor/WorkshopSceneBuilder.cs` + `Editor/TextureFactory.cs` – budowa sceny i tekstur jednym kliknięciem

## Wersje
Unity 6000.3.28f1 · XR Interaction Toolkit 3.7.0 · OpenXR 1.19.0 · XR Plug-in Management 4.7.0 ·
Input System 1.20.1 · uGUI/TextMeshPro 2.0.0 · Shader Graph (wymagany przez Starter Assets).
