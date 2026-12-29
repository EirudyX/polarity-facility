using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolarityFacility
{
    public sealed partial class LastTrain : MonoBehaviour
    {
        public const float RailZ = 1, End = 2.2f, Dock = 5.55f, Waiting = 7.35f, SeatX = .85f;
        public static readonly Vector3 Pad = new(0, 0, RailZ - 3.6f);
        public static readonly Vector3 Shelf = new(-3.55f, .25f, -1.94f);
        public static readonly Vector3 Counter = new(-3.15f, .72f, 5.24f);
        public static Vector3 Spawn(int i) => new(i == 0 ? -1.2f : 1.2f, .49f, -3.86f);
        private static Vector3 Seat(int i) => new(i == 0 ? -SeatX : SeatX, 0, Dock);

        [SerializeField] Rigidbody[] balls;
        [SerializeField] Renderer[] cores;
        [SerializeField] TrailRenderer[] trails;
        [SerializeField] Material red, blue;
        [SerializeField] BoxCollider barrier;
        [SerializeField] Camera view;
        readonly bool[] north = { true, false }, jump = new bool[2], flip = new bool[2], ground = new bool[2];
        readonly Vector3[] drive = new Vector3[2];
        readonly int[] seats = { -1, -1 };
        bool swapped, latched, released, powered, issued, collected;
        float age, slider, speed, jaw, surge, cooldown, boarding, powerTime, issueTime, departure, pickup;
        bool Docked => powerTime >= 2.65f;
        bool Cleared => leg == Leg.Depot && departure >= 6;
        static readonly string[] Args = Environment.GetCommandLineArgs();
        static readonly int ProofIndex = LevelNavigation.ChapterProof >= 0 ? LevelNavigation.ChapterProof : Array.IndexOf(Args, "-lastTrainProof");
        public static string ProofPrefix => ProofIndex >= 0 && ProofIndex + 1 < Args.Length ? Args[ProofIndex + 1] : null;
        // Keep chapter playback independent from the longer inventory/replay test.
        static string SaveKey(string item)
        {
            if (LevelNavigation.ChapterProof >= 0) return "LastTrain.ChapterTest." + item;
            return ProofIndex >= 0 ? "LastTrain.Test." + item : "LastTrain." + item + ".1";
        }
        static readonly string TicketKey = SaveKey("Ticket");
        static readonly string PlateKey = SaveKey("Plate");
        static readonly string ClearKey = SaveKey("Completed");
        static readonly string DepotKey = SaveKey("Depot");
        static readonly string SealKey = SaveKey("Seal");
        public static bool Collected => PlayerPrefs.GetInt(TicketKey, 0) == 1;

        void Awake()
        {
            if (ProofIndex >= 0 && proofPass == 0) ClearTestSaves();
            liftStation=LiftRequest!=null;
            collected = issued = liftStation ? LiftRequest() : Collected;
            issueTime = collected ? 2 : 0;
            font = LevelNavigation.FindChineseFont();
            InitAudio();
            if (liftStation) { BindStation(); return; }
            if (startRoom>0 && startRoom<=Access) EnterDepot(startRoom);
            else if (startInWorkshop && Completed) EnterWorkshop();
            startInWorkshop = false;
            startRoom=0;
            UpdateStation(0);
        }

        void Update()
        {
            if (ProofIndex >= 0) return;
            if (Cleared && LevelNavigation.Confirm)
            {
                LevelNavigation.ContinueFromTrain();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                LevelNavigation.ReturnToLevels();
                return;
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                if (leg==Leg.Depot && !Cleared) EnterDepot(room);
                else if (leg != Leg.Station && !Cleared) ResetTransfer();
                else Restart();
                return;
            }
            if (departure > 0) return;
            if(room==4 && !aligned)
            {
                if(Input.GetKeyDown(KeyCode.Backspace)) Rewind();
                if(Input.GetKeyDown(KeyCode.F)) { suggestion=Suggest(Board); hintUntil=age+9; }
            }
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                swapped = !swapped;
                helpUntil = age + 4;
                Sound(5);
            }
            Read(swapped ? 1 : 0, KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.Q, KeyCode.Space);
            Read(swapped ? 0 : 1, KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
                KeyCode.RightShift, KeyCode.RightControl);
        }

        static void Restart() => SceneManager.LoadScene("LastTrain");

        void Read(int i, KeyCode up, KeyCode down, KeyCode left, KeyCode right, KeyCode toggle, KeyCode leap)
        {
            int Axis(KeyCode a, KeyCode b) => (Input.GetKey(a) ? 1 : 0) - (Input.GetKey(b) ? 1 : 0);
            drive[i] = new Vector3(Axis(right, left), 0, Axis(up, down)).normalized;
            flip[i] |= Input.GetKeyDown(toggle);
            jump[i] |= Input.GetKeyDown(leap);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            age += dt;
            if (departure > 0)
            {
                float before = departure;
                departure += dt;
                if (leg==Leg.Depot) { Epilogue(before); return; }
                if (leg == Leg.Station)
                {
                    if (before < .84f && departure >= .84f) Sound(9);
                    if (!liftStation && departure >= 3.42f) EnterWorkshop();
                    return;
                }
                if(departure>=6) { EnterDepot(1); return; }
                if (before < 2.36f && departure >= 2.36f) Sound(9);
                if (before < 3.2f && departure >= 3.2f) Sound(2);
                if (before < 4.72f && departure >= 4.72f) Sound(6);
                return;
            }

            for (int i = 0; i < 2; i++)
            {
                Rigidbody b = balls[i];
                ground[i] = b.linearVelocity.y < .55f && Physics.SphereCast(b.position, .39f,
                    Vector3.down, out var hit, .13f, 1, QueryTriggerInteraction.Ignore) && hit.normal.y > .7f;
                if (jump[i] && ground[i])
                {
                    b.linearVelocity = MagnetRules.Planar(b.linearVelocity) + Vector3.up * 4.07f;
                    ground[i] = false;
                    Sound(4);
                }
                if (flip[i])
                {
                    north[i] = !north[i];
                    cores[i].sharedMaterial = north[i] ? red : blue;
                    Sound(north[i] ? 0 : 1);
                }
                jump[i] = flip[i] = false;
            }
            if (leg != Leg.Station)
            {
                if(leg==Leg.Depot) DepotStep(dt);
                else TransferStep(dt);
                return;
            }
            PairStep(dt);
            bool pressed = Resting(0, Pad, .76f) || Resting(1, Pad, .76f);
            if (pressed != released) Sound(pressed ? 2 : 3);
            released = pressed;
            jaw = Mathf.MoveTowards(jaw, released ? 1 : 0, dt * 5);
            Slide(dt);
            if (issued && !collected)
            {
                issueTime += dt;
                if (issueTime >= .72f && (TouchesTicket(0) || TouchesTicket(1)))
                {
                    collected = true;
                    pickup = age;
                    if (!liftStation) PlayerPrefs.SetInt(TicketKey, 1);
                    PlayerPrefs.Save();
                    Sound(7);
                }
            }
            if (!powered) return;
            powerTime += dt;
            if (!Docked) return;
            if (barrier.enabled)
            {
                barrier.enabled = false;
                Sound(6);
            }
            for (int s = 0; s < 2; s++)
            {
                int occupant = Resting(0, Seat(s), .68f) ? 0 : Resting(1, Seat(s), .68f) ? 1 : -1;
                if (occupant >= 0 && seats[s] != occupant) Sound(s == 0 ? 0 : 1);
                seats[s] = occupant;
            }
            boarding = MagnetRules.TwoSockets(seats[0] == 0, seats[1] == 0, seats[0] == 1, seats[1] == 1)
                ? boarding + dt : 0;
            if (boarding < .35f) return;
            LeaveDock(dt);
        }

        void LeaveDock(float dt)
        {
            departure = dt;
            Sound(7);
            for (int s = 0; s < 2; s++)
            {
                Rigidbody passenger = balls[seats[s]];
                passenger.isKinematic = true;
                passenger.interpolation = RigidbodyInterpolation.None;
                passenger.transform.SetParent(car, true);
            }
        }

        bool TouchesTicket(int i) => Vector3.Distance(balls[i].position, Shelf + Vector3.up * .34f) < .75f
            && balls[i].position.y > .63f;

        bool Resting(int i, Vector3 target, float radius) =>
            ground[i] && drive[i] == Vector3.zero && MagnetRules.Distance(balls[i].position, target) < radius
            && MagnetRules.Planar(balls[i].linearVelocity).sqrMagnitude < 1.15f;

        void PairStep(float dt)
        {
            cooldown -= dt;
            surge -= dt;
            Vector3 delta = balls[1].position - balls[0].position;
            float distance = MagnetRules.Planar(delta).magnitude;
            Vector3 axis = MagnetRules.Planar(delta).normalized;
            bool same = north[0] == north[1];
            if (MagnetRules.IsRelease(latched, same))
            {
                latched = false;
                surge = .32f;
                cooldown = .52f;
                for (int i = 0; i < 2; i++)
                    balls[i].linearVelocity = Vector3.up * balls[i].linearVelocity.y + axis * (i == 0 ? -5.2f : 5.2f);
                Sound(3);
            }
            if (MagnetRules.CanLatch(same, distance, Mathf.Abs(delta.y), cooldown)) latched = true;
            if (distance > 1.6f || Mathf.Abs(delta.y) > .7f) latched = false;
            float separating = Vector3.Dot(balls[1].linearVelocity - balls[0].linearVelocity, axis);
            float pair = latched ? Mathf.Clamp((distance - .96f) * 34 + separating * 5, -10, 26)
                : MagnetRules.PairForce(same, distance);
            pair += MagnetRules.TetherForce(distance, separating);
            for (int i = 0; i < 2; i++)
            {
                Rigidbody b = balls[i];
                Vector3 toward = i == 0 ? axis : -axis;
                Vector3 input = MagnetRules.LimitOutwardDrive(drive[i], toward, distance);
                Vector3 planar = MagnetRules.Planar(b.linearVelocity);
                bool coast = drive[i] == Vector3.zero;
                float damping = surge > 0 ? .55f : !ground[i] ? .22f : coast ? 10 : 5.1f;
                float strength = surge > 0 ? 4 : ground[i] ? 21 : 5;
                Vector3 force = input * strength + toward * pair - planar * damping;
                if (ground[i] && coast && surge <= 0)
                {
                    Vector3 rest = Pad;
                    if (Docked && b.position.z > Dock - 1) rest = Seat(b.position.x < 0 ? 0 : 1);
                    Vector3 offset = MagnetRules.Planar(rest - b.position);
                    if (offset.magnitude < (rest == Pad ? .84f : .76f))
                        force = 64 * offset - 15 * planar;
                    else if (planar.sqrMagnitude < .035f && Mathf.Abs(pair) < 2 && !latched)
                        force = -planar * 24;
                }
                b.AddForce(force, ForceMode.Acceleration);
                if (planar.magnitude > MagnetRules.SpeedLimit)
                    b.linearVelocity = planar.normalized * MagnetRules.SpeedLimit + Vector3.up * b.linearVelocity.y;
            }
        }

        // The two pole forces are projected onto the one degree of freedom of the carriage.
        float RailForce(int i)
        {
            Vector3 d = balls[i].position - new Vector3(slider, .48f, RailZ);
            float r = d.magnitude;
            float falloff = Mathf.Clamp01((2.4f - r) / 1.2f);
            return (north[i] ? -1 : 1) * 45 * d.x / Mathf.Max(.5f, r) * falloff;
        }

        void Slide(float dt)
        {
            if (powered && !Docked)
            {
                slider = Mathf.SmoothStep(End, 0, Mathf.InverseLerp(.45f, 1.6f, powerTime));
                speed = 0;
                return;
            }
            if (!released)
            {
                speed = 0;
                return;
            }
            speed = Mathf.Clamp(speed + (RailForce(0) + RailForce(1) - speed * 5.4f) * dt, -4.5f, 4.5f);
            slider = Mathf.Clamp(slider + speed * dt, -End, End);
            if (slider >= End - .16f && !powered)
            {
                slider = End;
                powered = true;
                Sound(6);
            }
            if (slider <= -End + .16f && !issued)
            {
                slider = -End;
                issued = true;
                Sound(7);
            }
            if (Mathf.Abs(slider) >= End) speed = 0;
        }
    }
}
