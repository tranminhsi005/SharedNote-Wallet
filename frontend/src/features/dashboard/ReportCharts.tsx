import { useMemo, useState } from "react";
import type { ReportBarBucket, ReportPieSlice, ReportTone } from "./reportTypes";

export const TONE_COLOR: Record<ReportTone, string> = {
  accent: "#c6ff3d",
  white: "#f3f4f6",
  "lime-soft": "#84cc16",
  muted: "#7e7e7e",
  danger: "#f87171",
};

export type BarSeriesDef = {
  key: "primary" | "secondary" | "tertiary";
  label: string;
  color: string;
};

function formatCompact(value: number, isCurrency: boolean): string {
  const abs = Math.abs(value);
  const sign = value < 0 ? "-" : "";
  if (isCurrency) {
    if (abs >= 1_000_000_000) return `${sign}${(abs / 1_000_000_000).toFixed(1).replace(/\.0$/, "")}tỷ`;
    if (abs >= 1_000_000) return `${sign}${(abs / 1_000_000).toFixed(1).replace(/\.0$/, "")}tr`;
    if (abs >= 1_000) return `${sign}${(abs / 1_000).toFixed(0)}k`;
  }
  return new Intl.NumberFormat("vi-VN").format(value);
}

interface ReportBarChartProps {
  title: string;
  subtitle: string;
  buckets: ReportBarBucket[];
  series: BarSeriesDef[];
  formatValue: (v: number) => string;
  isCurrency?: boolean;
}

export function ReportBarChart({
  title,
  subtitle,
  buckets,
  series,
  formatValue,
  isCurrency = false,
}: ReportBarChartProps) {
  const [hoveredIdx, setHoveredIdx] = useState<number | null>(null);

  const hasAnyValue = useMemo(
    () =>
      buckets.some((b) =>
        series.some((s) => Math.abs(b[s.key]) > 0),
      ),
    [buckets, series],
  );

  const maxValue = useMemo(() => {
    let max = 0;
    for (const b of buckets) {
      for (const s of series) {
        max = Math.max(max, Math.abs(b[s.key]));
      }
    }
    return max <= 0 ? 1 : max * 1.15;
  }, [buckets, series]);

  const width = 680;
  const height = 270;
  const padLeft = 54;
  const padRight = 18;
  const padTop = 20;
  const padBottom = 46;
  const chartW = width - padLeft - padRight;
  const chartH = height - padTop - padBottom;
  const groupW = buckets.length > 0 ? chartW / buckets.length : chartW;
  const innerGroupW = Math.min(groupW * 0.72, 62);
  const barGap = series.length > 1 ? 4 : 0;
  const barW = Math.max(6, (innerGroupW - barGap * (series.length - 1)) / series.length);

  const ticks = [0, 0.25, 0.5, 0.75, 1];
  const hoveredBucket = hoveredIdx !== null ? buckets[hoveredIdx] : null;

  return (
    <div className="report-chart-card">
      <div className="report-chart-head">
        <div>
          <h3 className="h2">{title}</h3>
          <small className="muted">{subtitle}</small>
        </div>
        <div className="report-legend-inline">
          {series.map((s) => (
            <span key={s.key} className="report-legend-chip">
              <i style={{ background: s.color }} />
              {s.label}
            </span>
          ))}
        </div>
      </div>

      {!buckets.length || !hasAnyValue ? (
        <div className="report-chart-empty">
          <p className="muted">Chưa có dữ liệu cột trong khoảng thời gian đã chọn.</p>
        </div>
      ) : (
        <div className="report-bar-wrap">
          <svg
            viewBox={`0 0 ${width} ${height}`}
            className="report-bar-svg"
            role="img"
            aria-label={title}
          >
            {ticks.map((ratio) => {
              const y = padTop + chartH * (1 - ratio);
              const val = Math.round(maxValue * ratio);
              return (
                <g key={ratio}>
                  <line
                    x1={padLeft}
                    y1={y}
                    x2={width - padRight}
                    y2={y}
                    stroke="#242424"
                    strokeDasharray={ratio === 0 ? undefined : "4 4"}
                  />
                  <text
                    x={padLeft - 8}
                    y={y + 4}
                    textAnchor="end"
                    fill="#8b8b8b"
                    fontSize="11"
                  >
                    {formatCompact(val, isCurrency)}
                  </text>
                </g>
              );
            })}

            {buckets.map((bucket, idx) => {
              const groupCenter = padLeft + groupW * idx + groupW / 2;
              const startX = groupCenter - innerGroupW / 2;
              const isHovered = hoveredIdx === idx;
              const displayLabel =
                bucket.label.length > 13 ? `${bucket.label.slice(0, 12)}…` : bucket.label;

              return (
                <g
                  key={bucket.key}
                  onMouseEnter={() => setHoveredIdx(idx)}
                  onMouseLeave={() => setHoveredIdx(null)}
                  style={{ cursor: "pointer" }}
                >
                  <rect
                    x={padLeft + groupW * idx}
                    y={padTop}
                    width={groupW}
                    height={chartH}
                    fill={isHovered ? "#ffffff08" : "transparent"}
                    rx={6}
                  />
                  {series.map((s, sIdx) => {
                    const raw = bucket[s.key];
                    const mag = Math.abs(raw);
                    const h = mag > 0 ? Math.max(4, (mag / maxValue) * chartH) : 0;
                    const x = startX + sIdx * (barW + barGap);
                    const y = padTop + chartH - h;
                    const fill = raw < 0 ? TONE_COLOR.danger : s.color;
                    return (
                      <rect
                        key={s.key}
                        x={x}
                        y={y}
                        width={barW}
                        height={h}
                        rx={4}
                        fill={fill}
                        opacity={hoveredIdx === null || isHovered ? 0.95 : 0.45}
                      >
                        <title>{`${bucket.label} · ${s.label}: ${formatValue(raw)}`}</title>
                      </rect>
                    );
                  })}
                  <text
                    x={groupCenter}
                    y={height - 16}
                    textAnchor="middle"
                    fill={isHovered ? "#ffffff" : "#9a9a9a"}
                    fontSize="11"
                    fontWeight={isHovered ? 600 : 400}
                  >
                    {displayLabel}
                  </text>
                </g>
              );
            })}
          </svg>

          {hoveredBucket && (
            <div className="report-hover-bar">
              <strong>{hoveredBucket.label}</strong>
              <div className="report-hover-values">
                {series.map((s) => (
                  <span key={s.key} style={{ color: hoveredBucket[s.key] < 0 ? TONE_COLOR.danger : s.color }}>
                    {s.label}: {formatValue(hoveredBucket[s.key])}
                  </span>
                ))}
              </div>
            </div>
          )}
        </div>
      )}
    </div>
  );
}

