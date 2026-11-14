using UnityEngine;
using Warsztat.Game;

namespace Warsztat.Robot
{
    /// <summary>
    /// FUNKCJONALNOŚĆ 1 – warstwa widoku: animacje robota liczone w kodzie, z płynnym przejściem między stanami:
    /// Idle, Walk, Wave, Pick up, Carry, Work, Inspect, Celebrate, Dance (w rytm radia), Hurt.
    /// Działa bez gotowych klipów. Jeśli podasz Animator (np. z gotowym modelem), dostaje on parametry
    /// "State" (int) i "Speed" (float), a animację proceduralną można wyłączyć polem useProcedural.
    /// </summary>
    public class RobotProceduralAnimator : MonoBehaviour
    {
        public RobotController robot;

        [Header("Kości (pivoty)")]
        public Transform body;
        public Transform leftArm, rightArm;
        public Transform leftLeg, rightLeg;
        public Transform antenna;
        public Renderer[] eyes;

        [Header("Opcjonalnie: gotowy Animator")]
        public Animator animator;
        public bool useProcedural = true;

        public float blendSpeed = 8f;

        static readonly int StateParam = Animator.StringToHash("State");
        static readonly int SpeedParam = Animator.StringToHash("Speed");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        Vector3 _bodyPos;
        Quaternion _bodyRot, _laRot, _raRot, _llRot, _rlRot, _antRot;
        float _phase, _blink;
        MaterialPropertyBlock _mpb;
        Color _eyeColor = GameColor.RobotEyes.ToUnityColor();

        void Start()
        {
            _bodyPos = body.localPosition;
            _bodyRot = body.localRotation;
            _laRot = leftArm.localRotation;
            _raRot = rightArm.localRotation;
            _llRot = leftLeg.localRotation;
            _rlRot = rightLeg.localRotation;
            if (antenna != null) _antRot = antenna.localRotation;
            _mpb = new MaterialPropertyBlock();
            _blink = Random.Range(2f, 5f);
        }

