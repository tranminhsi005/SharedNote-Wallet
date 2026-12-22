import { useEffect, useMemo, useState } from "react";
import { useQueries, useQuery } from "@tanstack/react-query";
import { Link, useLocation, useNavigate, useSearchParams } from "react-router-dom";
import { BarChart3, LayoutGrid } from "lucide-react";
import { api } from "../../lib/apiClient";
import type { Note, Statistics, Transaction, Wallet } from "../../lib/types";
import { date, money, unwrapData, unwrapList } from "../../lib/format";
import { AssetIcon, Card, Empty, ErrorBox, Loading, PageHeader, Select, SlidingNumber } from "../../components/ui";
import type { AiDraftHandoffState } from "../ai-agent/types";
import { OverviewReportsSection } from "./OverviewReportsSection";
import type { ReportDomain, ReportPeriod } from "./reportTypes";
import { TodoProgressBar } from "../notes/TodoProgressBar";

type NotesResult = { items: Note[]; totalItems: number };

export function DashboardAllWalletsPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const location = useLocation();
  const navigate = useNavigate();

  const initialTab = searchParams.get("tab") === "reports" ? "reports" : "overview";
  const [activeTab, setActiveTab] = useState<"overview" | "reports">(initialTab);
  const [aiReportSeed, setAiReportSeed] = useState<{
    domain?: ReportDomain;
    period?: ReportPeriod;
    fromDate?: string;
    toDate?: string;
    walletId?: string;
    nonce: number;
  } | null>(null);

  useEffect(() => {
    setActiveTab(searchParams.get("tab") === "reports" ? "reports" : "overview");
  }, [searchParams]);

  useEffect(() => {
    const aiDraft = (location.state as { aiDraft?: AiDraftHandoffState } | null)?.aiDraft;
    if (!aiDraft || aiDraft.intent !== "view_wallet_report") return;

    setAiReportSeed({
      domain: aiDraft.draft.reportDomain || undefined,
      period: aiDraft.draft.reportPeriod || undefined,
      fromDate: aiDraft.draft.reportFromDate?.slice(0, 10) || undefined,
      toDate: aiDraft.draft.reportToDate?.slice(0, 10) || undefined,
      walletId: aiDraft.draft.targetId || undefined,
      nonce: Date.now(),
    });
    setActiveTab("reports");
    navigate("/dashboard?tab=reports", { replace: true, state: null });
  }, [location.state, navigate]);

  const switchTab = (tab: "overview" | "reports") => {
    setActiveTab(tab);
    if (tab === "reports") {
      setSearchParams({ tab: "reports" }, { replace: true });
    } else {
      setSearchParams({}, { replace: true });
    }
  };

  const notes = useQuery({
    queryKey: ["notes", "dashboard"],
    queryFn: async (): Promise<NotesResult> => {
      const response = await api.get<any>("/notes", {
        params: { page: 1, pageSize: 5, sortBy: "updatedAt", sortDirection: "desc" },
      });
      const raw = response.data;
      return {
        items: raw.items ?? raw.data ?? [],
        totalItems: raw.totalItems ?? raw.pagination?.totalItems ?? raw.data?.length ?? 0,
      };
    },
  });

  const wallets = useQuery({
    queryKey: ["wallets"],
    queryFn: async () => {
      const response = await api.get<Wallet[] | { data: Wallet[] }>("/wallets");
      return unwrapList<Wallet>(response.data);
    },
  });

  const statsQueries = useQueries({
    queries: (wallets.data ?? []).map((currentWallet) => ({
      queryKey: ["statistics", currentWallet.id],
      queryFn: async () => {
        const response = await api.get<Statistics | { data: Statistics }>(
          `/wallets/${currentWallet.id}/statistics`,
        );
        return unwrapData(response.data);
      },
      retry: false,
    })),
  });

  const statsByWalletId = useMemo(() => {
    const map = new Map<string, Statistics>();
    (wallets.data ?? []).forEach((w, index) => {
      const s = statsQueries[index]?.data;
      if (s) map.set(w.id, s);
    });
    return map;
  }, [wallets.data, statsQueries]);

  // Ví có nhiều giao dịch nhất làm mặc định
  const defaultWalletId = useMemo(() => {
    if (!wallets.data?.length) return undefined;
    let maxTx = -1;
    let bestId = wallets.data[0].id;
    for (const w of wallets.data) {
      const txCount = statsByWalletId.get(w.id)?.transactionCount ?? 0;
      if (txCount > maxTx) {
        maxTx = txCount;
        bestId = w.id;
      }
    }
    return bestId;
  }, [wallets.data, statsByWalletId]);

  const [selectedWalletId, setSelectedWalletId] = useState<string | undefined>(undefined);

  const activeWalletId = selectedWalletId || defaultWalletId || wallets.data?.[0]?.id;
  const activeWallet = wallets.data?.find((w) => w.id === activeWalletId) || wallets.data?.[0];
  const activeStats = activeWallet ? statsByWalletId.get(activeWallet.id) : undefined;

  const transactionQueries = useQueries({
    queries: (wallets.data ?? []).map((currentWallet) => ({
      queryKey: ["transactions", currentWallet.id, "dashboard"],
      queryFn: async () => {
        const response = await api.get<{ items: Transaction[] }>(
          `/wallets/${currentWallet.id}/transactions`,
          { params: { page: 1, pageSize: 10, sortBy: "transactionDate", sortDirection: "desc" } },
        );
        return response.data.items ?? [];
      },
      retry: false,
    })),
  });

  const recentTransactions = transactionQueries
    .flatMap((query, index) =>
      (query.data ?? []).map((transaction) => ({ transaction, wallet: wallets.data![index] })),
    )
    .sort(
      (a, b) =>
        new Date(b.transaction.transactionDate).getTime() -
        new Date(a.transaction.transactionDate).getTime(),
    )
    .slice(0, 5);

  const transactionsLoading = transactionQueries.some((query) => query.isLoading);
  const transactionsError = transactionQueries.some((query) => query.isError);

  if (notes.isLoading || wallets.isLoading) {
    return (
      <div className="content">
        <Loading />
      </div>
    );
  }
  const noteData = notes.data ?? { items: [], totalItems: 0 };

  return (
    <div className="content dashboard-v1">
      <PageHeader
        eyebrow=""
        title="Tổng quan"
        action={
          <div className="overview-tabs" role="tablist" aria-label="Chế độ xem Tổng quan">
            <button
              type="button"
              role="tab"
              aria-selected={activeTab === "overview"}
              className={`overview-tab-btn ${activeTab === "overview" ? "is-active" : ""}`}
              onClick={() => switchTab("overview")}
            >
              <LayoutGrid size={15} />
              <span>Tổng quan</span>
            </button>
            <button
              type="button"
              role="tab"
              aria-selected={activeTab === "reports"}
              className={`overview-tab-btn ${activeTab === "reports" ? "is-active" : ""}`}
              onClick={() => switchTab("reports")}
            >
              <BarChart3 size={15} />
              <span>Báo cáo</span>
            </button>
          </div>
        }
      />

      {activeTab === "reports" ? (
        <OverviewReportsSection
          key={`${aiReportSeed?.domain ?? ""}-${aiReportSeed?.period ?? ""}-${aiReportSeed?.fromDate ?? ""}-${aiReportSeed?.toDate ?? ""}-${aiReportSeed?.walletId ?? ""}-${aiReportSeed?.nonce ?? 0}`}
          wallets={wallets.data ?? []}
          initialDomain={aiReportSeed?.domain ?? "transactions"}
          initialPeriod={aiReportSeed?.period}
          initialFromDate={aiReportSeed?.fromDate}
          initialToDate={aiReportSeed?.toDate}
          initialWalletId={aiReportSeed?.walletId}
        />
      ) : (
        <>
          <div className="grid stats-grid" style={{ marginBottom: 16 }}>
            <Card className="interactive">
              <div
                style={{
                  display: "flex",
                  justifyContent: "space-between",
                  alignItems: "center",
                  marginBottom: 8,
                  gap: 8,
                }}
              >
                <p className="stat-label" style={{ margin: 0 }}>
                  Số dư hiện tại
                </p>
                {wallets.data && wallets.data.length > 0 && (
                  <Select
                    value={activeWallet?.id || ""}
                    onChange={(e) => setSelectedWalletId(e.target.value)}
                    className="dashboard-wallet-select"
                    style={{
                      width: "auto",
                      maxWidth: "60%",
                      padding: "3px 8px",
                      fontSize: 11.5,
                      borderRadius: 8,
                      background: "#1c1c1c",
                      color: "#fff",
                      border: "1px solid #333",
                      cursor: "pointer",
                      outline: "none",
                    }}
                    aria-label="Chọn ví"
                  >
                    {wallets.data.map((w) => (
                      <option key={w.id} value={w.id}>
                        {w.name}
                      </option>
                    ))}
                  </Select>
                )}
              </div>
              <p className="stat-value">
                <SlidingNumber
                  value={money(
                    activeStats?.currentBalance ?? activeWallet?.currentBalance ?? 0,
                    activeWallet?.currency || "VND",
                  )}
                />
              </p>
              <small className="muted">
                {activeWallet?.name ? `${activeWallet.name} · ${activeWallet.currency}` : "Chưa có ví"}
              </small>
            </Card>
            <Card className="interactive">
              <p className="stat-label">Tổng thu nhập</p>
              <p className="stat-value accent">
                +<SlidingNumber value={money(activeStats?.totalIncome ?? 0, activeWallet?.currency || "VND")} />
              </p>
              <small className="accent">Theo kỳ hiện tại ({activeWallet?.name || "Ví"})</small>
            </Card>
            <Card className="interactive">
              <p className="stat-label">Tổng chi phí</p>
              <p className="stat-value danger">
                -<SlidingNumber value={money(activeStats?.totalExpense ?? 0, activeWallet?.currency || "VND")} />
              </p>
              <small className="danger">Theo kỳ hiện tại ({activeWallet?.name || "Ví"})</small>
            </Card>
            <Card className="interactive">
              <p className="stat-label">Ghi chú gần đây</p>
              <p className="stat-value">
                <SlidingNumber value={noteData.totalItems} />
              </p>
              <small className="muted">Tổng ghi chú</small>
            </Card>
          </div>
          <div className="grid two-grid">
            <Card>
              <div style={{ display: "flex", justifyContent: "space-between", marginBottom: 18 }}>
                <h2 className="h2">Ghi chú gần đây</h2>
                <Link className="asset-link" to="/notes" aria-label="Mở trang ghi chú" title="Mở trang ghi chú">
                  <AssetIcon name="linkto.png" size={23} />
                </Link>
              </div>
              {notes.isError ? (
                <ErrorBox onRetry={() => notes.refetch()} />
              ) : noteData.items.length ? (
                <div className="list">
                  {noteData.items.map((note) => (
                    <Link className="list-row list-row-link" to={`/notes/${note.id}`} key={note.id}>
                      <span className="dot" style={{ background: note.color || "var(--accent)" }} />
                      <div className="grow">
                        <strong className="truncate" style={{ display: "block" }}>
                          {note.title || "Không tiêu đề"}
                        </strong>
                        <small className="muted">Cập nhật {date(note.updatedAt)}</small>
                        <TodoProgressBar
                          completed={note.completedTodoCount ?? 0}
                          total={note.totalTodoCount ?? 0}
                          compact
                        />
                      </div>
                      {note.isPinned && <span className="badge badge-accent">Đã ghim</span>}
                    </Link>
                  ))}
                </div>
              ) : (
                <Empty title="Chưa có ghi chú">Tạo ghi chú đầu tiên để bắt đầu.</Empty>
              )}
            </Card>
            <Card>
              <div style={{ display: "flex", justifyContent: "space-between", marginBottom: 18 }}>
                <h2 className="h2">Giao dịch gần đây</h2>
                <Link className="asset-link" to="/wallets" aria-label="Mở trang ví" title="Mở trang ví">
                  <AssetIcon name="linkto.png" size={23} />
                </Link>
              </div>
              {transactionsError ? (
                <ErrorBox onRetry={() => transactionQueries.forEach((query) => query.refetch())} />
              ) : transactionsLoading ? (
                <Loading />
              ) : recentTransactions.length ? (
                <div className="list">
                  {recentTransactions.map(({ transaction, wallet: transactionWallet }) => (
                    <Link
                      className="list-row list-row-link"
                      to={`/wallets/${transactionWallet.id}?tx=${transaction.id}`}
                      key={`${transactionWallet.id}-${transaction.id}`}
                    >
                      <span className={`dot ${transaction.type === 2 ? "danger" : ""}`} />
                      <div className="grow">
                        <strong>{transaction.description || "Giao dịch"}</strong>
                        <small className="muted" style={{ display: "block" }}>
                          {transactionWallet.name} · {date(transaction.transactionDate)}
                        </small>
                      </div>
                      <strong className={transaction.type === 1 ? "accent" : "danger"}>
                        {transaction.type === 1 ? "+" : "-"}
                        {money(transaction.amount, transactionWallet.currency)}
                      </strong>
                    </Link>
                  ))}
                </div>
              ) : (
                <Empty title="Chưa có giao dịch">Các giao dịch của tất cả ví sẽ hiển thị ở đây.</Empty>
              )}
            </Card>
          </div>
        </>
      )}
    </div>
  );
}
