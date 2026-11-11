using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Warsztat.Interaction;
using Warsztat.Machine;

namespace Warsztat.Robot
{
    public enum RobotState
    {
        Idle,        // bezczynność
        Waving,      // powitanie (machanie ręką)
        Walking,     // chodzenie
        Carrying,    // chodzenie z częścią w ręce
        PickingUp,   // podnoszenie części z koszyka
        Working,     // praca przy maszynie / skrzynce
        Inspecting,  // oglądanie czegoś podczas spaceru
        Celebrating, // radość po wykonaniu zadania
        Dancing,     // taniec przy muzyce / po wygranej
        Hurt         // reakcja na trafienie przedmiotem
    }

    /// <summary>
    /// FUNKCJONALNOŚĆ 1 – logika robota R-1.
    /// Zachowania są sekwencjami (korutynami), np. dostarczenie części:
    /// podejście do koszyka → podniesienie → przejście do maszyny → włożenie → radość → powrót.
    /// Gdy robot jest wolny: wita gracza, sprawdza koszyk, przypomina zadanie, spaceruje, tańczy przy radiu.
    /// Cele gry (jaka część jest potrzebna) ustawia GameManager przez SetRequest().
    /// </summary>
    public class RobotController : MonoBehaviour, IDesktopClickable
    {
        [Header("Referencje")]
        public MachineController machine;
        public Transform workPoint;
        public RobotHeadLook headLook;
        public RobotSpeech speech;
        public ItemTray tray;
        public Transform trayPoint;
        public Transform hand;
        public Light flashlight;
        public LightGroup lights;
        public RadioController radio;
        public FuseBox fuseBox;
        [Tooltip("Trasa od stanowiska do skrzynki elektrycznej (omija stół)")]
        public Transform[] fuseRoute;
        public WanderPoint[] wanderPoints;

        [Header("Ruch")]
        public float walkSpeed = 0.75f;
        public float turnSpeed = 240f;
        public float arriveDistance = 0.03f;

        [Header("Zachowanie")]
        public string fuseItemName = "Bezpiecznik";
        public float greetDistance = 3.0f;
        public float waveDuration = 2.6f;
        public float workDuration = 5f;
        public float lookAtPlayerDistance = 4f;
        public float lookAtItemTime = 2.5f;
        public float reminderInterval = 30f;
        public float wanderIntervalMin = 12f;
        public float wanderIntervalMax = 20f;
        public float hurtSpeed = 1.8f;

        /// <summary>Tryb imprezy (po wygranej) – robot tylko tańczy.</summary>
        [HideInInspector] public bool partyMode;

        public RobotState State { get; private set; } = RobotState.Idle;
        public string Activity { get; private set; } = "Odpoczywa";
        public string CurrentRequest { get; private set; } = "";
        public bool IsBusy => _routine != null;

        public event System.Action<RobotState> StateChanged;
        public event System.Action Greeted;
        public event System.Action<GrabbableItem> WrongPart;
        public event System.Action FuseInstalled;

        Vector3 _homePos;
        Quaternion _homeRot;
        Transform _player;
        Transform _itemFocus, _lookOverride;
        float _itemFocusUntil, _idleTimer, _nextWander, _lastReminder = -100f;
        bool _greeted, _interruptible;
        int _pokeCount;
        GrabbableItem _lastComplained;
        Coroutine _routine;
        XRSimpleInteractable _pokeInteractable;

        // ───────────────────────── cykl życia ─────────────────────────

        void Awake()
        {
            _homePos = transform.position;
            _homeRot = transform.rotation;
            _nextWander = Random.Range(wanderIntervalMin, wanderIntervalMax);
            _pokeInteractable = GetComponent<XRSimpleInteractable>();
            if (flashlight != null) flashlight.enabled = false;
        }

        void OnEnable()
        {
            if (machine != null) machine.RunningChanged += OnMachineRunningChanged;
            if (lights != null) lights.LightsChanged += OnLightsChanged;
            if (radio != null) radio.PlayingChanged += OnRadioChanged;
            if (_pokeInteractable != null) _pokeInteractable.selectEntered.AddListener(OnPokeSelect);
            GrabbableItem.AnyGrabbed += OnItemGrabbed;
        }

