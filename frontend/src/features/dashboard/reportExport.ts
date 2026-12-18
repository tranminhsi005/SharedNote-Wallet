import { TONE_COLOR, type BarSeriesDef } from "./ReportCharts";
import type { ReportBarBucket, ReportPieSlice } from "./reportTypes";

export type ReportKpiExport = {
  label: string;
  value: string;
  tone?: "accent" | "danger" | "default";
};

export type ReportExportSpec = {
  fileBaseName: string;
  title: string;
  periodLabel: string;
  rangeLabel: string;
  walletLabel?: string;
  kpis: ReportKpiExport[];
  barTitle: string;
  buckets: ReportBarBucket[];
  series: BarSeriesDef[];
  pieTitle: string;
  slices: ReportPieSlice[];
  centerLabel: string;
  centerValue: string;
  formatValue: (v: number) => string;
  detailHeaders: string[];
  detailRows: Array<Array<string | number>>;
};

function sanitizeCsvCell(value: string | number | null | undefined): string {
  if (value === null || value === undefined) return "";
  if (typeof value === "number") return Number.isFinite(value) ? String(value) : "";
  const str = String(value);
  // Protect Excel/Sheets from CSV formula injection on text cells
  const safe = /^[=+\-@\t\r]/.test(str) ? `'${str}` : str;
  const escaped = safe.replace(/"/g, '""');
  return /[",\n\r]/.test(escaped) ? `"${escaped}"` : escaped;
}

function toCsvLine(cells: Array<string | number | null | undefined>): string {
  return cells.map(sanitizeCsvCell).join(",");
}

function triggerDownload(blob: Blob, fileName: string) {
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  window.setTimeout(() => URL.revokeObjectURL(url), 2500);
}

export function exportReportCsv(spec: ReportExportSpec) {
  const lines: string[] = [];

  lines.push(toCsvLine(["BÁO CÁO SHAREDNOTE", spec.title]));
  lines.push(toCsvLine(["Kỳ lọc", spec.periodLabel]));
  lines.push(toCsvLine(["Khoảng thời gian", spec.rangeLabel]));
  if (spec.walletLabel) {
    lines.push(toCsvLine(["Phạm vi ví", spec.walletLabel]));
  }
  lines.push(toCsvLine(["Thời điểm xuất", new Date().toLocaleString("vi-VN")]));
  lines.push("");

  lines.push(toCsvLine(["TỔNG HỢP KPI", "Giá trị"]));
  for (const kpi of spec.kpis) {
    lines.push(toCsvLine([kpi.label, kpi.value]));
  }
  lines.push("");

  lines.push(toCsvLine([`DỮ LIỆU BIỂU ĐỒ CỘT - ${spec.barTitle}`, ...spec.series.map((s) => s.label)]));
  for (const b of spec.buckets) {
    lines.push(toCsvLine([b.label, ...spec.series.map((s) => b[s.key])]));
  }
  lines.push("");

  const totalAbs = spec.slices.reduce((sum, s) => sum + Math.abs(s.value), 0);
  lines.push(toCsvLine([`DỮ LIỆU BIỂU ĐỒ TRÒN - ${spec.pieTitle}`, "Giá trị", "Tỷ lệ (%)"]));
  for (const s of spec.slices) {
    const pct = totalAbs > 0 ? ((Math.abs(s.value) / totalAbs) * 100).toFixed(1) : "0.0";
    lines.push(toCsvLine([s.label, s.value, `${pct}%`]));
  }
  lines.push("");

  lines.push(toCsvLine(spec.detailHeaders));
  for (const row of spec.detailRows) {
    lines.push(toCsvLine(row));
  }

  const csvContent = `\uFEFF${lines.join("\r\n")}`;
  const blob = new Blob([csvContent], { type: "text/csv;charset=utf-8;" });
  triggerDownload(blob, `${spec.fileBaseName}.csv`);
}

function drawRoundedRect(
  ctx: CanvasRenderingContext2D,
  x: number,
  y: number,
  w: number,
  h: number,
  r: number,
) {
  const radius = Math.min(r, w / 2, h / 2);
  ctx.beginPath();
  ctx.moveTo(x + radius, y);
  ctx.lineTo(x + w - radius, y);
  ctx.quadraticCurveTo(x + w, y, x + w, y + radius);
  ctx.lineTo(x + w, y + h - radius);
  ctx.quadraticCurveTo(x + w, y + h, x + w - radius, y + h);
  ctx.lineTo(x + radius, y + h);
  ctx.quadraticCurveTo(x, y + h, x, y + h - radius);
  ctx.lineTo(x, y + radius);
  ctx.quadraticCurveTo(x, y, x + radius, y);
  ctx.closePath();
}

export function exportReportChartsPng(spec: ReportExportSpec) {
  const W = 1600;
  const H = 920;
  const canvas = document.createElement("canvas");
  canvas.width = W;
  canvas.height = H;
  const ctx = canvas.getContext("2d");
  if (!ctx) return;

  // Background matching SharedNote dark matte theme
  ctx.fillStyle = "#080808";
  ctx.fillRect(0, 0, W, H);

  // Header
  ctx.fillStyle = "#c6ff3d";
  ctx.fillRect(48, 42, 8, 56);

  ctx.fillStyle = "#ffffff";
  ctx.font = '700 30px "Plus Jakarta Sans", "Be Vietnam Pro", sans-serif';
  ctx.fillText(spec.title, 72, 68);

  ctx.fillStyle = "#9a9a9a";
  ctx.font = '500 16px "Plus Jakarta Sans", "Be Vietnam Pro", sans-serif';
  const metaText = [spec.periodLabel, spec.rangeLabel, spec.walletLabel].filter(Boolean).join("  ·  ");
  ctx.fillText(metaText, 72, 96);

  // KPI strip
  const kpiCount = Math.max(1, spec.kpis.length);
  const kpiGap = 16;
  const kpiW = (W - 96 - kpiGap * (kpiCount - 1)) / kpiCount;
  spec.kpis.forEach((kpi, idx) => {
    const kx = 48 + idx * (kpiW + kpiGap);
    const ky = 122;
    ctx.fillStyle = "#121212";
    drawRoundedRect(ctx, kx, ky, kpiW, 84, 14);
    ctx.fill();
    ctx.strokeStyle = "#242424";
    ctx.lineWidth = 1.5;
    ctx.stroke();

    ctx.fillStyle = "#8a8a8a";
    ctx.font = '600 13px "Plus Jakarta Sans", sans-serif';
    ctx.fillText(kpi.label.toUpperCase(), kx + 18, ky + 30);

    ctx.fillStyle =
      kpi.tone === "danger" ? "#f87171" : kpi.tone === "accent" ? "#c6ff3d" : "#ffffff";
    ctx.font = '800 24px "Plus Jakarta Sans", sans-serif';
    ctx.fillText(kpi.value, kx + 18, ky + 64);
  });

  // Left card: Bar Chart
  const leftX = 48;
  const cardY = 228;
  const leftW = 910;
  const cardH = 640;
  ctx.fillStyle = "#111111";
  drawRoundedRect(ctx, leftX, cardY, leftW, cardH, 20);
  ctx.fill();
  ctx.strokeStyle = "#242424";
  ctx.stroke();

  ctx.fillStyle = "#ffffff";
  ctx.font = '700 20px "Plus Jakarta Sans", sans-serif';
  ctx.fillText(spec.barTitle, leftX + 28, cardY + 42);

  // Bar legend
  let lx = leftX + 28;
  spec.series.forEach((s) => {
    ctx.fillStyle = s.color;
    ctx.fillRect(lx, cardY + 62, 14, 14);
    ctx.fillStyle = "#d4d4d4";
    ctx.font = '500 14px "Plus Jakarta Sans", sans-serif';
    ctx.fillText(s.label, lx + 20, cardY + 74);
    lx += ctx.measureText(s.label).width + 48;
  });

  const bx = leftX + 86;
  const by = cardY + 104;
  const bw = leftW - 118;
  const bh = cardH - 180;

  let maxBar = 0;
  spec.buckets.forEach((b) => {
    spec.series.forEach((s) => {
      maxBar = Math.max(maxBar, Math.abs(b[s.key]));
    });
  });
  maxBar = maxBar <= 0 ? 1 : maxBar * 1.15;

  for (let i = 0; i <= 4; i++) {
    const ratio = i / 4;
    const gy = by + bh * (1 - ratio);
    ctx.strokeStyle = "#242424";
    ctx.lineWidth = 1;
    ctx.beginPath();
    ctx.moveTo(bx, gy);
    ctx.lineTo(bx + bw, gy);
    ctx.stroke();

    ctx.fillStyle = "#888888";
    ctx.font = '500 12px "Plus Jakarta Sans", sans-serif';
    ctx.textAlign = "right";
    ctx.fillText(spec.formatValue(Math.round(maxBar * ratio)), bx - 10, gy + 4);
  }
  ctx.textAlign = "left";

  const bucketCount = Math.max(1, spec.buckets.length);
  const groupW = bw / bucketCount;
  const innerW = Math.min(groupW * 0.7, 74);
  const gap = spec.series.length > 1 ? 6 : 0;
  const barW = Math.max(8, (innerW - gap * (spec.series.length - 1)) / spec.series.length);

  spec.buckets.forEach((b, idx) => {
    const cx = bx + groupW * idx + groupW / 2;
    const sx = cx - innerW / 2;
    spec.series.forEach((s, sIdx) => {
      const val = b[s.key];
      const mag = Math.abs(val);
      const h = mag > 0 ? Math.max(4, (mag / maxBar) * bh) : 0;
      const x = sx + sIdx * (barW + gap);
      const y = by + bh - h;
      ctx.fillStyle = val < 0 ? "#f87171" : s.color;
      if (h > 0) {
        drawRoundedRect(ctx, x, y, barW, h, 4);
        ctx.fill();
      }
    });

    ctx.fillStyle = "#a3a3a3";
    ctx.font = '500 12px "Plus Jakarta Sans", sans-serif';
    ctx.textAlign = "center";
    const lbl = b.label.length > 14 ? `${b.label.slice(0, 13)}…` : b.label;
    ctx.fillText(lbl, cx, by + bh + 26);
  });
  ctx.textAlign = "left";

  // Right card: Donut Chart
  const rightX = leftX + leftW + 24;
  const rightW = W - rightX - 48;
  ctx.fillStyle = "#111111";
  drawRoundedRect(ctx, rightX, cardY, rightW, cardH, 20);
  ctx.fill();
  ctx.strokeStyle = "#242424";
  ctx.stroke();

  ctx.fillStyle = "#ffffff";
  ctx.font = '700 20px "Plus Jakarta Sans", sans-serif';
  ctx.fillText(spec.pieTitle, rightX + 28, cardY + 42);

  const nonZero = spec.slices.filter((s) => Math.abs(s.value) > 0);
  const totalAbs = nonZero.reduce((sum, s) => sum + Math.abs(s.value), 0);
  const dcx = rightX + rightW / 2;
  const dcy = cardY + 230;
  const dr = 115;

  ctx.strokeStyle = "#202020";
  ctx.lineWidth = 34;
  ctx.beginPath();
  ctx.arc(dcx, dcy, dr, 0, Math.PI * 2);
  ctx.stroke();

  let startAngle = -Math.PI / 2;
  nonZero.forEach((s) => {
    const sweep = totalAbs > 0 ? (Math.abs(s.value) / totalAbs) * Math.PI * 2 : 0;
    ctx.strokeStyle = TONE_COLOR[s.tone] ?? "#c6ff3d";
    ctx.lineWidth = 34;
    ctx.beginPath();
    ctx.arc(dcx, dcy, dr, startAngle, startAngle + sweep);
    ctx.stroke();
    startAngle += sweep;
  });

  ctx.textAlign = "center";
  ctx.fillStyle = "#9a9a9a";
  ctx.font = '500 13px "Plus Jakarta Sans", sans-serif';
  ctx.fillText(spec.centerLabel, dcx, dcy - 8);
  ctx.fillStyle = "#ffffff";
  ctx.font = '800 22px "Plus Jakarta Sans", sans-serif';
  ctx.fillText(spec.centerValue, dcx, dcy + 22);
  ctx.textAlign = "left";

  // Donut legend rows
  let rowY = cardY + 410;
  nonZero.slice(0, 6).forEach((s) => {
    const pct = totalAbs > 0 ? ((Math.abs(s.value) / totalAbs) * 100).toFixed(1) : "0.0";
    ctx.fillStyle = TONE_COLOR[s.tone] ?? "#c6ff3d";
    ctx.beginPath();
    ctx.arc(rightX + 36, rowY - 5, 6, 0, Math.PI * 2);
    ctx.fill();

    ctx.fillStyle = "#e5e5e5";
    ctx.font = '500 15px "Plus Jakarta Sans", sans-serif';
    ctx.fillText(s.label, rightX + 54, rowY);

    ctx.textAlign = "right";
    ctx.fillStyle = s.tone === "danger" ? "#f87171" : "#ffffff";
    ctx.font = '700 15px "Plus Jakarta Sans", sans-serif';
    ctx.fillText(`${spec.formatValue(s.value)} (${pct}%)`, rightX + rightW - 28, rowY);
    ctx.textAlign = "left";
    rowY += 34;
  });

  canvas.toBlob((blob) => {
    if (blob) {
      triggerDownload(blob, `${spec.fileBaseName}-bieu-do.png`);
    }
  }, "image/png");
}

export function exportCsvWithChart(spec: ReportExportSpec) {
  exportReportCsv(spec);
  window.setTimeout(() => {
    exportReportChartsPng(spec);
  }, 180);
}
