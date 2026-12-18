import { useEffect, useRef, useState, type CSSProperties } from "react";

export type DinoMood = "idle" | "listen" | "think" | "happy" | "refuse";

interface ShDinoMascotProps {
  size?: number;
  mood?: DinoMood;
  interactive?: boolean;
  className?: string;
  directionsSrc?: string;
  reactionsSrc?: string;
}

const DIRECTIONS = [
  "up-left",
  "up",
  "up-right",
  "left",
  "center",
  "right",
  "down-left",
  "down",
  "down-right",
] as const;

const REACTIONS = [
  "blink",
  "heart",
  "sparkle",
  "surprised",
  "wink",
  "bashful",
  "sleepy",
  "dizzy",
  "delighted",
] as const;

type Direction = (typeof DIRECTIONS)[number];
type Reaction = (typeof REACTIONS)[number];

const CLOCKWISE: Direction[] = [
  "right",
  "down-right",
  "down",
  "down-left",
  "left",
  "up-left",
  "up",
  "up-right",
];
const SECTOR = (Math.PI * 2) / CLOCKWISE.length;
const HYSTERESIS = 0.12;
const DEAD_ZONE = 42;

const PAYOFFS: Reaction[] = ["heart", "sparkle", "delighted"];
const SQUASH: Keyframe[] = [
  { transform: "scale(1, 1)", easing: "ease-in" },
  { transform: "scale(1.10, 0.86)", offset: 0.18, easing: "ease-out" },
  { transform: "scale(0.95, 1.08)", offset: 0.45, easing: "ease-in-out" },
  { transform: "scale(1.03, 0.97)", offset: 0.72, easing: "ease-in-out" },
  { transform: "scale(1, 1)" },
];

function cellStyle(index: number): CSSProperties {
  const safe = index < 0 ? 4 : index;
  return {
    backgroundPosition: `${(safe % 3) * 50}% ${Math.floor(safe / 3) * 50}%`,
  };
}

function wrapAngle(angle: number) {
  return Math.atan2(Math.sin(angle), Math.cos(angle));
}

