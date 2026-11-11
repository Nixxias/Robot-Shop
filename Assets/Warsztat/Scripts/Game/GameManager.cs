using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Warsztat.Audio;
using Warsztat.Interaction;
using Warsztat.Machine;
using Warsztat.Robot;

namespace Warsztat.Game
{
    public enum GameStage
    {
        MeetRobot,     // podejdź do robota
        StartMachine,  // samouczek: włącz maszynę
        Production,    // zlecenie: dostarczaj części, maszyna produkuje mechanizmy
        Blackout,      // awaria prądu: znajdź bezpiecznik
        Finished       // wygrana
    }

    /// <summary>
    /// Cel gry „Zlecenie dla warsztatu R-1”:
    /// wyprodukuj z robotem określoną liczbę mechanizmów jak najszybciej.
    /// Prowadzi gracza przez etapy, liczy czas, pomyłki i rekord (zapisywany na dysku),
    /// po 3. mechanizmie wywołuje awarię prądu, na końcu ogłasza wygraną.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Referencje")]
        public RobotController robot;
        public MachineController machine;
        public MachineButton machineButton;
        public LightGroup lights;
        public FuseBox fuseBox;
        public ItemTray tray;
        public ObjectiveMarker marker;

        [Header("Zasady")]
        public int targetMechanisms = 5;
        public int blackoutAfter = 3;
        [Tooltip("Czasy (s) na ocenę 3/3 i 2/3")]
        public float threeStarTime = 240f;
        public float twoStarTime = 420f;

        public GameStage Stage { get; private set; } = GameStage.MeetRobot;
        public int Produced { get; private set; }
        public int Mistakes { get; private set; }
        public float ElapsedTime => _timerRunning ? Time.time - _startTime : _finalTime;
        public float BestTime { get; private set; }
        public bool NewRecord { get; private set; }
        public string HeldItem { get; private set; } = "—";

        public event System.Action Changed;

        const string BestKey = "WarsztatR1_BestTime";

        readonly List<GrabbableItem> _items = new List<GrabbableItem>();
        readonly List<string> _pool = new List<string>();
        string _lastPart;
        bool _blackoutDone, _timerRunning;
        float _startTime, _finalTime, _finishedAt;
        AudioSource _audio;

        // ───────────────────────── start ─────────────────────────

        void Start()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;