        void OnDisable()
        {
            if (machine != null) machine.RunningChanged -= OnMachineRunningChanged;
            if (lights != null) lights.LightsChanged -= OnLightsChanged;
            if (radio != null) radio.PlayingChanged -= OnRadioChanged;
            if (_pokeInteractable != null) _pokeInteractable.selectEntered.RemoveListener(OnPokeSelect);
            GrabbableItem.AnyGrabbed -= OnItemGrabbed;
        }

        void Update()
        {
            RefreshPlayer();
            if (_routine == null) TickFree();
            UpdateLookTarget();
        }

        // ───────────────────────── API dla GameManagera ─────────────────────────

        public void SetRequest(string part, bool announce)
        {
            CurrentRequest = part ?? "";
            _lastComplained = null;
            _lastReminder = Time.time;
            if (announce) Say(RequestText());
            StateChanged?.Invoke(State);
        }

        public string RequestText()
        {
            if (string.IsNullOrEmpty(CurrentRequest)) return "Na razie niczego nie potrzebuję.";
            if (CurrentRequest == fuseItemName)
                return "Potrzebuję bezpiecznika! Zapasowy jest w szufladzie stołu. Połóż go na niebieskim koszyku.";
            return $"Potrzebuję części: {CurrentRequest}. Połóż ją na niebieskim koszyku na stole.";
        }

        public void Say(string message, float duration = -1f)
        {
            if (speech != null) speech.Say(message, duration);
        }

        public void Poke()
        {
            if (partyMode) { Say("Hurra! Udało się!"); return; }
            if (!_greeted && CanInterrupt)
            {
                _greeted = true;
                Run(GreetRoutine(true), true);
                return;
            }
            if (CanInterrupt) Run(GreetRoutine(false), true);
            else Say(Activity + "...");
        }

        public void DesktopClick() => Poke();
        void OnPokeSelect(SelectEnterEventArgs args) => Poke();

        // ───────────────────────── zachowanie, gdy robot jest wolny ─────────────────────────

        bool CanInterrupt => _routine == null || _interruptible;

        void TickFree()
        {
            bool near = _player != null && FlatDistance(_player.position) <= greetDistance;

            if (!_greeted && near)
            {
                _greeted = true;
                Run(GreetRoutine(true), true);
                return;
            }

            // taniec: po wygranej albo gdy gra radio
            bool dance = partyMode || (radio != null && radio.IsPlaying);
            if (dance)
            {
                if (State != RobotState.Dancing) SetState(RobotState.Dancing, partyMode ? "Świętuje!" : "Tańczy");
            }
            else if (State == RobotState.Dancing)
            {
                SetState(RobotState.Idle, "Odpoczywa");
            }
            if (partyMode) return;

            // koszyk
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

            // przypomnienie zadania
            if (_greeted && near && !string.IsNullOrEmpty(CurrentRequest) && Time.time - _lastReminder > reminderInterval)
            {
                _lastReminder = Time.time;
                Say(RequestText());
            }

            // spacer z nudów
            if (!dance && wanderPoints != null && wanderPoints.Length > 0)
            {
                _idleTimer += Time.deltaTime;
                if (_idleTimer >= _nextWander)
                {
                    _idleTimer = 0f;
                    _nextWander = Random.Range(wanderIntervalMin, wanderIntervalMax);
                    var p = wanderPoints[Random.Range(0, wanderPoints.Length)];
                    if (p != null) Run(WanderRoutine(p), true);
                }
            }
        }

        // ───────────────────────── reakcje na zdarzenia ─────────────────────────

        void OnMachineRunningChanged(bool running)
        {
            if (running && CanInterrupt && !partyMode && workPoint != null)
                Run(MachineVisitRoutine(), true);
        }

        void OnLightsChanged(bool lit)
        {
            if (flashlight != null) flashlight.enabled = !lit;
            if (lights != null && !lights.IsPowered) return; // przy awarii mówi GameManager
            Say(lit ? "O, jasno! Wyłączam latarkę." : "Ciemno! Włączam latarkę.");
        }

