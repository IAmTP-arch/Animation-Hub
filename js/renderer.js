const TAU = Math.PI * 2;

function lerp(a, b, t) {
  return a + (b - a) * t;
}

export class StageRenderer {
  constructor(canvas) {
    this.canvas = canvas;
    this.ctx = canvas.getContext('2d');
    this.width = 800;
    this.height = 500;

    this.particles = [];
    this.trails = [];
    this.smoothedPose = null;

    this.resize();
    window.addEventListener('resize', () => this.resize());
  }

  resize() {
    const rect = this.canvas.parentElement.getBoundingClientRect();
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    this.width = Math.max(320, Math.floor(rect.width));
    this.height = Math.max(320, Math.floor(rect.height));
    this.canvas.width = Math.floor(this.width * dpr);
    this.canvas.height = Math.floor(this.height * dpr);
    this.ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  }

  spawnBurst(x, y, colors, count = 18) {
    for (let i = 0; i < count; i++) {
      const angle = (TAU * i) / count + (Math.random() - 0.5) * 0.5;
      const speed = 1.8 + Math.random() * 5.2;
      this.particles.push({
        x,
        y,
        vx: Math.cos(angle) * speed,
        vy: Math.sin(angle) * speed - 1.5,
        size: 3.5 + Math.random() * 5.5,
        color: colors[Math.floor(Math.random() * colors.length)],
        life: 1,
        decay: 0.015 + Math.random() * 0.02,
        shape: Math.random() > 0.45 ? 'circle' : 'pill',
        rot: Math.random() * TAU
      });
    }
    if (this.particles.length > 260) {
      this.particles.splice(0, this.particles.length - 260);
    }
  }

  blendPose(target, smoothFactor) {
    if (!this.smoothedPose) {
      this.smoothedPose = { ...target };
      return this.smoothedPose;
    }
    const alpha = 1 - Math.min(0.95, Math.max(0.05, smoothFactor));
    const keys = [
      'x', 'y', 'rot', 'torsoTilt', 'headTilt', 'headBob',
      'lArm', 'rArm', 'lForearm', 'rForearm',
      'lLeg', 'rLeg', 'lKnee', 'rKnee', 'squashX', 'squashY'
    ];
    for (const k of keys) {
      this.smoothedPose[k] = lerp(this.smoothedPose[k], target[k], alpha);
    }
    this.smoothedPose.face = target.face;
    this.smoothedPose.burst = target.burst;
    return this.smoothedPose;
  }

