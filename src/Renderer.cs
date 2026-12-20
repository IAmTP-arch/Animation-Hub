using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace AnimationHub
{
    public class RenderSettings
    {
        public int Bpm = 124;
        public float Speed = 1.0f;
        public int Chaos = 20;
        public int Bounce = 65;
        public int Smooth = 72;
        public float Scale = 1.0f;
        public int Squad = 1;
        public bool FxParticles = true;
        public bool FxBeatRing = true;
        public bool FxTrails = true;
        public bool FxLights = true;
        public bool FxBeatZoom = true;
        public bool FxMirror = false;
    }

    internal struct Particle
    {
        public float X, Y, Vx, Vy, Size, Life, Decay, Rot;
        public Color Color;
    }

    internal struct TrailGhost
    {
        public float X, Y, Radius, Life;
        public Color Color;
    }

    public class StageRenderer
    {
        private readonly List<Particle> particles = new List<Particle>();
        private readonly List<TrailGhost> trails = new List<TrailGhost>();
        private readonly Random rng = new Random();
        private bool hasSmoothed;
        private Pose smoothedPose;

        public void SpawnBurst(float x, float y, Skin skin, int count)
        {
            Color[] palette = { skin.Primary, skin.Secondary, skin.Accent, skin.Glow };
            for (int i = 0; i < count; i++)
            {
                double a = (Math.PI * 2.0 * i) / count + (rng.NextDouble() - 0.5) * 0.5;
                float spd = 2.0f + (float)rng.NextDouble() * 5.0f;
                particles.Add(new Particle
                {
                    X = x,
                    Y = y,
                    Vx = (float)Math.Cos(a) * spd,
                    Vy = (float)Math.Sin(a) * spd - 1.6f,
                    Size = 4f + (float)rng.NextDouble() * 5.5f,
                    Color = palette[rng.Next(palette.Length)],
                    Life = 1.0f,
                    Decay = 0.018f + (float)rng.NextDouble() * 0.02f,
                    Rot = (float)(rng.NextDouble() * 360.0)
                });
            }
            if (particles.Count > 220)
            {
                particles.RemoveRange(0, particles.Count - 220);
            }
        }

        public void Render(Graphics g, int width, int height, Skin skin, Emote emote, StageTheme theme, RenderSettings cfg, float beatPhase, float beatPulse, float dt)
        {
            if (width < 20 || height < 20) return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.CompositingQuality = CompositingQuality.HighSpeed;

            GraphicsState rootState = g.Save();

            float chaosNorm = cfg.Chaos / 100f;
            float zoom = cfg.FxBeatZoom ? 1f + beatPulse * 0.045f : 1f;
            float shake = chaosNorm * beatPulse * 7f;
            float sx = ((float)rng.NextDouble() - 0.5f) * shake;
            float sy = ((float)rng.NextDouble() - 0.5f) * shake;

            g.TranslateTransform(width / 2f + sx, height / 2f + sy);
            g.ScaleTransform(zoom, zoom);
            g.TranslateTransform(-width / 2f, -height / 2f);

            // 1. Background gradient
            using (var bg = new LinearGradientBrush(new Rectangle(-40, -40, width + 80, height + 80), theme.Top, theme.Bottom, 90f))
            {
                var blend = new ColorBlend
                {
                    Colors = new[] { theme.Top, theme.Mid, theme.Bottom },
                    Positions = new[] { 0f, 0.55f, 1f }
                };
                bg.InterpolationColors = blend;
                g.FillRectangle(bg, -40, -40, width + 80, height + 80);
            }

            // 2. Spotlights
            if (cfg.FxLights)
            {
                DrawSpotlights(g, width, height, theme, beatPhase, beatPulse);
            }

            // 3. Stage Floor
            float floorY = height * 0.78f;
            DrawFloor(g, width, height, floorY, theme, beatPulse);

            // 4. Beat Visualizer Ring
            if (cfg.FxBeatRing)
            {
                DrawBeatRing(g, width / 2f, height * 0.46f, Math.Min(width, height) * 0.23f, skin, beatPhase, beatPulse);
            }

            // 5. Evaluate & smoothly blend pose
            Pose raw = emote.Evaluate(beatPhase, beatPulse);
            float bounceMult = 0.45f + (cfg.Bounce / 100f) * 1.05f;
            raw.Y *= bounceMult;
            raw.SquashX = 1f + (raw.SquashX - 1f) * bounceMult;
            raw.SquashY = 1f + (raw.SquashY - 1f) * bounceMult;

            if (chaosNorm > 0.02f)
            {
                float t = Environment.TickCount * 0.015f;
                raw.LArm += (float)Math.Sin(t * 2.1f) * chaosNorm * 0.85f;
                raw.RArm += (float)Math.Cos(t * 2.4f) * chaosNorm * 0.85f;
                raw.TorsoTilt += (float)Math.Sin(t * 1.6f) * chaosNorm * 0.22f;
                raw.X += (float)Math.Sin(t * 1.3f) * chaosNorm * 16f;
            }

            float alpha = 1f - Math.Min(0.92f, Math.Max(0.08f, cfg.Smooth / 100f));
            smoothedPose = hasSmoothed ? Pose.Lerp(smoothedPose, raw, alpha) : raw;
            hasSmoothed = true;

            // 6. Motion Trails
            if (cfg.FxTrails)
            {
                trails.Add(new TrailGhost
                {
                    X = width / 2f + smoothedPose.X,
                    Y = floorY - 70f + smoothedPose.Y,
                    Radius = 36f * cfg.Scale,
                    Life = 0.55f,
                    Color = skin.Glow
                });
                if (trails.Count > 14) trails.RemoveAt(0);
                DrawTrails(g, dt);
            }
            else
            {
                trails.Clear();
            }

            // 7. Squad Dancers (1..5)
            float spread = Math.Min(135f, width * 0.17f);
            float[][] slots = GetSquadSlots(cfg.Squad, spread);
            for (int i = 0; i < slots.Length; i++)
            {
                float dx = slots[i][0];
                float slotScale = slots[i][1];
                float delay = slots[i][2];
                bool isCenter = slots[i][3] > 0.5f;

                Pose p = isCenter ? smoothedPose : emote.Evaluate(beatPhase - delay, beatPulse);
                float cx = width / 2f + dx + p.X * slotScale;
                float cy = floorY - 72f * cfg.Scale * slotScale + p.Y * slotScale;

                // Soft floor shadow
                float shScale = Math.Max(0.35f, 1f - Math.Abs(p.Y) / 180f);
                float shW = 84f * cfg.Scale * slotScale * shScale;
                float shH = 20f * cfg.Scale * slotScale * shScale;
                using (var shBrush = new SolidBrush(Color.FromArgb(85, 0, 0, 0)))
                {
                    g.FillEllipse(shBrush, width / 2f + dx + p.X * slotScale - shW / 2f, floorY - shH / 2f + 6f, shW, shH);
                }

                GraphicsState st = g.Save();
                g.TranslateTransform(cx, cy);
                bool mirror = cfg.FxMirror && (cfg.Squad == 1 || i % 2 == 1);
                g.ScaleTransform((mirror ? -1f : 1f) * cfg.Scale * slotScale, cfg.Scale * slotScale);
                DrawCharacter(g, skin, p, beatPhase);
                g.Restore(st);
            }

            // 8. Particles
            if (cfg.FxParticles)
            {
                if (smoothedPose.Burst && rng.NextDouble() < 0.35)
                {
                    SpawnBurst(width / 2f + smoothedPose.X, floorY - 95f + smoothedPose.Y, skin, 6 + (int)(chaosNorm * 8));
                }
                UpdateAndDrawParticles(g, dt);
            }
            else
            {
                particles.Clear();
            }

            g.Restore(rootState);
        }

        private static float[][] GetSquadSlots(int squad, float spread)
        {
            if (squad <= 1) return new[] { new[] { 0f, 1f, 0f, 1f } };
            if (squad == 2) return new[] { new[] { -spread * 0.7f, 0.92f, 0.4f, 0f }, new[] { spread * 0.7f, 1f, 0f, 1f } };
            if (squad == 3) return new[] { new[] { -spread, 0.82f, 0.5f, 0f }, new[] { spread, 0.82f, 0.5f, 0f }, new[] { 0f, 1f, 0f, 1f } };
            if (squad == 4) return new[] { new[] { -spread * 1.4f, 0.76f, 0.9f, 0f }, new[] { spread * 1.4f, 0.76f, 0.9f, 0f }, new[] { -spread * 0.55f, 0.92f, 0.35f, 0f }, new[] { spread * 0.55f, 1f, 0f, 1f } };
            return new[]
            {
                new[] { -spread * 1.6f, 0.7f, 1.0f, 0f },
                new[] { spread * 1.6f, 0.7f, 1.0f, 0f },
                new[] { -spread * 0.82f, 0.84f, 0.5f, 0f },
                new[] { spread * 0.82f, 0.84f, 0.5f, 0f },
                new[] { 0f, 1f, 0f, 1f }
            };
        }

        private static void DrawSpotlights(Graphics g, int width, int height, StageTheme theme, float beatPhase, float beatPulse)
        {
            Color[] colors = { theme.Light1, theme.Light2, theme.Light3 };
            for (int i = 0; i < 3; i++)
            {
                float ox = width * (0.2f + i * 0.3f);
                float sway = (float)Math.Sin(beatPhase * 0.35f + i * 2.1f) * (width * 0.18f);
                float spread = 110f + beatPulse * 45f;
                PointF[] poly =
                {
                    new PointF(ox - 16f, -10f),
                    new PointF(ox + 16f, -10f),
                    new PointF(ox + sway + spread, height),
                    new PointF(ox + sway - spread, height)
                };
                using (var br = new LinearGradientBrush(new PointF(ox, 0), new PointF(ox + sway, height), Color.FromArgb(55, colors[i]), Color.FromArgb(0, colors[i])))
                {
                    g.FillPolygon(br, poly);
                }
            }
        }

        private static void DrawFloor(Graphics g, int width, int height, float floorY, StageTheme theme, float beatPulse)
        {
            using (var br = new LinearGradientBrush(new RectangleF(0, floorY, width, Math.Max(10, height - floorY)), Color.FromArgb(55, theme.Light2), Color.FromArgb(220, 6, 8, 20), 90f))
            {
                g.FillRectangle(br, 0, floorY, width, height - floorY);
            }
            using (var pen = new Pen(Color.FromArgb((int)(110 + beatPulse * 110), theme.Light1), 2.5f))
            {
                g.DrawLine(pen, 0, floorY, width, floorY);
            }
        }

        private static void DrawBeatRing(Graphics g, float cx, float cy, float baseRadius, Skin skin, float beatPhase, float beatPulse)
        {
            int bars = 36;
            float r = baseRadius + beatPulse * 14f;
            for (int i = 0; i < bars; i++)
            {
                double a = (Math.PI * 2.0 * i) / bars + beatPhase * 0.08;
                float wave = 0.5f + 0.5f * (float)Math.Sin(i * 0.6f + beatPhase * 1.4f);
                float len = 10f + (beatPulse * 0.65f + wave * 0.35f) * 34f;
                float x1 = cx + (float)Math.Cos(a) * r;
                float y1 = cy + (float)Math.Sin(a) * r;
                float x2 = cx + (float)Math.Cos(a) * (r + len);
                float y2 = cy + (float)Math.Sin(a) * (r + len);

                Color c = i % 2 == 0 ? skin.Primary : skin.Secondary;
                using (var pen = new Pen(Color.FromArgb((int)(85 + wave * 120), c), 5f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, x1, y1, x2, y2);
                }
            }
        }

        private void DrawTrails(Graphics g, float dt)
        {
            for (int i = trails.Count - 1; i >= 0; i--)
            {
                var tr = trails[i];
                tr.Life -= dt * 2.1f;
                if (tr.Life <= 0f) { trails.RemoveAt(i); continue; }
                trails[i] = tr;
                int alpha = Math.Max(0, Math.Min(90, (int)(tr.Life * 90)));
                using (var br = new SolidBrush(Color.FromArgb(alpha, tr.Color)))
                {
                    g.FillEllipse(br, tr.X - tr.Radius, tr.Y - tr.Radius, tr.Radius * 2f, tr.Radius * 2f);
                }
            }
        }

        private void UpdateAndDrawParticles(Graphics g, float dt)
        {
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.X += p.Vx * (dt * 60f);
                p.Y += p.Vy * (dt * 60f);
                p.Vy += 0.09f * (dt * 60f);
                p.Life -= p.Decay * (dt * 60f);
                if (p.Life <= 0f) { particles.RemoveAt(i); continue; }
                particles[i] = p;
                int a = Math.Max(0, Math.Min(255, (int)(p.Life * 255)));
                using (var br = new SolidBrush(Color.FromArgb(a, p.Color)))
                {
                    g.FillEllipse(br, p.X - p.Size / 2f, p.Y - p.Size / 2f, p.Size, p.Size);
                }
            }
        }

        private static void DrawCharacter(Graphics g, Skin skin, Pose pose, float beatPhase)
        {
            GraphicsState st = g.Save();
            g.RotateTransform(pose.Rot * 57.29578f);
            g.ScaleTransform(pose.SquashX, pose.SquashY);

            // Soft character glow halo
            using (var glow = new SolidBrush(Color.FromArgb(35, skin.Glow)))
            {
                g.FillEllipse(glow, -52, -96, 104, 152);
            }

            // Legs
            DrawLimb(g, -14f, 18f, pose.LLeg, pose.LKnee, 30f, 26f, 13f, skin.LimbColor);
            DrawLimb(g, 14f, 18f, pose.RLeg, pose.RKnee, 30f, 26f, 13f, skin.LimbColor);

            // Torso + Arms + Head
            GraphicsState torsoSt = g.Save();
            g.RotateTransform(pose.TorsoTilt * 57.29578f);

            DrawLimb(g, -24f, -20f, pose.LArm, pose.LForearm, 28f, 24f, 12f, skin.LimbColor);
            DrawLimb(g, 24f, -20f, pose.RArm, pose.RForearm, 28f, 24f, 12f, skin.LimbColor);

            // Body
            using (var bodyBrush = new LinearGradientBrush(new RectangleF(-34, -38, 68, 76), skin.Primary, skin.Secondary, 45f))
            {
                if (skin.Shape == BodyShape.Blob)
                {
                    g.FillEllipse(bodyBrush, -33, -36, 66, 72);
                }
                else if (skin.Shape == BodyShape.Blocky)
                {
                    using (var path = RoundedRect(-29, -34, 58, 62, 8)) g.FillPath(bodyBrush, path);
                }
                else if (skin.Shape == BodyShape.Bot)
                {
                    using (var path = RoundedRect(-29, -34, 58, 62, 16)) g.FillPath(bodyBrush, path);
                }
                else if (skin.Shape == BodyShape.Cloud)
                {
                    g.FillEllipse(bodyBrush, -34, -22, 38, 38);
                    g.FillEllipse(bodyBrush, -4, -22, 38, 38);
                    g.FillEllipse(bodyBrush, -22, -38, 44, 44);
                    g.FillEllipse(bodyBrush, -24, -12, 48, 44);
                }
                else
                {
                    using (var path = RoundedRect(-27, -34, 54, 62, 26)) g.FillPath(bodyBrush, path);
                }
            }

            // Gloss highlight on torso
            using (var hi = new SolidBrush(Color.FromArgb(45, 255, 255, 255)))
            {
                g.FillEllipse(hi, -16, -24, 16, 26);
            }

            // Head
            GraphicsState headSt = g.Save();
            g.TranslateTransform(0f, -56f + pose.HeadBob * 0.5f);
            g.RotateTransform(pose.HeadTilt * 57.29578f);

            using (var headBrush = new LinearGradientBrush(new RectangleF(-32, -32, 64, 64), skin.Primary, skin.Secondary, 45f))
            {
                if (skin.Shape == BodyShape.Blocky)
                {
                    using (var path = RoundedRect(-29, -28, 58, 56, 8)) g.FillPath(headBrush, path);
                }
                else if (skin.Shape == BodyShape.Bot)
                {
                    using (var path = RoundedRect(-30, -26, 60, 52, 18)) g.FillPath(headBrush, path);
                }
                else
                {
                    g.FillEllipse(headBrush, -30, -30, 60, 60);
                }
            }

            using (var hi = new SolidBrush(Color.FromArgb(55, 255, 255, 255)))
            {
                g.FillEllipse(hi, -18, -20, 16, 9);
            }

            DrawAccessory(g, skin, beatPhase);
            DrawFace(g, pose.Face, skin);

            g.Restore(headSt);
            g.Restore(torsoSt);
            g.Restore(st);
        }

        private static void DrawLimb(Graphics g, float x, float y, float a1, float a2, float l1, float l2, float width, Color color)
        {
            float jx = x + (float)Math.Sin(a1) * l1;
            float jy = y + (float)Math.Cos(a1) * l1;
            float ex = jx + (float)Math.Sin(a1 + a2) * l2;
            float ey = jy + (float)Math.Cos(a1 + a2) * l2;

            using (var pen = new Pen(color, width))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new[] { new PointF(x, y), new PointF(jx, jy), new PointF(ex, ey) });
            }
            using (var hi = new Pen(Color.FromArgb(55, 255, 255, 255), width * 0.25f))
            {
                hi.StartCap = LineCap.Round;
                hi.EndCap = LineCap.Round;
                g.DrawLine(hi, x, y, jx, jy);
            }
        }

        private static void DrawAccessory(Graphics g, Skin skin, float beatPhase)
        {
            switch (skin.Accessory)
            {
                case AccessoryType.RedCap:
                case AccessoryType.TrainerCap:
                    using (var br = new SolidBrush(skin.Primary))
                    {
                        g.FillPie(br, -31, -34, 62, 38, 180, 180);
                        g.FillRectangle(br, -8, -20, 42, 8);
                    }
                    using (var badge = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(badge, -9, -29, 18, 12);
                    }
                    break;
                case AccessoryType.BlueSpikes:
                    using (var br = new SolidBrush(skin.Primary))
                    {
                        g.FillPolygon(br, new[] { new PointF(-12, -26), new PointF(-36, -42), new PointF(-24, -10) });
                        g.FillPolygon(br, new[] { new PointF(0, -28), new PointF(-22, -52), new PointF(-10, -22) });
                        g.FillPolygon(br, new[] { new PointF(12, -26), new PointF(-2, -48), new PointF(20, -18) });
                    }
                    break;
                case AccessoryType.SpartanVisor:
                case AccessoryType.SpaceVisor:
                case AccessoryType.CyberVisor:
                case AccessoryType.BountyHelmet:
                    using (var br = new SolidBrush(skin.Accent))
                    using (var path = RoundedRect(-23, -12, 46, 19, 9))
                    {
                        g.FillPath(br, path);
                    }
                    using (var gl = new SolidBrush(Color.FromArgb(95, 255, 255, 255)))
                    {
                        g.FillEllipse(gl, -16, -9, 14, 6);
                    }
                    break;
                case AccessoryType.HeroTunicHat:
                    using (var br = new SolidBrush(skin.Primary))
                    {
                        g.FillPolygon(br, new[] { new PointF(-24, -18), new PointF(24, -18), new PointF(40, -46) });
                    }
                    break;
                case AccessoryType.Crown:
                    using (var br = new SolidBrush(Color.FromArgb(255, 224, 102)))
                    {
                        g.FillPolygon(br, new[]
                        {
                            new PointF(-18, -24), new PointF(-14, -40), new PointF(-4, -30),
                            new PointF(0, -44), new PointF(4, -30), new PointF(14, -40), new PointF(18, -24)
                        });
                    }
                    break;
                case AccessoryType.Headphones:
                    using (var pen = new Pen(Color.FromArgb(26, 31, 59), 6f))
                    {
                        g.DrawArc(pen, -33, -34, 66, 62, 180, 180);
                    }
                    using (var br = new SolidBrush(skin.Accent))
                    {
                        g.FillRectangle(br, -36, -12, 9, 24);
                        g.FillRectangle(br, 27, -12, 9, 24);
                    }
                    break;
                case AccessoryType.NinjaBand:
                    using (var br = new SolidBrush(skin.Accent))
                    {
                        g.FillRectangle(br, -30, -18, 60, 9);
                        float sway = (float)Math.Sin(beatPhase * 2f) * 8f;
                        g.FillPolygon(br, new[] { new PointF(26, -15), new PointF(48, -22 + sway), new PointF(46, -10 + sway) });
                    }
                    break;
                case AccessoryType.CatEars:
                    using (var br = new SolidBrush(skin.Primary))
                    {
                        g.FillPolygon(br, new[] { new PointF(-24, -16), new PointF(-26, -42), new PointF(-6, -24) });
                        g.FillPolygon(br, new[] { new PointF(24, -16), new PointF(26, -42), new PointF(6, -24) });
                    }
                    break;
                case AccessoryType.BunnyEars:
                    using (var br = new SolidBrush(skin.Primary))
                    using (var path1 = RoundedRect(-20, -58, 13, 36, 6))
                    using (var path2 = RoundedRect(7, -58, 13, 36, 6))
                    {
                        g.FillPath(br, path1);
                        g.FillPath(br, path2);
                    }
                    break;
                case AccessoryType.Halo:
                    using (var pen = new Pen(Color.FromArgb(255, 245, 157), 4f))
                    {
                        g.DrawEllipse(pen, -19, -44, 38, 11);
                    }
                    break;
                case AccessoryType.Shades:
                    using (var br = new SolidBrush(Color.FromArgb(16, 20, 38)))
                    using (var p1 = RoundedRect(-24, -10, 21, 14, 5))
                    using (var p2 = RoundedRect(3, -10, 21, 14, 5))
                    {
                        g.FillPath(br, p1);
                        g.FillPath(br, p2);
                        g.FillRectangle(br, -3, -6, 6, 4);
                    }
                    break;
                case AccessoryType.KnightPlume:
                    using (var br = new SolidBrush(skin.Accent))
                    {
                        g.FillEllipse(br, -8, -48, 16, 26);
                    }
                    break;
                case AccessoryType.TentacleHair:
                    using (var br = new SolidBrush(skin.Secondary))
                    {
                        g.FillEllipse(br, -34, -26, 16, 30);
                        g.FillEllipse(br, 18, -26, 16, 30);
                    }
                    break;
                case AccessoryType.PhantomMask:
                    using (var br = new SolidBrush(Color.White))
                    using (var path = RoundedRect(-24, -12, 48, 16, 8))
                    {
                        g.FillPath(br, path);
                    }
                    break;
            }
        }

        private static void DrawFace(Graphics g, FaceStyle face, Skin skin)
        {
            if (skin.Accessory == AccessoryType.SpartanVisor ||
                skin.Accessory == AccessoryType.SpaceVisor ||
                skin.Accessory == AccessoryType.BountyHelmet)
            {
                return; // Full visor helmet
            }

            Color dark = Color.FromArgb(18, 21, 40);
            using (var pen = new Pen(dark, 3.2f))
            using (var br = new SolidBrush(dark))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                if (face == FaceStyle.Zen || face == FaceStyle.Chill)
                {
                    g.DrawArc(pen, -15, -7, 10, 10, 0, 180);
                    g.DrawArc(pen, 5, -7, 10, 10, 0, 180);
                }
                else if (face == FaceStyle.Wink)
                {
                    g.FillEllipse(br, -14, -7, 8, 8);
                    g.DrawArc(pen, 5, -6, 10, 10, 180, 180);
                }
                else if (face == FaceStyle.Dizzy || face == FaceStyle.Chaotic)
                {
                    g.DrawLine(pen, -14, -7, -6, 1);
                    g.DrawLine(pen, -6, -7, -14, 1);
                    g.DrawLine(pen, 6, -7, 14, 1);
                    g.DrawLine(pen, 14, -7, 6, 1);
                }
                else
                {
                    g.FillEllipse(br, -14, -7, 8.5f, 8.5f);
                    g.FillEllipse(br, 5.5f, -7, 8.5f, 8.5f);
                    using (var w = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(w, -12.5f, -6f, 3f, 3f);
                        g.FillEllipse(w, 7f, -6f, 3f, 3f);
                    }
                }

                // Mouth
                if (face == FaceStyle.Hype || face == FaceStyle.Chaotic)
                {
                    g.FillPie(br, -7, 2, 14, 14, 0, 180);
                }
                else if (face == FaceStyle.Shock)
                {
                    g.DrawEllipse(pen, -4.5f, 5, 9, 9);
                }
                else
                {
                    g.DrawArc(pen, -6, 2, 12, 10, 20, 140);
                }
            }

            using (var blush = new SolidBrush(Color.FromArgb(70, 255, 110, 160)))
            {
                g.FillEllipse(blush, -22, 2, 10, 6);
                g.FillEllipse(blush, 12, 2, 10, 6);
            }
        }

        public static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
        {
            float d = r * 2f;
            var path = new GraphicsPath();
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