        void LateUpdate()
        {
            RobotState s = robot.State;
            bool walking = s == RobotState.Walking || s == RobotState.Carrying;

            if (animator != null)
            {
                animator.SetInteger(StateParam, (int)s);
                animator.SetFloat(SpeedParam, walking ? 1f : 0f);
            }
            if (!useProcedural) return;

            float dt = Time.deltaTime;
            float t = Time.time;
            _phase += dt * (walking ? 7f : 2f);

            // przesunięcia w stopniach względem pozy spoczynkowej
            // oś X: ręka/noga do przodu = wartości ujemne; oś Z: prawa ręka w bok = dodatnie, lewa = ujemne
            Vector3 la = Vector3.zero, ra = Vector3.zero, ll = Vector3.zero, rl = Vector3.zero;
            float bob = 0f, lean = 0f, roll = 0f, ant = 0f;
            float sw = Mathf.Sin(_phase);

            switch (s)
            {
                case RobotState.Idle:
                    bob = sw * 0.008f;
                    la = new Vector3(sw * 4f, 0f, -5f);
                    ra = new Vector3(-sw * 4f, 0f, 5f);
                    ant = sw * 6f;
                    break;

                case RobotState.Walking:
                    ll = new Vector3(sw * 28f, 0f, 0f);
                    rl = new Vector3(-sw * 28f, 0f, 0f);
                    la = new Vector3(-sw * 22f, 0f, -5f);
                    ra = new Vector3(sw * 22f, 0f, 5f);
                    bob = Mathf.Abs(sw) * 0.025f;
                    lean = 5f;
                    ant = Mathf.Sin(_phase * 2f) * 12f;
                    break;

                case RobotState.Carrying:
                    ll = new Vector3(sw * 24f, 0f, 0f);
                    rl = new Vector3(-sw * 24f, 0f, 0f);
                    la = new Vector3(-sw * 18f, 0f, -5f);
                    ra = new Vector3(-80f, 0f, 5f);            // prawa ręka niesie część przed sobą
                    bob = Mathf.Abs(sw) * 0.02f;
                    lean = 3f;
                    ant = Mathf.Sin(_phase * 2f) * 10f;
                    break;

                case RobotState.PickingUp:
                    la = new Vector3(-65f, 0f, -10f);
                    ra = new Vector3(-75f, 0f, 10f);
                    lean = 22f;
                    break;

                case RobotState.Waving:
                    ra = new Vector3(0f, 0f, 150f + Mathf.Sin(t * 9f) * 22f); // ręka w górze, machanie
                    la = new Vector3(0f, 0f, -8f);
                    bob = Mathf.Sin(t * 4f) * 0.01f;
                    ant = Mathf.Sin(t * 9f) * 10f;
                    break;

                case RobotState.Working:
                {
                    float r = Mathf.Sin(t * 3f);                         // ręce "majstrują" przed sobą
                    la = new Vector3(-70f + r * 15f, 0f, -10f);
                    ra = new Vector3(-70f - r * 15f, 0f, 10f);
                    lean = 14f + r * 4f;
                    ant = r * 8f;
                    break;
                }

                case RobotState.Inspecting:
                    la = new Vector3(-110f, 0f, -35f);                   // "ręka pod brodą"
                    ra = new Vector3(0f, 0f, 8f);
                    lean = 8f;
                    roll = Mathf.Sin(t * 1.5f) * 4f;
                    break;

                case RobotState.Celebrating:
                {
                    float j = Mathf.Abs(Mathf.Sin(t * 8f));
                    bob = j * 0.08f;
                    la = new Vector3(0f, 0f, -150f - Mathf.Sin(t * 10f) * 15f);
                    ra = new Vector3(0f, 0f, 150f + Mathf.Sin(t * 10f) * 15f);
                    ant = Mathf.Sin(t * 14f) * 20f;
                    break;
                }

                case RobotState.Dancing:
                {
                    float beat = robot.radio != null && robot.radio.IsPlaying ? robot.radio.BeatPhase : Mathf.Repeat(t * 2f, 1f);
                    float b = Mathf.Sin(beat * Mathf.PI * 2f);
                    float half = Mathf.Sin(beat * Mathf.PI);              // 0..1..0 w każdym bicie
                    bob = half * 0.05f;
                    roll = b * 10f;
                    la = new Vector3(0f, 0f, -70f - b * 50f);
                    ra = new Vector3(0f, 0f, 70f - b * 50f);
                    ll = new Vector3(b * 10f, 0f, 0f);
                    rl = new Vector3(-b * 10f, 0f, 0f);
                    ant = b * 25f;
                    break;
                }

                case RobotState.Hurt:
                {
                    float shake = Mathf.Sin(t * 45f) * 10f;
                    roll = shake;
                    lean = -10f;
                    la = new Vector3(0f, 0f, -45f);
                    ra = new Vector3(0f, 0f, 45f);
                    ant = shake * 2f;
                    break;
                }
            }

            float k = 1f - Mathf.Exp(-blendSpeed * dt);
            Blend(leftArm, _laRot * Quaternion.Euler(la), k);
            Blend(rightArm, _raRot * Quaternion.Euler(ra), k);
            Blend(leftLeg, _llRot * Quaternion.Euler(ll), k);
            Blend(rightLeg, _rlRot * Quaternion.Euler(rl), k);
            Blend(body, _bodyRot * Quaternion.Euler(lean, 0f, roll), k);
            if (antenna != null) Blend(antenna, _antRot * Quaternion.Euler(0f, 0f, ant), k);
            body.localPosition = Vector3.Lerp(body.localPosition, _bodyPos + Vector3.up * bob, k);

            UpdateEyes(s);
        }

        // mruganie oczami (i zmrużone oczy przy "ała")
        void UpdateEyes(RobotState s)
        {
            if (eyes == null || eyes.Length == 0) return;
            _blink -= Time.deltaTime;
            bool closed = _blink < 0f || s == RobotState.Hurt;
            if (_blink < -0.12f) _blink = Random.Range(2f, 5f);

            Color c = s == RobotState.Hurt ? GameColor.RobotHurt.ToUnityColor() : _eyeColor;
            foreach (var e in eyes)
            {
                if (e == null) continue;
                e.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionId, closed ? c * 0.15f : c * 1.5f);
                e.SetPropertyBlock(_mpb);
                Vector3 sc = e.transform.localScale;
                float y = closed ? sc.x * 0.2f : sc.x;
                e.transform.localScale = new Vector3(sc.x, Mathf.Lerp(sc.y, y, 0.5f), sc.z);
            }
        }

        static void Blend(Transform tr, Quaternion goal, float k)
        {
            tr.localRotation = Quaternion.Slerp(tr.localRotation, goal, k);
        }
    }
}