  render(state, metrics, beatPhase, beatPulse, dt) {
    const { ctx, width, height } = this;
    const { skin, emote, theme, settings } = state;

    ctx.save();

    // Camera beat zoom & chaos shake
    const camZoom = settings.fxCameraKick ? 1 + metrics.bass * 0.055 + beatPulse * 0.02 : 1;
    const chaosNorm = settings.chaos / 100;
    const shakeAmt = chaosNorm * (metrics.bass * 8 + beatPulse * 4);
    const shakeX = (Math.random() - 0.5) * shakeAmt;
    const shakeY = (Math.random() - 0.5) * shakeAmt;

    ctx.translate(width / 2 + shakeX, height / 2 + shakeY);
    ctx.scale(camZoom, camZoom);
    ctx.translate(-width / 2, -height / 2);

    // 1. Background gradient
    const bgGrad = ctx.createLinearGradient(0, 0, 0, height);
    bgGrad.addColorStop(0, theme.top);
    bgGrad.addColorStop(0.55, theme.mid);
    bgGrad.addColorStop(1, theme.bottom);
    ctx.fillStyle = bgGrad;
    ctx.fillRect(-40, -40, width + 80, height + 80);

    // 2. Spotlights
    if (settings.fxLights) {
      this.drawSpotlights(theme, beatPhase, metrics.overall);
    }

    // 3. Stage Floor
    const floorY = height * 0.78;
    this.drawFloor(theme, floorY, beatPulse, metrics.bass);

    // 4. Audio-reactive Beat Ring
    if (settings.fxVisualizer) {
      this.drawBeatRing(width / 2, height * 0.48, metrics, skin, beatPhase);
    }

    // 5. Evaluate primary pose + chaos modifiers
    const rawPose = emote.pose(beatPhase, metrics.bass);
    const bounceMult = 0.4 + (settings.bounce / 100) * 1.1;
    const modPose = {
      ...rawPose,
      y: rawPose.y * bounceMult,
      squashX: 1 + (rawPose.squashX - 1) * bounceMult,
      squashY: 1 + (rawPose.squashY - 1) * bounceMult
    };

    if (chaosNorm > 0.02) {
      const t = performance.now() * 0.015;
      modPose.lArm += Math.sin(t * 2.1) * chaosNorm * 0.9;
      modPose.rArm += Math.cos(t * 2.4) * chaosNorm * 0.9;
      modPose.torsoTilt += Math.sin(t * 1.6) * chaosNorm * 0.22;
      modPose.headTilt += Math.cos(t * 2.9) * chaosNorm * 0.26;
      modPose.x += Math.sin(t * 1.3) * chaosNorm * 18;
    }

    const mainPose = this.blendPose(modPose, settings.smooth / 100);

    // 6. Motion Trails
    if (settings.fxTrails) {
      this.trails.push({
        x: width / 2 + mainPose.x,
        y: floorY - 70 + mainPose.y,
        color: skin.glow,
        life: 0.55,
        radius: 34 * settings.scale
      });
      if (this.trails.length > 16) this.trails.shift();
      this.drawTrails(dt);
    } else {
      this.trails.length = 0;
    }

    // 7. Squad of Dancers (1 to 5)
    const squad = settings.squad;
    const offsets = this.getSquadLayout(squad, width);

    for (let i = 0; i < offsets.length; i++) {
      const slot = offsets[i];
      const isCenter = slot.isCenter;
      const pose = isCenter
        ? mainPose
        : emote.pose(beatPhase - slot.phaseDelay, metrics.bass);

      const cx = width / 2 + slot.dx + pose.x * slot.scale;
      const cy = floorY - 68 * settings.scale * slot.scale + pose.y * slot.scale;

      // Floor shadow
      ctx.save();
      const shadowScale = Math.max(0.35, 1 - Math.abs(pose.y) / 180);
      ctx.fillStyle = 'rgba(0, 0, 0, 0.32)';
      ctx.beginPath();
      ctx.ellipse(
        width / 2 + slot.dx + pose.x * slot.scale,
        floorY + 6,
        42 * settings.scale * slot.scale * shadowScale,
        11 * settings.scale * slot.scale * shadowScale,
        0,
        0,
        TAU
      );
      ctx.fill();
      ctx.restore();

      ctx.save();
      ctx.translate(cx, cy);
      if (settings.fxMirror && i % 2 === 1) {
        ctx.scale(-1, 1);
      } else if (settings.fxMirror && squad === 1) {
        ctx.scale(-1, 1);
      }
      ctx.scale(settings.scale * slot.scale, settings.scale * slot.scale);
      this.drawCharacter(skin, pose, beatPhase, metrics.bass);
      ctx.restore();
    }

    // 8. Particle Bursts
    if (settings.fxParticles) {
      if ((mainPose.burst && Math.random() < 0.35) || (metrics.bass > 0.72 && Math.random() < 0.25)) {
        this.spawnBurst(
          width / 2 + mainPose.x,
          floorY - 95 + mainPose.y,
          skin.particles,
          6 + Math.floor(chaosNorm * 10)
        );
      }
      this.updateAndDrawParticles(dt);
    } else {
      this.particles.length = 0;
    }

    ctx.restore();
  }

  getSquadLayout(squad, width) {
    const spread = Math.min(130, width * 0.18);
    if (squad === 1) return [{ dx: 0, scale: 1, phaseDelay: 0, isCenter: true }];
    if (squad === 2) {
      return [
        { dx: -spread * 0.7, scale: 0.92, phaseDelay: 0.4, isCenter: false },
        { dx: spread * 0.7, scale: 1, phaseDelay: 0, isCenter: true }
      ];
    }
    if (squad === 3) {
      return [
        { dx: -spread, scale: 0.82, phaseDelay: 0.5, isCenter: false },
        { dx: spread, scale: 0.82, phaseDelay: 0.5, isCenter: false },
        { dx: 0, scale: 1, phaseDelay: 0, isCenter: true }
      ];
    }
    if (squad === 4) {
      return [
        { dx: -spread * 1.4, scale: 0.76, phaseDelay: 0.9, isCenter: false },
        { dx: spread * 1.4, scale: 0.76, phaseDelay: 0.9, isCenter: false },
        { dx: -spread * 0.55, scale: 0.92, phaseDelay: 0.35, isCenter: false },
        { dx: spread * 0.55, scale: 1, phaseDelay: 0, isCenter: true }
      ];
    }
    return [
      { dx: -spread * 1.6, scale: 0.7, phaseDelay: 1.0, isCenter: false },
      { dx: spread * 1.6, scale: 0.7, phaseDelay: 1.0, isCenter: false },
      { dx: -spread * 0.82, scale: 0.84, phaseDelay: 0.5, isCenter: false },
      { dx: spread * 0.82, scale: 0.84, phaseDelay: 0.5, isCenter: false },
      { dx: 0, scale: 1, phaseDelay: 0, isCenter: true }
    ];
  }