        void OnRadioChanged(bool playing)
        {
            if (partyMode) return;
            Say(playing ? "Muzyka! Uwielbiam tę piosenkę!" : "Koniec imprezy. Wracamy do pracy.");
        }

        void OnItemGrabbed(GrabbableItem item)
        {
            _itemFocus = item.transform;
            _itemFocusUntil = Time.time + lookAtItemTime;
            if (_routine == null && !partyMode && item.displayName == CurrentRequest && Random.value < 0.6f)
                Say("Tak, to tego potrzebuję! Połóż to na koszyku.");
        }

        void OnCollisionEnter(Collision collision)
        {
            if (collision.relativeVelocity.magnitude < hurtSpeed) return;
            var item = collision.collider.GetComponentInParent<GrabbableItem>();
            if (item == null || item.IsHeld) return;
            if (CanInterrupt && !partyMode) Run(HurtRoutine(), true);
            else Say("Ała!");
        }

        // ───────────────────────── sekwencje (korutyny) ─────────────────────────

        void Run(IEnumerator routine, bool interruptible)
        {
            if (_routine != null) StopCoroutine(_routine);
            _lookOverride = null;
            _interruptible = interruptible;
            _routine = StartCoroutine(Wrapper(routine));
        }

        // Spłaszcza sekwencję w jedną korutynę – zatrzymanie jej zatrzymuje wszystko.
        IEnumerator Wrapper(IEnumerator routine)
        {
            while (routine.MoveNext()) yield return routine.Current;
            _routine = null;
            _lookOverride = null;
            _idleTimer = 0f;
            SetState(RobotState.Idle, "Odpoczywa");
        }

        IEnumerator GreetRoutine(bool first)
        {
            SetState(RobotState.Waving, "Wita się");
            if (first)
            {
                Say("Cześć! Jestem R-1. Pomożesz mi wykonać zlecenie?", 4f);
                Greeted?.Invoke();
            }
            else
            {
                string[] lines =
                {
                    "Hej! " + RequestText(),
                    $"Wyprodukowaliśmy już {(machine != null ? machine.ProducedCount : 0)} mechanizmów.",
                    "Pokrętło MOC przyspiesza produkcję!",
                    "Spróbuj włączyć radio na regale.",
                    "Lubię ten warsztat. Jest tu tyle śrubek!"
                };
                Say(lines[_pokeCount % lines.Length]);
                _pokeCount++;
            }
            _lastReminder = Time.time;

            float e = 0f;
            while (e < waveDuration)
            {
                e += Time.deltaTime;
                if (_player != null) FaceTowards(_player.position);
                yield return null;
            }
            var home = GoHome();
            while (home.MoveNext()) yield return home.Current;
        }

        IEnumerator MachineVisitRoutine()
        {
            Say("Maszyna ruszyła! Idę zobaczyć.");
            _lookOverride = machine.lookPoint;
            SetState(RobotState.Walking, "Idzie do maszyny");
            while (!MoveTowards(workPoint.position))
            {
                if (!machine.IsRunning) break;
                yield return null;
            }

            if (machine.IsRunning)
            {
                SetState(RobotState.Working, "Sprawdza maszynę");
                float e = 0f;
                while (e < workDuration && machine.IsRunning)
                {
                    e += Time.deltaTime;
                    FaceTowards(machine.transform.position);
                    yield return null;
                }
                Say("Wszystko działa jak trzeba!");
            }
            _lookOverride = null;
            var home = GoHome();
            while (home.MoveNext()) yield return home.Current;
        }

