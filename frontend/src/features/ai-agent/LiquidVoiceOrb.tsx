import { useEffect, useRef, useState, type CSSProperties, type PointerEventHandler } from "react";

export type LiquidOrbState = "idle" | "listen" | "think" | "speak";

interface LiquidVoiceOrbProps {
  state: LiquidOrbState;
  audioLevel?: number;
  onClick: () => void;
  ariaLabel: string;
  title?: string;
  disabled?: boolean;
  style?: CSSProperties;
  isDragging?: boolean;
  className?: string;
  onPointerDown?: PointerEventHandler<HTMLButtonElement>;
  onPointerMove?: PointerEventHandler<HTMLButtonElement>;
  onPointerUp?: PointerEventHandler<HTMLButtonElement>;
  onPointerCancel?: PointerEventHandler<HTMLButtonElement>;
}

const VERTEX_SHADER = "attribute vec2 p;void main(){gl_Position=vec4(p,0.,1.);}";

// Matches SharedNote black / neon lime (#c6ff3d) / white palette + luminous speak aura
const FRAGMENT_SHADER = `precision mediump float;
uniform vec2 res;uniform float t,e,sp;
float h(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
float no(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);
return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+1.),f.x),f.y);}
float fbm(vec2 p){float v=0.,a=.5;for(int i=0;i<4;i++){v+=a*no(p);p=mat2(1.6,1.2,-1.2,1.6)*p;a*=.5;}return v;}
void main(){
 vec2 u=(gl_FragCoord.xy*2.-res)/res.y;
 float d=length(u),a=atan(u.y,u.x);
 float w=sin(a*3.+t*1.7)*.5+sin(a*5.-t*2.3)*.3+sin(a*2.+t*1.1)*.4;
 float R=.72+w*(.018+.05*e);
 vec2 p=u*(1.4+.6*d*d);
 vec2 q=vec2(fbm(p+t*.23),fbm(p+vec2(5.2,1.3)-t*.19));
 vec2 r=vec2(fbm(p+3.*q+vec2(1.7,9.2)+t*.27),fbm(p+3.*q+vec2(8.3,2.8)-t*.21));
 float f=fbm(p+3.*r);
 vec3 baseAccent=mix(vec3(.776,1.,.239),vec3(.28,.96,.76),sp*.62);
 vec3 c=mix(vec3(.03,.04,.02),mix(vec3(.24,.38,.05),vec3(.06,.34,.28),sp*.6),smoothstep(.25,.6,f));
 c=mix(c,baseAccent,smoothstep(.45,.66,r.x));
 c=mix(c,vec3(.96,1.,.94),smoothstep(.55,.82,q.y*f*1.7));
 c=mix(c,vec3(.04,.05,.03),smoothstep(.55,.75,r.y)*.82);
 c+=vec3(1.)*pow(1.-abs(sin(f*14.+t)),9.)*.2;
 c+=mix(baseAccent,vec3(1.,1.,1.),.5+.5*sin(a+t*.7))*pow(clamp(d/R,0.,1.),5.)*.85;
 c+=vec3(1.)*pow(max(0.,1.-length(u-vec2(-.24,.3))*2.6),3.)*.6;
 float in_=smoothstep(R+.008,R-.008,d);
 float glow=exp(-max(d-R,0.)*13.)*(.45+.35*e);
 for(int i=0;i<3;i++){float k=fract(t*.22+float(i)/3.);
  glow+=smoothstep(.012,0.,abs(d-R-k*.22-w*.012))*(1.-k)*e;}
 glow*=smoothstep(1.,.85,d);
 float al=clamp(in_+(1.-in_)*glow,0.,1.);
 vec3 col=c*in_+baseAccent*(1.-in_)*glow;
 gl_FragColor=vec4(min(col,vec3(al)),al);
}`;