  drawSpotlights(theme, beatPhase, energy) {
    const { ctx, width, height } = this;
    ctx.save();
    ctx.globalCompositeOperation = 'screen';
    for (let i = 0; i < 3; i++) {
      const originX = width * (0.2 + i * 0.3);
      const sway = Math.sin(beatPhase * 0.35 + i * 2.1) * (width * 0.2);
      const grad = ctx.createLinearGradient(originX, 0, originX + sway, height * 0.85);
      grad.addColorStop(0, `${theme.lights[i % theme.lights.length]}44`);
      grad.addColorStop(1, 'rgba(0,0,0,0)');

      ctx.fillStyle = grad;
      ctx.beginPath();
      ctx.moveTo(originX - 18, -10);
      ctx.lineTo(originX + 18, -10);
      ctx.lineTo(originX + sway + 120 + energy * 45, height);
      ctx.lineTo(originX + sway - 120 - energy * 45, height);
      ctx.closePath();
      ctx.fill();
    }
    ctx.restore();
  }

  drawFloor(theme, floorY, beatPulse, bass) {
    const { ctx, width, height } = this;
    ctx.save();
    const grad = ctx.createLinearGradient(0, floorY - 12, 0, height);
    grad.addColorStop(0, theme.floor);
    grad.addColorStop(1, 'rgba(5, 7, 18, 0.88)');
    ctx.fillStyle = grad;
    ctx.fillRect(0, floorY, width, height - floorY);

    // Smooth glowing horizon line
    ctx.strokeStyle = theme.lights[0];
    ctx.globalAlpha = 0.35 + beatPulse * 0.35 + bass * 0.2;
    ctx.lineWidth = 2.5;
    ctx.beginPath();
    ctx.moveTo(0, floorY);
    ctx.lineTo(width, floorY);
    ctx.stroke();

    // Soft center stage glow pad
    const padGrad = ctx.createRadialGradient(
      width / 2, floorY + 8, 12,
      width / 2, floorY + 8, width * 0.34
    );
    padGrad.addColorStop(0, `${theme.lights[1]}55`);
    padGrad.addColorStop(1, 'rgba(0,0,0,0)');
    ctx.globalAlpha = 0.65 + bass * 0.35;
    ctx.fillStyle = padGrad;
    ctx.beginPath();
    ctx.ellipse(width / 2, floorY + 10, width * 0.34, 42, 0, 0, TAU);
    ctx.fill();
    ctx.restore();
  }

  drawBeatRing(cx, cy, metrics, skin, beatPhase) {
    const { ctx } = this;
    const bars = 40;
    const baseRadius = Math.min(this.width, this.height) * 0.24 + metrics.bass * 18;

    ctx.save();
    ctx.translate(cx, cy);
    ctx.rotate(beatPhase * 0.08);
    ctx.lineCap = 'round';

    for (let i = 0; i < bars; i++) {
      const angle = (TAU * i) / bars;
      const binVal = (metrics.bins[i % metrics.bins.length] || 0) / 255;
      const len = 10 + binVal * 44;

      const x1 = Math.cos(angle) * baseRadius;
      const y1 = Math.sin(angle) * baseRadius;
      const x2 = Math.cos(angle) * (baseRadius + len);
      const y2 = Math.sin(angle) * (baseRadius + len);

      ctx.strokeStyle = i % 2 === 0 ? skin.primary : skin.secondary;
      ctx.globalAlpha = 0.32 + binVal * 0.55;
      ctx.lineWidth = 5;
      ctx.beginPath();
      ctx.moveTo(x1, y1);
      ctx.lineTo(x2, y2);
      ctx.stroke();
    }
    ctx.restore();
  }