interface ReportDonutChartProps {
  title: string;
  subtitle: string;
  slices: ReportPieSlice[];
  centerLabel: string;
  centerValue: string;
  formatValue: (v: number) => string;
}

export function ReportDonutChart({
  title,
  subtitle,
  slices,
  centerLabel,
  centerValue,
  formatValue,
}: ReportDonutChartProps) {
  const [activeKey, setActiveKey] = useState<string | null>(null);

  const nonZero = useMemo(
    () => slices.filter((s) => Math.abs(s.value) > 0),
    [slices],
  );

  const totalAbs = useMemo(
    () => nonZero.reduce((acc, s) => acc + Math.abs(s.value), 0),
    [nonZero],
  );

  const radius = 64;
  const circumference = 2 * Math.PI * radius;

  const segments = useMemo(() => {
    let offset = 0;
    return nonZero.map((slice) => {
      const ratio = totalAbs > 0 ? Math.abs(slice.value) / totalAbs : 0;
      const len = ratio * circumference;
      const seg = {
        ...slice,
        ratio,
        percent: Math.round(ratio * 1000) / 10,
        dashArray: `${len} ${circumference}`,
        dashOffset: -offset,
        color: TONE_COLOR[slice.tone] ?? TONE_COLOR.accent,
      };
      offset += len;
      return seg;
    });
  }, [circumference, nonZero, totalAbs]);

  const activeSlice = segments.find((s) => s.key === activeKey) ?? null;

  return (
    <div className="report-chart-card">
      <div className="report-chart-head">
        <div>
          <h3 className="h2">{title}</h3>
          <small className="muted">{subtitle}</small>
        </div>
      </div>

      {!segments.length ? (
        <div className="report-chart-empty">
          <p className="muted">Chưa có phân bổ tỷ trọng trong khoảng thời gian đã chọn.</p>
        </div>
      ) : (
        <div className="report-donut-wrap">
          <div className="report-donut-svg-box">
            <svg viewBox="0 0 180 180" className="report-donut-svg" role="img" aria-label={title}>
              <circle
                cx="90"
                cy="90"
                r={radius}
                fill="none"
                stroke="#202020"
                strokeWidth="22"
              />
              {segments.map((seg) => {
                const isActive = activeKey === seg.key;
                return (
                  <circle
                    key={seg.key}
                    cx="90"
                    cy="90"
                    r={radius}
                    fill="none"
                    stroke={seg.color}
                    strokeWidth={isActive ? 26 : 22}
                    strokeDasharray={seg.dashArray}
                    strokeDashoffset={seg.dashOffset}
                    transform="rotate(-90 90 90)"
                    opacity={activeKey === null || isActive ? 1 : 0.42}
                    style={{ transition: "stroke-width 0.18s ease, opacity 0.18s ease", cursor: "pointer" }}
                    onMouseEnter={() => setActiveKey(seg.key)}
                    onMouseLeave={() => setActiveKey(null)}
                  >
                    <title>{`${seg.label}: ${formatValue(seg.value)} (${seg.percent}%)`}</title>
                  </circle>
                );
              })}
            </svg>
            <div className="report-donut-center">
              <small className="muted">{activeSlice ? activeSlice.label : centerLabel}</small>
              <strong style={{ color: activeSlice?.tone === "danger" ? TONE_COLOR.danger : "#fff" }}>
                {activeSlice ? `${activeSlice.percent}%` : centerValue}
              </strong>
            </div>
          </div>

          <div className="report-donut-legend">
            {segments.map((seg) => (
              <div
                key={seg.key}
                className={`report-donut-row ${activeKey === seg.key ? "is-active" : ""}`}
                onMouseEnter={() => setActiveKey(seg.key)}
                onMouseLeave={() => setActiveKey(null)}
              >
                <span className="report-donut-dot" style={{ background: seg.color }} />
                <span className="report-donut-name">{seg.label}</span>
                <strong style={{ color: seg.tone === "danger" ? TONE_COLOR.danger : "#fff" }}>
                  {formatValue(seg.value)}
                </strong>
                <small className="muted">{seg.percent}%</small>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