        IEnumerator DeliverRoutine(GrabbableItem item)
        {
            string part = item.displayName;
            _lastComplained = null;

            // 1. podejście do koszyka i podniesienie części
            var pick = PickUp(item);
            while (pick.MoveNext()) yield return pick.Current;
            Say($"Dzięki! {part} to jest to, czego potrzebowałem.");

            // 2. przejście do maszyny
            _lookOverride = machine.lookPoint;
            SetState(RobotState.Carrying, "Niesie część do maszyny");
            while (!MoveTowards(workPoint.position)) yield return null;
            var turn = TurnTo(machine.transform.position);
            while (turn.MoveNext()) yield return turn.Current;

            // 3. produkcja
            SetState(RobotState.Working, "Wkłada część do maszyny");
            bool wasRunning = machine.IsRunning;
            machine.SetRunning(true);
            var wait = Wait(0.8f);
            while (wait.MoveNext()) yield return wait.Current;
            float t = machine.Produce(item);
            Say("Produkuję mechanizm...");
            wait = Wait(t + 0.3f);
            while (wait.MoveNext()) yield return wait.Current;
            if (!wasRunning) machine.SetRunning(false);

            // 4. radość i powrót
            var cheer = Celebrate("Gotowe! Mechanizm jedzie taśmociągiem.");
            while (cheer.MoveNext()) yield return cheer.Current;
            _lookOverride = null;
            var home = GoHome();
            while (home.MoveNext()) yield return home.Current;
        }

        IEnumerator FuseRoutine(GrabbableItem item)
        {
            var pick = PickUp(item);
            while (pick.MoveNext()) yield return pick.Current;
            Say("Bezpiecznik! Idę do skrzynki elektrycznej.");

            // trasa wokół stołu do skrzynki
            SetState(RobotState.Carrying, "Niesie bezpiecznik");
            if (fuseRoute != null)
                foreach (var p in fuseRoute)
                    if (p != null) while (!MoveTowards(p.position)) yield return null;
            Transform stand = fuseBox.robotStandPoint != null ? fuseBox.robotStandPoint : fuseBox.transform;
            while (!MoveTowards(stand.position)) yield return null;
            var turn = TurnTo(fuseBox.transform.position);
            while (turn.MoveNext()) yield return turn.Current;

            SetState(RobotState.Working, "Naprawia instalację");
            _lookOverride = fuseBox.transform;
            var wait = Wait(1.8f);
            while (wait.MoveNext()) yield return wait.Current;
            if (fuseBox.fuseSlot != null) item.LockAt(fuseBox.fuseSlot); // bezpiecznik zostaje w skrzynce
            else item.Respawn();
            fuseBox.Repair();
            FuseInstalled?.Invoke();

            var cheer = Celebrate("Naprawione! Prąd wrócił.");
            while (cheer.MoveNext()) yield return cheer.Current;
            _lookOverride = null;

            SetState(RobotState.Walking, "Wraca na miejsce");
            if (fuseRoute != null)
                for (int i = fuseRoute.Length - 1; i >= 0; i--)
                    if (fuseRoute[i] != null) while (!MoveTowards(fuseRoute[i].position)) yield return null;
            var home = GoHome();
            while (home.MoveNext()) yield return home.Current;
        }

        IEnumerator WanderRoutine(WanderPoint point)
        {
            SetState(RobotState.Walking, "Spaceruje");
            while (!MoveTowards(point.transform.position)) yield return null;
            Vector3 look = point.lookAt != null ? point.lookAt.position : point.transform.position + point.transform.forward;
            var turn = TurnTo(look);
            while (turn.MoveNext()) yield return turn.Current;

            SetState(RobotState.Inspecting, "Ogląda: " + point.label);
            _lookOverride = point.lookAt;
            Say(point.Comment);
            var wait = Wait(3f);
            while (wait.MoveNext()) yield return wait.Current;
            _lookOverride = null;
            var home = GoHome();
            while (home.MoveNext()) yield return home.Current;
        }

        IEnumerator HurtRoutine()
        {
            string[] lines = { "Ała!", "Hej, uważaj!", "Auć! To bolało.", "Nie rzucaj we mnie!" };
            SetState(RobotState.Hurt, "Ała!");
            Say(lines[Random.Range(0, lines.Length)]);
            _lookOverride = _player;
            var wait = Wait(1.4f);
            while (wait.MoveNext()) yield return wait.Current;
            _lookOverride = null;
            var home = GoHome();
            while (home.MoveNext()) yield return home.Current;
        }