  drawTrails(dt) {
    const { ctx } = this;
    for (let i = this.trails.length - 1; i >= 0; i--) {
      const tr = this.trails[i];
      tr.life -= dt * 2.2;
      if (tr.life <= 0) {
        this.trails.splice(i, 1);
        continue;
      }
      ctx.save();
      ctx.globalAlpha = tr.life * 0.3;
      const g = ctx.createRadialGradient(tr.x, tr.y, 4, tr.x, tr.y, tr.radius * 1.4);
      g.addColorStop(0, tr.color);
      g.addColorStop(1, 'rgba(0,0,0,0)');
      ctx.fillStyle = g;
      ctx.beginPath();
      ctx.arc(tr.x, tr.y, tr.radius * 1.4, 0, TAU);
      ctx.fill();
      ctx.restore();
    }
  }

  updateAndDrawParticles(dt) {
    const { ctx } = this;
    for (let i = this.particles.length - 1; i >= 0; i--) {
      const p = this.particles[i];
      p.x += p.vx * (dt * 60);
      p.y += p.vy * (dt * 60);
      p.vy += 0.08 * (dt * 60);
      p.life -= p.decay * (dt * 60);
      p.rot += 0.08;

      if (p.life <= 0) {
        this.particles.splice(i, 1);
        continue;
      }
      ctx.save();
      ctx.globalAlpha = Math.max(0, p.life);
      ctx.translate(p.x, p.y);
      ctx.rotate(p.rot);
      ctx.fillStyle = p.color;
      if (p.shape === 'circle') {
        ctx.beginPath();
        ctx.arc(0, 0, p.size, 0, TAU);
        ctx.fill();
      } else {
        ctx.beginPath();
        ctx.roundRect(-p.size, -p.size * 0.45, p.size * 2, p.size * 0.9, p.size * 0.45);
        ctx.fill();
      }
      ctx.restore();
    }
  }

  drawCharacter(skin, pose, beatPhase, bass) {
    const { ctx } = this;
    ctx.save();
    ctx.rotate(pose.rot);
    ctx.scale(pose.squashX, pose.squashY);

    // Optional RGB glitch aura for Chaos Glitch skin
    if (skin.accessory === 'glitch') {
      ctx.save();
      ctx.globalAlpha = 0.25;
      ctx.translate(Math.sin(beatPhase * 8) * 5, 0);
      this.drawBodyCore(skin, pose, beatPhase, true);
      ctx.restore();
    }

    this.drawBodyCore(skin, pose, beatPhase, false, bass);
    ctx.restore();
  }

