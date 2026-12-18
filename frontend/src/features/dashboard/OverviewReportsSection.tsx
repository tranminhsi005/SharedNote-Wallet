import { useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import {
  ChevronLeft,
  ChevronRight,
  Download,
  FileSpreadsheet,
  FileText,
  Image as ImageIcon,
  ListTodo,
  Receipt,
  Wallet as WalletIcon,
} from "lucide-react";
import { api } from "../../lib/apiClient";
import { date, money } from "../../lib/format";
import type { ApiResponse, Wallet } from "../../lib/types";
import { Button, Card, Empty, ErrorBox, Loading, Select, SlidingNumber } from "../../components/ui";
import { ReportBarChart, ReportDonutChart, TONE_COLOR, type BarSeriesDef } from "./ReportCharts";
import { exportCsvWithChart, exportReportChartsPng, exportReportCsv, type ReportExportSpec } from "./reportExport";
import type { OverviewReportResponse, ReportDomain, ReportPeriod } from "./reportTypes";

interface OverviewReportsSectionProps {
  wallets: Wallet[];
  initialDomain?: ReportDomain;
  initialPeriod?: ReportPeriod;
  initialFromDate?: string;
  initialToDate?: string;
  initialWalletId?: string;
}

function toIsoDate(d: Date): string {
  const y = d.getFullYear();
  const m = String(d.getMonth() + 1).padStart(2, "0");
  const day = String(d.getDate()).padStart(2, "0");
  return `${y}-${m}-${day}`;
}

function getMonday(anchor: Date): Date {
  const d = new Date(anchor);
  const diff = (d.getDay() - 1 + 7) % 7;
  d.setDate(d.getDate() - diff);
  return d;
}

function computePeriodRange(
  period: ReportPeriod,
  anchor: Date,
  customFrom: string,
  customTo: string,
): { from: string; to: string; label: string } {
  if (period === "week") {
    const mon = getMonday(anchor);
    const sun = new Date(mon);
    sun.setDate(mon.getDate() + 6);
    return {
      from: toIsoDate(mon),
      to: toIsoDate(sun),
      label: `Tuần ${mon.toLocaleDateString("vi-VN")} – ${sun.toLocaleDateString("vi-VN")}`,
    };
  }
  if (period === "year") {
    const y = anchor.getFullYear();
    return {
      from: `${y}-01-01`,
      to: `${y}-12-31`,
      label: `Năm ${y}`,
    };
  }
  if (period === "custom" && customFrom && customTo) {
    const [f, t] = customFrom <= customTo ? [customFrom, customTo] : [customTo, customFrom];
    return {
      from: f,
      to: t,
      label: `${new Date(f).toLocaleDateString("vi-VN")} – ${new Date(t).toLocaleDateString("vi-VN")}`,
    };
  }

  const first = new Date(anchor.getFullYear(), anchor.getMonth(), 1);
  const last = new Date(anchor.getFullYear(), anchor.getMonth() + 1, 0);
  return {
    from: toIsoDate(first),
    to: toIsoDate(last),
    label: `Tháng ${anchor.getMonth() + 1}/${anchor.getFullYear()}`,
  };
}

const DOMAIN_OPTIONS: Array<{ id: ReportDomain; label: string; icon: typeof Receipt }> = [
  { id: "transactions", label: "Giao dịch", icon: Receipt },
  { id: "wallets", label: "Ví", icon: WalletIcon },
  { id: "todos", label: "Công việc (Todo)", icon: ListTodo },
  { id: "notes", label: "Ghi chú", icon: FileText },
];

const PERIOD_OPTIONS: Array<{ id: ReportPeriod; label: string }> = [
  { id: "week", label: "Theo tuần" },
  { id: "month", label: "Theo tháng" },
  { id: "year", label: "Theo năm" },
  { id: "custom", label: "Tùy chọn" },
];

const priorityLabel = (p: number) =>
  p === 4 ? "Khẩn cấp" : p === 3 ? "Cao" : p === 2 ? "Trung bình" : "Thấp";

export function OverviewReportsSection({
  wallets,
  initialDomain = "transactions",
  initialPeriod,
  initialFromDate = "",
  initialToDate = "",
  initialWalletId = "",
}: OverviewReportsSectionProps) {
  const [domain, setDomain] = useState<ReportDomain>(initialDomain);
  const [period, setPeriod] = useState<ReportPeriod>(
    initialPeriod ?? (initialFromDate || initialToDate ? "custom" : "month"),
  );
  const [anchorDate, setAnchorDate] = useState<Date>(() => new Date());
  const [customFrom, setCustomFrom] = useState<string>(() => {
    if (initialFromDate) return initialFromDate;
    const now = new Date();
    return toIsoDate(new Date(now.getFullYear(), now.getMonth(), 1));
  });
  const [customTo, setCustomTo] = useState<string>(() => {
    if (initialToDate) return initialToDate;
    const now = new Date();
    return toIsoDate(new Date(now.getFullYear(), now.getMonth() + 1, 0));
  });
  const [selectedWalletId, setSelectedWalletId] = useState<string>(initialWalletId);

  const range = useMemo(
    () => computePeriodRange(period, anchorDate, customFrom, customTo),
    [anchorDate, customFrom, customTo, period],
  );

  const tzOffsetMinutes = useMemo(() => new Date().getTimezoneOffset(), []);

  const reportQuery = useQuery({
    queryKey: ["overview-report", period, range.from, range.to, selectedWalletId, tzOffsetMinutes],
    queryFn: async () => {
      const response = await api.get<ApiResponse<OverviewReportResponse>>("/reports/overview", {
        params: {
          period,
          fromDate: range.from,
          toDate: range.to,
          walletId: selectedWalletId || undefined,
          tzOffsetMinutes,
        },
      });
      return response.data.data;
    },
  });

  const stepPeriod = (dir: -1 | 1) => {
    setAnchorDate((prev) => {
      const next = new Date(prev);
      if (period === "week") next.setDate(next.getDate() + dir * 7);
      else if (period === "month") next.setMonth(next.getMonth() + dir);
      else if (period === "year") next.setFullYear(next.getFullYear() + dir);
      return next;
    });
  };

  const selectedWalletName = useMemo(
    () => wallets.find((w) => w.id === selectedWalletId)?.name ?? "Tất cả ví",
    [selectedWalletId, wallets],
  );

  const report = reportQuery.data;

  const exportSpec = useMemo<ReportExportSpec | null>(() => {
    if (!report) return null;
    const periodLabel = PERIOD_OPTIONS.find((p) => p.id === period)?.label ?? "Theo tháng";
    const fileTag = `${domain}-${range.from}-den-${range.to}`;

    if (domain === "transactions") {
      const s = report.transactions;
      const cur = s.currency || "VND";
      const fmt = (v: number) => money(v, cur);
      const series: BarSeriesDef[] = [
        { key: "primary", label: "Thu nhập", color: TONE_COLOR.accent },
        { key: "secondary", label: "Chi phí", color: TONE_COLOR.danger },
      ];
      return {
        fileBaseName: `bao-cao-${fileTag}`,
        title: "Báo cáo Giao dịch",
        periodLabel,
        rangeLabel: range.label,
        walletLabel: selectedWalletName,
        kpis: [
          { label: "Tổng thu", value: `+${fmt(s.totalIncome)}`, tone: "accent" },
          { label: "Tổng chi", value: `-${fmt(s.totalExpense)}`, tone: "danger" },
          {
            label: "Chênh lệch ròng",
            value: `${s.netChange >= 0 ? "+" : "-"}${fmt(Math.abs(s.netChange))}`,
            tone: s.netChange >= 0 ? "accent" : "danger",
          },
          { label: "Số giao dịch", value: String(s.totalCount), tone: "default" },
        ],
        barTitle: "Biểu đồ cột Thu / Chi theo kỳ",
        buckets: s.barSeries,
        series,
        pieTitle: "Tỷ trọng Thu nhập & Chi phí",
        slices: s.pieSlices,
        centerLabel: "Tổng giao dịch",
        centerValue: String(s.totalCount),
        formatValue: fmt,
        detailHeaders: ["Ngày giao dịch", "Ví", "Loại", "Số tiền", "Tiền tệ", "Mô tả"],
        detailRows: s.items.map((tx) => [
          new Date(tx.transactionDate).toLocaleString("vi-VN"),
          tx.walletName,
          tx.type === 1 ? "Thu nhập" : "Chi phí",
          tx.type === 1 ? tx.amount : -tx.amount,
          tx.currency,
          tx.description,
        ]),
      };
    }

    if (domain === "wallets") {
      const s = report.wallets;
      const cur = s.primaryCurrency || "VND";
      const fmt = (v: number) => money(v, cur);
      const series: BarSeriesDef[] = [
        { key: "primary", label: "Số dư hiện tại", color: TONE_COLOR.white },
        { key: "tertiary", label: "Thu trong kỳ", color: TONE_COLOR.accent },
        { key: "secondary", label: "Chi trong kỳ", color: TONE_COLOR.danger },
      ];
      return {
        fileBaseName: `bao-cao-${fileTag}`,
        title: "Báo cáo Ví & Ngân sách",
        periodLabel,
        rangeLabel: range.label,
        walletLabel: selectedWalletName,
        kpis: [
          { label: "Tổng số ví", value: String(s.totalWallets), tone: "default" },
          {
            label: `Tổng số dư (${cur})`,
            value: fmt(s.totalBalancePrimaryCurrency),
            tone: s.totalBalancePrimaryCurrency < 0 ? "danger" : "accent",
          },
          { label: "Tổng chi kỳ này", value: `-${fmt(s.totalExpenseInPeriod)}`, tone: "danger" },
          {
            label: "Ví âm / Vượt ngân sách",
            value: String(s.overBudgetOrNegativeCount),
            tone: s.overBudgetOrNegativeCount > 0 ? "danger" : "default",
          },
        ],
        barTitle: "Biểu đồ cột Số dư & Thu/Chi theo ví",
        buckets: s.barSeries,
        series,
        pieTitle: "Phân bổ số dư các ví",
        slices: s.pieSlices,
        centerLabel: `Tổng (${cur})`,
        centerValue: fmt(s.totalBalancePrimaryCurrency),
        formatValue: fmt,
        detailHeaders: [
          "Tên ví",
          "Loại ví",
          "Tiền tệ",
          "Số dư hiện tại",
          "Thu trong kỳ",
          "Chi trong kỳ",
          "Ngân sách tháng",
          "Số giao dịch",
          "Cảnh báo",
        ],
        detailRows: s.items.map((w) => [
          w.name,
          w.type,
          w.currency,
          w.currentBalance,
          w.incomeInPeriod,
          w.expenseInPeriod,
          w.monthlyBudget ?? "",
          w.transactionCount,
          w.isNegative ? "Số dư âm" : w.isOverBudget ? "Vượt ngân sách" : "Bình thường",
        ]),
      };
    }

    if (domain === "todos") {
      const s = report.todos;
      const fmt = (v: number) => `${v} việc`;
      const series: BarSeriesDef[] = [
        { key: "primary", label: "Hoàn thành", color: TONE_COLOR.accent },
        { key: "secondary", label: "Đang làm", color: TONE_COLOR.white },
        { key: "tertiary", label: "Quá hạn", color: TONE_COLOR.danger },
      ];
      return {
        fileBaseName: `bao-cao-${fileTag}`,
        title: "Báo cáo Công việc (Todo)",
        periodLabel,
        rangeLabel: range.label,
        kpis: [
          { label: "Tổng công việc", value: String(s.totalInPeriod), tone: "default" },
          { label: "Đã hoàn thành", value: `${s.completedCount} (${s.completionRate}%)`, tone: "accent" },
          { label: "Quá hạn", value: String(s.overdueCount), tone: s.overdueCount > 0 ? "danger" : "default" },
          { label: "Mức khẩn cấp", value: String(s.urgentCount), tone: s.urgentCount > 0 ? "danger" : "default" },
        ],
        barTitle: "Biểu đồ cột Tiến độ công việc",
        buckets: s.barSeries,
        series,
        pieTitle: "Tỷ lệ trạng thái công việc",
        slices: s.pieSlices,
        centerLabel: "Hoàn thành",
        centerValue: `${s.completionRate}%`,
        formatValue: fmt,
        detailHeaders: ["Công việc", "Ghi chú", "Ưu tiên", "Trạng thái", "Hạn hoàn thành"],
        detailRows: s.items.map((t) => [
          t.title,
          t.noteTitle,
          priorityLabel(t.priority),
          t.isCompleted ? "Hoàn thành" : t.isOverdue ? "Quá hạn" : "Đang làm",
          t.dueDate ? new Date(t.dueDate).toLocaleString("vi-VN") : "Không đặt hạn",
        ]),
      };
    }

    const s = report.notes;
    const fmt = (v: number) => `${v} ghi chú`;
    const series: BarSeriesDef[] = [
      { key: "primary", label: "Hoạt động", color: TONE_COLOR.accent },
      { key: "secondary", label: "Hết hạn", color: TONE_COLOR.danger },
    ];
    return {
      fileBaseName: `bao-cao-${fileTag}`,
      title: "Báo cáo Ghi chú",
      periodLabel,
      rangeLabel: range.label,
      kpis: [
        { label: "Ghi chú trong kỳ", value: String(s.totalInPeriod), tone: "default" },
        { label: "Đang hoạt động", value: String(s.activeCount), tone: "accent" },
        { label: "Đã ghim", value: String(s.pinnedCount), tone: "default" },
        { label: "Đã hết hạn", value: String(s.expiredCount), tone: s.expiredCount > 0 ? "danger" : "default" },
      ],
      barTitle: "Biểu đồ cột Ghi chú theo kỳ",
      buckets: s.barSeries,
      series,
      pieTitle: "Cơ cấu trạng thái ghi chú",
      slices: s.pieSlices,
      centerLabel: "Tổng ghi chú",
      centerValue: String(s.totalInPeriod),
      formatValue: fmt,
      detailHeaders: ["Tiêu đề", "Ghim", "Chia sẻ", "Trạng thái", "Số việc", "Cập nhật gần nhất"],
      detailRows: s.items.map((n) => [
        n.title,
        n.isPinned ? "Có" : "Không",
        n.isShared ? "Được chia sẻ" : "Chính chủ",
        n.isExpired ? "Đã hết hạn" : "Hoạt động",
        n.todoCount,
        new Date(n.updatedAt).toLocaleString("vi-VN"),
      ]),
    };
  }, [domain, period, range.from, range.label, range.to, report, selectedWalletName]);

  return (
    <div className="report-section">
      <Card className="report-toolbar-card">
        <div className="report-toolbar-top">
          <div className="report-domain-tabs" role="tablist" aria-label="Loại báo cáo">
            {DOMAIN_OPTIONS.map((opt) => {
              const Icon = opt.icon;
              const active = domain === opt.id;
              return (
                <button
                  key={opt.id}
                  type="button"
                  role="tab"
                  aria-selected={active}
                  className={`report-tab-btn ${active ? "is-active" : ""}`}
                  onClick={() => setDomain(opt.id)}
                >
                  <Icon size={15} />
                  <span>{opt.label}</span>
                </button>
              );
            })}
          </div>

          <div className="report-export-group">
            <Button
              type="button"
              disabled={!exportSpec}
              onClick={() => exportSpec && exportCsvWithChart(exportSpec)}
              title="Tải xuống file CSV chi tiết và ảnh PNG biểu đồ"
            >
              <Download size={15} /> Xuất CSV + Biểu đồ
            </Button>
            <Button
              type="button"
              variant="ghost"
              disabled={!exportSpec}
              onClick={() => exportSpec && exportReportCsv(exportSpec)}
              title="Chỉ xuất file CSV"
            >
              <FileSpreadsheet size={15} /> CSV
            </Button>
            <Button
              type="button"
              variant="ghost"
              disabled={!exportSpec}
              onClick={() => exportSpec && exportReportChartsPng(exportSpec)}
              title="Chỉ tải ảnh biểu đồ PNG"
            >
              <ImageIcon size={15} /> Ảnh biểu đồ
            </Button>
          </div>
        </div>

        <div className="report-filters-row">
          <div className="report-period-pills">
            {PERIOD_OPTIONS.map((opt) => (
              <button
                key={opt.id}
                type="button"
                className={`report-period-btn ${period === opt.id ? "is-active" : ""}`}
                onClick={() => setPeriod(opt.id)}
              >
                {opt.label}
              </button>
            ))}
          </div>

          {period !== "custom" ? (
            <div className="report-stepper">
              <button
                type="button"
                className="icon-btn"
                onClick={() => stepPeriod(-1)}
                aria-label="Kỳ trước"
              >
                <ChevronLeft size={16} />
              </button>
              <span className="report-range-badge">{range.label}</span>
              <button
                type="button"
                className="icon-btn"
                onClick={() => stepPeriod(1)}
                aria-label="Kỳ sau"
              >
                <ChevronRight size={16} />
              </button>
            </div>
          ) : (
            <div className="report-custom-dates">
              <input
                type="date"
                className="input"
                value={customFrom}
                onChange={(e) => setCustomFrom(e.target.value)}
                aria-label="Từ ngày"
              />
              <span className="muted">đến</span>
              <input
                type="date"
                className="input"
                value={customTo}
                onChange={(e) => setCustomTo(e.target.value)}
                aria-label="Đến ngày"
              />
            </div>
          )}

          {(domain === "transactions" || domain === "wallets") && wallets.length > 0 && (
            <Select
              value={selectedWalletId}
              onChange={(e) => setSelectedWalletId(e.target.value)}
              aria-label="Lọc theo ví"
              style={{ width: "auto", minWidth: 180 }}
            >
              <option value="">Tất cả ví</option>
              {wallets.map((w) => (
                <option key={w.id} value={w.id}>
                  {w.name} ({w.currency})
                </option>
              ))}
            </Select>
          )}
        </div>
      </Card>

      {reportQuery.isLoading ? (
        <Loading />
      ) : reportQuery.isError || !report || !exportSpec ? (
        <ErrorBox onRetry={() => reportQuery.refetch()} />
      ) : (
        <>
          <div className="grid stats-grid">
            {exportSpec.kpis.map((kpi) => (
              <Card key={kpi.label} className="interactive">
                <p className="stat-label">{kpi.label}</p>
                <p
                  className={`stat-value ${
                    kpi.tone === "danger" ? "danger" : kpi.tone === "accent" ? "accent" : ""
                  }`}
                >
                  <SlidingNumber value={kpi.value} />
                </p>
              </Card>
            ))}
          </div>

          <div className="report-charts-grid">
            <Card>
              <ReportBarChart
                title={exportSpec.barTitle}
                subtitle={range.label}
                buckets={exportSpec.buckets}
                series={exportSpec.series}
                formatValue={exportSpec.formatValue}
                isCurrency={domain === "transactions" || domain === "wallets"}
              />
            </Card>
            <Card>
              <ReportDonutChart
                title={exportSpec.pieTitle}
                subtitle={range.label}
                slices={exportSpec.slices}
                centerLabel={exportSpec.centerLabel}
                centerValue={exportSpec.centerValue}
                formatValue={exportSpec.formatValue}
              />
            </Card>
          </div>

          <Card>
            <div className="report-detail-head">
              <h2 className="h2">Chi tiết trong kỳ ({exportSpec.detailRows.length})</h2>
              <small className="muted">Nhấn vào từng dòng để đi tới trang chi tiết</small>
            </div>

            {domain === "transactions" && (
              report.transactions.items.length ? (
                <div className="list">
                  {report.transactions.items.slice(0, 40).map((tx) => (
                    <Link
                      key={tx.id}
                      className="list-row list-row-link"
                      to={`/wallets/${tx.walletId}?tx=${tx.id}`}
                    >
                      <span className={`dot ${tx.type === 2 ? "danger" : ""}`} />
                      <div className="grow">
                        <strong>{tx.description || "Giao dịch"}</strong>
                        <small className="muted" style={{ display: "block" }}>
                          {tx.walletName} · {date(tx.transactionDate)}
                        </small>
                      </div>
                      <strong className={tx.type === 1 ? "accent" : "danger"}>
                        {tx.type === 1 ? "+" : "-"}
                        {money(tx.amount, tx.currency)}
                      </strong>
                    </Link>
                  ))}
                </div>
              ) : (
                <Empty title="Không có giao dịch trong kỳ này" />
              )
            )}

            {domain === "wallets" && (
              report.wallets.items.length ? (
                <div className="list">
                  {report.wallets.items.map((w) => (
                    <Link key={w.id} className="list-row list-row-link" to={`/wallets/${w.id}`}>
                      <span className={`dot ${w.isNegative || w.isOverBudget ? "danger" : ""}`} />
                      <div className="grow">
                        <strong>{w.name}</strong>
                        <small className="muted" style={{ display: "block" }}>
                          {w.type} · {w.transactionCount} giao dịch · Thu +{money(w.incomeInPeriod, w.currency)} / Chi{" "}
                          <span className="danger">-{money(w.expenseInPeriod, w.currency)}</span>
                        </small>
                      </div>
                      <div style={{ textAlign: "right" }}>
                        <strong className={w.currentBalance < 0 ? "danger" : "accent"}>
                          {money(w.currentBalance, w.currency)}
                        </strong>
                        {(w.isNegative || w.isOverBudget) && (
                          <span className="badge badge-danger" style={{ display: "block", marginTop: 4 }}>
                            {w.isNegative ? "Số dư âm" : "Vượt ngân sách"}
                          </span>
                        )}
                      </div>
                    </Link>
                  ))}
                </div>
              ) : (
                <Empty title="Chưa có ví nào" />
              )
            )}

            {domain === "todos" && (
              report.todos.items.length ? (
                <div className="list">
                  {report.todos.items.slice(0, 40).map((t) => (
                    <Link key={t.id} className="list-row list-row-link" to={`/notes/${t.noteId}`}>
                      <span className={`dot ${t.isOverdue ? "danger" : ""}`} />
                      <div className="grow">
                        <strong style={{ textDecoration: t.isCompleted ? "line-through" : "none" }}>
                          {t.title}
                        </strong>
                        <small className="muted" style={{ display: "block" }}>
                          {t.noteTitle} · {priorityLabel(t.priority)}
                          {t.dueDate ? ` · Hạn ${date(t.dueDate)}` : ""}
                        </small>
                      </div>
                      <span
                        className={`badge ${
                          t.isOverdue ? "badge-danger" : t.isCompleted ? "badge-accent" : ""
                        }`}
                      >
                        {t.isCompleted ? "Hoàn thành" : t.isOverdue ? "Quá hạn" : "Đang làm"}
                      </span>
                    </Link>
                  ))}
                </div>
              ) : (
                <Empty title="Không có công việc trong kỳ này" />
              )
            )}

            {domain === "notes" && (
              report.notes.items.length ? (
                <div className="list">
                  {report.notes.items.slice(0, 40).map((n) => (
                    <Link key={n.id} className="list-row list-row-link" to={`/notes/${n.id}`}>
                      <span className={`dot ${n.isExpired ? "danger" : ""}`} />
                      <div className="grow">
                        <strong>{n.title}</strong>
                        <small className="muted" style={{ display: "block" }}>
                          Cập nhật {date(n.updatedAt)} · {n.todoCount} công việc
                        </small>
                      </div>
                      <div style={{ display: "flex", gap: 6 }}>
                        {n.isPinned && <span className="badge badge-accent">Đã ghim</span>}
                        {n.isExpired && <span className="badge badge-danger">Đã hết hạn</span>}
                      </div>
                    </Link>
                  ))}
                </div>
              ) : (
                <Empty title="Không có ghi chú nào trong kỳ này" />
              )
            )}
          </Card>
        </>
      )}
    </div>
  );
}