        // ───────────────────────── kroki pomocnicze ─────────────────────────

        IEnumerator PickUp(GrabbableItem item)
        {
            _lookOverride = item.transform;
            if (trayPoint != null)
            {
                SetState(RobotState.Walking, "Podchodzi do koszyka");
                while (!MoveTowards(trayPoint.position)) yield return null;
            }
            var turn = TurnTo(item.transform.position);
            while (turn.MoveNext()) yield return turn.Current;

            SetState(RobotState.PickingUp, "Podnosi: " + item.displayName);
            var wait = Wait(0.7f);
            while (wait.MoveNext()) yield return wait.Current;
            item.AttachTo(hand != null ? hand : transform);
            wait = Wait(0.4f);
            while (wait.MoveNext()) yield return wait.Current;
            _lookOverride = null;
        }

        IEnumerator Celebrate(string message)
        {
            SetState(RobotState.Celebrating, "Cieszy się");
            Say(message);
            float e = 0f;
            while (e < 2.2f)
            {
                e += Time.deltaTime;
                if (e < 1f) transform.Rotate(0f, 360f * Time.deltaTime, 0f); // piruet
                yield return null;
            }
        }

        IEnumerator GoHome()
        {
            SetState(RobotState.Walking, "Wraca na miejsce");
            while (!MoveTowards(_homePos)) yield return null;
            while (!RotateTowards(_homeRot)) yield return null;
        }

        IEnumerator TurnTo(Vector3 point)
        {
            Vector3 to = point - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 1e-4f) yield break;
            Quaternion look = Quaternion.LookRotation(to.normalized, Vector3.up);
            while (!RotateTowards(look)) yield return null;
        }

        static IEnumerator Wait(float seconds)
        {
            float e = 0f;
            while (e < seconds)
            {
                e += Time.deltaTime;
                yield return null;
            }
        }

        // ───────────────────────── ruch i spojrzenie ─────────────────────────

        void SetState(RobotState s, string activity)
        {
            bool changed = s != State || activity != Activity;
            State = s;
            Activity = activity;
            if (changed) StateChanged?.Invoke(s);
        }

        void UpdateLookTarget()
        {
            if (headLook == null) return;
            Transform target = null;
            bool carrying = State == RobotState.Carrying || State == RobotState.PickingUp;

            if (!carrying && _itemFocus != null && Time.time < _itemFocusUntil)
                target = _itemFocus;                                    // podniesiony przez gracza przedmiot
            else if (_lookOverride != null)
                target = _lookOverride;                                 // cel bieżącej czynności
            else if (_player != null && FlatDistance(_player.position) <= lookAtPlayerDistance &&
                     (State == RobotState.Idle || State == RobotState.Waving ||
                      State == RobotState.Dancing || State == RobotState.Hurt))
                target = _player;                                       // gracz

            headLook.target = target;
        }

        void RefreshPlayer()
        {
            if (_player != null && _player.gameObject.activeInHierarchy) return;
            var cam = Camera.main;
            _player = cam != null ? cam.transform : null;
        }

        float FlatDistance(Vector3 p)
        {
            Vector3 d = p - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        /// <summary>Obraca robota w stronę celu i idzie do niego. Zwraca true po dotarciu.</summary>
        bool MoveTowards(Vector3 target)
        {
            Vector3 to = target - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist <= arriveDistance) return true;

            Quaternion look = Quaternion.LookRotation(to / dist, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * Time.deltaTime);

            // idzie dopiero, gdy jest mniej więcej zwrócony w stronę celu
            if (Quaternion.Angle(transform.rotation, look) < 45f)
                transform.position += to / dist * Mathf.Min(walkSpeed * Time.deltaTime, dist);
            return false;
        }

        bool RotateTowards(Quaternion rot)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, turnSpeed * Time.deltaTime);
            return Quaternion.Angle(transform.rotation, rot) < 1f;
        }

        void FaceTowards(Vector3 point)
        {
            Vector3 to = point - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 1e-4f) return;
            RotateTowards(Quaternion.LookRotation(to.normalized, Vector3.up));
        }
    }
}