  drawBodyCore(skin, pose, beatPhase, ghostOnly = false, bass = 0) {
    const { ctx } = this;
    ctx.lineCap = 'round';
    ctx.lineJoin = 'round';

    const hipY = 18;
    const shoulderY = -26;

    // Legs (smooth rounded capsules)
    this.drawLimb(-14, hipY, pose.lLeg, pose.lKnee, 30, 26, 13, skin.limbColor, skin.glow);
    this.drawLimb(14, hipY, pose.rLeg, pose.rKnee, 30, 26, 13, skin.limbColor, skin.glow);

    // Torso
    ctx.save();
    ctx.rotate(pose.torsoTilt);

    // Back Arms
    this.drawLimb(-24, shoulderY + 6, pose.lArm, pose.lForearm, 28, 24, 12, skin.limbColor, skin.glow);
    this.drawLimb(24, shoulderY + 6, pose.rArm, pose.rForearm, 28, 24, 12, skin.limbColor, skin.glow);

    // Body silhouette
    const bodyGrad = ctx.createLinearGradient(-28, -36, 28, 32);
    bodyGrad.addColorStop(0, skin.primary);
    bodyGrad.addColorStop(1, skin.secondary);

    ctx.shadowColor = skin.glow;
    ctx.shadowBlur = ghostOnly ? 0 : 18 + bass * 14;
    ctx.fillStyle = bodyGrad;

    if (skin.bodyShape === 'blob') {
      ctx.beginPath();
      ctx.ellipse(0, -2, 34, 38, 0, 0, TAU);
      ctx.fill();
    } else if (skin.bodyShape === 'bot') {
      ctx.beginPath();
      ctx.roundRect(-29, -34, 58, 62, 18);
      ctx.fill();
    } else if (skin.bodyShape === 'cloud') {
      ctx.beginPath();
      ctx.arc(-16, -6, 20, 0, TAU);
      ctx.arc(16, -6, 20, 0, TAU);
      ctx.arc(0, -18, 24, 0, TAU);
      ctx.arc(0, 8, 25, 0, TAU);
      ctx.fill();
    } else {
      ctx.beginPath();
      ctx.roundRect(-27, -34, 54, 62, 27);
      ctx.fill();
    }

    // Soft glossy belly highlight
    if (!ghostOnly) {
      ctx.shadowBlur = 0;
      ctx.fillStyle = 'rgba(255, 255, 255, 0.18)';
      ctx.beginPath();
      ctx.ellipse(-8, -14, 10, 16, -0.3, 0, TAU);
      ctx.fill();
    }

    // Head
    ctx.save();
    ctx.translate(0, -56 + pose.headBob * 0.5);
    ctx.rotate(pose.headTilt);

    const headGrad = ctx.createLinearGradient(-26, -26, 26, 26);
    headGrad.addColorStop(0, skin.primary);
    headGrad.addColorStop(1, skin.secondary);

    ctx.shadowColor = skin.glow;
    ctx.shadowBlur = ghostOnly ? 0 : 16;
    ctx.fillStyle = headGrad;
    ctx.beginPath();
    if (skin.bodyShape === 'bot') {
      ctx.roundRect(-30, -26, 60, 52, 20);
    } else {
      ctx.arc(0, 0, 30, 0, TAU);
    }
    ctx.fill();

    // Glossy head reflection
    ctx.shadowBlur = 0;
    ctx.fillStyle = 'rgba(255, 255, 255, 0.24)';
    ctx.beginPath();
    ctx.ellipse(-10, -13, 9, 5, -0.45, 0, TAU);
    ctx.fill();

    if (!ghostOnly) {
      this.drawAccessory(skin, beatPhase);
      this.drawFace(pose.face, skin);
    }

    ctx.restore(); // head
    ctx.restore(); // torso
  }

  drawLimb(x, y, angle1, angle2, len1, len2, thickness, color, glow) {
    const { ctx } = this;
    const jx = x + Math.sin(angle1) * len1;
    const jy = y + Math.cos(angle1) * len1;
    const ex = jx + Math.sin(angle1 + angle2) * len2;
    const ey = jy + Math.cos(angle1 + angle2) * len2;

    ctx.save();
    ctx.shadowColor = glow;
    ctx.shadowBlur = 10;
    ctx.strokeStyle = color;
    ctx.lineWidth = thickness;
    ctx.beginPath();
    ctx.moveTo(x, y);
    ctx.lineTo(jx, jy);
    ctx.lineTo(ex, ey);
    ctx.stroke();

    // Soft highlight stroke
    ctx.shadowBlur = 0;
    ctx.strokeStyle = 'rgba(255,255,255,0.22)';
    ctx.lineWidth = thickness * 0.28;
    ctx.beginPath();
    ctx.moveTo(x, y);
    ctx.lineTo(jx, jy);
    ctx.stroke();
    ctx.restore();
  }