export function LiquidVoiceOrb({
  state,
  audioLevel,
  onClick,
  ariaLabel,
  title,
  disabled,
  style,
  isDragging,
  className = "",
  onPointerDown,
  onPointerMove,
  onPointerUp,
  onPointerCancel,
}: LiquidVoiceOrbProps) {
  const buttonRef = useRef<HTMLButtonElement | null>(null);
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const stateRef = useRef<LiquidOrbState>(state);
  const audioLevelRef = useRef<number | undefined>(audioLevel);
  const [noGl, setNoGl] = useState(false);

  useEffect(() => {
    stateRef.current = state;
  }, [state]);

  useEffect(() => {
    audioLevelRef.current = audioLevel;
  }, [audioLevel]);

  useEffect(() => {
    const cv = canvasRef.current;
    if (!cv) return;

    const gl = cv.getContext("webgl", {
      premultipliedAlpha: true,
      alpha: true,
      antialias: true,
    });
    if (!gl) {
      setNoGl(true);
      return;
    }

    const vs = gl.createShader(gl.VERTEX_SHADER);
    const fs = gl.createShader(gl.FRAGMENT_SHADER);
    const pr = gl.createProgram();
    if (!vs || !fs || !pr) {
      setNoGl(true);
      return;
    }

    gl.shaderSource(vs, VERTEX_SHADER);
    gl.compileShader(vs);
    gl.shaderSource(fs, FRAGMENT_SHADER);
    gl.compileShader(fs);
    gl.attachShader(pr, vs);
    gl.attachShader(pr, fs);
    gl.linkProgram(pr);

    if (!gl.getProgramParameter(pr, gl.LINK_STATUS)) {
      gl.deleteShader(vs);
      gl.deleteShader(fs);
      gl.deleteProgram(pr);
      setNoGl(true);
      return;
    }

    gl.useProgram(pr);
    const buf = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER, buf);
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
    const loc = gl.getAttribLocation(pr, "p");
    gl.enableVertexAttribArray(loc);
    gl.vertexAttribPointer(loc, 2, gl.FLOAT, false, 0, 0);

    const res = gl.getUniformLocation(pr, "res");
    const ut = gl.getUniformLocation(pr, "t");
    const ue = gl.getUniformLocation(pr, "e");
    const usp = gl.getUniformLocation(pr, "sp");
    const slow = window.matchMedia?.("(prefers-reduced-motion: reduce)").matches ? 0.25 : 1;

    let t = 0;
    let e = 0;
    let sp = 0;
    let b = 0;
    let last = 0;
    let rafId = 0;

    const draw = (ms: number) => {
      const dt = last === 0 ? 0.016 : Math.min((ms - last) / 1000, 0.05);
      last = ms;
      const curState = stateRef.current;
      const level = audioLevelRef.current;
      const hasLevel = typeof level === "number" && Number.isFinite(level);
      const clampedLevel = hasLevel ? Math.max(0, Math.min(1, level)) : 0;

      const goal =
        curState === "speak"
          ? 0.58 + (hasLevel ? clampedLevel * 0.65 : 0.35 * Math.sin(ms / 95) * Math.sin(ms / 240))
          : curState === "listen"
            ? hasLevel
              ? 0.32 + clampedLevel * 0.72
              : 0.65 + 0.35 * Math.sin(ms / 110) * Math.sin(ms / 290)
            : curState === "think"
              ? 0.5
              : 0;
      e += (goal - e) * 0.14;

      const spGoal = curState === "speak" ? 1 : 0;
      sp += (spGoal - sp) * 0.1;

      const beat =
        slow === 1 && curState === "speak"
          ? (hasLevel ? 0.04 + clampedLevel * 0.12 : 0.1 * Math.pow(Math.abs(Math.sin(ms / 190)), 3))
          : slow === 1 && curState === "listen"
            ? hasLevel
              ? clampedLevel * 0.11
              : 0.13 * Math.pow(Math.abs(Math.sin(ms / 230)), 4) * (0.7 + 0.3 * Math.sin(ms / 610))
            : 0;
      b += (beat - b) * 0.35;
      if (buttonRef.current) {
        buttonRef.current.style.transform = `scale(${1 + b})`;
      }

      const speed =
        curState === "think"
          ? 2.6
          : curState === "speak"
            ? 2.1
            : curState === "listen"
              ? 1.6
              : 0.8;
      t += dt * slow * speed;

      const dpr = Math.min(window.devicePixelRatio || 1, 2);
      const s = Math.max(64, Math.round(cv.clientWidth * dpr));
      if (cv.width !== s || cv.height !== s) {
        cv.width = s;
        cv.height = s;
        gl.viewport(0, 0, s, s);
      }

      gl.uniform2f(res, s, s);
      gl.uniform1f(ut, t);
      gl.uniform1f(ue, e);
      gl.uniform1f(usp, sp);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
      rafId = window.requestAnimationFrame(draw);
    };

    rafId = window.requestAnimationFrame(draw);

    return () => {
      window.cancelAnimationFrame(rafId);
      if (buf) gl.deleteBuffer(buf);
      gl.deleteShader(vs);
      gl.deleteShader(fs);
      gl.deleteProgram(pr);
    };
  }, []);

  return (
    <button
      ref={buttonRef}
      type="button"
      className={`sh-liquid-orb ${state !== "idle" ? "is-active" : ""} ${isDragging ? "is-dragging" : ""} ${noGl ? "nogl" : ""} ${className}`}
      style={style}
      onClick={onClick}
      onPointerDown={onPointerDown}
      onPointerMove={onPointerMove}
      onPointerUp={onPointerUp}
      onPointerCancel={onPointerCancel}
      aria-label={ariaLabel}
      title={title}
      disabled={disabled}
    >
      <canvas ref={canvasRef} />
    </button>
  );
}
