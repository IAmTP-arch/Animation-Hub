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
        private float prevCharY;
        private float secondaryBounce;
        private Image customBgImage;

        private static readonly Color InkOutline = Color.FromArgb(20, 17, 38);

        public bool HasCustomBg { get { return customBgImage != null; } }

        public void SetCustomBg(string filePath)
        {
            ClearCustomBg();
            if (!string.IsNullOrEmpty(filePath))
            {
                using (var raw = Image.FromFile(filePath))
                {
                    customBgImage = new Bitmap(raw);
                }
            }
        }

        public void ClearCustomBg()
        {
            if (customBgImage != null)
            {
                try { customBgImage.Dispose(); } catch { }
                customBgImage = null;
            }
        }

        public void SpawnBurst(float x, float y, Skin skin, int count)
        {
            Color[] palette = { skin.Primary, skin.Secondary, skin.Accent, skin.Glow, Color.White };
            for (int i = 0; i < count; i++)
            {
                double a = (Math.PI * 2.0 * i) / count + (rng.NextDouble() - 0.5) * 0.5;
                float spd = 2.2f + (float)rng.NextDouble() * 5.6f;
                particles.Add(new Particle
                {
                    X = x,
                    Y = y,
                    Vx = (float)Math.Cos(a) * spd,
                    Vy = (float)Math.Sin(a) * spd - 2.0f,
                    Size = 4.5f + (float)rng.NextDouble() * 6f,
                    Color = palette[rng.Next(palette.Length)],
                    Life = 1.0f,
                    Decay = 0.017f + (float)rng.NextDouble() * 0.02f,
                    Rot = (float)(rng.NextDouble() * 360.0)
                });
            }
            if (particles.Count > 240)
            {
                particles.RemoveRange(0, particles.Count - 240);
            }
        }

        public void Render(Graphics g, int width, int height, Skin skin, Emote emote, StageTheme theme, RenderSettings cfg, float beatPhase, float beatPulse, float dt)
        {
            if (width < 20 || height < 20) return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            GraphicsState rootState = g.Save();

            float chaosNorm = cfg.Chaos / 100f;
            float zoom = cfg.FxBeatZoom ? 1f + beatPulse * 0.042f : 1f;
            float shake = chaosNorm * beatPulse * 7.5f;
            float sx = ((float)rng.NextDouble() - 0.5f) * shake;
            float sy = ((float)rng.NextDouble() - 0.5f) * shake;

            g.TranslateTransform(width / 2f + sx, height / 2f + sy);
            g.ScaleTransform(zoom, zoom);
            g.TranslateTransform(-width / 2f, -height / 2f);

            // 1. Rich backdrop gradient OR user's Custom BG Image
            if (customBgImage != null)
            {
                DrawCoverImage(g, customBgImage, -20, -20, width + 40, height + 40);
                // Subtle dark vignette so the character & neon FX pop over any wallpaper
                using (var dim = new LinearGradientBrush(new Rectangle(-20, -20, width + 40, height + 40), Color.FromArgb(85, 8, 10, 24), Color.FromArgb(140, 8, 10, 24), 90f))
                {
                    g.FillRectangle(dim, -20, -20, width + 40, height + 40);
                }
            }
            else
            {
                using (var bg = new LinearGradientBrush(new Rectangle(-40, -40, width + 80, height + 80), theme.Top, theme.Bottom, 90f))
                {
                    bg.InterpolationColors = new ColorBlend
                    {
                        Colors = new[] { theme.Top, theme.Mid, theme.Bottom },
                        Positions = new[] { 0f, 0.55f, 1f }
                    };
                    g.FillRectangle(bg, -40, -40, width + 80, height + 80);
                }
            }

            // 2. Spotlights
            if (cfg.FxLights)
            {
                DrawSpotlights(g, width, height, theme, beatPhase, beatPulse);
            }

            // 3. Perspective Stage Floor
            float floorY = height * 0.78f;
            DrawFloor(g, width, height, floorY, theme, beatPulse);

            // 4. Beat Visualizer Ring
            if (cfg.FxBeatRing)
            {
                DrawBeatRing(g, width / 2f, height * 0.45f, Math.Min(width, height) * 0.24f, skin, beatPhase, beatPulse);
            }

            // 5. Evaluate & blend pose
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

            // Secondary follow-through bounce (makes head & accessories feel juicy!)
            float velY = smoothedPose.Y - prevCharY;
            prevCharY = smoothedPose.Y;
            secondaryBounce = secondaryBounce * 0.78f + Math.Max(-10f, Math.Min(10f, velY * 0.45f)) * 0.22f;

            // 6. Motion Trails
            if (cfg.FxTrails)
            {
                trails.Add(new TrailGhost
                {
                    X = width / 2f + smoothedPose.X,
                    Y = floorY - 82f + smoothedPose.Y,
                    Radius = 40f * cfg.Scale,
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
            float baseCharScale = Math.Max(0.85f, Math.Min(1.35f, height / 520f)) * cfg.Scale;
            float spread = Math.Min(155f, width * 0.17f);
            float[][] slots = GetSquadSlots(cfg.Squad, spread);
            for (int i = 0; i < slots.Length; i++)
            {
                float dx = slots[i][0];
                float slotScale = slots[i][1];
                float delay = slots[i][2];
                bool isCenter = slots[i][3] > 0.5f;

                Pose p = isCenter ? smoothedPose : emote.Evaluate(beatPhase - delay, beatPulse);
                float totalScale = baseCharScale * slotScale;
                float cx = width / 2f + dx + p.X * slotScale;

                // Dynamic foot grounding: keep lowest shoe planted flush on floorY when not airborne!
                float lowestFootLocalY = ComputeLowestFootY(p);
                float groundedY = floorY - lowestFootLocalY * totalScale;
                float cy = p.Airborne
                    ? (floorY - 76f * totalScale + p.Y * slotScale)
                    : (groundedY + Math.Min(0f, p.Y * slotScale));

                // Soft grounded shadow
                float heightAboveFloor = Math.Max(0f, floorY - (cy + lowestFootLocalY * totalScale));
                float shScale = Math.Max(0.32f, 1f - heightAboveFloor / 190f);
                float shW = 96f * totalScale * shScale;
                float shH = 22f * totalScale * shScale;
                using (var shBrush = new SolidBrush(Color.FromArgb(115, 0, 0, 0)))
                {
                    g.FillEllipse(shBrush, width / 2f + dx + p.X * slotScale - shW / 2f, floorY - shH / 2f + 4f, shW, shH);
                }

                GraphicsState st = g.Save();
                g.TranslateTransform(cx, cy);
                bool mirror = cfg.FxMirror && (cfg.Squad == 1 || i % 2 == 1);
                g.ScaleTransform((mirror ? -1f : 1f) * totalScale, totalScale);
                DrawCharacter(g, skin, p, beatPhase, secondaryBounce);
                g.Restore(st);
            }

            // 8. Particles
            if (cfg.FxParticles)
            {
                if (smoothedPose.Burst && rng.NextDouble() < 0.35)
                {
                    SpawnBurst(width / 2f + smoothedPose.X, floorY - 100f + smoothedPose.Y, skin, 6 + (int)(chaosNorm * 8));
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
                float ox = width * (0.18f + i * 0.32f);
                float sway = (float)Math.Sin(beatPhase * 0.35f + i * 2.1f) * (width * 0.16f);
                float spread = 120f + beatPulse * 48f;
                PointF[] poly =
                {
                    new PointF(ox - 16f, -10f),
                    new PointF(ox + 16f, -10f),
                    new PointF(ox + sway + spread, height),
                    new PointF(ox + sway - spread, height)
                };
                using (var br = new LinearGradientBrush(new PointF(ox, 0), new PointF(ox + sway, height), Color.FromArgb(48, colors[i]), Color.FromArgb(0, colors[i])))
                {
                    g.FillPolygon(br, poly);
                }
            }
        }

        private static void DrawFloor(Graphics g, int width, int height, float floorY, StageTheme theme, float beatPulse)
        {
            using (var br = new LinearGradientBrush(new RectangleF(0, floorY, width, Math.Max(10, height - floorY)), Color.FromArgb(65, theme.Light2), Color.FromArgb(235, 7, 9, 22), 90f))
            {
                g.FillRectangle(br, 0, floorY, width, height - floorY);
            }

            // Perspective grid lines for depth
            using (var gridPen = new Pen(Color.FromArgb(42, theme.Light2), 1.2f))
            {
                float cx = width / 2f;
                for (int i = -6; i <= 6; i++)
                {
                    float topX = cx + i * (width / 14f);
                    float botX = cx + i * (width / 5.5f);
                    g.DrawLine(gridPen, topX, floorY, botX, height);
                }
                for (int r = 1; r <= 4; r++)
                {
                    float y = floorY + (height - floorY) * (r * r / 16f);
                    g.DrawLine(gridPen, 0, y, width, y);
                }
            }

            // Glowing horizon line
            using (var glowPen = new Pen(Color.FromArgb((int)(55 + beatPulse * 70), theme.Light1), 7f))
            {
                g.DrawLine(glowPen, 0, floorY, width, floorY);
            }
            using (var pen = new Pen(Color.FromArgb((int)(145 + beatPulse * 95), theme.Light1), 2.2f))
            {
                g.DrawLine(pen, 0, floorY, width, floorY);
            }
        }

        private static void DrawBeatRing(Graphics g, float cx, float cy, float baseRadius, Skin skin, float beatPhase, float beatPulse)
        {
            int bars = 40;
            float r = baseRadius + beatPulse * 14f;
            for (int i = 0; i < bars; i++)
            {
                double a = (Math.PI * 2.0 * i) / bars + beatPhase * 0.08;
                float wave = 0.5f + 0.5f * (float)Math.Sin(i * 0.6f + beatPhase * 1.4f);
                float len = 10f + (beatPulse * 0.65f + wave * 0.35f) * 36f;
                float x1 = cx + (float)Math.Cos(a) * r;
                float y1 = cy + (float)Math.Sin(a) * r;
                float x2 = cx + (float)Math.Cos(a) * (r + len);
                float y2 = cy + (float)Math.Sin(a) * (r + len);

                Color c = i % 2 == 0 ? skin.Primary : skin.Secondary;
                using (var pen = new Pen(Color.FromArgb((int)(70 + wave * 115), c), 5.5f))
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
                tr.Life -= dt * 2.2f;
                if (tr.Life <= 0f) { trails.RemoveAt(i); continue; }
                trails[i] = tr;
                int alpha = Math.Max(0, Math.Min(75, (int)(tr.Life * 75)));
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

        private static float ComputeLowestFootY(Pose p)
        {
            float ly = 18f + (float)Math.Cos(p.LLeg) * 26f + (float)Math.Cos(p.LLeg + p.LKnee) * 24f + 8f;
            float ry = 18f + (float)Math.Cos(p.RLeg) * 26f + (float)Math.Cos(p.RLeg + p.RKnee) * 24f + 8f;
            return Math.Max(ly, ry) * p.SquashY;
        }

        private static void DrawCoverImage(Graphics g, Image img, int x, int y, int w, int h)
        {
            float imgRatio = (float)img.Width / Math.Max(1, img.Height);
            float boxRatio = (float)w / Math.Max(1, h);
            float drawW, drawH, drawX, drawY;
            if (imgRatio > boxRatio)
            {
                drawH = h;
                drawW = h * imgRatio;
                drawX = x - (drawW - w) / 2f;
                drawY = y;
            }
            else
            {
                drawW = w;
                drawH = w / imgRatio;
                drawX = x;
                drawY = y - (drawH - h) / 2f;
            }
            g.DrawImage(img, drawX, drawY, drawW, drawH);
        }

        // === STYLISTIC GAME CHARACTER RENDERER ===
        private static void DrawCharacter(Graphics g, Skin skin, Pose pose, float beatPhase, float followThroughY)
        {
            GraphicsState st = g.Save();
            g.RotateTransform(pose.Rot * 57.29578f);
            g.ScaleTransform(pose.SquashX, pose.SquashY);

            // Soft character rim aura
            using (var glow = new SolidBrush(Color.FromArgb(30, skin.Glow)))
            {
                g.FillEllipse(glow, -60, -108, 120, 175);
            }

            float hipX = pose.HipShift;

            // Space Crewmate backpack behind torso
            if (skin.Accessory == AccessoryType.SpaceVisor)
            {
                float bpX = pose.Facing >= 0 ? -40f + hipX : 22f + hipX;
                using (var bpPath = UiTheme.RoundPath(new RectangleF(bpX, -28, 18, 44), 8))
                using (var bpBr = new SolidBrush(Darken(skin.Primary, 28)))
                using (var outPen = new Pen(InkOutline, 3.5f))
                {
                    g.FillPath(bpBr, bpPath);
                    g.DrawPath(outPen, bpPath);
                }
            }

            // Legs + Stylized Sneakers/Boots
            Color shoeColor = GetShoeColor(skin);
            float legSpread = 13f * (1f - Math.Abs(pose.Facing) * 0.28f);
            DrawLegWithShoe(g, -legSpread + hipX, 18f, pose.LLeg, pose.LKnee, skin.LimbColor, shoeColor, pose.Facing >= -0.2f ? -1 : -1, skin);
            DrawLegWithShoe(g, legSpread + hipX, 18f, pose.RLeg, pose.RKnee, skin.LimbColor, shoeColor, 1, skin);

            // Torso + Arms + Head
            GraphicsState torsoSt = g.Save();
            g.TranslateTransform(hipX, 0f);
            g.RotateTransform(pose.TorsoTilt * 57.29578f);

            Color gloveColor = GetGloveColor(skin);
            float shoulderSpread = 24f * (1f - Math.Abs(pose.Facing) * 0.25f);

            // Back Arms (drawn BEHIND torso for true 3D overlap on Floss, Griddy, Moonwalk)
            if (!pose.LArmInFront) DrawArmWithGlove(g, -shoulderSpread, -20f + pose.LShoulderY, pose.LArm, pose.LForearm, skin.Primary, gloveColor, pose.LHand);
            if (!pose.RArmInFront) DrawArmWithGlove(g, shoulderSpread, -20f + pose.RShoulderY, pose.RArm, pose.RForearm, skin.Primary, gloveColor, pose.RHand);

            // Sculpted Torso with Outline + Cel Shading + Shoulder Pads
            DrawTorso(g, skin, pose.Facing);

            // Front Arms (drawn IN FRONT of torso)
            if (pose.LArmInFront) DrawArmWithGlove(g, -shoulderSpread, -20f + pose.LShoulderY, pose.LArm, pose.LForearm, skin.Primary, gloveColor, pose.LHand);
            if (pose.RArmInFront) DrawArmWithGlove(g, shoulderSpread, -20f + pose.RShoulderY, pose.RArm, pose.RForearm, skin.Primary, gloveColor, pose.RHand);

            // Head (with subtle secondary follow-through bounce!)
            GraphicsState headSt = g.Save();
            g.TranslateTransform(pose.Facing * 3f, -58f + pose.HeadBob * 0.5f + followThroughY * 0.6f);
            g.RotateTransform(pose.HeadTilt * 57.29578f);

            DrawHead(g, skin, pose.Face, beatPhase, pose.Facing);

            g.Restore(headSt);
            g.Restore(torsoSt);
            g.Restore(st);
        }

        private static void DrawLegWithShoe(Graphics g, float x, float y, float a1, float a2, Color legColor, Color shoeColor, int dir, Skin skin)
        {
            float jx = x + (float)Math.Sin(a1) * 26f;
            float jy = y + (float)Math.Cos(a1) * 26f;
            float ex = jx + (float)Math.Sin(a1 + a2) * 24f;
            float ey = jy + (float)Math.Cos(a1 + a2) * 24f;

            // Thick dark outline first, then colored fill + soft highlight
            using (var outPen = new Pen(InkOutline, 18.5f))
            using (var fillPen = new Pen(legColor, 12f))
            using (var hiPen = new Pen(Color.FromArgb(45, 255, 255, 255), 3.2f))
            {
                outPen.StartCap = outPen.EndCap = fillPen.StartCap = fillPen.EndCap = hiPen.StartCap = hiPen.EndCap = LineCap.Round;
                outPen.LineJoin = fillPen.LineJoin = LineJoin.Round;
                var pts = new[] { new PointF(x, y), new PointF(jx, jy), new PointF(ex, ey) };
                g.DrawLines(outPen, pts);
                g.DrawLines(fillPen, pts);
                g.DrawLine(hiPen, x - 2f, y, jx - 2f, jy);
            }

            // Stylized Sneaker / Boot at foot
            GraphicsState footSt = g.Save();
            g.TranslateTransform(ex, ey + 2f);
            g.RotateTransform((a1 + a2) * 14f);
            float ox = dir > 0 ? -7f : -19f;
            var shoeRect = new RectangleF(ox, -9f, 27f, 16f);
            using (var shoePath = UiTheme.RoundPath(shoeRect, 7.5f))
            using (var shoeBr = new LinearGradientBrush(shoeRect, Lighten(shoeColor, 22), Darken(shoeColor, 24), 90f))
            using (var outPen = new Pen(InkOutline, 3.2f))
            {
                g.FillPath(shoeBr, shoePath);
                // White sneaker sole
                using (var soleBr = new SolidBrush(Color.FromArgb(245, 247, 255)))
                {
                    g.FillRectangle(soleBr, ox + 2f, 2.5f, 23f, 4.5f);
                }
                // Speedster white strap + gold buckle, or modern sneaker laces
                if (skin.Id == "blue-speedster")
                {
                    using (var strap = new SolidBrush(Color.White))
                        g.FillRectangle(strap, ox + 10f, -8f, 6f, 11f);
                    using (var buckle = new SolidBrush(Color.FromArgb(255, 215, 45)))
                        g.FillRectangle(buckle, ox + 15f, -4f, 4f, 5f);
                }
                else
                {
                    using (var strPen = new Pen(Color.White, 2.2f))
                    {
                        g.DrawLine(strPen, ox + 9f, -6f, ox + 13f, 1f);
                        g.DrawLine(strPen, ox + 14f, -6f, ox + 18f, 1f);
                    }
                }
                g.DrawPath(outPen, shoePath);
            }
            g.Restore(footSt);
        }

        private static void DrawArmWithGlove(Graphics g, float x, float y, float a1, float a2, Color sleeveColor, Color gloveColor, HandGesture gesture)
        {
            float jx = x + (float)Math.Sin(a1) * 24f;
            float jy = y + (float)Math.Cos(a1) * 24f;
            float ex = jx + (float)Math.Sin(a1 + a2) * 22f;
            float ey = jy + (float)Math.Cos(a1 + a2) * 22f;

            using (var outPen = new Pen(InkOutline, 16.5f))
            using (var fillPen = new Pen(sleeveColor, 10.5f))
            {
                outPen.StartCap = outPen.EndCap = fillPen.StartCap = fillPen.EndCap = LineCap.Round;
                outPen.LineJoin = fillPen.LineJoin = LineJoin.Round;
                var pts = new[] { new PointF(x, y), new PointF(jx, jy), new PointF(ex, ey) };
                g.DrawLines(outPen, pts);
                g.DrawLines(fillPen, pts);
            }

            // Stylized Glove / Hand Gesture
            if (gesture == HandGesture.Goggles)
            {
                // Griddy OK-goggles ring!
                using (var outPen = new Pen(InkOutline, 7.5f))
                using (var ringPen = new Pen(gloveColor, 4.2f))
                {
                    g.DrawEllipse(outPen, ex - 8f, ey - 8f, 16f, 16f);
                    g.DrawEllipse(ringPen, ex - 8f, ey - 8f, 16f, 16f);
                }
            }
            else if (gesture == HandGesture.LHand)
            {
                // Iconic L-shape hand for Take The L
                using (var outPen = new Pen(InkOutline, 8.5f))
                using (var fPen = new Pen(gloveColor, 4.8f))
                {
                    outPen.StartCap = outPen.EndCap = fPen.StartCap = fPen.EndCap = LineCap.Round;
                    outPen.LineJoin = fPen.LineJoin = LineJoin.Round;
                    var pts = new[] { new PointF(ex - 4f, ey - 14f), new PointF(ex - 4f, ey + 2f), new PointF(ex + 10f, ey + 2f) };
                    g.DrawLines(outPen, pts);
                    g.DrawLines(fPen, pts);
                }
            }
            else if (gesture == HandGesture.Point)
            {
                // Disco / Victory pointing finger
                var handRect = new RectangleF(ex - 8f, ey - 8f, 16f, 16f);
                using (var br = new SolidBrush(gloveColor))
                using (var outPen = new Pen(InkOutline, 3f))
                using (var fOut = new Pen(InkOutline, 7.5f))
                using (var fIn = new Pen(gloveColor, 4f))
                {
                    fOut.StartCap = fOut.EndCap = fIn.StartCap = fIn.EndCap = LineCap.Round;
                    float dx = (float)Math.Sin(a1 + a2) * 14f;
                    float dy = (float)Math.Cos(a1 + a2) * 14f;
                    g.DrawLine(fOut, ex, ey, ex + dx, ey + dy);
                    g.DrawLine(fIn, ex, ey, ex + dx, ey + dy);
                    g.FillEllipse(br, handRect);
                    g.DrawEllipse(outPen, handRect);
                }
            }
            else
            {
                var handRect = new RectangleF(ex - 9f, ey - 9f, 18f, 18f);
                using (var br = new LinearGradientBrush(handRect, Lighten(gloveColor, 15), Darken(gloveColor, 18), 45f))
                using (var outPen = new Pen(InkOutline, 3f))
                {
                    g.FillEllipse(br, handRect);
                    g.DrawEllipse(outPen, handRect);
                }
                using (var shine = new SolidBrush(Color.FromArgb(90, 255, 255, 255)))
                {
                    g.FillEllipse(shine, ex - 5f, ey - 6f, 6f, 4f);
                }
            }
        }

        private static void DrawTorso(Graphics g, Skin skin, float facing)
        {
            GraphicsPath bodyPath;
            if (skin.Shape == BodyShape.Blob)
            {
                bodyPath = new GraphicsPath();
                bodyPath.AddEllipse(-32, -34, 64, 68);
            }
            else if (skin.Shape == BodyShape.Blocky)
            {
                bodyPath = UiTheme.RoundPath(new RectangleF(-27, -32, 54, 58), 7);
            }
            else if (skin.Shape == BodyShape.Bot)
            {
                bodyPath = UiTheme.RoundPath(new RectangleF(-28, -33, 56, 60), 14);
            }
            else if (skin.Shape == BodyShape.Cloud)
            {
                bodyPath = new GraphicsPath();
                bodyPath.AddEllipse(-31, -32, 62, 62);
            }
            else
            {
                bodyPath = UiTheme.RoundPath(new RectangleF(-26, -32, 52, 58), 22);
            }

            using (bodyPath)
            using (var bodyBr = new LinearGradientBrush(new RectangleF(-32, -36, 64, 72), Lighten(skin.Primary, 12), skin.Secondary, 55f))
            using (var outPen = new Pen(InkOutline, 3.8f))
            {
                g.FillPath(bodyBr, bodyPath);

                // Clip outfit details inside torso silhouette
                GraphicsState clipSt = g.Save();
                g.SetClip(bodyPath, CombineMode.Intersect);

                // Cel-shaded shadow along right edge
                using (var shBr = new SolidBrush(Color.FromArgb(42, 10, 8, 30)))
                {
                    g.FillEllipse(shBr, 6, -34, 34, 74);
                }

                // Character-specific outfit details
                if (skin.Id == "plumber-hero")
                {
                    using (var ovBr = new SolidBrush(skin.Secondary))
                    {
                        g.FillRectangle(ovBr, -28, -2, 56, 36);
                        g.FillRectangle(ovBr, -17, -34, 9, 36);
                        g.FillRectangle(ovBr, 8, -34, 9, 36);
                    }
                    using (var btnBr = new SolidBrush(Color.FromArgb(255, 214, 50)))
                    {
                        g.FillEllipse(btnBr, -16, -2, 7, 7);
                        g.FillEllipse(btnBr, 9, -2, 7, 7);
                    }
                }
                else if (skin.Id == "blue-speedster")
                {
                    using (var belly = new SolidBrush(Color.FromArgb(245, 206, 162)))
                        g.FillEllipse(belly, -15, -18, 30, 38);
                }
                else if (skin.Id == "master-spartan" || skin.Id == "bounty-hunter" || skin.Id == "royal-knight")
                {
                    using (var plate = new SolidBrush(Darken(skin.Primary, 22)))
                        g.FillRectangle(plate, -28, 4, 56, 10);
                    using (var core = new SolidBrush(skin.Accent))
                        g.FillEllipse(core, -7, -16, 14, 14);
                }
                else if (skin.Id == "hylian-hero")
                {
                    using (var strap = new Pen(Color.FromArgb(120, 68, 32), 7f))
                        g.DrawLine(strap, -24, -30, 24, 18);
                    using (var belt = new SolidBrush(Color.FromArgb(110, 60, 28)))
                        g.FillRectangle(belt, -28, 8, 56, 9);
                    using (var buckle = new SolidBrush(Color.FromArgb(250, 204, 21)))
                        g.FillRectangle(buckle, -6, 7, 12, 11);
                }
                else
                {
                    // Clean modern hoodie/suit chest stripe + accent emblem
                    using (var stripe = new SolidBrush(Color.FromArgb(55, 255, 255, 255)))
                        g.FillRectangle(stripe, -28, 4, 56, 8);
                    using (var emblem = new SolidBrush(skin.Accent))
                        g.FillEllipse(emblem, -6, -15, 12, 12);
                }

                // Soft glossy highlight on left shoulder
                using (var hi = new SolidBrush(Color.FromArgb(55, 255, 255, 255)))
                {
                    g.FillEllipse(hi, -20, -26, 14, 22);
                }

                g.Restore(clipSt);
                g.DrawPath(outPen, bodyPath);
            }
        }

        private static void DrawHead(Graphics g, Skin skin, FaceStyle face, float beatPhase, float facing)
        {
            // Back accessories (e.g., ears, spikes, scarf tails)
            DrawBackAccessory(g, skin, beatPhase);

            // Skin tone or character head color
            bool humanFace = skin.Id == "plumber-hero" || skin.Id == "hylian-hero" || skin.Id == "monster-tamer" ||
                             skin.Id == "squid-inkling" || skin.Id == "royale-dancer" || skin.Id == "phantom-thief" ||
                             skin.Id == "blocky-crafter";
            Color headTop = humanFace ? Color.FromArgb(255, 224, 194) : Lighten(skin.Primary, 16);
            Color headBot = humanFace ? Color.FromArgb(242, 190, 148) : skin.Secondary;

            GraphicsPath headPath;
            if (skin.Shape == BodyShape.Blocky)
            {
                headPath = UiTheme.RoundPath(new RectangleF(-32, -31, 64, 60), 9);
            }
            else if (skin.Shape == BodyShape.Bot)
            {
                headPath = UiTheme.RoundPath(new RectangleF(-33, -30, 66, 58), 20);
            }
            else
            {
                headPath = new GraphicsPath();
                headPath.AddEllipse(-33, -32, 66, 64);
            }

            using (headPath)
            using (var headBr = new LinearGradientBrush(new RectangleF(-34, -34, 68, 68), headTop, headBot, 50f))
            using (var outPen = new Pen(InkOutline, 3.8f))
            {
                g.FillPath(headBr, headPath);

                // Soft cel-shading + character muzzle/hair inside head
                GraphicsState clipSt = g.Save();
                g.SetClip(headPath, CombineMode.Intersect);

                if (skin.Id == "blue-speedster")
                {
                    using (var muzzle = new SolidBrush(Color.FromArgb(252, 214, 174)))
                        g.FillEllipse(muzzle, -22 + facing * 6f, 2, 44, 24);
                }
                else if (skin.Id == "blocky-crafter")
                {
                    using (var hair = new SolidBrush(Color.FromArgb(74, 46, 26)))
                    {
                        g.FillRectangle(hair, -34, -32, 68, 16);
                        g.FillRectangle(hair, -34, -18, 10, 14);
                        g.FillRectangle(hair, 24, -18, 10, 14);
                    }
                }

                using (var shBr = new SolidBrush(Color.FromArgb(34, 20, 12, 40)))
                {
                    g.FillEllipse(shBr, 10 - facing * 4f, -32, 34, 70);
                }
                using (var hi = new SolidBrush(Color.FromArgb(70, 255, 255, 255)))
                {
                    g.FillEllipse(hi, -21, -24, 18, 10);
                }
                g.Restore(clipSt);

                g.DrawPath(outPen, headPath);
            }

            // Face shifted horizontally by 3D facing!
            GraphicsState faceSt = g.Save();
            g.TranslateTransform(facing * 7.5f, 0f);
            DrawExpressiveFace(g, face, skin);
            g.Restore(faceSt);

            // Front headwear / visors / hair
            DrawFrontAccessory(g, skin, beatPhase);
        }

        private static void DrawBackAccessory(Graphics g, Skin skin, float beatPhase)
        {
            using (var outPen = new Pen(InkOutline, 3.5f))
            {
                if (skin.Accessory == AccessoryType.BlueSpikes)
                {
                    using (var br = new SolidBrush(skin.Primary))
                    {
                        PointF[] s1 = { new PointF(-10, -24), new PointF(-44, -36), new PointF(-24, -4) };
                        PointF[] s2 = { new PointF(-2, -28), new PointF(-36, -54), new PointF(-12, -18) };
                        PointF[] s3 = { new PointF(12, -26), new PointF(-10, -56), new PointF(22, -16) };
                        g.FillPolygon(br, s1); g.DrawPolygon(outPen, s1);
                        g.FillPolygon(br, s2); g.DrawPolygon(outPen, s2);
                        g.FillPolygon(br, s3); g.DrawPolygon(outPen, s3);
                    }
                }
                else if (skin.Accessory == AccessoryType.CatEars)
                {
                    using (var br = new SolidBrush(skin.Primary))
                    using (var inner = new SolidBrush(Color.FromArgb(255, 165, 205)))
                    {
                        PointF[] l = { new PointF(-27, -14), new PointF(-31, -46), new PointF(-6, -26) };
                        PointF[] r = { new PointF(27, -14), new PointF(31, -46), new PointF(6, -26) };
                        g.FillPolygon(br, l); g.DrawPolygon(outPen, l);
                        g.FillPolygon(br, r); g.DrawPolygon(outPen, r);
                        g.FillPolygon(inner, new[] { new PointF(-23, -18), new PointF(-26, -37), new PointF(-11, -24) });
                        g.FillPolygon(inner, new[] { new PointF(23, -18), new PointF(26, -37), new PointF(11, -24) });
                    }
                }
                else if (skin.Accessory == AccessoryType.BunnyEars)
                {
                    float w = (float)Math.Sin(beatPhase) * 6f;
                    using (var br = new SolidBrush(skin.Primary))
                    using (var inner = new SolidBrush(Color.FromArgb(255, 196, 220)))
                    using (var e1 = UiTheme.RoundPath(new RectangleF(-22, -66 + w * 0.3f, 15, 42), 7))
                    using (var e2 = UiTheme.RoundPath(new RectangleF(7, -66 - w * 0.3f, 15, 42), 7))
                    {
                        g.FillPath(br, e1); g.DrawPath(outPen, e1);
                        g.FillPath(br, e2); g.DrawPath(outPen, e2);
                        g.FillEllipse(inner, -18, -58 + w * 0.3f, 7, 26);
                        g.FillEllipse(inner, 11, -58 - w * 0.3f, 7, 26);
                    }
                }
                else if (skin.Accessory == AccessoryType.HeroTunicHat)
                {
                    // Pointed elf ears
                    using (var earBr = new SolidBrush(Color.FromArgb(250, 214, 178)))
                    {
                        PointF[] le = { new PointF(-28, -4), new PointF(-44, -12), new PointF(-26, 8) };
                        PointF[] re = { new PointF(28, -4), new PointF(44, -12), new PointF(26, 8) };
                        g.FillPolygon(earBr, le); g.DrawPolygon(outPen, le);
                        g.FillPolygon(earBr, re); g.DrawPolygon(outPen, re);
                    }
                }
            }
        }

        private static void DrawFrontAccessory(Graphics g, Skin skin, float beatPhase)
        {
            using (var outPen = new Pen(InkOutline, 3.2f))
            {
                switch (skin.Accessory)
                {
                    case AccessoryType.RedCap:
                    case AccessoryType.TrainerCap:
                        using (var br = new LinearGradientBrush(new RectangleF(-34, -40, 74, 30), Lighten(skin.Primary, 16), Darken(skin.Primary, 18), 90f))
                        {
                            using (var dome = new GraphicsPath())
                            {
                                dome.AddArc(-33, -40, 66, 42, 180, 180);
                                dome.CloseFigure();
                                g.FillPath(br, dome);
                                g.DrawPath(outPen, dome);
                            }
                            using (var brim = UiTheme.RoundPath(new RectangleF(-12, -23, 50, 10), 5))
                            {
                                g.FillPath(br, brim);
                                g.DrawPath(outPen, brim);
                            }
                        }
                        using (var badge = new SolidBrush(Color.White))
                        {
                            g.FillEllipse(badge, -10, -35, 20, 14);
                            g.DrawEllipse(outPen, -10, -35, 20, 14);
                        }
                        if (skin.Id == "plumber-hero")
                        {
                            // Classic hero mustache!
                            using (var stache = new SolidBrush(Color.FromArgb(62, 34, 18)))
                            {
                                g.FillEllipse(stache, -17, 6, 17, 9);
                                g.FillEllipse(stache, 0, 6, 17, 9);
                            }
                        }
                        break;

                    case AccessoryType.HeroTunicHat:
                        // Golden swept bangs
                        using (var hair = new SolidBrush(Color.FromArgb(250, 210, 65)))
                        {
                            PointF[] bangs = { new PointF(-28, -16), new PointF(-12, -6), new PointF(-4, -18), new PointF(8, -5), new PointF(28, -16), new PointF(24, -28), new PointF(-24, -28) };
                            g.FillPolygon(hair, bangs);
                            g.DrawPolygon(outPen, bangs);
                        }
                        using (var cap = new SolidBrush(skin.Primary))
                        {
                            PointF[] hat = { new PointF(-28, -18), new PointF(28, -18), new PointF(46, -46), new PointF(6, -36) };
                            g.FillPolygon(cap, hat);
                            g.DrawPolygon(outPen, hat);
                        }
                        break;

                    case AccessoryType.SpartanVisor:
                    case AccessoryType.BountyHelmet:
                    case AccessoryType.SpaceVisor:
                    case AccessoryType.CyberVisor:
                        var vr = new RectangleF(-25, -14, 50, 22);
                        using (var vPath = UiTheme.RoundPath(vr, 10))
                        using (var vBr = new LinearGradientBrush(vr, Lighten(skin.Accent, 35), Darken(skin.Accent, 25), 35f))
                        {
                            g.FillPath(vBr, vPath);
                            using (var shine = new SolidBrush(Color.FromArgb(135, 255, 255, 255)))
                            {
                                g.FillPolygon(shine, new[] { new PointF(-18, -11), new PointF(-4, -11), new PointF(-12, 5), new PointF(-22, 5) });
                            }
                            g.DrawPath(outPen, vPath);
                        }
                        break;

                    case AccessoryType.Crown:
                        using (var br = new LinearGradientBrush(new RectangleF(-20, -48, 40, 26), Color.FromArgb(255, 240, 120), Color.FromArgb(245, 165, 20), 90f))
                        {
                            PointF[] pts =
                            {
                                new PointF(-20, -24), new PointF(-16, -44), new PointF(-6, -32),
                                new PointF(0, -48), new PointF(6, -32), new PointF(16, -44), new PointF(20, -24)
                            };
                            g.FillPolygon(br, pts);
                            g.DrawPolygon(outPen, pts);
                        }
                        break;

                    case AccessoryType.Headphones:
                        using (var band = new Pen(InkOutline, 10f)) g.DrawArc(band, -36, -36, 72, 66, 180, 180);
                        using (var bandIn = new Pen(skin.Secondary, 5f)) g.DrawArc(bandIn, -36, -36, 72, 66, 180, 180);
                        using (var cup = new SolidBrush(skin.Accent))
                        using (var c1 = UiTheme.RoundPath(new RectangleF(-39, -13, 12, 26), 6))
                        using (var c2 = UiTheme.RoundPath(new RectangleF(27, -13, 12, 26), 6))
                        {
                            g.FillPath(cup, c1); g.DrawPath(outPen, c1);
                            g.FillPath(cup, c2); g.DrawPath(outPen, c2);
                        }
                        break;

                    case AccessoryType.NinjaBand:
                        using (var br = new SolidBrush(skin.Accent))
                        {
                            var bandR = new RectangleF(-32, -22, 64, 11);
                            g.FillRectangle(br, bandR);
                            g.DrawRectangle(outPen, bandR.X, bandR.Y, bandR.Width, bandR.Height);
                            float sway = (float)Math.Sin(beatPhase * 2f) * 9f;
                            PointF[] tail = { new PointF(28, -19), new PointF(52, -26 + sway), new PointF(49, -12 + sway) };
                            g.FillPolygon(br, tail);
                            g.DrawPolygon(outPen, tail);
                        }
                        break;

                    case AccessoryType.Shades:
                        using (var br = new SolidBrush(Color.FromArgb(18, 22, 42)))
                        using (var l1 = UiTheme.RoundPath(new RectangleF(-26, -12, 23, 16), 5))
                        using (var l2 = UiTheme.RoundPath(new RectangleF(3, -12, 23, 16), 5))
                        {
                            g.FillPath(br, l1); g.DrawPath(outPen, l1);
                            g.FillPath(br, l2); g.DrawPath(outPen, l2);
                            g.FillRectangle(br, -4, -7, 8, 5);
                            using (var gl = new Pen(Color.FromArgb(140, 255, 255, 255), 2.5f))
                            {
                                g.DrawLine(gl, -21, -8, -13, -1);
                                g.DrawLine(gl, 8, -8, 16, -1);
                            }
                        }
                        break;

                    case AccessoryType.Halo:
                        using (var penOut = new Pen(InkOutline, 7f)) g.DrawEllipse(penOut, -21, -48, 42, 12);
                        using (var penIn = new Pen(Color.FromArgb(255, 244, 140), 3.6f)) g.DrawEllipse(penIn, -21, -48, 42, 12);
                        break;

                    case AccessoryType.KnightPlume:
                        using (var br = new SolidBrush(skin.Accent))
                        using (var plume = UiTheme.RoundPath(new RectangleF(-9, -54, 18, 30), 9))
                        {
                            g.FillPath(br, plume);
                            g.DrawPath(outPen, plume);
                        }
                        break;

                    case AccessoryType.TentacleHair:
                        using (var br = new SolidBrush(skin.Primary))
                        using (var t1 = UiTheme.RoundPath(new RectangleF(-37, -26, 17, 36), 8))
                        using (var t2 = UiTheme.RoundPath(new RectangleF(20, -26, 17, 36), 8))
                        {
                            g.FillPath(br, t1); g.DrawPath(outPen, t1);
                            g.FillPath(br, t2); g.DrawPath(outPen, t2);
                        }
                        break;

                    case AccessoryType.PhantomMask:
                        using (var br = new SolidBrush(Color.White))
                        using (var mask = UiTheme.RoundPath(new RectangleF(-26, -13, 52, 17), 8))
                        {
                            g.FillPath(br, mask);
                            g.DrawPath(outPen, mask);
                        }
                        break;
                }
            }
        }

        private static void DrawExpressiveFace(Graphics g, FaceStyle face, Skin skin)
        {
            if (skin.Accessory == AccessoryType.SpartanVisor ||
                skin.Accessory == AccessoryType.SpaceVisor ||
                skin.Accessory == AccessoryType.BountyHelmet)
            {
                return;
            }

            // Expressive Anime / Arcade Eyes
            if (face == FaceStyle.Zen || face == FaceStyle.Chill)
            {
                using (var pen = new Pen(InkOutline, 3.6f))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    g.DrawArc(pen, -18, -8, 12, 10, 10, 160);
                    g.DrawArc(pen, 6, -8, 12, 10, 10, 160);
                }
            }
            else if (face == FaceStyle.Dizzy || face == FaceStyle.Chaotic)
            {
                using (var pen = new Pen(InkOutline, 3.6f))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, -16, -9, -7, 0); g.DrawLine(pen, -7, -9, -16, 0);
                    g.DrawLine(pen, 7, -9, 16, 0); g.DrawLine(pen, 16, -9, 7, 0);
                }
            }
            else
            {
                DrawDetailedEye(g, -12f, -4f, skin.Accent);
                if (face == FaceStyle.Wink)
                {
                    using (var pen = new Pen(InkOutline, 3.6f))
                    {
                        pen.StartCap = pen.EndCap = LineCap.Round;
                        g.DrawArc(pen, 6, -8, 12, 10, 190, 160);
                    }
                }
                else
                {
                    DrawDetailedEye(g, 12f, -4f, skin.Accent);
                }

                // Expressive Eyebrows!
                using (var browPen = new Pen(InkOutline, 3.2f))
                {
                    browPen.StartCap = browPen.EndCap = LineCap.Round;
                    float tilt = (face == FaceStyle.Hype || face == FaceStyle.Cool) ? 3.5f : (face == FaceStyle.Shock ? -3f : 0f);
                    g.DrawLine(browPen, -19, -15 - tilt * 0.5f, -6, -15 + tilt);
                    g.DrawLine(browPen, 6, -15 + tilt, 19, -15 - tilt * 0.5f);
                }
            }

            // Mouth
            using (var pen = new Pen(InkOutline, 3.2f))
            using (var darkBr = new SolidBrush(InkOutline))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                if (face == FaceStyle.Hype || face == FaceStyle.Chaotic)
                {
                    g.FillPie(darkBr, -9, 4, 18, 16, 0, 180);
                    using (var tongue = new SolidBrush(Color.FromArgb(255, 110, 145)))
                    {
                        g.FillEllipse(tongue, -4, 12, 8, 6);
                    }
                }
                else if (face == FaceStyle.Shock)
                {
                    g.FillEllipse(darkBr, -5.5f, 7, 11, 11);
                }
                else if (face == FaceStyle.Cool)
                {
                    g.DrawBezier(pen, -8, 11, -2, 14, 6, 12, 10, 7);
                }
                else
                {
                    g.DrawArc(pen, -8, 5, 16, 12, 15, 150);
                }
            }

            // Soft cheeks
            using (var blush = new SolidBrush(Color.FromArgb(75, 255, 105, 155)))
            {
                g.FillEllipse(blush, -24, 3, 10, 6);
                g.FillEllipse(blush, 14, 3, 10, 6);
            }
        }

        private static void DrawDetailedEye(Graphics g, float cx, float cy, Color irisColor)
        {
            var r = new RectangleF(cx - 6.5f, cy - 8f, 13f, 15.5f);
            using (var wBr = new SolidBrush(Color.White))
            using (var outPen = new Pen(InkOutline, 2.4f))
            {
                g.FillEllipse(wBr, r);
                g.DrawEllipse(outPen, r);
            }
            using (var iris = new SolidBrush(Darken(irisColor, 15)))
            using (var pupil = new SolidBrush(InkOutline))
            using (var hi = new SolidBrush(Color.White))
            {
                g.FillEllipse(iris, cx - 4.2f, cy - 4.8f, 8.4f, 10f);
                g.FillEllipse(pupil, cx - 2.6f, cy - 2.6f, 5.2f, 6.2f);
                g.FillEllipse(hi, cx - 3.6f, cy - 5.2f, 3.6f, 3.6f);
                g.FillEllipse(hi, cx + 1.2f, cy + 1.6f, 2f, 2f);
            }
        }

        private static Color GetShoeColor(Skin skin)
        {
            if (skin.Id == "plumber-hero") return Color.FromArgb(135, 72, 34);
            if (skin.Id == "blue-speedster") return Color.FromArgb(235, 36, 56);
            if (skin.Id == "hylian-hero") return Color.FromArgb(128, 70, 32);
            return skin.Secondary;
        }

        private static Color GetGloveColor(Skin skin)
        {
            if (skin.Id == "plumber-hero" || skin.Id == "blue-speedster" || skin.Id == "monster-tamer")
                return Color.FromArgb(248, 250, 255);
            return Lighten(skin.Accent, 10);
        }

        private static Color Lighten(Color c, int amt)
        {
            return Color.FromArgb(c.A, Math.Min(255, c.R + amt), Math.Min(255, c.G + amt), Math.Min(255, c.B + amt));
        }

        private static Color Darken(Color c, int amt)
        {
            return Color.FromArgb(c.A, Math.Max(0, c.R - amt), Math.Max(0, c.G - amt), Math.Max(0, c.B - amt));
        }
    }
}
