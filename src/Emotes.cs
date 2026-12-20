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

    public struct Pose
    {
        public float X;
        public float Y;
        public float Rot;
        public float TorsoTilt;
        public float HeadTilt;
        public float HeadBob;
        public float LArm;
        public float RArm;
        public float LForearm;
        public float RForearm;
        public float LLeg;
        public float RLeg;
        public float LKnee;
        public float RKnee;
        public float SquashX;
        public float SquashY;
        public FaceStyle Face;
        public bool Burst;

        public static Pose Default()
        {
            return new Pose
            {
                SquashX = 1f,
                SquashY = 1f,
                LArm = -0.5f,
                RArm = 0.5f,
                LForearm = -0.25f,
                RForearm = 0.25f,
                LLeg = -0.22f,
                RLeg = 0.22f,
                LKnee = 0.15f,
                RKnee = -0.15f,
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
                TorsoTilt = LerpVal(a.TorsoTilt, b.TorsoTilt, t),
                HeadTilt = LerpVal(a.HeadTilt, b.HeadTilt, t),
                HeadBob = LerpVal(a.HeadBob, b.HeadBob, t),
                LArm = LerpVal(a.LArm, b.LArm, t),
                RArm = LerpVal(a.RArm, b.RArm, t),
                LForearm = LerpVal(a.LForearm, b.LForearm, t),
                RForearm = LerpVal(a.RForearm, b.RForearm, t),
                LLeg = LerpVal(a.LLeg, b.LLeg, t),
                RLeg = LerpVal(a.RLeg, b.RLeg, t),
                LKnee = LerpVal(a.LKnee, b.LKnee, t),
                RKnee = LerpVal(a.RKnee, b.RKnee, t),
                SquashX = LerpVal(a.SquashX, b.SquashX, t),
                SquashY = LerpVal(a.SquashY, b.SquashY, t),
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

        private static float Sin(float v) { return (float)Math.Sin(v); }
        private static float Cos(float v) { return (float)Math.Cos(v); }
        private static float Abs(float v) { return Math.Abs(v); }
        private static float Pow(float a, float b) { return (float)Math.Pow(a, b); }
        private const float PI = (float)Math.PI;
        private const float TAU = (float)(Math.PI * 2.0);

        public static List<Emote> CreateEmotes()
        {
            var list = new List<Emote>();
            Action<string, string, string, Func<float, float, Pose>> Add = (id, name, cat, fn) =>
            {
                list.Add(new Emote { Id = id, Name = name, Category = cat, Evaluate = fn });
            };

            // === POPULAR DANCES (14) ===
            Add("the-griddy", "The Griddy", "Popular", (p, e) =>
            {
                // Iconic heel-tap stride + arm swing + eye-goggles lift every 2 beats
                float stride = Sin(p);
                float bounce = Abs(Sin(p));
                bool goggles = ((int)(p / TAU) % 4) >= 2;
                var pose = Pose.Default();
                pose.X = Sin(p * 0.5f) * 58f;
                pose.Y = -bounce * 28f - e * 8f;
                pose.TorsoTilt = 0.24f + stride * 0.1f;
                pose.HeadBob = bounce * 10f;
                if (goggles)
                {
                    // Iconic hands up by the eyes ("B-ok goggles")
                    pose.LArm = -2.25f + Sin(p * 2f) * 0.12f;
                    pose.RArm = 2.25f - Sin(p * 2f) * 0.12f;
                    pose.LForearm = 1.45f;
                    pose.RForearm = -1.45f;
                    pose.Face = FaceStyle.Cool;
                }
                else
                {
                    // Wide rhythmic back-and-forth arm swings
                    pose.LArm = -0.9f + stride * 1.15f;
                    pose.RArm = 0.9f + stride * 1.15f;
                    pose.LForearm = -0.35f;
                    pose.RForearm = 0.35f;
                    pose.Face = FaceStyle.Hype;
                }
                pose.LLeg = stride * 0.85f;
                pose.RLeg = -stride * 0.85f;
                pose.LKnee = Abs(Cos(p)) * 0.55f;
                pose.RKnee = -Abs(Sin(p)) * 0.55f;
                pose.SquashX = 1f + (1f - bounce) * 0.14f;
                pose.SquashY = 1f - (1f - bounce) * 0.12f;
                pose.Burst = bounce > 0.94f;
                return pose;
            });

            Add("basic-headbop", "Basic Headbop", "Popular", (p, e) =>
            {
                float b = Pow(Abs(Sin(p * 0.5f)), 2f);
                var pose = Pose.Default();
                pose.Y = b * 10f;
                pose.HeadBob = b * 22f + e * 6f;
                pose.HeadTilt = Sin(p * 0.25f) * 0.14f;
                pose.TorsoTilt = Sin(p * 0.25f) * 0.08f;
                pose.LArm = -0.45f - b * 0.18f;
                pose.RArm = 0.45f + b * 0.18f;
                pose.LForearm = -0.4f;
                pose.RForearm = 0.4f;
                pose.SquashX = 1f + b * 0.08f;
                pose.SquashY = 1f - b * 0.08f;
                pose.Face = FaceStyle.Chill;
                return pose;
            });

            Add("the-floss", "The Floss", "Popular", (p, e) =>
            {
                float s = Sin(p * 2f);
                var pose = Pose.Default();
                pose.X = -s * 24f;
                pose.TorsoTilt = -s * 0.22f;
                pose.LArm = s * 1.55f - 0.35f;
                pose.RArm = s * 1.55f + 0.35f;
                pose.LForearm = 0.1f;
                pose.RForearm = -0.1f;
                pose.LLeg = -0.25f - s * 0.18f;
                pose.RLeg = 0.25f - s * 0.18f;
                pose.Face = FaceStyle.Happy;
                return pose;
            });

            Add("default-dance", "Default Dance", "Popular", (p, e) =>
            {
                int step = ((int)(p / PI)) % 4;
                float b = Abs(Sin(p));
                var pose = Pose.Default();
                pose.Y = -b * 22f;
                if (step == 0)
                {
                    pose.LArm = -1.6f; pose.RArm = 1.6f; pose.LForearm = 1.3f; pose.RForearm = -1.3f; // clap
                    pose.LLeg = -0.45f; pose.RLeg = 0.25f;
                }
                else if (step == 1)
                {
                    pose.X = 24f; pose.TorsoTilt = 0.22f;
                    pose.LArm = -2.2f; pose.RArm = 0.7f; pose.LLeg = -0.2f; pose.RLeg = 0.65f;
                }
                else if (step == 2)
                {
                    pose.X = -24f; pose.TorsoTilt = -0.22f;
                    pose.LArm = -0.7f; pose.RArm = 2.2f; pose.LLeg = -0.65f; pose.RLeg = 0.2f;
                }
                else
                {
                    pose.LArm = -2.4f; pose.RArm = 2.4f; pose.LLeg = -0.4f; pose.RLeg = 0.4f;
                    pose.Burst = true;
                }
                pose.Face = FaceStyle.Hype;
                return pose;
            });

            Add("orange-justice", "Orange Justice", "Popular", (p, e) =>
            {
                float s = Sin(p);
                float b = Abs(Sin(p));
                var pose = Pose.Default();
                pose.X = Sin(p * 0.5f) * 32f;
                pose.Y = -b * 34f;
                pose.TorsoTilt = s * 0.28f;
                pose.LArm = -1.6f + s * 1.1f;
                pose.RArm = 1.6f - s * 1.1f;
                pose.LForearm = -0.8f * s;
                pose.RForearm = 0.8f * s;
                pose.LLeg = -0.45f - b * 0.25f;
                pose.RLeg = 0.45f + b * 0.25f;
                pose.Face = FaceStyle.Hype;
                return pose;
            });

            Add("take-the-l", "Take The L", "Popular", (p, e) =>
            {
                float s = Sin(p);
                var pose = Pose.Default();
                pose.Y = -Abs(s) * 36f;
                pose.TorsoTilt = s * 0.16f;
                pose.LArm = -0.8f;
                pose.RArm = 2.45f; // L hand up on forehead
                pose.RForearm = -1.1f;
                pose.LLeg = s > 0 ? -0.95f : -0.15f;
                pose.RLeg = s < 0 ? 0.95f : 0.15f;
                pose.LKnee = s > 0 ? 1.0f : 0.1f;
                pose.RKnee = s < 0 ? -1.0f : -0.1f;
                pose.Face = FaceStyle.Wink;
                return pose;
            });

            Add("slickback", "Slickback Glide", "Popular", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 0.25f) * 95f;
                pose.Y = -28f - Abs(Sin(p)) * 12f;
                pose.TorsoTilt = -0.22f * Math.Sign(Cos(p * 0.25f) == 0 ? 1 : Cos(p * 0.25f));
                pose.LArm = -1.1f + Sin(p) * 0.65f;
                pose.RArm = 1.1f - Sin(p) * 0.65f;
                pose.LLeg = Sin(p) * 0.95f;
                pose.RLeg = -Sin(p) * 0.95f;
                pose.LKnee = 0.45f;
                pose.RKnee = -0.45f;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("get-sturdy", "Get Sturdy", "Popular", (p, e) =>
            {
                float b = Abs(Sin(p));
                float s = Sin(p * 0.5f);
                var pose = Pose.Default();
                pose.X = s * 36f;
                pose.Y = 18f - b * 36f;
                pose.TorsoTilt = 0.28f;
                pose.LArm = -1.3f + Sin(p) * 0.8f;
                pose.RArm = 1.3f + Cos(p) * 0.8f;
                pose.LLeg = -0.75f + Sin(p) * 0.4f;
                pose.RLeg = 0.75f + Cos(p) * 0.4f;
                pose.SquashX = 1.2f;
                pose.SquashY = 0.85f;
                pose.Face = FaceStyle.Hype;
                pose.Burst = b > 0.94f;
                return pose;
            });

            Add("renegade", "Renegade", "Popular", (p, e) =>
            {
                int step = ((int)(p / (PI * 0.5f))) % 4;
                var pose = Pose.Default();
                pose.Y = -Abs(Sin(p)) * 16f;
                pose.HeadBob = Abs(Sin(p)) * 10f;
                if (step == 0) { pose.LArm = -2.2f; pose.RArm = 0.8f; pose.LForearm = 1.2f; }
                else if (step == 1) { pose.LArm = -0.8f; pose.RArm = 2.2f; pose.RForearm = -1.2f; }
                else if (step == 2) { pose.LArm = -1.8f; pose.RArm = 1.8f; pose.TorsoTilt = 0.2f; }
                else { pose.LArm = -2.5f; pose.RArm = 2.5f; pose.TorsoTilt = -0.2f; }
                pose.Face = FaceStyle.Wink;
                return pose;
            });

            Add("gangnam-ride", "Gangnam Ride", "Popular", (p, e) =>
            {
                float b = Abs(Sin(p));
                var pose = Pose.Default();
                pose.Y = -b * 34f;
                pose.LArm = -1.2f;
                pose.LForearm = 1.1f;
                pose.RArm = 2.55f + Sin(p * 2f) * 0.35f; // lasso spin
                pose.RForearm = Cos(p * 2f) * 0.6f;
                pose.LLeg = -0.65f;
                pose.RLeg = 0.65f;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("dab-flash", "Dab Flash", "Popular", (p, e) =>
            {
                float s = Sin(p * 0.5f) >= 0 ? 1f : -1f;
                var pose = Pose.Default();
                pose.Y = -Abs(Sin(p)) * 16f;
                pose.TorsoTilt = s * 0.28f;
                pose.HeadTilt = s * 0.42f;
                pose.LArm = s > 0 ? -2.35f : -0.7f;
                pose.RArm = s > 0 ? 0.7f : 2.35f;
                pose.LForearm = s > 0 ? 0.1f : 1.35f;
                pose.RForearm = s > 0 ? -1.35f : -0.1f;
                pose.LLeg = -0.4f;
                pose.RLeg = 0.4f;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("moonwalk-slide", "Moonwalk", "Popular", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 0.25f) * 88f;
                pose.Y = -Abs(Sin(p)) * 10f;
                pose.TorsoTilt = -0.25f * Math.Sign(Cos(p * 0.25f) == 0 ? 1 : Cos(p * 0.25f));
                pose.LArm = -0.9f + Sin(p) * 0.5f;
                pose.RArm = 0.9f - Sin(p) * 0.5f;
                pose.LLeg = Sin(p) * 0.65f;
                pose.RLeg = -Sin(p) * 0.65f;
                pose.LKnee = Abs(Cos(p)) * 0.5f;
                pose.RKnee = -Abs(Sin(p)) * 0.5f;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("crab-rave", "Crab Rave", "Popular", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 0.5f) * 68f;
                pose.Y = 16f - Abs(Sin(p * 2f)) * 22f;
                pose.LArm = -2.1f + Sin(p * 2f) * 0.4f;
                pose.RArm = 2.1f - Sin(p * 2f) * 0.4f;
                pose.LForearm = -0.9f;
                pose.RForearm = 0.9f;
                pose.LLeg = -0.85f + Sin(p * 2f) * 0.25f;
                pose.RLeg = 0.85f - Sin(p * 2f) * 0.25f;
                pose.SquashX = 1.22f;
                pose.SquashY = 0.84f;
                pose.Face = FaceStyle.Hype;
                return pose;
            });

            Add("electro-shuffle", "Electro Shuffle", "Popular", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 0.5f) * 44f;
                pose.Y = -Abs(Sin(p)) * 28f;
                pose.TorsoTilt = Sin(p) * 0.16f;
                pose.LArm = -0.85f + Cos(p) * 0.95f;
                pose.RArm = 0.85f + Cos(p) * 0.95f;
                pose.LLeg = Sin(p) * 0.88f;
                pose.RLeg = -Sin(p) * 0.88f;
                pose.LKnee = 0.4f;
                pose.RKnee = -0.4f;
                pose.Face = FaceStyle.Hype;
                return pose;
            });

            // === DANCE (10) ===
            Add("beat-bounce", "Beat Bounce", "Dance", (p, e) =>
            {
                float b = Abs(Sin(p * 0.5f));
                var pose = Pose.Default();
                pose.Y = -b * 36f - e * 10f;
                pose.TorsoTilt = Sin(p * 0.5f) * 0.15f;
                pose.HeadBob = -b * 8f;
                pose.LArm = -1.1f + Sin(p) * 0.65f;
                pose.RArm = 1.1f + Sin(p) * 0.65f;
                pose.LLeg = -0.26f - b * 0.18f;
                pose.RLeg = 0.26f + b * 0.18f;
                pose.SquashX = 1f + (1f - b) * 0.16f;
                pose.SquashY = 1f - (1f - b) * 0.14f;
                return pose;
            });

            Add("groove-sway", "Groove Sway", "Dance", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 0.5f) * 46f;
                pose.Y = -Abs(Cos(p * 0.5f)) * 18f;
                pose.TorsoTilt = Sin(p * 0.5f) * 0.28f;
                pose.HeadTilt = -Sin(p * 0.5f) * 0.2f;
                pose.LArm = -1.4f + Sin(p * 0.5f) * 0.8f;
                pose.RArm = 1.4f + Sin(p * 0.5f) * 0.8f;
                pose.LForearm = Sin(p) * 0.7f;
                pose.RForearm = -Sin(p) * 0.7f;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("disco-point", "Disco Point", "Dance", (p, e) =>
            {
                float s = Sin(p * 0.5f);
                var pose = Pose.Default();
                pose.X = s * 24f;
                pose.Y = -Abs(Sin(p)) * 16f;
                pose.TorsoTilt = s * 0.22f;
                pose.LArm = s > 0 ? -2.45f : -0.4f;
                pose.RArm = s > 0 ? 0.4f : 2.45f;
                pose.LLeg = -0.35f + s * 0.2f;
                pose.RLeg = 0.35f + s * 0.2f;
                pose.Face = FaceStyle.Wink;
                pose.Burst = Abs(Sin(p)) > 0.95f;
                return pose;
            });

            Add("wave-arms", "Wave Arms", "Dance", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Y = -Sin(p) * 14f;
                pose.TorsoTilt = Sin(p * 0.5f) * 0.18f;
                pose.LArm = -1.55f + Sin(p) * 0.7f;
                pose.RArm = 1.55f + Sin(p - 1.2f) * 0.7f;
                pose.LForearm = Sin(p - 0.8f) * 1.1f;
                pose.RForearm = Sin(p - 2.0f) * 1.1f;
                pose.Face = FaceStyle.Chill;
                return pose;
            });

            Add("robot-lock", "Robot Lock", "Dance", (p, e) =>
            {
                float q = (float)Math.Round(Sin(p * 0.5f) * 2f) / 2f;
                float q2 = (float)Math.Round(Cos(p) * 2f) / 2f;
                var pose = Pose.Default();
                pose.X = q * 26f;
                pose.TorsoTilt = q * 0.2f;
                pose.HeadTilt = -q2 * 0.28f;
                pose.LArm = -1.55f + q * 0.9f;
                pose.RArm = 1.55f - q2 * 0.9f;
                pose.LForearm = -1.2f * q2;
                pose.RForearm = 1.2f * q;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("salsa-spin", "Salsa Spin", "Dance", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 0.5f) * 36f;
                pose.Y = -Abs(Sin(p)) * 18f;
                pose.TorsoTilt = Sin(p) * 0.25f;
                pose.LArm = -2.1f + Sin(p) * 0.4f;
                pose.RArm = 1.2f + Cos(p) * 0.6f;
                pose.SquashX = 0.85f + Abs(Cos(p * 0.5f)) * 0.25f;
                return pose;
            });

            Add("hiphop-nod", "Hip-Hop Nod", "Dance", (p, e) =>
            {
                float k = Pow(Abs(Sin(p * 0.5f)), 2f);
                var pose = Pose.Default();
                pose.Y = k * 18f;
                pose.HeadBob = k * 18f;
                pose.LArm = -0.7f - k * 0.5f;
                pose.RArm = 1.3f + k * 0.4f;
                pose.LForearm = -0.9f;
                pose.RForearm = 0.9f;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("hype-pump", "Hype Pump", "Dance", (p, e) =>
            {
                float b = Abs(Sin(p));
                var pose = Pose.Default();
                pose.Y = -b * 38f;
                pose.LArm = -2.4f + b * 0.7f;
                pose.RArm = 2.4f - b * 0.7f;
                pose.LLeg = -0.3f - b * 0.2f;
                pose.RLeg = 0.3f + b * 0.2f;
                pose.Face = FaceStyle.Hype;
                pose.Burst = b > 0.95f;
                return pose;
            });

            Add("vogue-pose", "Vogue Pose", "Dance", (p, e) =>
            {
                int step = ((int)(p / PI)) % 4;
                var pose = Pose.Default();
                pose.Y = -12f;
                pose.Face = FaceStyle.Wink;
                if (step == 0) { pose.LArm = -2.4f; pose.RArm = 0.6f; pose.LForearm = 1.2f; pose.TorsoTilt = -0.25f; }
                else if (step == 1) { pose.LArm = -0.6f; pose.RArm = 2.4f; pose.RForearm = -1.2f; pose.TorsoTilt = 0.25f; }
                else if (step == 2) { pose.LArm = -1.8f; pose.RArm = 1.8f; pose.LForearm = 1.3f; pose.RForearm = -1.3f; }
                else { pose.LArm = -2.6f; pose.RArm = 2.6f; pose.TorsoTilt = 0.15f; }
                return pose;
            });

            Add("macarena", "Macarena", "Dance", (p, e) =>
            {
                int step = ((int)(p / (PI * 0.5f))) % 4;
                var pose = Pose.Default();
                pose.X = Sin(p) * 14f;
                pose.TorsoTilt = Sin(p) * 0.18f;
                if (step == 0) { pose.LArm = -1.4f; pose.RArm = 1.4f; }
                else if (step == 1) { pose.LArm = -1.5f; pose.RArm = 1.5f; pose.LForearm = 1.2f; pose.RForearm = -1.2f; }
                else if (step == 2) { pose.LArm = -2.1f; pose.RArm = 2.1f; pose.LForearm = 1.3f; pose.RForearm = -1.3f; }
                else { pose.LArm = -0.8f; pose.RArm = 0.8f; pose.LForearm = 0.9f; pose.RForearm = -0.9f; }
                pose.Face = FaceStyle.Happy;
                return pose;
            });

            // === CHAOS (10) ===
            Add("ragdoll-flail", "Ragdoll Flail", "Chaos", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 1.7f) * 58f;
                pose.Y = -Abs(Sin(p * 1.3f)) * 56f;
                pose.Rot = Sin(p * 0.9f) * 0.7f;
                pose.TorsoTilt = Sin(p * 2.1f) * 0.5f;
                pose.HeadTilt = Cos(p * 2.7f) * 0.6f;
                pose.LArm = Sin(p * 3.1f) * 2.6f;
                pose.RArm = Cos(p * 2.9f) * 2.6f;
                pose.LLeg = Sin(p * 2.5f) * 1.1f;
                pose.RLeg = Cos(p * 2.3f) * 1.1f;
                pose.Face = FaceStyle.Chaotic;
                pose.Burst = true;
                return pose;
            });

            Add("tornado-spin", "Tornado Spin", "Chaos", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 0.5f) * 72f;
                pose.Y = -36f - Sin(p * 2f) * 22f;
                pose.Rot = p * 1.5f;
                pose.LArm = -1.7f;
                pose.RArm = 1.7f;
                pose.SquashX = 0.78f + Abs(Sin(p * 3f)) * 0.4f;
                pose.Face = FaceStyle.Dizzy;
                pose.Burst = true;
                return pose;
            });

            Add("gravity-glitch", "Gravity Glitch", "Chaos", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 5f) * 14f;
                pose.Y = -45f + Cos(p * 0.5f) * 35f;
                pose.Rot = (Sin(p * 0.5f) > 0 ? 0f : PI) + Sin(p * 4f) * 0.15f;
                pose.LArm = -2.2f + Sin(p * 4f) * 0.6f;
                pose.RArm = 2.2f - Cos(p * 4f) * 0.6f;
                pose.Face = FaceStyle.Shock;
                return pose;
            });

            Add("hyper-vibrate", "Hyper Vibrate", "Chaos", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 12f) * 16f;
                pose.Y = -20f + Cos(p * 11f) * 14f;
                pose.LArm = -1.9f + Sin(p * 9f) * 0.7f;
                pose.RArm = 1.9f + Cos(p * 9f) * 0.7f;
                pose.SquashX = 1f + Sin(p * 12f) * 0.18f;
                pose.SquashY = 1f - Sin(p * 12f) * 0.18f;
                pose.Face = FaceStyle.Chaotic;
                return pose;
            });

            Add("noodle-arms", "Noodle Arms", "Chaos", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 0.5f) * 28f;
                pose.Y = -Abs(Sin(p)) * 18f;
                pose.TorsoTilt = Sin(p * 0.5f) * 0.32f;
                pose.LArm = -1.6f + Sin(p * 2f) * 1.3f;
                pose.RArm = 1.6f + Cos(p * 2f) * 1.3f;
                pose.LForearm = Sin(p * 3.5f) * 1.8f;
                pose.RForearm = Cos(p * 3.5f) * 1.8f;
                pose.Face = FaceStyle.Dizzy;
                return pose;
            });

            Add("boing-frenzy", "Boing Frenzy", "Chaos", (p, e) =>
            {
                float b = Abs(Sin(p));
                var pose = Pose.Default();
                pose.X = Sin(p * 0.5f) * 60f;
                pose.Y = -b * 92f;
                pose.LArm = -2.4f * b - 0.3f;
                pose.RArm = 2.4f * b + 0.3f;
                pose.SquashX = 1.38f - b * 0.6f;
                pose.SquashY = 0.68f + b * 0.62f;
                pose.Face = FaceStyle.Hype;
                pose.Burst = b < 0.12f;
                return pose;
            });

            Add("headbang-turbo", "Headbang Turbo", "Chaos", (p, e) =>
            {
                float h = Sin(p * 2f);
                var pose = Pose.Default();
                pose.Y = h * 14f;
                pose.TorsoTilt = h * 0.38f;
                pose.HeadTilt = h * 0.65f;
                pose.HeadBob = h * 18f;
                pose.LArm = -2.3f;
                pose.RArm = 2.3f;
                pose.LLeg = -0.45f;
                pose.RLeg = 0.45f;
                pose.Face = FaceStyle.Chaotic;
                return pose;
            });

            Add("jelly-melt", "Jelly Melt", "Chaos", (p, e) =>
            {
                float m = (Sin(p * 0.5f) + 1f) * 0.5f;
                var pose = Pose.Default();
                pose.Y = m * 42f;
                pose.LArm = -0.4f - m * 1.2f;
                pose.RArm = 0.4f + m * 1.2f;
                pose.SquashX = 1f + m * 0.65f;
                pose.SquashY = 1f - m * 0.45f;
                pose.Face = FaceStyle.Dizzy;
                return pose;
            });

            Add("rocket-launch", "Rocket Launch", "Chaos", (p, e) =>
            {
                float f = (p % TAU) / TAU;
                float lift = f < 0.25f ? 16f : -Sin(((f - 0.25f) / 0.75f) * PI) * 115f;
                var pose = Pose.Default();
                pose.X = Sin(p * 6f) * (f < 0.25f ? 8f : 3f);
                pose.Y = lift;
                pose.LArm = f < 0.25f ? -0.4f : -2.8f;
                pose.RArm = f < 0.25f ? 0.4f : 2.8f;
                pose.SquashX = f < 0.25f ? 1.3f : 0.82f;
                pose.SquashY = f < 0.25f ? 0.75f : 1.25f;
                pose.Face = FaceStyle.Shock;
                pose.Burst = f > 0.24f && f < 0.35f;
                return pose;
            });

            Add("chaos-overload", "Chaos Overload", "Chaos", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 2.3f) * 75f;
                pose.Y = -30f - Abs(Cos(p * 1.9f)) * 70f;
                pose.Rot = Sin(p * 1.5f) * 1.4f;
                pose.LArm = Sin(p * 4f) * 2.8f;
                pose.RArm = Cos(p * 4.3f) * 2.8f;
                pose.LLeg = Cos(p * 3.2f) * 1.3f;
                pose.RLeg = Sin(p * 3.5f) * 1.3f;
                pose.Face = FaceStyle.Chaotic;
                pose.Burst = true;
                return pose;
            });

            // === ACROBATIC (8) ===
            Add("backflip-loop", "Backflip Loop", "Acrobatic", (p, e) =>
            {
                float f = (p * 0.5f) % TAU;
                var pose = Pose.Default();
                pose.Y = -Abs(Sin(f * 0.5f)) * 100f;
                pose.Rot = -f;
                pose.LArm = -2.2f;
                pose.RArm = 2.2f;
                pose.LKnee = 0.9f;
                pose.RKnee = -0.9f;
                pose.Face = FaceStyle.Hype;
                return pose;
            });

            Add("cartwheel", "Cartwheel", "Acrobatic", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 0.5f) * 90f;
                pose.Y = -Abs(Cos(p * 0.5f)) * 45f;
                pose.Rot = p * 0.5f;
                pose.LArm = -2.6f;
                pose.RArm = 2.6f;
                pose.LLeg = -0.8f;
                pose.RLeg = 0.8f;
                return pose;
            });

            Add("breakdance-spin", "Breakdance Spin", "Acrobatic", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Y = 12f - Abs(Sin(p * 2f)) * 14f;
                pose.Rot = PI + Sin(p) * 0.25f;
                pose.LArm = -2.2f;
                pose.RArm = 2.2f;
                pose.LLeg = -0.9f + Sin(p * 2f) * 0.6f;
                pose.RLeg = 0.9f + Cos(p * 2f) * 0.6f;
                pose.SquashX = 0.8f + Abs(Cos(p * 2f)) * 0.35f;
                pose.Face = FaceStyle.Cool;
                pose.Burst = Abs(Sin(p * 2f)) > 0.92f;
                return pose;
            });

            Add("star-jump", "Star Jump", "Acrobatic", (p, e) =>
            {
                float j = Abs(Sin(p * 0.5f));
                var pose = Pose.Default();
                pose.Y = -j * 85f;
                pose.LArm = -0.4f - j * 2.1f;
                pose.RArm = 0.4f + j * 2.1f;
                pose.LLeg = -0.15f - j * 0.85f;
                pose.RLeg = 0.15f + j * 0.85f;
                pose.Face = FaceStyle.Hype;
                pose.Burst = j > 0.95f;
                return pose;
            });

            Add("floating-levitate", "Floating Levitate", "Acrobatic", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Y = -65f + Sin(p * 0.5f) * 20f;
                pose.LArm = -1.4f + Sin(p * 0.5f) * 0.3f;
                pose.RArm = 1.4f - Sin(p * 0.5f) * 0.3f;
                pose.Face = FaceStyle.Zen;
                return pose;
            });

            Add("ninja-kick", "Ninja Kick", "Acrobatic", (p, e) =>
            {
                float k = Abs(Sin(p * 0.5f));
                float side = Sin(p * 0.5f) >= 0 ? 1f : -1f;
                var pose = Pose.Default();
                pose.X = side * k * 28f;
                pose.Y = -k * 55f;
                pose.TorsoTilt = -side * k * 0.45f;
                pose.LArm = -1.8f;
                pose.RArm = 1.8f;
                pose.LLeg = side < 0 ? -1.45f * k : -0.2f;
                pose.RLeg = side > 0 ? 1.45f * k : 0.2f;
                pose.Face = FaceStyle.Cool;
                pose.Burst = k > 0.94f;
                return pose;
            });

            Add("handstand-balance", "Handstand", "Acrobatic", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 0.5f) * 24f;
                pose.Y = 8f;
                pose.Rot = PI + Sin(p * 0.5f) * 0.16f;
                pose.LArm = -2.9f;
                pose.RArm = 2.9f;
                pose.LLeg = -0.35f + Sin(p) * 0.45f;
                pose.RLeg = 0.35f + Sin(p) * 0.45f;
                pose.Face = FaceStyle.Wink;
                return pose;
            });

            Add("moon-bounce", "Moon Bounce", "Acrobatic", (p, e) =>
            {
                float b = Abs(Sin(p * 0.5f));
                var pose = Pose.Default();
                pose.X = Sin(p * 0.25f) * 50f;
                pose.Y = -b * 105f;
                pose.Rot = Sin(p * 0.5f) * 0.28f;
                pose.LArm = -1.9f + Sin(p * 0.5f) * 0.4f;
                pose.RArm = 1.9f - Sin(p * 0.5f) * 0.4f;
                return pose;
            });

            // === VIBE (8) ===
            Add("chill-sway", "Chill Sway", "Vibe", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 0.25f) * 24f;
                pose.Y = -Abs(Sin(p * 0.5f)) * 10f;
                pose.TorsoTilt = Sin(p * 0.25f) * 0.14f;
                pose.HeadTilt = Sin(p * 0.25f) * 0.18f;
                pose.Face = FaceStyle.Chill;
                return pose;
            });

            Add("zen-float", "Zen Float", "Vibe", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Y = -42f + Sin(p * 0.5f) * 14f;
                pose.LArm = -1.1f;
                pose.RArm = 1.1f;
                pose.LForearm = 0.9f;
                pose.RForearm = -0.9f;
                pose.LLeg = -0.9f;
                pose.RLeg = 0.9f;
                pose.LKnee = 1.3f;
                pose.RKnee = -1.3f;
                pose.Face = FaceStyle.Zen;
                return pose;
            });

            Add("heartbeat-pulse", "Heartbeat Pulse", "Vibe", (p, e) =>
            {
                float beat = Pow(Abs(Sin(p)), 4f);
                var pose = Pose.Default();
                pose.Y = -beat * 18f;
                pose.SquashX = 1f + beat * 0.26f;
                pose.SquashY = 1f + beat * 0.26f;
                pose.LArm = -0.9f - beat * 0.6f;
                pose.RArm = 0.9f + beat * 0.6f;
                pose.Burst = beat > 0.9f;
                return pose;
            });

            Add("air-guitar", "Air Guitar", "Vibe", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p * 0.5f) * 18f;
                pose.Y = -Abs(Sin(p)) * 14f;
                pose.TorsoTilt = -0.2f + Sin(p) * 0.12f;
                pose.LArm = -1.35f;
                pose.LForearm = 0.6f;
                pose.RArm = 0.6f + Sin(p * 3f) * 0.5f;
                pose.RForearm = -0.9f + Sin(p * 3f) * 0.5f;
                pose.Face = FaceStyle.Hype;
                return pose;
            });

            Add("dj-scratch", "DJ Scratch", "Vibe", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Y = -Abs(Sin(p)) * 14f;
                pose.HeadBob = Abs(Sin(p)) * 12f;
                pose.LArm = -1.8f;
                pose.LForearm = 1.3f;
                pose.RArm = 0.9f + Sin(p * 3f) * 0.45f;
                pose.RForearm = -0.7f + Cos(p * 3f) * 0.45f;
                pose.Face = FaceStyle.Cool;
                return pose;
            });

            Add("tpose-ascend", "T-Pose Ascend", "Vibe", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Y = -55f + Sin(p * 0.5f) * 28f;
                pose.LArm = -PI / 2f;
                pose.RArm = PI / 2f;
                pose.LForearm = 0f;
                pose.RForearm = 0f;
                pose.LLeg = -0.08f;
                pose.RLeg = 0.08f;
                pose.Face = FaceStyle.Shock;
                return pose;
            });

            Add("victory-spin", "Victory Spin", "Vibe", (p, e) =>
            {
                var pose = Pose.Default();
                pose.Y = -Abs(Sin(p)) * 45f;
                pose.LArm = -2.5f;
                pose.RArm = 2.5f;
                pose.SquashX = 0.7f + Abs(Cos(p)) * 0.45f;
                pose.Face = FaceStyle.Hype;
                pose.Burst = Abs(Sin(p)) > 0.94f;
                return pose;
            });

            Add("laser-rave", "Laser Rave", "Vibe", (p, e) =>
            {
                var pose = Pose.Default();
                pose.X = Sin(p) * 32f;
                pose.Y = -Abs(Sin(p * 2f)) * 30f;
                pose.LArm = -2.5f + Sin(p * 2f) * 1.1f;
                pose.RArm = 2.5f + Cos(p * 2f) * 1.1f;
                pose.Face = FaceStyle.Hype;
                pose.Burst = true;
                return pose;
            });

            return list;
        }
    }
}