  drawAccessory(skin, beatPhase) {
    const { ctx } = this;
    ctx.save();
    const acc = skin.accessory;

    if (acc === 'visor') {
      ctx.fillStyle = '#0c1026';
      ctx.beginPath();
      ctx.roundRect(-24, -10, 48, 17, 9);
      ctx.fill();
      ctx.strokeStyle = skin.accent;
      ctx.lineWidth = 2.5;
      ctx.stroke();
    } else if (acc === 'catEars' || acc === 'foxEars') {
      const tall = acc === 'foxEars' ? 28 : 22;
      ctx.fillStyle = skin.primary;
      for (const side of [-1, 1]) {
        ctx.beginPath();
        ctx.moveTo(side * 10, -24);
        ctx.quadraticCurveTo(side * 22, -24 - tall, side * 26, -12);
        ctx.closePath();
        ctx.fill();
      }
    } else if (acc === 'bunnyEars') {
      ctx.fillStyle = skin.primary;
      for (const side of [-1, 1]) {
        ctx.save();
        ctx.translate(side * 12, -26);
        ctx.rotate(side * (0.2 + Math.sin(beatPhase) * 0.14));
        ctx.beginPath();
        ctx.roundRect(-7, -34, 14, 36, 7);
        ctx.fill();
        ctx.fillStyle = skin.accent;
        ctx.beginPath();
        ctx.roundRect(-3.5, -28, 7, 24, 4);
        ctx.fill();
        ctx.restore();
      }
    } else if (acc === 'bearEars' || acc === 'slimeEars') {
      ctx.fillStyle = skin.secondary;
      for (const side of [-1, 1]) {
        ctx.beginPath();
        ctx.arc(side * 22, -22, 11, 0, TAU);
        ctx.fill();
      }
    } else if (acc === 'crown') {
      ctx.fillStyle = '#ffe066';
      ctx.beginPath();
      ctx.moveTo(-18, -24);
      ctx.lineTo(-14, -40);
      ctx.lineTo(-4, -30);
      ctx.lineTo(0, -44);
      ctx.lineTo(4, -30);
      ctx.lineTo(14, -40);
      ctx.lineTo(18, -24);
      ctx.closePath();
      ctx.fill();
    } else if (acc === 'antenna') {
      ctx.strokeStyle = skin.accent;
      ctx.lineWidth = 4;
      ctx.beginPath();
      ctx.moveTo(0, -26);
      ctx.lineTo(0, -42);
      ctx.stroke();
      ctx.fillStyle = '#ff5ca8';
      ctx.beginPath();
      ctx.arc(0, -45, 6, 0, TAU);
      ctx.fill();
    } else if (acc === 'headphones') {
      ctx.strokeStyle = '#1b1f3b';
      ctx.lineWidth = 6;
      ctx.beginPath();
      ctx.arc(0, -4, 32, Math.PI, 0);
      ctx.stroke();
      ctx.fillStyle = skin.secondary;
      ctx.beginPath();
      ctx.roundRect(-36, -12, 10, 24, 5);
      ctx.roundRect(26, -12, 10, 24, 5);
      ctx.fill();
    } else if (acc === 'halo') {
      ctx.strokeStyle = '#fff59d';
      ctx.lineWidth = 4;
      ctx.beginPath();
      ctx.ellipse(0, -38, 19, 6, 0, 0, TAU);
      ctx.stroke();
    } else if (acc === 'helmet') {
      ctx.strokeStyle = 'rgba(255,255,255,0.55)';
      ctx.lineWidth = 3;
      ctx.beginPath();
      ctx.arc(0, 0, 34, 0, TAU);
      ctx.stroke();
    } else if (acc === 'shades') {
      ctx.fillStyle = '#101426';
      ctx.beginPath();
      ctx.roundRect(-24, -10, 21, 14, 6);
      ctx.roundRect(3, -10, 21, 14, 6);
      ctx.fill();
      ctx.strokeStyle = '#101426';
      ctx.lineWidth = 3;
      ctx.beginPath();
      ctx.moveTo(-3, -4);
      ctx.lineTo(3, -4);
      ctx.stroke();
    } else if (acc === 'sharkFin') {
      ctx.fillStyle = skin.primary;
      ctx.beginPath();
      ctx.moveTo(-8, -26);
      ctx.quadraticCurveTo(4, -52, 14, -24);
      ctx.closePath();
      ctx.fill();
    } else if (acc === 'sakura') {
      ctx.fillStyle = '#ff5ca8';
      for (let i = 0; i < 5; i++) {
        const a = (TAU * i) / 5 + beatPhase * 0.2;
        ctx.beginPath();
        ctx.arc(16 + Math.cos(a) * 6, -24 + Math.sin(a) * 6, 4.5, 0, TAU);
        ctx.fill();
      }
      ctx.fillStyle = '#ffe066';
      ctx.beginPath();
      ctx.arc(16, -24, 3.5, 0, TAU);
      ctx.fill();
    } else if (acc === 'disco') {
      ctx.strokeStyle = 'rgba(255,255,255,0.45)';
      ctx.lineWidth = 1.5;
      for (let i = -20; i <= 20; i += 10) {
        ctx.beginPath();
        ctx.moveTo(-26, i);
        ctx.lineTo(26, i);
        ctx.stroke();
      }
    } else if (acc === 'knight') {
      ctx.fillStyle = skin.secondary;
      ctx.beginPath();
      ctx.moveTo(0, -26);
      ctx.quadraticCurveTo(14, -46, 0, -48);
      ctx.quadraticCurveTo(-14, -46, 0, -26);
      ctx.fill();
    } else if (acc === 'flame') {
      ctx.fillStyle = '#ffd166';
      ctx.beginPath();
      ctx.moveTo(-12, -25);
      ctx.quadraticCurveTo(0, -50 - Math.sin(beatPhase * 3) * 6, 12, -25);
      ctx.fill();
    } else if (acc === 'jelly') {
      ctx.strokeStyle = skin.accent;
      ctx.lineWidth = 3;
      for (let i = -16; i <= 16; i += 8) {
        ctx.beginPath();
        ctx.moveTo(i, 24);
        ctx.quadraticCurveTo(i + Math.sin(beatPhase * 2 + i) * 6, 36, i, 46);
        ctx.stroke();
      }
    } else if (acc === 'cloudPuffs') {
      ctx.fillStyle = '#ffffff';
      ctx.beginPath();
      ctx.arc(-18, -22, 10, 0, TAU);
      ctx.arc(0, -28, 12, 0, TAU);
      ctx.arc(18, -22, 10, 0, TAU);
      ctx.fill();
    }

    ctx.restore();
  }

