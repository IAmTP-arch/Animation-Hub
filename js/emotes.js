const TAU = Math.PI * 2;
const sin = Math.sin;
const cos = Math.cos;
const abs = Math.abs;

export const EMOTE_CATEGORIES = ['All', 'Dance', 'Chaos', 'Acrobatic', 'Vibe', 'Wild'];

function makePose(overrides = {}) {
  return {
    x: 0,
    y: 0,
    rot: 0,
    torsoTilt: 0,
    headTilt: 0,
    headBob: 0,
    lArm: -0.5,
    rArm: 0.5,
    lForearm: -0.25,
    rForearm: 0.25,
    lLeg: -0.22,
    rLeg: 0.22,
    lKnee: 0.15,
    rKnee: -0.15,
    squashX: 1,
    squashY: 1,
    face: 'happy',
    burst: false,
    ...overrides
  };
}

// 50 distinct procedural emotes synced to beat phase `p` (radians, TAU = 1 beat)
export const EMOTES = [
  // === DANCE (12) ===
  {
    id: 'beat-bounce',
    name: 'Beat Bounce',
    category: 'Dance',
    emoji: '🕺',
    pose: (p, e) => {
      const b = abs(sin(p * 0.5));
      return makePose({
        y: -b * 34 - e * 10,
        torsoTilt: sin(p * 0.5) * 0.14,
        headBob: -b * 8,
        lArm: -1.1 + sin(p) * 0.65,
        rArm: 1.1 + sin(p) * 0.65,
        lLeg: -0.26 - b * 0.18,
        rLeg: 0.26 + b * 0.18,
        squashX: 1 + (1 - b) * 0.16,
        squashY: 1 - (1 - b) * 0.14,
        face: 'happy'
      });
    }
  },
  {
    id: 'groove-sway',
    name: 'Groove Sway',
    category: 'Dance',
    emoji: '🎶',
    pose: (p) => makePose({
      x: sin(p * 0.5) * 44,
      y: -abs(cos(p * 0.5)) * 18,
      torsoTilt: sin(p * 0.5) * 0.28,
      headTilt: -sin(p * 0.5) * 0.2,
      lArm: -1.4 + sin(p * 0.5) * 0.8,
      rArm: 1.4 + sin(p * 0.5) * 0.8,
      lForearm: sin(p) * 0.7,
      rForearm: -sin(p) * 0.7,
      lLeg: -0.2 + sin(p * 0.5) * 0.3,
      rLeg: 0.2 + sin(p * 0.5) * 0.3,
      face: 'cool'
    })
  },
  {
    id: 'disco-point',
    name: 'Disco Point',
    category: 'Dance',
    emoji: '🪩',
    pose: (p) => {
      const s = sin(p * 0.5);
      return makePose({
        x: s * 22,
        y: -abs(sin(p)) * 16,
        torsoTilt: s * 0.22,
        lArm: s > 0 ? -2.45 : -0.4,
        rArm: s > 0 ? 0.4 : 2.45,
        lForearm: -0.1,
        rForearm: 0.1,
        lLeg: -0.35 + s * 0.2,
        rLeg: 0.35 + s * 0.2,
        face: 'wink',
        burst: abs(sin(p)) > 0.96
      });
    }
  },
  {
    id: 'moonwalk-slide',
    name: 'Moonwalk Slide',
    category: 'Dance',
    emoji: '🌙',
    pose: (p) => makePose({
      x: sin(p * 0.25) * 85,
      y: -abs(sin(p)) * 10,
      torsoTilt: -0.25 * Math.sign(cos(p * 0.25) || 1),
      lArm: -0.9 + sin(p) * 0.5,
      rArm: 0.9 - sin(p) * 0.5,
      lLeg: sin(p) * 0.65,
      rLeg: -sin(p) * 0.65,
      lKnee: abs(cos(p)) * 0.5,
      rKnee: -abs(sin(p)) * 0.5,
      face: 'cool'
    })
  },
  {
    id: 'shuffle-step',
    name: 'Shuffle Step',
    category: 'Dance',
    emoji: '👟',
    pose: (p) => makePose({
      x: sin(p * 0.5) * 38,
      y: -abs(sin(p)) * 26,
      torsoTilt: sin(p) * 0.14,
      lArm: -0.8 + cos(p) * 0.9,
      rArm: 0.8 + cos(p) * 0.9,
      lLeg: sin(p) * 0.85,
      rLeg: -sin(p) * 0.85,
      lKnee: 0.4,
      rKnee: -0.4,
      face: 'hype'
    })
  },
  {
    id: 'wave-arms',
    name: 'Wave Arms',
    category: 'Dance',
    emoji: '🌊',
    pose: (p) => makePose({
      y: -sin(p) * 14,
      torsoTilt: sin(p * 0.5) * 0.18,
      lArm: -1.55 + sin(p) * 0.7,
      rArm: 1.55 + sin(p - 1.2) * 0.7,
      lForearm: sin(p - 0.8) * 1.1,
      rForearm: sin(p - 2.0) * 1.1,
      lLeg: -0.28,
      rLeg: 0.28,
      face: 'chill'
    })
  },
  {
    id: 'robot-lock',
    name: 'Robot Lock',
    category: 'Dance',
    emoji: '🤖',
    pose: (p) => {
      const q = Math.round(sin(p * 0.5) * 2) / 2;
      const q2 = Math.round(cos(p) * 2) / 2;
      return makePose({
        x: q * 24,
        torsoTilt: q * 0.2,
        headTilt: -q2 * 0.28,
        lArm: -1.55 + q * 0.9,
        rArm: 1.55 - q2 * 0.9,
        lForearm: -1.2 * q2,
        rForearm: 1.2 * q,
        lLeg: -0.25 + q * 0.2,
        rLeg: 0.25 - q * 0.2,
        face: 'cool'
      });
    }
  },
  {
    id: 'salsa-spin',
    name: 'Salsa Spin',
    category: 'Dance',
    emoji: '💃',
    pose: (p) => makePose({
      x: sin(p * 0.5) * 35,
      y: -abs(sin(p)) * 18,
      torsoTilt: sin(p) * 0.25,
      lArm: -2.1 + sin(p) * 0.4,
      rArm: 1.2 + cos(p) * 0.6,
      lLeg: -0.4 + sin(p) * 0.45,
      rLeg: 0.4 - sin(p) * 0.45,
      squashX: 0.85 + abs(cos(p * 0.5)) * 0.25,
      face: 'happy'
    })
  },
  {
    id: 'hiphop-nod',
    name: 'Hip-Hop Nod',
    category: 'Dance',
    emoji: '🎤',
    pose: (p) => {
      const k = Math.pow(abs(sin(p * 0.5)), 2);
      return makePose({
        y: k * 18,
        torsoTilt: 0.16 * sin(p * 0.25),
        headBob: k * 16,
        headTilt: 0.15,
        lArm: -0.7 - k * 0.5,
        rArm: 1.3 + k * 0.4,
        lForearm: -0.9,
        rForearm: 0.9,
        lLeg: -0.32,
        rLeg: 0.32,
        squashX: 1 + k * 0.14,
        squashY: 1 - k * 0.12,
        face: 'cool'
      });
    }
  },
  {
    id: 'electric-slide',
    name: 'Electric Slide',
    category: 'Dance',
    emoji: '⚡',
    pose: (p) => makePose({
      x: sin(p * 0.5) * 65,
      y: -abs(cos(p)) * 16,
      torsoTilt: cos(p * 0.5) * 0.25,
      lArm: -1.6 + sin(p) * 0.5,
      rArm: 1.6 - sin(p) * 0.5,
      lLeg: -0.4 + cos(p) * 0.4,
      rLeg: 0.4 + cos(p) * 0.4,
      face: 'wink'
    })
  },
  {
    id: 'hype-pump',
    name: 'Hype Pump',
    category: 'Dance',
    emoji: '🔥',
    pose: (p) => {
      const b = abs(sin(p));
      return makePose({
        y: -b * 38,
        lArm: -2.4 + b * 0.7,
        rArm: 2.4 - b * 0.7,
        lForearm: -0.5,
        rForearm: 0.5,
        lLeg: -0.3 - b * 0.2,
        rLeg: 0.3 + b * 0.2,
        face: 'hype',
        burst: b > 0.95
      });
    }
  },
  {
    id: 'vogue-pose',
    name: 'Vogue Pose',
    category: 'Dance',
    emoji: '✨',
    pose: (p) => {
      const step = Math.floor((p / TAU) * 2) % 4;
      const poses = [
        { lArm: -2.4, rArm: 0.6, lForearm: 1.2, rForearm: -1.1, torsoTilt: -0.25, lLeg: -0.4, rLeg: 0.15 },
        { lArm: -0.6, rArm: 2.4, lForearm: 1.1, rForearm: -1.2, torsoTilt: 0.25, lLeg: -0.15, rLeg: 0.4 },
        { lArm: -1.8, rArm: 1.8, lForearm: 1.3, rForearm: -1.3, torsoTilt: 0, lLeg: -0.45, rLeg: 0.45 },
        { lArm: -2.6, rArm: 2.6, lForearm: 0.3, rForearm: -0.3, torsoTilt: 0.15, lLeg: -0.2, rLeg: 0.5 }
      ][step];
      return makePose({ ...poses, y: -12, face: 'wink' });
    }
  },

  // === CHAOS (10) ===
  {
    id: 'ragdoll-flail',
    name: 'Ragdoll Flail',
    category: 'Chaos',
    emoji: '🤪',
    pose: (p) => makePose({
      x: sin(p * 1.7) * 55,
      y: -abs(sin(p * 1.3)) * 55,
      rot: sin(p * 0.9) * 0.7,
      torsoTilt: sin(p * 2.1) * 0.5,
      headTilt: cos(p * 2.7) * 0.6,
      lArm: sin(p * 3.1) * 2.6,
      rArm: cos(p * 2.9) * 2.6,
      lForearm: sin(p * 4) * 1.4,
      rForearm: cos(p * 4) * 1.4,
      lLeg: sin(p * 2.5) * 1.1,
      rLeg: cos(p * 2.3) * 1.1,
      face: 'chaotic',
      burst: true
    })
  },
  {
    id: 'tornado-spin',
    name: 'Tornado Spin',
    category: 'Chaos',
    emoji: '🌪️',
    pose: (p) => makePose({
      x: sin(p * 0.5) * 70,
      y: -35 - sin(p * 2) * 22,
      rot: p * 1.5,
      lArm: -1.7,
      rArm: 1.7,
      lLeg: -0.5,
      rLeg: 0.5,
      squashX: 0.78 + abs(sin(p * 3)) * 0.4,
      face: 'dizzy',
      burst: true
    })
  },
  {
    id: 'gravity-glitch',
    name: 'Gravity Glitch',
    category: 'Chaos',
    emoji: '👾',
    pose: (p) => {
      const flip = sin(p * 0.5) > 0 ? 0 : Math.PI;
      return makePose({
        x: sin(p * 5) * 14,
        y: -45 + cos(p * 0.5) * 35,
        rot: flip + sin(p * 4) * 0.15,
        lArm: -2.2 + sin(p * 4) * 0.6,
        rArm: 2.2 - cos(p * 4) * 0.6,
        lLeg: sin(p * 3) * 0.6,
        rLeg: -sin(p * 3) * 0.6,
        face: 'shock'
      });
    }
  },
  {
    id: 'hyper-vibrate',
    name: 'Hyper Vibrate',
    category: 'Chaos',
    emoji: '📳',
    pose: (p) => makePose({
      x: sin(p * 12) * 16,
      y: -20 + cos(p * 11) * 14,
      torsoTilt: sin(p * 10) * 0.16,
      lArm: -1.9 + sin(p * 9) * 0.7,
      rArm: 1.9 + cos(p * 9) * 0.7,
      lLeg: -0.35 + sin(p * 8) * 0.3,
      rLeg: 0.35 - sin(p * 8) * 0.3,
      squashX: 1 + sin(p * 12) * 0.18,
      squashY: 1 - sin(p * 12) * 0.18,
      face: 'chaotic'
    })
  },
  {
    id: 'noodle-arms',
    name: 'Noodle Arms',
    category: 'Chaos',
    emoji: '🍜',
    pose: (p) => makePose({
      x: sin(p * 0.5) * 28,
      y: -abs(sin(p)) * 18,
      torsoTilt: sin(p * 0.5) * 0.32,
      lArm: -1.6 + sin(p * 2) * 1.3,
      rArm: 1.6 + cos(p * 2) * 1.3,
      lForearm: sin(p * 3.5) * 1.8,
      rForearm: cos(p * 3.5) * 1.8,
      lLeg: -0.25,
      rLeg: 0.25,
      face: 'dizzy'
    })
  },
  {
    id: 'boing-frenzy',
    name: 'Boing Frenzy',
    category: 'Chaos',
    emoji: '🦘',
    pose: (p) => {
      const b = abs(sin(p));
      return makePose({
        x: sin(p * 0.5) * 60,
        y: -b * 90,
        lArm: -2.4 * b - 0.3,
        rArm: 2.4 * b + 0.3,
        lLeg: -0.2 - b * 0.6,
        rLeg: 0.2 + b * 0.6,
        squashX: 1.38 - b * 0.6,
        squashY: 0.68 + b * 0.62,
        face: 'hype',
        burst: b < 0.12
      });
    }
  },
  {
    id: 'headbang-turbo',
    name: 'Headbang Turbo',
    category: 'Chaos',
    emoji: '🤘',
    pose: (p) => {
      const h = sin(p * 2);
      return makePose({
        y: h * 14,
        torsoTilt: h * 0.38,
        headTilt: h * 0.65,
        headBob: h * 18,
        lArm: -2.3,
        rArm: 2.3,
        lForearm: -0.6,
        rForearm: 0.6,
        lLeg: -0.45,
        rLeg: 0.45,
        face: 'chaotic'
      });
    }
  },
  {
    id: 'jelly-melt',
    name: 'Jelly Melt',
    category: 'Chaos',
    emoji: '🫠',
    pose: (p) => {
      const m = (sin(p * 0.5) + 1) * 0.5;
      return makePose({
        y: m * 42,
        torsoTilt: sin(p) * 0.22,
        lArm: -0.4 - m * 1.2,
        rArm: 0.4 + m * 1.2,
        lLeg: -0.2 - m * 0.7,
        rLeg: 0.2 + m * 0.7,
        squashX: 1 + m * 0.65,
        squashY: 1 - m * 0.45,
        face: 'dizzy'
      });
    }
  },
  {
    id: 'rocket-launch',
    name: 'Rocket Launch',
    category: 'Chaos',
    emoji: '🚀',
    pose: (p) => {
      const f = (p % TAU) / TAU;
      const lift = f < 0.25 ? 16 : -Math.sin(((f - 0.25) / 0.75) * Math.PI) * 115;
      return makePose({
        x: sin(p * 6) * (f < 0.25 ? 8 : 3),
        y: lift,
        lArm: f < 0.25 ? -0.4 : -2.8,
        rArm: f < 0.25 ? 0.4 : 2.8,
        lLeg: -0.1,
        rLeg: 0.1,
        squashX: f < 0.25 ? 1.3 : 0.82,
        squashY: f < 0.25 ? 0.75 : 1.25,
        face: 'shock',
        burst: f > 0.24 && f < 0.35
      });
    }
  },
  {
    id: 'chaos-overload',
    name: 'Chaos Overload',
    category: 'Chaos',
    emoji: '💥',
    pose: (p) => makePose({
      x: sin(p * 2.3) * 75,
      y: -30 - abs(cos(p * 1.9)) * 70,
      rot: sin(p * 1.5) * 1.4,
      lArm: sin(p * 4) * 2.8,
      rArm: cos(p * 4.3) * 2.8,
      lLeg: cos(p * 3.2) * 1.3,
      rLeg: sin(p * 3.5) * 1.3,
      squashX: 0.75 + abs(sin(p * 3)) * 0.6,
      squashY: 0.75 + abs(cos(p * 3)) * 0.6,
      face: 'chaotic',
      burst: true
    })
  },

  // === ACROBATIC (10) ===
  {
    id: 'backflip-loop',
    name: 'Backflip Loop',
    category: 'Acrobatic',
    emoji: '🤸',
    pose: (p) => {
      const f = (p * 0.5) % TAU;
      return makePose({
        y: -abs(sin(f * 0.5)) * 100,
        rot: -f,
        lArm: -2.2,
        rArm: 2.2,
        lLeg: -0.5,
        rLeg: 0.5,
        lKnee: 0.9,
        rKnee: -0.9,
        face: 'hype'
      });
    }
  },
  {
    id: 'cartwheel',
    name: 'Cartwheel',
    category: 'Acrobatic',
    emoji: '🎡',
    pose: (p) => makePose({
      x: sin(p * 0.5) * 90,
      y: -abs(cos(p * 0.5)) * 45,
      rot: p * 0.5,
      lArm: -2.6,
      rArm: 2.6,
      lLeg: -0.8,
      rLeg: 0.8,
      face: 'happy'
    })
  },
  {
    id: 'breakdance-spin',
    name: 'Breakdance Spin',
    category: 'Acrobatic',
    emoji: '🧢',
    pose: (p) => makePose({
      y: 12 - abs(sin(p * 2)) * 14,
      rot: Math.PI + sin(p) * 0.25,
      lArm: -2.2,
      rArm: 2.2,
      lLeg: -0.9 + sin(p * 2) * 0.6,
      rLeg: 0.9 + cos(p * 2) * 0.6,
      squashX: 0.8 + abs(cos(p * 2)) * 0.35,
      face: 'cool',
      burst: abs(sin(p * 2)) > 0.92
    })
  },
  {
    id: 'star-jump',
    name: 'Star Jump',
    category: 'Acrobatic',
    emoji: '⭐',
    pose: (p) => {
      const j = abs(sin(p * 0.5));
      return makePose({
        y: -j * 85,
        lArm: -0.4 - j * 2.1,
        rArm: 0.4 + j * 2.1,
        lLeg: -0.15 - j * 0.85,
        rLeg: 0.15 + j * 0.85,
        face: 'hype',
        burst: j > 0.95
      });
    }
  },
  {
    id: 'floating-levitate',
    name: 'Floating Levitate',
    category: 'Acrobatic',
    emoji: '🛸',
    pose: (p) => makePose({
      y: -65 + sin(p * 0.5) * 20,
      torsoTilt: sin(p * 0.25) * 0.15,
      lArm: -1.4 + sin(p * 0.5) * 0.3,
      rArm: 1.4 - sin(p * 0.5) * 0.3,
      lLeg: -0.15 + sin(p * 0.5) * 0.2,
      rLeg: 0.15 - sin(p * 0.5) * 0.2,
      face: 'zen'
    })
  },
  {
    id: 'kangaroo-hop',
    name: 'Kangaroo Hop',
    category: 'Acrobatic',
    emoji: '🐾',
    pose: (p) => {
      const b = abs(sin(p));
      return makePose({
        x: sin(p * 0.25) * 70,
        y: -b * 75,
        torsoTilt: 0.22,
        lArm: -0.8,
        rArm: 0.8,
        lForearm: -1.1,
        rForearm: 1.1,
        lLeg: -0.25 - b * 0.3,
        rLeg: 0.25 + b * 0.3,
        squashY: 0.85 + b * 0.3,
        face: 'happy'
      });
    }
  },
  {
    id: 'ninja-kick',
    name: 'Ninja Kick',
    category: 'Acrobatic',
    emoji: '🥷',
    pose: (p) => {
      const k = abs(sin(p * 0.5));
      const side = sin(p * 0.5) >= 0 ? 1 : -1;
      return makePose({
        x: side * k * 28,
        y: -k * 55,
        torsoTilt: -side * k * 0.45,
        lArm: -1.8,
        rArm: 1.8,
        lLeg: side < 0 ? -1.45 * k : -0.2,
        rLeg: side > 0 ? 1.45 * k : 0.2,
        face: 'cool',
        burst: k > 0.94
      });
    }
  },
  {
    id: 'handstand-balance',
    name: 'Handstand Balance',
    category: 'Acrobatic',
    emoji: '🙃',
    pose: (p) => makePose({
      x: sin(p * 0.5) * 24,
      y: 8,
      rot: Math.PI + sin(p * 0.5) * 0.16,
      lArm: -2.9,
      rArm: 2.9,
      lLeg: -0.35 + sin(p) * 0.45,
      rLeg: 0.35 + sin(p) * 0.45,
      face: 'wink'
    })
  },
  {
    id: 'corkscrew-twist',
    name: 'Corkscrew Twist',
    category: 'Acrobatic',
    emoji: '🔩',
    pose: (p) => makePose({
      y: -45 - abs(sin(p * 0.5)) * 45,
      rot: sin(p * 0.5) * 0.4,
      lArm: -2.6 + sin(p * 2) * 0.5,
      rArm: 2.6 - sin(p * 2) * 0.5,
      lLeg: sin(p * 2) * 0.4,
      rLeg: -sin(p * 2) * 0.4,
      squashX: 0.55 + abs(cos(p * 2)) * 0.6,
      face: 'dizzy'
    })
  },
  {
    id: 'moon-bounce',
    name: 'Moon Bounce',
    category: 'Acrobatic',
    emoji: '🌕',
    pose: (p) => {
      const b = abs(sin(p * 0.5));
      return makePose({
        x: sin(p * 0.25) * 50,
        y: -b * 105,
        rot: sin(p * 0.5) * 0.28,
        lArm: -1.9 + sin(p * 0.5) * 0.4,
        rArm: 1.9 - sin(p * 0.5) * 0.4,
        lLeg: -0.4 * b,
        rLeg: 0.4 * b,
        face: 'happy'
      });
    }
  },

  // === VIBE (10) ===
  {
    id: 'chill-sway',
    name: 'Chill Sway',
    category: 'Vibe',
    emoji: '😌',
    pose: (p) => makePose({
      x: sin(p * 0.25) * 24,
      y: -abs(sin(p * 0.5)) * 10,
      torsoTilt: sin(p * 0.25) * 0.14,
      headTilt: sin(p * 0.25) * 0.18,
      lArm: -0.6 + sin(p * 0.5) * 0.3,
      rArm: 0.6 - sin(p * 0.5) * 0.3,
      face: 'chill'
    })
  },
  {
    id: 'lofi-headbob',
    name: 'Lo-Fi Headbob',
    category: 'Vibe',
    emoji: '🎧',
    pose: (p) => {
      const b = Math.pow(abs(sin(p * 0.5)), 2);
      return makePose({
        y: b * 10,
        headBob: b * 15,
        headTilt: sin(p * 0.25) * 0.14,
        lArm: -0.5,
        rArm: 0.5,
        lForearm: -0.8,
        rForearm: 0.8,
        face: 'chill'
      });
    }
  },
  {
    id: 'zen-float',
    name: 'Zen Float',
    category: 'Vibe',
    emoji: '🧘',
    pose: (p) => makePose({
      y: -42 + sin(p * 0.5) * 14,
      lArm: -1.1,
      rArm: 1.1,
      lForearm: 0.9,
      rForearm: -0.9,
      lLeg: -0.9,
      rLeg: 0.9,
      lKnee: 1.3,
      rKnee: -1.3,
      face: 'zen'
    })
  },
  {
    id: 'heartbeat-pulse',
    name: 'Heartbeat Pulse',
    category: 'Vibe',
    emoji: '💓',
    pose: (p) => {
      const beat = Math.pow(abs(sin(p)), 4);
      return makePose({
        y: -beat * 18,
        squashX: 1 + beat * 0.26,
        squashY: 1 + beat * 0.26,
        lArm: -0.9 - beat * 0.6,
        rArm: 0.9 + beat * 0.6,
        face: 'happy',
        burst: beat > 0.9
      });
    }
  },
  {
    id: 'stargaze-drift',
    name: 'Stargaze Drift',
    category: 'Vibe',
    emoji: '🌌',
    pose: (p) => makePose({
      x: sin(p * 0.25) * 35,
      y: -25 + cos(p * 0.5) * 15,
      torsoTilt: -0.15 + sin(p * 0.25) * 0.12,
      headTilt: -0.25,
      lArm: -1.8 + sin(p * 0.5) * 0.3,
      rArm: 1.3 + cos(p * 0.5) * 0.3,
      face: 'zen'
    })
  },
  {
    id: 'cloud-nap',
    name: 'Cloud Nap',
    category: 'Vibe',
    emoji: '💤',
    pose: (p) => makePose({
      y: -20 + sin(p * 0.25) * 12,
      rot: -0.35 + sin(p * 0.25) * 0.08,
      lArm: -0.4,
      rArm: 0.4,
      lLeg: -0.15,
      rLeg: 0.15,
      face: 'zen'
    })
  },
  {
    id: 'finger-guns',
    name: 'Finger Guns',
    category: 'Vibe',
    emoji: '👉',
    pose: (p) => {
      const s = sin(p * 0.5);
      return makePose({
        x: s * 22,
        torsoTilt: s * 0.18,
        lArm: -1.4 + s * 0.5,
        rArm: 1.4 + s * 0.5,
        lForearm: -0.2,
        rForearm: 0.2,
        face: 'wink'
      });
    }
  },
  {
    id: 'jazz-hands',
    name: 'Jazz Hands',
    category: 'Vibe',
    emoji: '👐',
    pose: (p) => makePose({
      y: -abs(sin(p)) * 16,
      lArm: -1.9 + sin(p * 4) * 0.25,
      rArm: 1.9 + cos(p * 4) * 0.25,
      lForearm: -0.6 + sin(p * 6) * 0.4,
      rForearm: 0.6 + cos(p * 6) * 0.4,
      lLeg: -0.3,
      rLeg: 0.3,
      face: 'happy'
    })
  },
  {
    id: 'air-guitar',
    name: 'Air Guitar',
    category: 'Vibe',
    emoji: '🎸',
    pose: (p) => makePose({
      x: sin(p * 0.5) * 18,
      y: -abs(sin(p)) * 14,
      torsoTilt: -0.2 + sin(p) * 0.12,
      lArm: -1.35,
      lForearm: 0.6,
      rArm: 0.6 + sin(p * 3) * 0.5,
      rForearm: -0.9 + sin(p * 3) * 0.5,
      lLeg: -0.45,
      rLeg: 0.45,
      face: 'hype'
    })
  },
  {
    id: 'dj-scratch',
    name: 'DJ Scratch',
    category: 'Vibe',
    emoji: '🎧',
    pose: (p) => makePose({
      y: -abs(sin(p)) * 14,
      headBob: abs(sin(p)) * 12,
      lArm: -1.8,
      lForearm: 1.3,
      rArm: 0.9 + sin(p * 3) * 0.45,
      rForearm: -0.7 + cos(p * 3) * 0.45,
      lLeg: -0.32,
      rLeg: 0.32,
      face: 'cool'
    })
  },

  // === WILD / PARTY (8) ===
  {
    id: 'confetti-pop',
    name: 'Confetti Pop',
    category: 'Wild',
    emoji: '🎉',
    pose: (p) => {
      const pop = abs(sin(p * 0.5));
      return makePose({
        y: -pop * 60,
        lArm: -2.6 * pop - 0.2,
        rArm: 2.6 * pop + 0.2,
        lLeg: -0.4 * pop,
        rLeg: 0.4 * pop,
        face: 'hype',
        burst: pop > 0.88
      });
    }
  },
  {
    id: 'dab-flash',
    name: 'Dab Flash',
    category: 'Wild',
    emoji: '😎',
    pose: (p) => {
      const s = sin(p * 0.5) >= 0 ? 1 : -1;
      return makePose({
        y: -abs(sin(p)) * 16,
        torsoTilt: s * 0.26,
        headTilt: s * 0.4,
        lArm: s > 0 ? -2.3 : -0.7,
        rArm: s > 0 ? 0.7 : 2.3,
        lForearm: s > 0 ? 0.1 : 1.3,
        rForearm: s > 0 ? -1.3 : -0.1,
        lLeg: -0.4,
        rLeg: 0.4,
        face: 'cool'
      });
    }
  },
  {
    id: 'victory-spin',
    name: 'Victory Spin',
    category: 'Wild',
    emoji: '🏆',
    pose: (p) => makePose({
      y: -abs(sin(p)) * 45,
      lArm: -2.5,
      rArm: 2.5,
      lLeg: -0.35 + sin(p) * 0.3,
      rLeg: 0.35 - sin(p) * 0.3,
      squashX: 0.7 + abs(cos(p)) * 0.45,
      face: 'hype',
      burst: abs(sin(p)) > 0.94
    })
  },
  {
    id: 'tpose-ascend',
    name: 'T-Pose Ascend',
    category: 'Wild',
    emoji: '🛸',
    pose: (p) => makePose({
      y: -55 + sin(p * 0.5) * 28,
      lArm: -Math.PI / 2,
      rArm: Math.PI / 2,
      lForearm: 0,
      rForearm: 0,
      lLeg: -0.08,
      rLeg: 0.08,
      face: 'shock'
    })
  },
  {
    id: 'crab-rave',
    name: 'Crab Rave',
    category: 'Wild',
    emoji: '🦀',
    pose: (p) => makePose({
      x: sin(p * 0.5) * 65,
      y: 16 - abs(sin(p * 2)) * 22,
      lArm: -2.1 + sin(p * 2) * 0.4,
      rArm: 2.1 - sin(p * 2) * 0.4,
      lForearm: -0.9,
      rForearm: 0.9,
      lLeg: -0.85 + sin(p * 2) * 0.25,
      rLeg: 0.85 - sin(p * 2) * 0.25,
      squashX: 1.22,
      squashY: 0.84,
      face: 'hype'
    })
  },
  {
    id: 'penguin-waddle',
    name: 'Penguin Waddle',
    category: 'Wild',
    emoji: '🐧',
    pose: (p) => makePose({
      x: sin(p * 0.5) * 40,
      y: -abs(sin(p)) * 12,
      torsoTilt: sin(p) * 0.3,
      lArm: -0.75 + sin(p) * 0.2,
      rArm: 0.75 + sin(p) * 0.2,
      lLeg: -0.25 + sin(p) * 0.2,
      rLeg: 0.25 + sin(p) * 0.2,
      face: 'happy'
    })
  },
  {
    id: 'laser-rave',
    name: 'Laser Rave',
    category: 'Wild',
    emoji: '🌈',
    pose: (p) => makePose({
      x: sin(p) * 32,
      y: -abs(sin(p * 2)) * 30,
      lArm: -2.5 + sin(p * 2) * 1.1,
      rArm: 2.5 + cos(p * 2) * 1.1,
      lLeg: -0.4 + sin(p) * 0.3,
      rLeg: 0.4 - sin(p) * 0.3,
      face: 'hype',
      burst: true
    })
  },
  {
    id: 'mic-drop',
    name: 'Mic Drop',
    category: 'Wild',
    emoji: '🎙️',
    pose: (p) => {
      const f = (p * 0.5) % TAU;
      const drop = f > Math.PI;
      return makePose({
        y: drop ? 8 : -20,
        torsoTilt: drop ? 0.12 : -0.15,
        lArm: -0.6,
        rArm: drop ? 1.55 : 2.3,
        rForearm: drop ? 0.1 : -0.8,
        lLeg: -0.3,
        rLeg: 0.3,
        face: drop ? 'cool' : 'hype',
        burst: drop && f < Math.PI + 0.3
      });
    }
  }
];
