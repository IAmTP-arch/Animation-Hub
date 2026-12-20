using System;
using System.Collections.Generic;

namespace AnimationHub
{
    public enum FaceStyle
    {
        Happy,
        Hype,
        Chill,
        Cool,
        Wink,
        Dizzy,
        Shock,
        Zen,
        Chaotic
    }

    public enum HandGesture
    {
        Normal,
        Goggles,
        LHand,
        Point,
        Fist
    }

    public struct Pose
    {
        public float X;
        public float Y;
        public float Rot;
        public float Facing;      // -1 (left 3/4) .. 0 (front) .. +1 (right 3/4)
        public float TorsoTilt;
        public float HipShift;    // horizontal hip pop (crucial for Floss, Groove, Salsa)
        public float HeadTilt;
        public float HeadBob;
        public float LShoulderY;  // shoulder shrug offset
        public float RShoulderY;
        public float LArm;        // 0 = straight down, negative = out/up left, positive = across right
        public float RArm;        // 0 = straight down, positive = out/up right, negative = across left
        public float LForearm;
        public float RForearm;
        public bool LArmInFront;  // draw left arm over torso
        public bool RArmInFront;  // draw right arm over torso
        public HandGesture LHand;
        public HandGesture RHand;
        public float LLeg;
        public float RLeg;
        public float LKnee;
        public float RKnee;
        public float SquashX;
        public float SquashY;
        public bool Airborne;     // true for jumps/flips/levitate; false keeps lowest foot grounded!
        public FaceStyle Face;
        public bool Burst;

        public static Pose Default()
        {
            return new Pose
            {
                SquashX = 1f,
                SquashY = 1f,
                LArm = -0.32f,
                RArm = 0.32f,
                LForearm = 0.25f,
                RForearm = -0.25f,
                LArmInFront = true,
                RArmInFront = true,
                LLeg = -0.16f,
                RLeg = 0.16f,
                LKnee = 0.08f,
                RKnee = -0.08f,
                Airborne = false,
                Face = FaceStyle.Happy
            };
        }

        private static float LerpVal(float u, float v, float t) { return u + (v - u) * t; }

        public static Pose Lerp(Pose a, Pose b, float t)
        {
            return new Pose
            {
                X = LerpVal(a.X, b.X, t),
                Y = LerpVal(a.Y, b.Y, t),
                Rot = LerpVal(a.Rot, b.Rot, t),
                Facing = LerpVal(a.Facing, b.Facing, t),
                TorsoTilt = LerpVal(a.TorsoTilt, b.TorsoTilt, t),
                HipShift = LerpVal(a.HipShift, b.HipShift, t),
                HeadTilt = LerpVal(a.HeadTilt, b.HeadTilt, t),
                HeadBob = LerpVal(a.HeadBob, b.HeadBob, t),
                LShoulderY = LerpVal(a.LShoulderY, b.LShoulderY, t),
                RShoulderY = LerpVal(a.RShoulderY, b.RShoulderY, t),
                LArm = LerpVal(a.LArm, b.LArm, t),
                RArm = LerpVal(a.RArm, b.RArm, t),
                LForearm = LerpVal(a.LForearm, b.LForearm, t),
                RForearm = LerpVal(a.RForearm, b.RForearm, t),
                LArmInFront = b.LArmInFront,
                RArmInFront = b.RArmInFront,
                LHand = b.LHand,
                RHand = b.RHand,
                LLeg = LerpVal(a.LLeg, b.LLeg, t),
                RLeg = LerpVal(a.RLeg, b.RLeg, t),
                LKnee = LerpVal(a.LKnee, b.LKnee, t),
                RKnee = LerpVal(a.RKnee, b.RKnee, t),
                SquashX = LerpVal(a.SquashX, b.SquashX, t),
                SquashY = LerpVal(a.SquashY, b.SquashY, t),
                Airborne = b.Airborne,
                Face = b.Face,
                Burst = b.Burst
            };
        }
    }