  drawFace(face, skin) {
    const { ctx } = this;
    const dark = '#121528';
    const eyeColor = skin.accessory === 'visor' ? '#5ce1e6' : dark;

    ctx.save();
    ctx.strokeStyle = eyeColor;
    ctx.fillStyle = eyeColor;
    ctx.lineWidth = 3.2;

    if (face === 'zen' || face === 'chill') {
      // Relaxed closed arcs
      ctx.beginPath();
      ctx.arc(-10, -2, 5, 0, Math.PI);
      ctx.stroke();
      ctx.beginPath();
      ctx.arc(10, -2, 5, 0, Math.PI);
      ctx.stroke();
    } else if (face === 'wink') {
      ctx.beginPath();
      ctx.arc(-10, -3, 4.2, 0, TAU);
      ctx.fill();
      ctx.beginPath();
      ctx.arc(10, -2, 5, Math.PI, 0);
      ctx.stroke();
    } else if (face === 'dizzy' || face === 'chaotic') {
      for (const sx of [-10, 10]) {
        ctx.beginPath();
        ctx.moveTo(sx - 4, -7);
        ctx.lineTo(sx + 4, 1);
        ctx.moveTo(sx + 4, -7);
        ctx.lineTo(sx - 4, 1);
        ctx.stroke();
      }
    } else if (face === 'shock') {
      ctx.beginPath();
      ctx.arc(-10, -3, 5.2, 0, TAU);
      ctx.arc(10, -3, 5.2, 0, TAU);
      ctx.fill();
    } else {
      // Happy / Hype / Cool glossy eyes
      ctx.beginPath();
      ctx.arc(-10, -3, 4.3, 0, TAU);
      ctx.arc(10, -3, 4.3, 0, TAU);
      ctx.fill();
      ctx.fillStyle = '#ffffff';
      ctx.beginPath();
      ctx.arc(-11.5, -4.5, 1.5, 0, TAU);
      ctx.arc(8.5, -4.5, 1.5, 0, TAU);
      ctx.fill();
    }

    // Mouth
    ctx.strokeStyle = dark;
    ctx.fillStyle = dark;
    ctx.beginPath();
    if (face === 'hype' || face === 'chaotic') {
      ctx.arc(0, 7, 7, 0, Math.PI);
      ctx.fill();
    } else if (face === 'shock') {
      ctx.arc(0, 9, 4.5, 0, TAU);
      ctx.stroke();
    } else if (face === 'cool') {
      ctx.moveTo(-7, 9);
      ctx.quadraticCurveTo(2, 12, 9, 6);
      ctx.stroke();
    } else {
      ctx.arc(0, 6, 6, 0.15 * Math.PI, 0.85 * Math.PI);
      ctx.stroke();
    }

    // Rosy cheeks
    ctx.fillStyle = 'rgba(255, 110, 160, 0.32)';
    ctx.beginPath();
    ctx.ellipse(-17, 5, 5, 3, 0, 0, TAU);
    ctx.ellipse(17, 5, 5, 3, 0, 0, TAU);
    ctx.fill();

    ctx.restore();
  }
}