            foreach (var it in FindObjectsByType<GrabbableItem>(FindObjectsSortMode.None))
            {
                _items.Add(it);
                if (it.robotCanRequest && it.displayName != robot.fuseItemName && !_pool.Contains(it.displayName))
                    _pool.Add(it.displayName);
            }
            BestTime = PlayerPrefs.GetFloat(BestKey, 0f);
            SetStage(GameStage.MeetRobot);
        }

        void OnEnable()
        {
            if (robot != null)
            {
                robot.Greeted += OnGreeted;
                robot.WrongPart += OnWrongPart;
                robot.FuseInstalled += OnFuseInstalled;
            }
            if (machine != null)
            {
                machine.RunningChanged += OnMachineRunning;
                machine.ProducedChanged += OnProduced;
            }
            if (machineButton != null) machineButton.Pressed += OnButtonPressed;
            GrabbableItem.AnyGrabbed += OnAnyGrabbed;
            GrabbableItem.AnyReleased += OnAnyReleased;
        }

        void OnDisable()
        {
            if (robot != null)
            {
                robot.Greeted -= OnGreeted;
                robot.WrongPart -= OnWrongPart;
                robot.FuseInstalled -= OnFuseInstalled;
            }
            if (machine != null)
            {
                machine.RunningChanged -= OnMachineRunning;
                machine.ProducedChanged -= OnProduced;
            }
            if (machineButton != null) machineButton.Pressed -= OnButtonPressed;
            GrabbableItem.AnyGrabbed -= OnAnyGrabbed;
            GrabbableItem.AnyReleased -= OnAnyReleased;
        }

        // ───────────────────────── teksty celu ─────────────────────────

        public string Objective
        {
            get
            {
                switch (Stage)
                {
                    case GameStage.MeetRobot:
                        return "Podejdź do robota R-1 (albo kliknij go), żeby poznać zlecenie.";
                    case GameStage.StartMachine:
                        return "Włącz maszynę czerwonym przyciskiem START / STOP.";
                    case GameStage.Production:
                        return robot.IsBusy
                            ? "Robot pracuje: " + robot.Activity + "."
                            : $"Znajdź część: {robot.CurrentRequest} i połóż ją na niebieskim koszyku na stole.";
                    case GameStage.Blackout:
                        return "AWARIA PRĄDU! Znajdź zapasowy bezpiecznik w szufladzie stołu i połóż go na koszyku.";
                    default:
                        return "Zlecenie wykonane! Naciśnij START na maszynie, aby zagrać jeszcze raz.";
                }
            }
        }

        public int Stars => ElapsedTime <= threeStarTime ? 3 : ElapsedTime <= twoStarTime ? 2 : 1;

        // ───────────────────────── etapy ─────────────────────────

        void SetStage(GameStage stage)
        {
            Stage = stage;
            Changed?.Invoke();
        }

        void OnGreeted()
        {
            if (Stage != GameStage.MeetRobot) return;
            SetStage(GameStage.StartMachine);
            SayLater(4.2f, "Mam zlecenie na " + targetMechanisms +
                           " mechanizmów! Najpierw sprawdźmy maszynę – naciśnij czerwony przycisk START.");
        }

        void OnMachineRunning(bool running)
        {
            if (Stage == GameStage.StartMachine && running)
            {
                SetStage(GameStage.Production);
                _startTime = Time.time;
                _timerRunning = true;
                NextRequest(3.5f, "Działa! Zaczynamy zlecenie. ");
            }
            Changed?.Invoke();
        }

        void OnProduced(int total)
        {
            if (Stage != GameStage.Production) return;
            Produced++;
            Changed?.Invoke();

            if (Produced >= targetMechanisms) StartCoroutine(FinishAfter(2.5f));
            else if (!_blackoutDone && Produced >= blackoutAfter) StartCoroutine(BlackoutAfter(3f));
            else NextRequest(3f, $"Mamy {Produced} z {targetMechanisms}! ");
        }

        IEnumerator BlackoutAfter(float delay)
        {
            robot.SetRequest("", false);
            yield return new WaitForSeconds(delay);
            _blackoutDone = true;
            SetStage(GameStage.Blackout);
            _audio.PlayOneShot(SoundFactory.Thud, 1f);
            if (lights != null) lights.SetPowered(false);
            machine.SetPowered(false);
            if (fuseBox != null) fuseBox.Break();
            robot.SetRequest(robot.fuseItemName, false);
            robot.Say("AWARIA! Spalił się bezpiecznik. Zapasowy jest w szufladzie stołu – połóż go na koszyku!", 7f);
            Changed?.Invoke();
        }

        void OnFuseInstalled()
        {
            if (Stage != GameStage.Blackout) return;
            if (lights != null) lights.SetPowered(true);
            machine.SetPowered(true);
            SetStage(GameStage.Production);
            NextRequest(3f, "Wracamy do pracy! ");
        }

        IEnumerator FinishAfter(float delay)
        {
            robot.SetRequest("", false);
            _finalTime = Time.time - _startTime;
            _timerRunning = false;
            yield return new WaitForSeconds(delay);

            NewRecord = BestTime <= 0f || _finalTime < BestTime;
            if (NewRecord)
            {
                BestTime = _finalTime;
                PlayerPrefs.SetFloat(BestKey, BestTime);
                PlayerPrefs.Save();
            }
            _finishedAt = Time.time;
            SetStage(GameStage.Finished);
            robot.partyMode = true;
            robot.Say(NewRecord ? $"HURRA! Zlecenie wykonane w {FormatTime(_finalTime)}. To nowy rekord!"
                                : $"HURRA! Zlecenie wykonane w {FormatTime(_finalTime)}. Dziękuję za pomoc!", 8f);
            StartCoroutine(Fanfare());
        }

        IEnumerator Fanfare()
        {
            float[] pitches = { 1f, 1.26f, 1.5f, 2f };
            foreach (float p in pitches)
            {
                _audio.pitch = p;
                _audio.PlayOneShot(SoundFactory.Ding, 0.8f);
                yield return new WaitForSeconds(0.18f);
            }
            _audio.pitch = 1f;
        }

        void OnButtonPressed()
        {
            if (Stage == GameStage.Finished && Time.time - _finishedAt > 2f)
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void OnWrongPart(GrabbableItem item)
        {
            if (Stage != GameStage.Production && Stage != GameStage.Blackout) return;
            Mistakes++;
            Changed?.Invoke();
        }

        void OnAnyGrabbed(GrabbableItem item) { HeldItem = item.displayName; Changed?.Invoke(); }
        void OnAnyReleased(GrabbableItem item) { HeldItem = "—"; Changed?.Invoke(); }

        // ───────────────────────── zadania ─────────────────────────

        void NextRequest(float delay, string prefix)
        {
            if (_pool.Count == 0) return;
            string part;
            do part = _pool[Random.Range(0, _pool.Count)];
            while (_pool.Count > 1 && part == _lastPart);
            _lastPart = part;
            robot.SetRequest(part, false);
            SayLater(delay, prefix + robot.RequestText());
            Changed?.Invoke();
        }

        void SayLater(float delay, string message) => StartCoroutine(SayLaterRoutine(delay, message));

        IEnumerator SayLaterRoutine(float delay, string message)
        {
            yield return new WaitForSeconds(delay);
            robot.Say(message, 6f);
        }

        // ───────────────────────── znacznik celu ─────────────────────────

        void Update()
        {
            if (marker == null) return;
            switch (Stage)
            {
                case GameStage.MeetRobot:
                    marker.SetTarget(robot.transform, 1.45f);
                    break;
                case GameStage.StartMachine:
                case GameStage.Finished:
                    marker.SetTarget(machineButton != null ? machineButton.transform : null, 0.25f);
                    break;
                default:
                    marker.SetTarget(robot.IsBusy ? null : FindRequestedTarget(), 0.3f);
                    break;
            }
        }

        Transform FindRequestedTarget()
        {
            string part = robot.CurrentRequest;
            if (string.IsNullOrEmpty(part)) return null;

            var inTray = tray != null ? tray.GetSettledItem() : null;
            if (inTray != null && inTray.displayName == part) return null; // już leży w koszyku

            GrabbableItem best = null;
            float bestDist = float.MaxValue;
            Vector3 from = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            foreach (var it in _items)
            {
                if (it == null || it.displayName != part || it.IsTakenByRobot || it.IsLocked) continue;
                if (it.IsHeld) return tray != null ? tray.transform : null; // gracz trzyma część – pokaż koszyk
                float d = (it.transform.position - from).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = it; }
            }
            return best != null ? best.transform : null;
        }

        public static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{s / 60:00}:{s % 60:00}";
        }
    }
}