    public class Emote
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public Func<float, float, Pose> Evaluate { get; set; }
    }

    public static class EmoteCatalog
    {
        public static readonly string[] Categories = { "All", "Popular", "Dance", "Chaos", "Acrobatic", "Vibe" };

        private const float PI = (float)Math.PI;
        private const float TAU = (float)(Math.PI * 2.0);

        private static float Sin(float v) { return (float)Math.Sin(v); }
        private static float Cos(float v) { return (float)Math.Cos(v); }
        private static float Abs(float v) { return Math.Abs(v); }
        private static float Pow(float a, float b) { return (float)Math.Pow(Math.Max(0f, a), b); }

        // Snappy beat-hit curve: hits sharply on the beat (0) and eases smoothly
        private static float BeatSnap(float beatPhase)
        {
            float f = ((beatPhase / TAU) % 1f + 1f) % 1f;
            return Pow(1f - f, 2.6f);
        }

        // Smoothstep between two values based on normalized t (0..1)
        private static float Smooth(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return t * t * (3f - 2f * t);
        }

        // Snappy alternating -1..+1 wave with crisp holds at peaks (instead of mushy sine)
        private static float SnapWave(float phase, float sharpness)
        {
            float s = Sin(phase);
            return Math.Sign(s) * Pow(Abs(s), 1f / sharpness);
        }

        private static int BeatStep(float p, int stepsPerCycle, float beatsPerStep)
        {
            float b = p / (TAU * beatsPerStep);
            int idx = (int)Math.Floor(b);
            return ((idx % stepsPerCycle) + stepsPerCycle) % stepsPerCycle;
        }

        private static float StepFrac(float p, float beatsPerStep)
        {
            float b = p / (TAU * beatsPerStep);
            return b - (float)Math.Floor(b);
        }

        public static List<Emote> CreateEmotes()
        {
            var list = new List<Emote>();
            Action<string, string, string, Func<float, float, Pose>> Add = (id, name, cat, fn) =>
            {
                list.Add(new Emote { Id = id, Name = name, Category = cat, Evaluate = fn });
            };

            // ============================================================
            // === POPULAR DANCES (14) — Keyframed, snappy, recognizable ==
            // ============================================================

            Add("the-griddy", "The Griddy", "Popular", (p, e) =>
            {
                // 4-beat Griddy:
                // Beats 0-1: Forward-leaning heel-tap stride + crisp front/back arm swing
                // Beats 2-3: Iconic "B-ok goggles" hands raised right by the eyes while hopping side-to-side!
                int beat = BeatStep(p, 4, 1f);
                float f = StepFrac(p, 1f);
                float hop = Sin(f * PI);
                float snap = BeatSnap(p);
                bool leftLead = (beat % 2 == 0);
                bool goggles = (beat >= 2);

                var pose = Pose.Default();
                pose.Facing = goggles ? (leftLead ? -0.35f : 0.35f) : 0.55f;
                pose.X = Sin(p * 0.25f) * 52f;
                pose.Y = -hop * 22f;
                pose.Airborne = hop > 0.35f;
                pose.TorsoTilt = goggles ? 0.14f : 0.28f;
                pose.HipShift = (leftLead ? -6f : 6f);
                pose.HeadBob = snap * 10f;
                pose.HeadTilt = goggles ? (leftLead ? -0.14f : 0.14f) : -0.1f;

                if (goggles)
                {
                    // Both elbows flared out, hands forming B-ok goggles right in front of eyes!
                    pose.LArm = -1.78f;
                    pose.LForearm = -1.42f;
                    pose.RArm = 1.78f;
                    pose.RForearm = 1.42f;
                    pose.LArmInFront = true;
                    pose.RArmInFront = true;
                    pose.LShoulderY = -4f * hop;
                    pose.RShoulderY = -4f * hop;
                    pose.LHand = HandGesture.Goggles;
                    pose.RHand = HandGesture.Goggles;
                    pose.Face = FaceStyle.Cool;
                }
                else
                {
                    // Crisp Griddy arm pump: one arm swung back, one forward with 90-deg bent elbow + shoulder pop
                    float sw = SnapWave(p * 0.5f, 2.5f);
                    pose.LArm = -0.35f + sw * 1.05f;
                    pose.LForearm = -0.82f;
                    pose.RArm = 0.35f + sw * 1.05f;
                    pose.RForearm = -0.82f;
                    pose.LShoulderY = sw * 5f;
                    pose.RShoulderY = -sw * 5f;
                    pose.LArmInFront = sw > 0;
                    pose.RArmInFront = sw <= 0;
                    pose.LHand = HandGesture.Fist;
                    pose.RHand = HandGesture.Fist;
                    pose.Face = FaceStyle.Hype;
                }

                // Heel-tap alternating stride
                if (leftLead)
                {
                    pose.LLeg = -0.58f; pose.LKnee = 0.25f;
                    pose.RLeg = 0.42f; pose.RKnee = 0.65f;
                }
                else
                {
                    pose.LLeg = 0.42f; pose.LKnee = 0.65f;
                    pose.RLeg = -0.58f; pose.RKnee = 0.25f;
                }

                pose.SquashX = 1f + snap * 0.12f;
                pose.SquashY = 1f - snap * 0.10f;
                pose.Burst = goggles && f < 0.14f;
                return pose;
            });

            Add("basic-headbop", "Basic Headbop", "Popular", (p, e) =>
            {
                // Clean, grounded, ultra-smooth rhythmic headbop + subtle knee dip + shoulder groove
                float snap = BeatSnap(p);
                float groove = Sin(p * 0.5f);
                var pose = Pose.Default();
                pose.Airborne = false;
                pose.Facing = groove * 0.18f;
                pose.HipShift = groove * 5f;
                pose.TorsoTilt = groove * 0.06f;
                pose.HeadBob = snap * 20f;
                pose.HeadTilt = groove * 0.14f;
                pose.LShoulderY = -snap * 5f + groove * 3f;
                pose.RShoulderY = -snap * 5f - groove * 3f;
                pose.LArm = -0.28f - snap * 0.14f;
                pose.LForearm = 0.38f + snap * 0.22f;
                pose.RArm = 0.28f + snap * 0.14f;
                pose.RForearm = -0.38f - snap * 0.22f;
                pose.LLeg = -0.22f; pose.LKnee = snap * 0.26f;
                pose.RLeg = 0.22f; pose.RKnee = -snap * 0.26f;
                pose.SquashX = 1f + snap * 0.08f;
                pose.SquashY = 1f - snap * 0.07f;
                pose.Face = FaceStyle.Chill;
                return pose;
            });

            Add("the-floss", "The Floss", "Popular", (p, e) =>
            {
                // Real Floss: Hips pop sharply opposite to BOTH straight arms swinging together,
                // alternating front/back of torso every half-beat!
                int step = BeatStep(p, 4, 0.5f);
                float sw = SnapWave(p, 2.8f); // -1..+1 crisp swing
                bool backPass = (step == 1 || step == 3);

                var pose = Pose.Default();
                pose.Airborne = false;
                pose.HipShift = -sw * 18f;
                pose.TorsoTilt = -sw * 0.16f;
                pose.HeadTilt = sw * 0.08f;
                pose.LArm = sw * 1.15f - 0.12f;
                pose.RArm = sw * 1.15f + 0.12f;
                pose.LForearm = 0.05f;
                pose.RForearm = -0.05f;
                // One pass goes behind the body, next in front!
                pose.LArmInFront = !backPass;
                pose.RArmInFront = !backPass;
                pose.LLeg = -0.28f - sw * 0.14f; pose.LKnee = 0.12f;
                pose.RLeg = 0.28f - sw * 0.14f; pose.RKnee = -0.12f;
                pose.Face = FaceStyle.Happy;
                return pose;
            });

            Add("default-dance", "Default Dance", "Popular", (p, e) =>
            {
                // Iconic 4-beat cadence: Clap -> Strut Right -> Strut Left -> Wide Victory Hit!
                int step = BeatStep(p, 4, 1f);
                float f = StepFrac(p, 1f);
                float hit = Pow(1f - f, 2.5f);
                var pose = Pose.Default();
                pose.Face = FaceStyle.Hype;

                if (step == 0)
                {
                    // Big crisp CLAP in front of chest + knee bend
                    pose.LArm = 0.45f; pose.LForearm = 1.25f;
                    pose.RArm = -0.45f; pose.RForearm = -1.25f;
                    pose.LLeg = -0.34f; pose.LKnee = 0.35f;
                    pose.RLeg = 0.20f; pose.RKnee = -0.25f;
                    pose.SquashX = 1f + hit * 0.14f; pose.SquashY = 1f - hit * 0.12f;
                    pose.Burst = f < 0.12f;
                }
                else if (step == 1)
                {
                    // Strut right + shoulder pop
                    pose.X = 26f * Smooth(f);
                    pose.Facing = 0.35f;
                    pose.TorsoTilt = 0.18f;
                    pose.LArm = -1.9f; pose.LForearm = 0.6f;
                    pose.RArm = 0.9f; pose.RForearm = -0.9f;
                    pose.LLeg = -0.2f; pose.RLeg = 0.62f; pose.RKnee = -0.45f;
                }
                else if (step == 2)
                {
                    // Strut left + mirror pop
                    pose.X = -26f * Smooth(f);
                    pose.Facing = -0.35f;
                    pose.TorsoTilt = -0.18f;
                    pose.LArm = -0.9f; pose.LForearm = 0.9f;
                    pose.RArm = 1.9f; pose.RForearm = -0.6f;
                    pose.LLeg = -0.62f; pose.LKnee = 0.45f; pose.RLeg = 0.2f;
                }
                else
                {
                    // Finale double-arm spread + jump
                    float j = Sin(f * PI);
                    pose.Y = -j * 36f;
                    pose.Airborne = j > 0.25f;
                    pose.LArm = -2.25f; pose.LForearm = -0.25f;
                    pose.RArm = 2.25f; pose.RForearm = 0.25f;
                    pose.LLeg = -0.42f; pose.RLeg = 0.42f;
                    pose.Face = FaceStyle.Wink;
                    pose.Burst = f < 0.15f;
                }
                return pose;
            });

            Add("orange-justice", "Orange Justice", "Popular", (p, e) =>
            {
                // Wide bouncy alternating arm-pumps + deep knee bounce + hip sway
                float sw = SnapWave(p * 0.5f, 2.2f);
                float snap = BeatSnap(p);
                var pose = Pose.Default();
                pose.X = sw * 28f;
                pose.HipShift = sw * 14f;
                pose.TorsoTilt = -sw * 0.22f;
                pose.HeadBob = snap * 12f;
                pose.LArm = -1.45f + sw * 0.85f;
                pose.LForearm = -0.95f * sw;
                pose.RArm = 1.45f + sw * 0.85f;
                pose.RForearm = -0.95f * sw;
                pose.LLeg = -0.48f; pose.LKnee = 0.45f * snap + 0.15f;
                pose.RLeg = 0.48f; pose.RKnee = -0.45f * snap - 0.15f;
                pose.SquashX = 1f + snap * 0.16f;
                pose.SquashY = 1f - snap * 0.14f;
                pose.Face = FaceStyle.Hype;
                return pose;
            });

            Add("take-the-l", "Take The L", "Popular", (p, e) =>
            {
                // High-knee alternating kick hop + right hand held up at forehead + left hand on hip
                int beat = BeatStep(p, 2, 0.5f);
                float f = StepFrac(p, 0.5f);
                float hop = Sin(f * PI);
                var pose = Pose.Default();
                pose.Y = -hop * 28f;
                pose.Airborne = hop > 0.3f;
                pose.TorsoTilt = (beat == 0 ? 0.14f : -0.14f);
                pose.Facing = (beat == 0 ? 0.2f : -0.2f);
                // Left hand on hip, right hand raised to forehead making the L!
                pose.LArm = -0.85f; pose.LForearm = 1.25f;
                pose.RArm = 2.35f; pose.RForearm = 1.15f;
                pose.RHand = HandGesture.LHand;
                if (beat == 0)
                {
                    pose.LLeg = -0.95f; pose.LKnee = 1.1f;
                    pose.RLeg = 0.18f; pose.RKnee = -0.12f;
                }
                else
                {
                    pose.LLeg = -0.18f; pose.LKnee = 0.12f;
                    pose.RLeg = 0.95f; pose.RKnee = -1.1f;
                }
                pose.Face = FaceStyle.Wink;
                return pose;
            });

            Add("slickback", "Slickback Glide", "Popular", (p, e) =>
            {
                // Smooth floating sideways foot-cross glide!
                float dir = Cos(p * 0.25f) >= 0 ? 1f : -1f;
                float stride = Sin(p);
                var pose = Pose.Default();
                pose.X = Sin(p * 0.25f) * 95f;
                pose.Y = -20f - Abs(Sin(p)) * 10f;
                pose.Airborne = true;
                pose.Facing = dir * 0.65f;
                pose.TorsoTilt = -dir * 0.18f;
                pose.LArm = -0.95f + stride * 0.55f; pose.LForearm = -0.45f;
                pose.RArm = 0.95f - stride * 0.55f; pose.RForearm = 0.45f;
                pose.LLeg = stride * 0.85f; pose.LKnee = Abs(Cos(p)) * 0.65f;
                pose.RLeg = -stride * 0.85f; pose.RKnee = -Abs(Sin(p)) * 0.65f;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("get-sturdy", "Get Sturdy", "Popular", (p, e) =>
            {
                // Low athletic squat-bounce + alternating heel kick + crisp arm cross
                int step = BeatStep(p, 4, 0.5f);
                float f = StepFrac(p, 0.5f);
                float hop = Sin(f * PI);
                bool leftKick = (step % 2 == 0);
                var pose = Pose.Default();
                pose.X = (step < 2 ? -22f : 22f);
                pose.Y = -hop * 18f;
                pose.TorsoTilt = 0.30f;
                pose.Facing = leftKick ? -0.35f : 0.35f;
                pose.HeadBob = (1f - hop) * 10f;
                pose.LArm = leftKick ? -1.45f : 0.55f; pose.LForearm = -0.85f;
                pose.RArm = leftKick ? -0.55f : 1.45f; pose.RForearm = 0.85f;
                pose.LLeg = leftKick ? -0.92f : -0.45f; pose.LKnee = leftKick ? 0.25f : 0.85f;
                pose.RLeg = leftKick ? 0.45f : 0.92f; pose.RKnee = leftKick ? -0.85f : -0.25f;
                pose.SquashX = 1.15f; pose.SquashY = 0.88f;
                pose.Face = FaceStyle.Hype;
                pose.Burst = f < 0.12f;
                return pose;
            });

            Add("renegade", "Renegade", "Popular", (p, e) =>
            {
                // Crisp 4-hit upper-body combo: Woah -> Wave -> Clap -> Double Flex!
                int step = BeatStep(p, 4, 0.5f);
                float snap = BeatSnap(p * 2f);
                var pose = Pose.Default();
                pose.HeadBob = snap * 10f;
                pose.Face = FaceStyle.Wink;
                if (step == 0)
                {
                    pose.TorsoTilt = -0.18f; pose.Facing = -0.25f;
                    pose.LArm = -1.6f; pose.LForearm = -1.2f;
                    pose.RArm = 0.6f; pose.RForearm = 1.1f;
                }
                else if (step == 1)
                {
                    pose.TorsoTilt = 0.18f; pose.Facing = 0.25f;
                    pose.LArm = -0.6f; pose.LForearm = -1.1f;
                    pose.RArm = 1.6f; pose.RForearm = 1.2f;
                }
                else if (step == 2)
                {
                    pose.LArm = 0.35f; pose.LForearm = 1.2f;
                    pose.RArm = -0.35f; pose.RForearm = -1.2f;
                }
                else
                {
                    pose.LArm = -2.1f; pose.LForearm = -0.9f;
                    pose.RArm = 2.1f; pose.RForearm = 0.9f;
                    pose.Burst = snap > 0.8f;
                }
                pose.LLeg = -0.32f; pose.RLeg = 0.32f;
                return pose;
            });

            Add("gangnam-ride", "Gangnam Ride", "Popular", (p, e) =>
            {
                // Iconic horse-riding wide stance bounce + right lasso spin every 2 beats
                int bar = BeatStep(p, 4, 1f);
                float snap = BeatSnap(p);
                bool lasso = bar >= 2;
                var pose = Pose.Default();
                pose.Y = -Abs(Sin(p)) * 22f;
                pose.Airborne = Abs(Sin(p)) > 0.5f;
                pose.HipShift = Sin(p) * 8f;
                pose.LArm = -0.45f; pose.LForearm = 1.25f; // holding reins
                if (lasso)
                {
                    pose.RArm = 2.55f + Sin(p * 2f) * 0.25f;
                    pose.RForearm = Cos(p * 2f) * 0.7f;
                }
                else
                {
                    pose.RArm = 0.45f; pose.RForearm = -1.25f;
                }
                pose.LLeg = -0.58f; pose.LKnee = 0.55f;
                pose.RLeg = 0.58f; pose.RKnee = -0.55f;
                pose.SquashX = 1f + snap * 0.12f;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("dab-flash", "Dab Flash", "Popular", (p, e) =>
            {
                // Razor-sharp alternating left/right Dab with head tucked into elbow!
                int sideIdx = BeatStep(p, 2, 1f);
                float snap = BeatSnap(p);
                float s = sideIdx == 0 ? 1f : -1f;
                var pose = Pose.Default();
                pose.Facing = s * 0.45f;
                pose.TorsoTilt = s * 0.24f;
                pose.HeadTilt = s * 0.46f;
                pose.HeadBob = 8f + snap * 6f;
                pose.LArm = s > 0 ? -2.35f : -0.55f;
                pose.LForearm = s > 0 ? 0.05f : 1.55f;
                pose.RArm = s > 0 ? 0.55f : 2.35f;
                pose.RForearm = s > 0 ? -1.55f : -0.05f;
                pose.LLeg = -0.42f; pose.LKnee = 0.22f;
                pose.RLeg = 0.42f; pose.RKnee = -0.22f;
                pose.SquashX = 1f + snap * 0.14f;
                pose.Face = FaceStyle.Cool;
                pose.Burst = snap > 0.85f;
                return pose;
            });

            Add("moonwalk-slide", "Moonwalk", "Popular", (p, e) =>
            {
                // Side-profile smooth backward glide with alternating heel pop
                float dir = Cos(p * 0.25f) >= 0 ? 1f : -1f;
                float stride = Sin(p);
                var pose = Pose.Default();
                pose.Airborne = false;
                pose.X = Sin(p * 0.25f) * 90f;
                pose.Facing = -dir * 0.75f; // looks opposite to travel direction!
                pose.TorsoTilt = -dir * 0.16f;
                pose.LArm = -0.55f + stride * 0.45f; pose.LForearm = -0.6f;
                pose.RArm = 0.55f - stride * 0.45f; pose.RForearm = 0.6f;
                pose.LArmInFront = stride > 0;
                pose.RArmInFront = stride <= 0;
                pose.LLeg = stride * 0.62f; pose.LKnee = stride > 0 ? 0.55f : 0.08f;
                pose.RLeg = -stride * 0.62f; pose.RKnee = stride < 0 ? -0.55f : -0.08f;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("crab-rave", "Crab Rave", "Popular", (p, e) =>
            {
                // Wide low crab stance + snappy claw pinches + side scuttle!
                float scuttle = Sin(p * 0.5f);
                float pinch = SnapWave(p * 2f, 2.5f);
                var pose = Pose.Default();
                pose.X = scuttle * 68f;
                pose.Y = -Abs(Sin(p * 2f)) * 16f;
                pose.LArm = -2.0f + pinch * 0.28f; pose.LForearm = -1.1f;
                pose.RArm = 2.0f - pinch * 0.28f; pose.RForearm = 1.1f;
                pose.LLeg = -0.78f + pinch * 0.15f; pose.LKnee = 0.68f;
                pose.RLeg = 0.78f - pinch * 0.15f; pose.RKnee = -0.68f;
                pose.SquashX = 1.18f; pose.SquashY = 0.86f;
                pose.Face = FaceStyle.Hype;
                return pose;
            });

            Add("electro-shuffle", "Electro Shuffle", "Popular", (p, e) =>
            {
                // Crisp Running-Man / Shuffle footwork + pumping arms
                int step = BeatStep(p, 2, 0.5f);
                float f = StepFrac(p, 0.5f);
                float hop = Sin(f * PI);
                float s = step == 0 ? 1f : -1f;
                var pose = Pose.Default();
                pose.X = Sin(p * 0.25f) * 48f;
                pose.Y = -hop * 20f;
                pose.Facing = s * 0.3f;
                pose.TorsoTilt = s * 0.14f;
                pose.LArm = -0.8f + s * 0.8f; pose.LForearm = -0.75f;
                pose.RArm = 0.8f + s * 0.8f; pose.RForearm = 0.75f;
                pose.LLeg = s * 0.75f; pose.LKnee = s > 0 ? 0.65f : 0.15f;
                pose.RLeg = -s * 0.75f; pose.RKnee = s < 0 ? -0.65f : -0.15f;
                pose.Face = FaceStyle.Hype;
                return pose;
            });

            // === DANCE (10) ===
            Add("beat-bounce", "Beat Bounce", "Dance", (p, e) =>
            {
                float snap = BeatSnap(p);
                float sw = Sin(p * 0.5f);
                var pose = Pose.Default();
                pose.HipShift = sw * 10f;
                pose.TorsoTilt = sw * 0.12f;
                pose.HeadBob = snap * 14f;
                pose.LArm = -0.95f - snap * 0.45f; pose.LForearm = -0.65f;
                pose.RArm = 0.95f + snap * 0.45f; pose.RForearm = 0.65f;
                pose.LLeg = -0.32f; pose.LKnee = snap * 0.42f;
                pose.RLeg = 0.32f; pose.RKnee = -snap * 0.42f;
                pose.SquashX = 1f + snap * 0.15f;
                pose.SquashY = 1f - snap * 0.13f;
                return pose;
            });

            Add("groove-sway", "Groove Sway", "Dance", (p, e) =>
            {
                float sw = SnapWave(p * 0.5f, 1.8f);
                var pose = Pose.Default();
                pose.X = sw * 34f;
                pose.HipShift = sw * 14f;
                pose.Facing = sw * 0.32f;
                pose.TorsoTilt = sw * 0.22f;
                pose.HeadTilt = -sw * 0.18f;
                pose.LArm = -1.2f + sw * 0.75f; pose.LForearm = -0.65f;
                pose.RArm = 1.2f + sw * 0.75f; pose.RForearm = 0.65f;
                pose.LLeg = -0.30f; pose.RLeg = 0.30f;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("disco-point", "Disco Point", "Dance", (p, e) =>
            {
                // Classic Saturday Night Fever diagonal up-right / down-left point!
                int step = BeatStep(p, 2, 1f);
                float snap = BeatSnap(p);
                bool up = step == 0;
                var pose = Pose.Default();
                pose.Facing = up ? 0.35f : -0.25f;
                pose.HipShift = up ? -12f : 12f;
                pose.TorsoTilt = up ? -0.18f : 0.18f;
                pose.LArm = -0.85f; pose.LForearm = 1.2f; // hand on hip
                pose.RArm = up ? 2.55f : 0.55f;
                pose.RForearm = 0.05f;
                pose.RHand = HandGesture.Point;
                pose.LLeg = -0.38f; pose.RLeg = 0.38f;
                pose.SquashX = 1f + snap * 0.1f;
                pose.Face = FaceStyle.Wink;
                pose.Burst = up && snap > 0.85f;
                return pose;
            });

            Add("wave-arms", "Wave Arms", "Dance", (p, e) =>
            {
                var pose = Pose.Default();
                pose.HipShift = Sin(p * 0.5f) * 10f;
                pose.LArm = -1.55f + Sin(p) * 0.55f;
                pose.LForearm = Sin(p - 0.9f) * 0.95f;
                pose.RArm = 1.55f + Sin(p - 1.4f) * 0.55f;
                pose.RForearm = Sin(p - 2.3f) * 0.95f;
                pose.LLeg = -0.28f; pose.RLeg = 0.28f;
                pose.Face = FaceStyle.Chill;
                return pose;
            });

            Add("robot-lock", "Robot Lock", "Dance", (p, e) =>
            {
                int step = BeatStep(p, 4, 0.5f);
                var pose = Pose.Default();
                pose.Face = FaceStyle.Cool;
                if (step == 0) { pose.LArm = -1.57f; pose.LForearm = -1.4f; pose.RArm = 0.4f; pose.RForearm = 1.2f; pose.HeadTilt = -0.22f; }
                else if (step == 1) { pose.LArm = -0.4f; pose.LForearm = -1.2f; pose.RArm = 1.57f; pose.RForearm = 1.4f; pose.HeadTilt = 0.22f; }
                else if (step == 2) { pose.LArm = -1.57f; pose.LForearm = 0f; pose.RArm = 1.57f; pose.RForearm = 0f; pose.TorsoTilt = 0.16f; }
                else { pose.LArm = -2.2f; pose.LForearm = -1.2f; pose.RArm = 2.2f; pose.RForearm = 1.2f; pose.TorsoTilt = -0.16f; }
                return pose;
            });

            Add("salsa-spin", "Salsa Spin", "Dance", (p, e) =>
            {
                float sw = Sin(p * 0.5f);
                var pose = Pose.Default();
                pose.X = sw * 32f;
                pose.Facing = sw * 0.55f;
                pose.HipShift = sw * 14f;
                pose.TorsoTilt = sw * 0.18f;
                pose.LArm = -2.0f; pose.LForearm = -0.6f;
                pose.RArm = 1.2f + Cos(p) * 0.4f; pose.RForearm = 0.7f;
                pose.LLeg = -0.35f + Sin(p) * 0.3f;
                pose.RLeg = 0.35f - Sin(p) * 0.3f;
                return pose;
            });

            Add("hiphop-nod", "Hip-Hop Nod", "Dance", (p, e) =>
            {
                float snap = BeatSnap(p);
                var pose = Pose.Default();
                pose.Facing = 0.28f;
                pose.HeadBob = snap * 20f;
                pose.HeadTilt = 0.12f;
                pose.LArm = -0.65f; pose.LForearm = 1.05f;
                pose.RArm = 1.15f + snap * 0.35f; pose.RForearm = -0.85f;
                pose.LLeg = -0.34f; pose.LKnee = snap * 0.35f;
                pose.RLeg = 0.34f; pose.RKnee = -snap * 0.35f;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("hype-pump", "Hype Pump", "Dance", (p, e) =>
            {
                float b = Abs(Sin(p));
                var pose = Pose.Default();
                pose.Y = -b * 34f;
                pose.Airborne = b > 0.35f;
                pose.LArm = -2.35f + b * 0.55f; pose.LForearm = -0.45f;
                pose.RArm = 2.35f - b * 0.55f; pose.RForearm = 0.45f;
                pose.LLeg = -0.32f - b * 0.18f; pose.RLeg = 0.32f + b * 0.18f;
                pose.Face = FaceStyle.Hype;
                pose.Burst = b > 0.94f;
                return pose;
            });

            Add("vogue-pose", "Vogue Pose", "Dance", (p, e) =>
            {
                int step = BeatStep(p, 4, 1f);
                var pose = Pose.Default();
                pose.Face = FaceStyle.Wink;
                if (step == 0) { pose.LArm = -2.4f; pose.LForearm = 1.3f; pose.RArm = 0.6f; pose.RForearm = -1.2f; pose.TorsoTilt = -0.22f; pose.Facing = -0.35f; }
                else if (step == 1) { pose.LArm = -0.6f; pose.LForearm = 1.2f; pose.RArm = 2.4f; pose.RForearm = -1.3f; pose.TorsoTilt = 0.22f; pose.Facing = 0.35f; }
                else if (step == 2) { pose.LArm = -1.8f; pose.LForearm = 1.35f; pose.RArm = 1.8f; pose.RForearm = -1.35f; pose.HipShift = 10f; }
                else { pose.LArm = -2.6f; pose.RArm = 2.6f; pose.TorsoTilt = 0.12f; }
                return pose;
            });

            Add("macarena", "Macarena", "Dance", (p, e) =>
            {
                int step = BeatStep(p, 4, 0.5f);
                var pose = Pose.Default();
                pose.HipShift = Sin(p) * 12f;
                if (step == 0) { pose.LArm = -1.25f; pose.RArm = 1.25f; }
                else if (step == 1) { pose.LArm = -1.35f; pose.LForearm = 1.3f; pose.RArm = 1.35f; pose.RForearm = -1.3f; }
                else if (step == 2) { pose.LArm = -2.1f; pose.LForearm = 1.4f; pose.RArm = 2.1f; pose.RForearm = -1.4f; }
                else { pose.LArm = -0.8f; pose.LForearm = 1.15f; pose.RArm = 0.8f; pose.RForearm = -1.15f; }
                pose.Face = FaceStyle.Happy;
                return pose;
            });

            // === CHAOS (10) ===
            Add("ragdoll-flail", "Ragdoll Flail", "Chaos", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Airborne = true;
                pose.X = Sin(p * 1.7f) * 58f;
                pose.Y = -Abs(Sin(p * 1.3f)) * 56f;
                pose.Rot = Sin(p * 0.9f) * 0.65f;
                pose.TorsoTilt = Sin(p * 2.1f) * 0.45f;
                pose.HeadTilt = Cos(p * 2.7f) * 0.55f;
                pose.LArm = Sin(p * 3.1f) * 2.5f;
                pose.RArm = Cos(p * 2.9f) * 2.5f;
                pose.LLeg = Sin(p * 2.5f) * 1.0f;
                pose.RLeg = Cos(p * 2.3f) * 1.0f;
                pose.Face = FaceStyle.Chaotic;
                pose.Burst = true;
                return pose;
            });

            Add("tornado-spin", "Tornado Spin", "Chaos", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Airborne = true;
                pose.X = Sin(p * 0.5f) * 70f;
                pose.Y = -36f - Sin(p * 2f) * 20f;
                pose.Facing = Sin(p * 3f);
                pose.LArm = -1.65f; pose.RArm = 1.65f;
                pose.SquashX = 0.72f + Abs(Cos(p * 3f)) * 0.42f;
                pose.Face = FaceStyle.Dizzy;
                pose.Burst = true;
                return pose;
            });

            Add("gravity-glitch", "Gravity Glitch", "Chaos", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Airborne = true;
                pose.X = Sin(p * 5f) * 14f;
                pose.Y = -45f + Cos(p * 0.5f) * 32f;
                pose.Rot = (Sin(p * 0.5f) > 0 ? 0f : PI) + Sin(p * 4f) * 0.14f;
                pose.LArm = -2.2f + Sin(p * 4f) * 0.5f;
                pose.RArm = 2.2f - Cos(p * 4f) * 0.5f;
                pose.Face = FaceStyle.Shock;
                return pose;
            });

            Add("hyper-vibrate", "Hyper Vibrate", "Chaos", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 12f) * 14f;
                pose.Y = -14f + Cos(p * 11f) * 10f;
                pose.LArm = -1.9f + Sin(p * 9f) * 0.6f;
                pose.RArm = 1.9f + Cos(p * 9f) * 0.6f;
                pose.SquashX = 1f + Sin(p * 12f) * 0.16f;
                pose.SquashY = 1f - Sin(p * 12f) * 0.16f;
                pose.Face = FaceStyle.Chaotic;
                return pose;
            });

            Add("noodle-arms", "Noodle Arms", "Chaos", (p, e) =>
            {
                var pose = Pose.Default();
                pose.HipShift = Sin(p * 0.5f) * 14f;
                pose.TorsoTilt = Sin(p * 0.5f) * 0.28f;
                pose.LArm = -1.6f + Sin(p * 2f) * 1.2f; pose.LForearm = Sin(p * 3.5f) * 1.5f;
                pose.RArm = 1.6f + Cos(p * 2f) * 1.2f; pose.RForearm = Cos(p * 3.5f) * 1.5f;
                pose.Face = FaceStyle.Dizzy;
                return pose;
            });

            Add("boing-frenzy", "Boing Frenzy", "Chaos", (p, e) =>
            {
                float b = Abs(Sin(p));
                var pose = Pose.Default();
                pose.Airborne = b > 0.25f;
                pose.X = Sin(p * 0.5f) * 58f;
                pose.Y = -b * 88f;
                pose.LArm = -2.4f * b - 0.3f; pose.RArm = 2.4f * b + 0.3f;
                pose.SquashX = 1.34f - b * 0.55f; pose.SquashY = 0.72f + b * 0.55f;
                pose.Face = FaceStyle.Hype;
                pose.Burst = b < 0.12f;
                return pose;
            });

            Add("headbang-turbo", "Headbang Turbo", "Chaos", (p, e) =>
            {
                float h = Sin(p * 2f);
                var pose = Pose.Default();
                pose.TorsoTilt = h * 0.34f;
                pose.HeadTilt = h * 0.6f;
                pose.HeadBob = h * 18f;
                pose.LArm = -2.2f; pose.LForearm = -0.6f;
                pose.RArm = 2.2f; pose.RForearm = 0.6f;
                pose.LLeg = -0.45f; pose.RLeg = 0.45f;
                pose.Face = FaceStyle.Chaotic;
                return pose;
            });

            Add("jelly-melt", "Jelly Melt", "Chaos", (p, e) =>
            {
                float m = (Sin(p * 0.5f) + 1f) * 0.5f;
                var pose = Pose.Default();
                pose.LArm = -0.4f - m * 1.1f; pose.RArm = 0.4f + m * 1.1f;
                pose.SquashX = 1f + m * 0.55f; pose.SquashY = 1f - m * 0.42f;
                pose.Face = FaceStyle.Dizzy;
                return pose;
            });

            Add("rocket-launch", "Rocket Launch", "Chaos", (p, e) =>
            {
                float f = StepFrac(p, 1f);
                bool air = f >= 0.25f;
                float lift = !air ? 0f : -Sin(((f - 0.25f) / 0.75f) * PI) * 115f;
                var pose = Pose.Default();
                pose.Airborne = air;
                pose.X = Sin(p * 6f) * (!air ? 7f : 2f);
                pose.Y = lift;
                pose.LArm = !air ? -0.4f : -2.8f; pose.RArm = !air ? 0.4f : 2.8f;
                pose.SquashX = !air ? 1.28f : 0.84f; pose.SquashY = !air ? 0.76f : 1.22f;
                pose.Face = FaceStyle.Shock;
                pose.Burst = f > 0.24f && f < 0.36f;
                return pose;
            });

            Add("chaos-overload", "Chaos Overload", "Chaos", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Airborne = true;
                pose.X = Sin(p * 2.3f) * 72f;
                pose.Y = -28f - Abs(Cos(p * 1.9f)) * 68f;
                pose.Rot = Sin(p * 1.5f) * 1.3f;
                pose.LArm = Sin(p * 4f) * 2.7f; pose.RArm = Cos(p * 4.3f) * 2.7f;
                pose.LLeg = Cos(p * 3.2f) * 1.2f; pose.RLeg = Sin(p * 3.5f) * 1.2f;
                pose.Face = FaceStyle.Chaotic;
                pose.Burst = true;
                return pose;
            });

            // === ACROBATIC (8) ===
            Add("backflip-loop", "Backflip Loop", "Acrobatic", (p, e) =>
            {
                float f = (p * 0.5f) % TAU;
                var pose = Pose.Default();
                pose.Airborne = true;
                pose.Y = -Abs(Sin(f * 0.5f)) * 100f;
                pose.Rot = -f;
                pose.LArm = -2.2f; pose.RArm = 2.2f;
                pose.LKnee = 0.9f; pose.RKnee = -0.9f;
                pose.Face = FaceStyle.Hype;
                return pose;
            });

            Add("cartwheel", "Cartwheel", "Acrobatic", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Airborne = true;
                pose.X = Sin(p * 0.5f) * 90f;
                pose.Y = -Abs(Cos(p * 0.5f)) * 42f;
                pose.Rot = p * 0.5f;
                pose.LArm = -2.6f; pose.RArm = 2.6f;
                pose.LLeg = -0.8f; pose.RLeg = 0.8f;
                return pose;
            });

            Add("breakdance-spin", "Breakdance Spin", "Acrobatic", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Airborne = true;
                pose.Y = 4f - Abs(Sin(p * 2f)) * 12f;
                pose.Rot = PI + Sin(p) * 0.2f;
                pose.LArm = -2.2f; pose.RArm = 2.2f;
                pose.LLeg = -0.9f + Sin(p * 2f) * 0.55f;
                pose.RLeg = 0.9f + Cos(p * 2f) * 0.55f;
                pose.SquashX = 0.8f + Abs(Cos(p * 2f)) * 0.35f;
                pose.Face = FaceStyle.Cool;
                pose.Burst = Abs(Sin(p * 2f)) > 0.92f;
                return pose;
            });

            Add("star-jump", "Star Jump", "Acrobatic", (p, e) =>
            {
                float j = Abs(Sin(p * 0.5f));
                var pose = Pose.Default();
                pose.Airborne = j > 0.25f;
                pose.Y = -j * 82f;
                pose.LArm = -0.4f - j * 2.1f; pose.RArm = 0.4f + j * 2.1f;
                pose.LLeg = -0.15f - j * 0.82f; pose.RLeg = 0.15f + j * 0.82f;
                pose.Face = FaceStyle.Hype;
                pose.Burst = j > 0.95f;
                return pose;
            });

            Add("floating-levitate", "Floating Levitate", "Acrobatic", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Airborne = true;
                pose.Y = -62f + Sin(p * 0.5f) * 18f;
                pose.LArm = -1.4f + Sin(p * 0.5f) * 0.25f;
                pose.RArm = 1.4f - Sin(p * 0.5f) * 0.25f;
                pose.Face = FaceStyle.Zen;
                return pose;
            });

            Add("ninja-kick", "Ninja Kick", "Acrobatic", (p, e) =>
            {
                float k = Abs(Sin(p * 0.5f));
                float side = Sin(p * 0.5f) >= 0 ? 1f : -1f;
                var pose = Pose.Default();
                pose.Airborne = k > 0.35f;
                pose.Facing = side * 0.5f;
                pose.X = side * k * 28f;
                pose.Y = -k * 52f;
                pose.TorsoTilt = -side * k * 0.42f;
                pose.LArm = -1.8f; pose.RArm = 1.8f;
                pose.LLeg = side < 0 ? -1.45f * k : -0.2f;
                pose.RLeg = side > 0 ? 1.45f * k : 0.2f;
                pose.Face = FaceStyle.Cool;
                pose.Burst = k > 0.94f;
                return pose;
            });

            Add("handstand-balance", "Handstand", "Acrobatic", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Airborne = true;
                pose.X = Sin(p * 0.5f) * 22f;
                pose.Y = 4f;
                pose.Rot = PI + Sin(p * 0.5f) * 0.14f;
                pose.LArm = -2.9f; pose.RArm = 2.9f;
                pose.LLeg = -0.35f + Sin(p) * 0.45f;
                pose.RLeg = 0.35f + Sin(p) * 0.45f;
                pose.Face = FaceStyle.Wink;
                return pose;
            });

            Add("moon-bounce", "Moon Bounce", "Acrobatic", (p, e) =>
            {
                float b = Abs(Sin(p * 0.5f));
                var pose = Pose.Default();
                pose.Airborne = b > 0.2f;
                pose.X = Sin(p * 0.25f) * 48f;
                pose.Y = -b * 100f;
                pose.Rot = Sin(p * 0.5f) * 0.25f;
                pose.LArm = -1.9f + Sin(p * 0.5f) * 0.35f;
                pose.RArm = 1.9f - Sin(p * 0.5f) * 0.35f;
                return pose;
            });

            // === VIBE (8) ===
            Add("chill-sway", "Chill Sway", "Vibe", (p, e) =>
            {
                float sw = Sin(p * 0.25f);
                var pose = Pose.Default();
                pose.HipShift = sw * 10f;
                pose.Facing = sw * 0.22f;
                pose.TorsoTilt = sw * 0.12f;
                pose.HeadTilt = sw * 0.16f;
                pose.Face = FaceStyle.Chill;
                return pose;
            });

            Add("zen-float", "Zen Float", "Vibe", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Airborne = true;
                pose.Y = -42f + Sin(p * 0.5f) * 14f;
                pose.LArm = -1.1f; pose.LForearm = 0.9f;
                pose.RArm = 1.1f; pose.RForearm = -0.9f;
                pose.LLeg = -0.9f; pose.LKnee = 1.3f;
                pose.RLeg = 0.9f; pose.RKnee = -1.3f;
                pose.Face = FaceStyle.Zen;
                return pose;
            });

            Add("heartbeat-pulse", "Heartbeat Pulse", "Vibe", (p, e) =>
            {
                float beat = Pow(Abs(Sin(p)), 4f);
                var pose = Pose.Default();
                pose.SquashX = 1f + beat * 0.24f;
                pose.SquashY = 1f + beat * 0.24f;
                pose.LArm = -0.9f - beat * 0.55f;
                pose.RArm = 0.9f + beat * 0.55f;
                pose.Burst = beat > 0.9f;
                return pose;
            });

            Add("air-guitar", "Air Guitar", "Vibe", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Facing = 0.35f;
                pose.HipShift = Sin(p * 0.5f) * 10f;
                pose.TorsoTilt = -0.18f + Sin(p) * 0.1f;
                pose.LArm = -1.35f; pose.LForearm = 0.55f;
                pose.RArm = 0.55f + Sin(p * 3f) * 0.45f; pose.RForearm = -0.9f + Sin(p * 3f) * 0.45f;
                pose.LLeg = -0.45f; pose.RLeg = 0.45f;
                pose.Face = FaceStyle.Hype;
                return pose;
            });

            Add("dj-scratch", "DJ Scratch", "Vibe", (p, e) =>
            {
                float snap = BeatSnap(p);
                var pose = Pose.Default();
                pose.HeadBob = snap * 14f;
                pose.LArm = -1.8f; pose.LForearm = 1.3f; // hand on headphones
                pose.RArm = 0.9f + Sin(p * 3f) * 0.4f; pose.RForearm = -0.7f + Cos(p * 3f) * 0.4f;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("tpose-ascend", "T-Pose Ascend", "Vibe", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Airborne = true;
                pose.Y = -55f + Sin(p * 0.5f) * 26f;
                pose.LArm = -PI / 2f; pose.LForearm = 0f;
                pose.RArm = PI / 2f; pose.RForearm = 0f;
                pose.LLeg = -0.08f; pose.RLeg = 0.08f;
                pose.Face = FaceStyle.Shock;
                return pose;
            });

            Add("victory-spin", "Victory Spin", "Vibe", (p, e) =>
            {
                float b = Abs(Sin(p));
                var pose = Pose.Default();
                pose.Airborne = b > 0.3f;
                pose.Y = -b * 42f;
                pose.Facing = Sin(p * 2f);
                pose.LArm = -2.45f; pose.RArm = 2.45f;
                pose.SquashX = 0.72f + Abs(Cos(p * 2f)) * 0.42f;
                pose.Face = FaceStyle.Hype;
                pose.Burst = b > 0.94f;
                return pose;
            });

            Add("laser-rave", "Laser Rave", "Vibe", (p, e) =>
            {
                var pose = Pose.Default();
                pose.HipShift = Sin(p) * 12f;
                pose.LArm = -2.45f + Sin(p * 2f) * 1.0f;
                pose.RArm = 2.45f + Cos(p * 2f) * 1.0f;
                pose.LLeg = -0.4f; pose.RLeg = 0.4f;
                pose.Face = FaceStyle.Hype;
                pose.Burst = true;
                return pose;
            });

            return list;
        }
    }
}