export function ShDinoMascot({
  size = 64,
  mood = "idle",
  interactive = false,
  className = "",
  directionsSrc = "/mascots/dino-directions.webp",
  reactionsSrc = "/mascots/dino-reactions.webp",
}: ShDinoMascotProps) {
  const rootRef = useRef<HTMLDivElement>(null);
  const squashRef = useRef<HTMLSpanElement>(null);
  const timersRef = useRef<number[]>([]);
  const boopsRef = useRef({ count: 0, at: 0 });
  const prevMoodRef = useRef<DinoMood>(mood);

  const [direction, setDirection] = useState<Direction>("center");
  const [reaction, setReaction] = useState<Reaction | null>(null);
  const [pupilOffset, setPupilOffset] = useState({ x: 0, y: 0 });
  const [spritesReady, setSpritesReady] = useState<boolean>(true);

  // Preload official Koboyo dino 3x3 sprite sheets; fall back to SVG if unavailable
  useEffect(() => {
    let cancelled = false;
    const imgDir = new Image();
    const imgReact = new Image();
    let loaded = 0;

    const onLoad = () => {
      loaded += 1;
      if (!cancelled && loaded >= 2) {
        setSpritesReady(true);
      }
    };
    const onError = () => {
      if (!cancelled) {
        setSpritesReady(false);
      }
    };

    imgDir.onload = onLoad;
    imgReact.onload = onLoad;
    imgDir.onerror = onError;
    imgReact.onerror = onError;
    imgDir.src = directionsSrc;
    imgReact.src = reactionsSrc;

    return () => {
      cancelled = true;
    };
  }, [directionsSrc, reactionsSrc]);

  // Cursor gaze tracking following Koboyo page-mascot angle quantization
  useEffect(() => {
    if (typeof window === "undefined") return;
    if (!window.matchMedia?.("(hover: hover) and (pointer: fine)").matches) return;

    let sector = -1;
    let pointer: { x: number; y: number } | null = null;
    let rafId = 0;

    const aim = () => {
      rafId = 0;
      const el = rootRef.current;
      if (!el || !pointer) return;

      const box = el.getBoundingClientRect();
      if (box.width === 0 || box.height === 0) return;

      const dx = pointer.x - (box.left + box.width / 2);
      const dy = pointer.y - (box.top + box.height / 2);
      const dist = Math.hypot(dx, dy);

      if (dist < DEAD_ZONE) {
        sector = -1;
        setDirection("center");
        setPupilOffset({ x: 0, y: 0 });
        return;
      }

      const nx = (dx / dist) * 2.4;
      const ny = (dy / dist) * 2.0;
      setPupilOffset({ x: nx, y: ny });

      const angle = Math.atan2(dy, dx);
      if (sector !== -1 && Math.abs(wrapAngle(angle - sector * SECTOR)) < SECTOR / 2 + HYSTERESIS) {
        return;
      }

      sector = (Math.round(angle / SECTOR) + CLOCKWISE.length) % CLOCKWISE.length;
      setDirection(CLOCKWISE[sector]);
    };

    const scheduleAim = () => {
      if (!rafId) {
        rafId = window.requestAnimationFrame(aim);
      }
    };

    const onPointerMove = (event: PointerEvent) => {
      pointer = { x: event.clientX, y: event.clientY };
      scheduleAim();
    };

    window.addEventListener("pointermove", onPointerMove, { passive: true });
    window.addEventListener("scroll", scheduleAim, { passive: true });

    return () => {
      if (rafId) window.cancelAnimationFrame(rafId);
      window.removeEventListener("pointermove", onPointerMove);
      window.removeEventListener("scroll", scheduleAim);
    };
  }, []);

  // Subtle natural blink while idle
  useEffect(() => {
    if (typeof window === "undefined") return;
    if (window.matchMedia?.("(prefers-reduced-motion: reduce)").matches) return;

    const interval = window.setInterval(() => {
      if (mood !== "idle") return;
      setReaction((curr) => (curr === null ? "blink" : curr));
      const t = window.setTimeout(() => {
        setReaction((curr) => (curr === "blink" ? null : curr));
      }, 150);
      timersRef.current.push(t);
    }, 4600);

    return () => window.clearInterval(interval);
  }, [mood]);

  // Mood-driven expression changes
  useEffect(() => {
    if (prevMoodRef.current === mood) return;
    prevMoodRef.current = mood;

    if (mood === "happy") {
      setReaction("delighted");
      const t = window.setTimeout(() => setReaction(null), 900);
      timersRef.current.push(t);
    } else if (mood === "listen") {
      setReaction("surprised");
      const t = window.setTimeout(() => setReaction(null), 500);
      timersRef.current.push(t);
    } else if (mood === "think") {
      setReaction("sparkle");
      const t = window.setTimeout(() => setReaction(null), 650);
      timersRef.current.push(t);
    } else if (mood === "refuse") {
      setReaction("bashful");
      const t = window.setTimeout(() => setReaction(null), 900);
      timersRef.current.push(t);
    }
  }, [mood]);

  useEffect(() => {
    return () => {
      timersRef.current.forEach(window.clearTimeout);
    };
  }, []);

  const triggerBoop = () => {
    if (!interactive) return;
    timersRef.current.forEach(window.clearTimeout);
    timersRef.current = [];

    const later = (ms: number, next: Reaction | null) => {
      timersRef.current.push(window.setTimeout(() => setReaction(next), ms));
    };

    const now = Date.now();
    const boops = boopsRef.current;
    boops.count = now - boops.at < 1600 ? boops.count + 1 : 1;
    boops.at = now;

    if (boops.count >= 4) {
      boops.count = 0;
      setReaction("dizzy");
      later(1100, null);
    } else {
      setReaction("blink");
      later(120, PAYOFFS[(boops.count - 1) % PAYOFFS.length]);
      later(560, null);
    }

    if (!window.matchMedia?.("(prefers-reduced-motion: reduce)").matches) {
      squashRef.current?.animate(SQUASH, { duration: 420, easing: "linear" });
    }
  };

  const layerBase: CSSProperties = {
    position: "absolute",
    inset: 0,
    backgroundSize: "300% 300%",
    backgroundRepeat: "no-repeat",
    pointerEvents: "none",
  };

  return (
    <div
      ref={rootRef}
      onClick={interactive ? triggerBoop : undefined}
      className={`sh-dino-mascot ${interactive ? "is-interactive" : ""} ${className}`}
      style={{ width: size, height: size }}
      aria-hidden="true"
    >
      <span ref={squashRef} className="sh-dino-squash">
        {spritesReady ? (
          <>
            <span
              style={{
                ...layerBase,
                backgroundImage: `url(${directionsSrc})`,
                ...cellStyle(DIRECTIONS.indexOf(direction)),
                opacity: reaction ? 0 : 1,
              }}
            />
            <span
              style={{
                ...layerBase,
                backgroundImage: `url(${reactionsSrc})`,
                ...cellStyle(REACTIONS.indexOf(reaction ?? "blink")),
                opacity: reaction ? 1 : 0,
              }}
            />
          </>
        ) : (
          <svg viewBox="0 0 64 64" width={size} height={size} className="sh-dino-fallback-svg">
            {/* Dorsal spikes */}
            <path d="M18 14 L23 7 L27 14 Z M28 11 L33 4 L37 12 Z M38 13 L43 7 L45 16 Z" fill="#fa5a0f" />
            {/* Dino head & body */}
            <path
              d="M14 48 C14 34 18 15 33 14 C46 13 53 20 53 30 C53 37 46 40 39 40 L39 54 C39 57 21 57 18 53 C15 51 14 50 14 48 Z"
              fill="#57c878"
              stroke="#0f1d3d"
              strokeWidth="2.5"
            />
            {/* Belly highlight */}
            <path d="M23 41 C28 41 33 44 33 54 L23 54 Z" fill="#b7f0ad" />
            {/* Eyes */}
            <circle cx="29" cy="26" r="4.8" fill="#fff" stroke="#0f1d3d" strokeWidth="1.8" />
            <circle cx="42" cy="26" r="4.8" fill="#fff" stroke="#0f1d3d" strokeWidth="1.8" />
            {reaction === "blink" ? (
              <>
                <line x1="25" y1="26" x2="33" y2="26" stroke="#0f1d3d" strokeWidth="2.2" strokeLinecap="round" />
                <line x1="38" y1="26" x2="46" y2="26" stroke="#0f1d3d" strokeWidth="2.2" strokeLinecap="round" />
              </>
            ) : (
              <>
                <circle cx={29 + pupilOffset.x} cy={26 + pupilOffset.y} r="2.2" fill="#0f1d3d" />
                <circle cx={42 + pupilOffset.x} cy={26 + pupilOffset.y} r="2.2" fill="#0f1d3d" />
              </>
            )}
            {/* Smile */}
            <path d="M29 34 Q36 38 44 33" fill="none" stroke="#0f1d3d" strokeWidth="2.2" strokeLinecap="round" />
          </svg>
        )}
      </span>
    </div>
  );
}
