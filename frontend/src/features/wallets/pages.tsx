import { useEffect, useState } from "react";
import { motion } from "framer-motion";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ArrowDownRight,
  ArrowLeftRight,
  ArrowUpRight,
  Edit3,
  Plus,
  Settings,
  Wallet as WalletIcon,
} from "lucide-react";
import { Link, useLocation, useNavigate, useParams } from "react-router-dom";
import { api } from "../../lib/apiClient";
import type {
  ApiResponse,
  Page,
  Statistics,
  Transaction,
  Wallet,
} from "../../lib/types";
import { date, extractApiError, money } from "../../lib/format";
import {
  Button,
  Card,
  Empty,
  ErrorBox,
  Loading,
  PageHeader,
  SlidingNumber,
} from "../../components/ui";
import { AssetIcon } from "../../components/ui";
import { VoiceEvidenceBanner, focusFirstMissingField } from "../ai-agent/VoiceEvidenceBanner";
import type { AiDraftHandoffState, VoiceDraftMissingField } from "../ai-agent/types";
export function WalletsPage() {
  const location = useLocation();
  const navigate = useNavigate();
  const q = useQuery({
    queryKey: ["wallets"],
    queryFn: async () => {
      const r = await api.get<Wallet[] | ApiResponse<Wallet[]>>("/wallets");
      return Array.isArray(r.data) ? r.data : r.data.data;
    },
  });
  const [show, setShow] = useState(false);
  const [aiEvidence, setAiEvidence] = useState<AiDraftHandoffState | null>(null);
  const [aiChecked, setAiChecked] = useState(false);
  const [form, setForm] = useState({
    name: "Ví cá nhân",
    type: "Personal",
    currency: "VND",
    initialBalance: "0",
    allowNegativeBalance: false,
    monthlyBudget: "",
    description: "",
  });

  useEffect(() => {
    const aiDraft = (location.state as { aiDraft?: AiDraftHandoffState } | null)?.aiDraft;
    if (!aiDraft || aiDraft.intent !== "create_wallet") return;
    setForm({
      name: aiDraft.draft.walletName ?? "",
      type: aiDraft.draft.walletType ?? "",
      currency: aiDraft.draft.walletCurrency ?? "",
      initialBalance:
        aiDraft.draft.walletInitialBalance !== null &&
        aiDraft.draft.walletInitialBalance !== undefined
          ? String(aiDraft.draft.walletInitialBalance)
          : "",
      allowNegativeBalance: Boolean(aiDraft.draft.walletAllowNegativeBalance),
      monthlyBudget:
        aiDraft.draft.walletMonthlyBudget !== null &&
        aiDraft.draft.walletMonthlyBudget !== undefined
          ? String(aiDraft.draft.walletMonthlyBudget)
          : "",
      description: aiDraft.draft.walletDescription ?? "",
    });
    setAiEvidence(aiDraft);
    setAiChecked(false);
    setShow(true);
    navigate(location.pathname + location.search, { replace: true, state: null });
  }, [location.pathname, location.search, location.state, navigate]);

  const createMissing: VoiceDraftMissingField[] = [];
  if (aiEvidence) {
    if (!form.name.trim()) createMissing.push({ field: "walletName", label: "Tên ví", required: true, suggestion: "Nhập tên cho ví mới" });
    if (!form.type.trim()) createMissing.push({ field: "walletType", label: "Loại ví", required: true, suggestion: "Ví dụ: Personal, Shared hoặc Cash" });
    if (!form.currency.trim()) createMissing.push({ field: "walletCurrency", label: "Tiền tệ", required: true, suggestion: "Ví dụ: VND, USD hoặc EUR" });
  }

  const openManualCreate = () => {
    setAiEvidence(null);
    setForm({
      name: "Ví cá nhân",
      type: "Personal",
      currency: "VND",
      initialBalance: "0",
      allowNegativeBalance: false,
      monthlyBudget: "",
      description: "",
    });
    setShow(true);
  };

  const qc = useQueryClient();
  const create = useMutation({
    mutationFn: () =>
      api.post("/wallets", {
        ...form,
        initialBalance: form.initialBalance.trim() === "" ? 0 : Number(form.initialBalance),
        monthlyBudget: form.monthlyBudget.trim() ? Number(form.monthlyBudget) : null,
      }),
    onSuccess: () => {
      setShow(false);
      setAiEvidence(null);
      qc.invalidateQueries({ queryKey: ["wallets"] });
    },
  });
  const canSubmitWallet =
    Boolean(form.name.trim()) &&
    Boolean(form.type.trim()) &&
    Boolean(form.currency.trim()) &&
    (form.initialBalance.trim() === "" || !Number.isNaN(Number(form.initialBalance))) &&
    !create.isPending;
  return (
    <div className="content wallets-v1">
      <PageHeader
        eyebrow=""
        title="Ví cá nhân"
        action={
          <Button onClick={openManualCreate}>
            <AssetIcon name="add.png" size={16} /> Tạo ví
          </Button>
        }
      />
      {q.isLoading ? (
        <Loading />
      ) : q.isError ? (
        <ErrorBox onRetry={() => q.refetch()} />
      ) : q.data?.length ? (
        <div
          className="grid wallets-grid"
          style={{ gridTemplateColumns: "repeat(auto-fill,minmax(280px,1fr))" }}
        >
          {q.data.map((w) => (
            <Link
              to={`/wallets/${w.id}`}
              key={w.id}
              style={{ textDecoration: "none", color: "#fff" }}
            >
              <Card className="interactive">
                <WalletIcon className="accent" />
                <span
                  className="badge"
                  style={{ marginTop: 10, display: "inline-flex" }}
                >
                  {w.canManage ? "Ví của tôi" : "Được chia sẻ"}
                </span>
                <p className="muted" style={{ marginBottom: 6 }}>
                  {w.type} · {w.currency}
                </p>
                <h2 className="h2">{w.name}</h2>
                <p className="stat-value" style={{ marginTop: 22 }}>
                  <SlidingNumber value={money(w.currentBalance, w.currency)} />
                </p>
                <small className="muted">Cập nhật {date(w.updatedAt)}</small>
              </Card>
            </Link>
          ))}
        </div>
      ) : (
        <Card>
          <Empty title="Chưa có ví">
            Tạo ví đầu tiên để theo dõi tài chính.
          </Empty>
        </Card>
      )}
      {show && (
        <div
          id="ai-create-wallet-modal"
          className="overlay"
          style={{ display: "grid", placeItems: "center" }}
        >
          <Card style={{ width: "min(520px,calc(100% - 32px))" }}>
            <h2 className="h2">Tạo ví mới</h2>
            <VoiceEvidenceBanner
              handoff={aiEvidence}
              liveMissing={createMissing}
              checked={aiChecked}
              onCheckMissing={() => {
                setAiChecked(true);
                focusFirstMissingField("#ai-create-wallet-modal");
              }}
              onDismiss={() => {
                setAiEvidence(null);
                setAiChecked(false);
              }}
            />
            <div className="form-grid" style={{ marginTop: 18 }}>
              <input
                className={`input ${aiChecked && !form.name.trim() ? "is-missing" : ""}`}
                placeholder="Tên ví (bắt buộc)"
                value={form.name}
                onChange={(e) => setForm({ ...form, name: e.target.value })}
              />
              <div className="two-grid grid">
                <input
                  className={`input ${aiChecked && !form.type.trim() ? "is-missing" : ""}`}
                  placeholder="Loại ví: Personal / Shared / Cash"
                  value={form.type}
                  onChange={(e) => setForm({ ...form, type: e.target.value })}
                />
                <input
                  className={`input ${aiChecked && !form.currency.trim() ? "is-missing" : ""}`}
                  placeholder="Tiền tệ: VND / USD / EUR"
                  value={form.currency}
                  onChange={(e) =>
                    setForm({ ...form, currency: e.target.value })
                  }
                />
              </div>
              <input
                className="input"
                type="number"
                placeholder="Số dư ban đầu (không bắt buộc, mặc định 0)"
                value={form.initialBalance}
                onChange={(e) =>
                  setForm({ ...form, initialBalance: e.target.value })
                }
              />
              <label style={{ display: "flex", gap: 10, alignItems: "center" }}>
                <input
                  type="checkbox"
                  checked={form.allowNegativeBalance}
                  onChange={(e) =>
                    setForm({ ...form, allowNegativeBalance: e.target.checked })
                  }
                />
                Cho phép số dư âm
              </label>
              <input
                className="input"
                type="number"
                min="0"
                placeholder="Ngân sách tháng (không bắt buộc)"
                value={form.monthlyBudget}
                onChange={(e) => setForm({ ...form, monthlyBudget: e.target.value })}
              />
              <textarea
                className="textarea"
                placeholder="Mô tả ví (không bắt buộc)"
                value={form.description}
                onChange={(e) =>
                  setForm({ ...form, description: e.target.value })
                }
              />
              {create.isError && (
                <div className="inline-error">
                  {extractApiError(create.error, "Không thể tạo ví.")}
                </div>
              )}
              <div className="form-actions">
                <Button variant="ghost" onClick={() => { setShow(false); setAiEvidence(null); setAiChecked(false); create.reset(); }}>
                  Hủy
                </Button>
                <Button disabled={!canSubmitWallet} onClick={() => create.mutate()}>
                  {create.isPending ? "Đang tạo..." : "Tạo ví"}
                </Button>
              </div>
            </div>
          </Card>
        </div>
      )}
    </div>
  );
}
export function WalletDetailPage() {
  const { walletId } = useParams();
  const location = useLocation();
  const navigate = useNavigate();
  const [type, setType] = useState("1");
  const [description, setDescription] = useState("");
  const [amount, setAmount] = useState("");
  const [toWalletId, setToWalletId] = useState("");
  const [transferAmount, setTransferAmount] = useState("");
  const [transferDescription, setTransferDescription] = useState("");
  const [txKeyword, setTxKeyword] = useState("");
  const [txType, setTxType] = useState("");
  const [txFromDate, setTxFromDate] = useState("");
  const [txToDate, setTxToDate] = useState("");
  const [reportFromDate, setReportFromDate] = useState("");
  const [reportToDate, setReportToDate] = useState("");
  const [editOpen, setEditOpen] = useState(false);
  const [transactionEdit, setTransactionEdit] = useState<Transaction | null>(null);
  const [transactionForm, setTransactionForm] = useState({ type: "1", amount: "", description: "" });
  const [txEditError, setTxEditError] = useState("");
  const [pendingDraft, setPendingDraft] = useState<AiDraftHandoffState | null>(null);
  const [highlightedTxId, setHighlightedTxId] = useState<string | null>(null);
  const [highlightedReport, setHighlightedReport] = useState(false);
  const [txEvidence, setTxEvidence] = useState<AiDraftHandoffState | null>(null);
  const [txChecked, setTxChecked] = useState(false);
  const [transferEvidence, setTransferEvidence] = useState<AiDraftHandoffState | null>(null);
  const [transferChecked, setTransferChecked] = useState(false);
  const [walletEditEvidence, setWalletEditEvidence] = useState<AiDraftHandoffState | null>(null);
  const [walletEditChecked, setWalletEditChecked] = useState(false);
  const [txEditEvidence, setTxEditEvidence] = useState<AiDraftHandoffState | null>(null);
  const [txEditChecked, setTxEditChecked] = useState(false);
  const [editForm, setEditForm] = useState({
    name: "",
    type: "",
    currency: "",
    allowNegativeBalance: false,
    description: "",
  });
  const qc = useQueryClient();
  const removeWallet = useMutation({
    mutationFn: () => api.delete(`/wallets/${walletId}`),
    onSuccess: () => {
      qc.removeQueries({ queryKey: ["wallets", walletId] });
      qc.removeQueries({ queryKey: ["stats", walletId] });
      qc.removeQueries({ queryKey: ["tx", walletId] });
      qc.removeQueries({ queryKey: ["members", walletId] });
      qc.removeQueries({ queryKey: ["transfers", walletId] });
      qc.removeQueries({ queryKey: ["audit", walletId] });
      qc.invalidateQueries({ queryKey: ["wallets"], exact: true });
      navigate("/wallets", { replace: true });
    },
  });
  const hideWallet = useMutation({
    mutationFn: () => api.delete(`/wallets/${walletId}/hide`),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ["wallets"] }); navigate("/wallets", { replace: true }); },
  });
  const isDeleting = removeWallet.isPending;
  const wallet = useQuery({
    queryKey: ["wallets", walletId],
    queryFn: async () => {
      const r = await api.get<ApiResponse<Wallet>>(`/wallets/${walletId}`);
      return r.data.data;
    },
    enabled: !!walletId && !isDeleting,
    retry: false,
  });
  const wallets = useQuery({
    queryKey: ["wallets"],
    queryFn: async () => {
      const r = await api.get<Wallet[] | ApiResponse<Wallet[]>>("/wallets");
      return Array.isArray(r.data) ? r.data : r.data.data;
    },
  });
  const stats = useQuery({
    queryKey: ["stats", walletId, reportFromDate, reportToDate],
    queryFn: async () => {
      const r = await api.get<Statistics | ApiResponse<Statistics>>(
        `/wallets/${walletId}/statistics`,
        { params: { fromDate: reportFromDate || undefined, toDate: reportToDate || undefined } },
      );
      const raw: any = r.data;
      return raw.data?.currentBalance === undefined ? raw : raw.data;
    },
    enabled: !!walletId && !isDeleting,
    retry: false,
  });
  const tx = useQuery({
    queryKey: ["tx", walletId, txKeyword, txType, txFromDate, txToDate],
    queryFn: async () => {
      const r = await api.get<Page<Transaction>>(
        `/wallets/${walletId}/transactions`,
        { params: { page: 1, pageSize: 30, keyword: txKeyword || undefined, type: txType || undefined, fromDate: txFromDate || undefined, toDate: txToDate || undefined } },
      );
      return r.data;
    },
    enabled: !!walletId && !isDeleting,
    retry: false,
  });
  const add = useMutation({
    mutationFn: () =>
      api.post(`/wallets/${walletId}/transactions`, {
        type: Number(type),
        amount: Number(amount),
        description,
        transactionDate: new Date().toISOString(),
      }),
    onSuccess: async () => {
      setAmount("");
      setDescription("");
      setTxEvidence(null);
      await Promise.all([
        qc.invalidateQueries({ queryKey: ["wallets"] }),
        qc.invalidateQueries({ queryKey: ["wallets", walletId] }),
        qc.invalidateQueries({ queryKey: ["stats", walletId] }),
        qc.invalidateQueries({ queryKey: ["statistics", walletId] }),
        qc.invalidateQueries({ queryKey: ["tx", walletId] }),
        qc.invalidateQueries({ queryKey: ["transactions", walletId] }),
      ]);
      await Promise.all([wallet.refetch(), stats.refetch(), tx.refetch()]);
    },
  });
  const transfer = useMutation({
    mutationFn: () =>
      api.post("/wallet-transfers", {
        fromWalletId: walletId,
        toWalletId,
        amount: Number(transferAmount),
        description: transferDescription || null,
        transferDate: new Date().toISOString(),
      }),
    onSuccess: async () => {
      const destId = toWalletId;
      setToWalletId("");
      setTransferAmount("");
      setTransferDescription("");
      setTransferEvidence(null);
      await Promise.all([
        qc.invalidateQueries({ queryKey: ["wallets"] }),
        qc.invalidateQueries({ queryKey: ["wallets", walletId] }),
        destId
          ? qc.invalidateQueries({ queryKey: ["wallets", destId] })
          : Promise.resolve(),
        qc.invalidateQueries({ queryKey: ["stats", walletId] }),
        qc.invalidateQueries({ queryKey: ["statistics", walletId] }),
        destId
          ? qc.invalidateQueries({ queryKey: ["stats", destId] })
          : Promise.resolve(),
        destId
          ? qc.invalidateQueries({ queryKey: ["statistics", destId] })
          : Promise.resolve(),
        qc.invalidateQueries({ queryKey: ["tx", walletId] }),
        qc.invalidateQueries({ queryKey: ["transactions", walletId] }),
      ]);
      await Promise.all([wallet.refetch(), stats.refetch(), tx.refetch()]);
    },
  });
  const updateWallet = useMutation({
    mutationFn: () => api.put(`/wallets/${walletId}`, editForm),
    onSuccess: async () => {
      setEditOpen(false);
      setWalletEditEvidence(null);
      await wallet.refetch();
      qc.invalidateQueries({ queryKey: ["wallets"] });
    },
  });

  useEffect(() => {
    const aiDraft = (location.state as { aiDraft?: AiDraftHandoffState } | null)?.aiDraft;
    if (!aiDraft) return;
    setPendingDraft(aiDraft);
    navigate(location.pathname + location.search, { replace: true, state: null });
  }, [location.pathname, location.search, location.state, navigate]);

  useEffect(() => {
    if (!pendingDraft) return;
    if (pendingDraft.intent === "create_transaction" && wallet.data) {
      if (pendingDraft.draft.transactionType) setType(String(pendingDraft.draft.transactionType));
      setAmount(
        pendingDraft.draft.transactionAmount !== null && pendingDraft.draft.transactionAmount !== undefined
          ? String(pendingDraft.draft.transactionAmount)
          : "",
      );
      setDescription(pendingDraft.draft.transactionDescription ?? "");
      setTxEvidence(pendingDraft);
      setTxChecked(false);
      setPendingDraft(null);
      window.setTimeout(() => document.getElementById("wallet-tx-card")?.scrollIntoView({ behavior: "smooth", block: "center" }), 140);
      return;
    }
    if (pendingDraft.intent === "create_transfer" && wallet.data) {
      setToWalletId(pendingDraft.draft.toWalletId ?? "");
      setTransferAmount(
        pendingDraft.draft.transferAmount !== null && pendingDraft.draft.transferAmount !== undefined
          ? String(pendingDraft.draft.transferAmount)
          : "",
      );
      setTransferDescription(pendingDraft.draft.transferDescription ?? "");
      setTransferEvidence(pendingDraft);
      setTransferChecked(false);
      setPendingDraft(null);
      window.setTimeout(() => document.getElementById("wallet-transfer-card")?.scrollIntoView({ behavior: "smooth", block: "center" }), 140);
      return;
    }
    if (pendingDraft.intent === "update_wallet" && wallet.data) {
      const wData = wallet.data;
      setEditForm({
        name: pendingDraft.draft.walletName?.trim() ? pendingDraft.draft.walletName : wData.name,
        type: pendingDraft.draft.walletType?.trim() ? pendingDraft.draft.walletType : wData.type,
        currency: pendingDraft.draft.walletCurrency?.trim() ? pendingDraft.draft.walletCurrency : wData.currency,
        allowNegativeBalance:
          pendingDraft.draft.walletAllowNegativeBalance !== null && pendingDraft.draft.walletAllowNegativeBalance !== undefined
            ? pendingDraft.draft.walletAllowNegativeBalance
            : wData.allowNegativeBalance,
        description:
          pendingDraft.draft.walletDescription !== null && pendingDraft.draft.walletDescription !== undefined
            ? pendingDraft.draft.walletDescription
            : (wData.description || ""),
      });
      setWalletEditEvidence(pendingDraft);
      setWalletEditChecked(false);
      setEditOpen(true);
      setPendingDraft(null);
      return;
    }
    if (pendingDraft.intent === "update_transaction" && !tx.isLoading) {
      const items = tx.data?.items ?? [];
      const matched = items.find((item) => item.id === pendingDraft.draft.transactionId) ?? items[0];
      if (matched) {
        setTransactionEdit(matched);
        setTransactionForm({
          type: pendingDraft.draft.transactionType ? String(pendingDraft.draft.transactionType) : String(matched.type),
          amount:
            pendingDraft.draft.transactionAmount !== null && pendingDraft.draft.transactionAmount !== undefined
              ? String(pendingDraft.draft.transactionAmount)
              : String(matched.amount),
          description:
            pendingDraft.draft.transactionDescription?.trim()
              ? pendingDraft.draft.transactionDescription
              : (matched.description || ""),
        });
        setTxEditEvidence(pendingDraft);
        setTxEditChecked(false);
      }
      setPendingDraft(null);
      return;
    }
    if (pendingDraft.intent === "find_transaction") {
      if (pendingDraft.draft.findLatest) {
        setTxKeyword("");
        setTxType("");
        setTxFromDate("");
        setTxToDate("");
      } else if (pendingDraft.draft.searchQuery) {
        setTxKeyword(pendingDraft.draft.searchQuery);
      }
      const matchedTxId = pendingDraft.draft.transactionId ?? null;
      if (matchedTxId) {
        setHighlightedTxId(matchedTxId);
        window.setTimeout(() => {
          document.getElementById(`tx-${matchedTxId}`)?.scrollIntoView({ behavior: "smooth", block: "center" });
        }, 180);
      }
      setPendingDraft(null);
      return;
    }
    if (pendingDraft.intent === "view_wallet_report" && wallet.data) {
      if (pendingDraft.draft.reportFromDate) setReportFromDate(pendingDraft.draft.reportFromDate.slice(0, 10));
      if (pendingDraft.draft.reportToDate) setReportToDate(pendingDraft.draft.reportToDate.slice(0, 10));
      setHighlightedReport(true);
      window.setTimeout(() => {
        document.getElementById("wallet-report-card")?.scrollIntoView({ behavior: "smooth", block: "center" });
      }, 180);
      setPendingDraft(null);
    }
  }, [pendingDraft, wallet.data, tx.data, tx.isLoading]);
  if (wallet.isLoading)
    return (
      <div className="content">
        <Loading />
      </div>
    );
  if (wallet.isError || !wallet.data)
    return (
      <div className="content">
        <ErrorBox />
      </div>
    );
  const w = wallet.data;
  const downloadCsv = async () => {
    const response = await api.get(`/wallets/${walletId}/transactions/export.csv`, { responseType: "blob", params: { keyword: txKeyword || undefined, type: txType || undefined, fromDate: txFromDate || undefined, toDate: txToDate || undefined } });
    const url = URL.createObjectURL(response.data);
    const link = document.createElement("a");
    link.href = url;
    link.download = `lich-su-giao-dich-${w.name}.csv`;
    link.click();
    URL.revokeObjectURL(url);
  };
  return (
    <div className="content wallet-detail-v1">
      <PageHeader
        eyebrow={`Ví cá nhân / ${w.name} - ${w.currency}`}
        title={<SlidingNumber value={money(w.currentBalance, w.currency)} />}
        action={
          <div style={{ display: "flex", gap: 8 }}>
            <Link to="/wallets" className="btn btn-ghost">
              Quay lại
            </Link>
            {w.canManage ? (
              <button
                className="icon-btn"
                aria-label="Chỉnh sửa ví"
                onClick={() => {
                  setEditForm({
                    name: w.name,
                    type: w.type,
                    currency: w.currency,
                    allowNegativeBalance: w.allowNegativeBalance,
                    description: w.description || "",
                  });
                  setEditOpen(true);
                }}
              >
                <AssetIcon name="edit.png" size={17} />
              </button>
            ) : (
              <button className="icon-btn" aria-label="Xóa khỏi danh sách" title="Xóa khỏi danh sách của tôi" disabled={hideWallet.isPending} onClick={() => { if (window.confirm('Xóa ví này khỏi danh sách của bạn?')) hideWallet.mutate(); }}><AssetIcon name="delete.png" size={17} /></button>
            )}
            {w.canManage && (
              <button
                className="icon-btn"
                aria-label="Xóa ví"
                title="Xóa ví"
                disabled={removeWallet.isPending}
                onClick={() => {
                  if (
                    window.confirm(`Bạn có chắc muốn xóa ví "${w.name}" không?`)
                  )
                    removeWallet.mutate();
                }}
              >
                <AssetIcon name="delete.png" size={17} />
              </button>
            )}
          </div>
        }
      />
      <div className="grid stats-grid" style={{ marginBottom: 16 }}>
        <Card>
          <p className="stat-label">Tổng thu</p>
          <p className="stat-value accent">
            <SlidingNumber value={money(stats.data?.totalIncome || 0, w.currency)} />
          </p>
        </Card>
        <Card>
          <p className="stat-label">Tổng chi</p>
          <p className="stat-value danger">
            <SlidingNumber value={money(stats.data?.totalExpense || 0, w.currency)} />
          </p>
        </Card>
        <Card>
          <p className="stat-label">Số giao dịch</p>
          <p className="stat-value"><SlidingNumber value={stats.data?.transactionCount || 0} /></p>
        </Card>
      </div>
      <Card id="wallet-report-card" className={highlightedReport ? "ai-found-highlight" : ""} style={{ marginBottom: 16 }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}><h2 className="h2">Báo cáo thu chi theo tháng</h2><span className="muted">So sánh thu và chi</span></div>
        <div className="transaction-filters" style={{ marginTop: 14 }}><input className="input" type="date" value={reportFromDate} onChange={e => setReportFromDate(e.target.value)} /><input className="input" type="date" value={reportToDate} onChange={e => setReportToDate(e.target.value)} /></div>
        <div className="monthly-report" style={{ marginTop: 18 }}>
          {(stats.data?.monthly ?? []).map((item: { month: string; income: number; expense: number }) => { const max = Math.max(item.income, item.expense, 1); return <div className="monthly-report-row" key={item.month}><strong>{item.month}</strong><div className="monthly-bars"><span className="monthly-bar income" style={{ width: `${Math.max(3, item.income / max * 100)}%` }} title={`Thu ${money(item.income, w.currency)}`} /><span className="monthly-bar expense" style={{ width: `${Math.max(3, item.expense / max * 100)}%` }} title={`Chi ${money(item.expense, w.currency)}`} /></div><small className="muted">+{money(item.income, w.currency)} / -{money(item.expense, w.currency)}</small></div>; })}
        </div>
      </Card>
      <div className="grid two-grid">
        <Card id="wallet-tx-card" className="wallet-card-action">
          <h2 className="h2">Thêm giao dịch</h2>
          <VoiceEvidenceBanner
            handoff={txEvidence}
            liveMissing={[
              ...(!description.trim()
                ? [{ field: "transactionDescription", label: "Nội dung giao dịch", required: true, suggestion: "Nhập mô tả khoản thu/chi" }]
                : []),
              ...(!amount || Number(amount) <= 0
                ? [{ field: "transactionAmount", label: "Số tiền", required: true, suggestion: "Nhập số tiền lớn hơn 0" }]
                : []),
            ]}
            checked={txChecked}
            onCheckMissing={() => {
              setTxChecked(true);
              focusFirstMissingField("#wallet-tx-card");
            }}
            onDismiss={() => {
              setTxEvidence(null);
              setTxChecked(false);
            }}
          />
          <div className="form-grid" style={{ marginTop: 18 }}>
            <div className="tx-type-toggle">
              <motion.span
                className={`tx-pill ${type === "1" ? "tx-pill-income" : "tx-pill-expense"}`}
                animate={{ left: type === "1" ? "5px" : "50%" }}
                transition={{ type: "spring", stiffness: 235, damping: 22, mass: 0.82 }}
              />
              <button
                className={`tx-type-btn ${type === "1" ? "active-income" : ""}`}
                onClick={() => setType("1")}
              >
                <span className="tx-btn-label">
                  <ArrowUpRight size={15} /> Thu nhập
                </span>
              </button>
              <button
                className={`tx-type-btn ${type === "2" ? "active-expense" : ""}`}
                onClick={() => setType("2")}
              >
                <span className="tx-btn-label">
                  <ArrowDownRight size={15} /> Chi phí
                </span>
              </button>
            </div>
            <input
              className={`input ${txChecked && !description.trim() ? "is-missing" : ""}`}
              placeholder="Nội dung giao dịch"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
            />
            {add.error && (
              <div className="inline-error">
                {extractApiError(add.error, "Số dư hiện tại không đủ để tạo khoản chi này.")}
              </div>
            )}
            <input
              className={`input ${txChecked && (!amount || Number(amount) <= 0) ? "is-missing" : ""}`}
              type="number"
              placeholder="Số tiền"
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
            />
            <Button
              disabled={!amount || !description || add.isPending}
              onClick={() => add.mutate()}
            >
              <AssetIcon name="add.png" size={16} /> Lưu giao dịch
            </Button>
          </div>
        </Card>
        <Card
          className="wallet-card-tx-history"
          style={{ display: "flex", flexDirection: "column" }}
        >
          <div style={{ display: "flex", justifyContent: "space-between" }}>
            <div style={{ display: "flex", gap: 8, alignItems: "center" }}><h2 className="h2">Lịch sử giao dịch</h2><button className="icon-btn" onClick={() => void downloadCsv()} title="Xuất CSV"><AssetIcon name="linkto.png" size={16} /></button></div>
            <Link
              to={`/wallets/${walletId}/settings`}
              className="icon-btn"
              aria-label="Quản lý ví"
            >
              <Settings size={18} />
            </Link>
          </div>
          <div className="transaction-filters">
            <input className="input" placeholder="Tìm nội dung giao dịch..." value={txKeyword} onChange={e => setTxKeyword(e.target.value)} />
            <select className="select" value={txType} onChange={e => setTxType(e.target.value)}><option value="">Thu và chi</option><option value="1">Thu</option><option value="2">Chi</option></select>
            <input className="input" type="date" value={txFromDate} onChange={e => setTxFromDate(e.target.value)} />
            <input className="input" type="date" value={txToDate} onChange={e => setTxToDate(e.target.value)} />
          </div>
          {tx.isLoading ? (
            <Loading />
          ) : tx.data?.items.length ? (
            <div
              className="list transaction-list"
              style={{
                marginTop: 14,
                overflowY: "auto",
                flex: 1,
                minHeight: 0,
              }}
            >
              {tx.data.items.map((t) => (
                <div
                  id={`tx-${t.id}`}
                  className={`list-row ${highlightedTxId === t.id ? "ai-found-highlight" : ""}`}
                  key={t.id}
                >
                  <span className={`dot ${t.type === 2 ? "danger" : ""}`} />
                  <div className="grow">
                    <strong>{t.description || "Giao dịch"}</strong>
                    <small className="muted" style={{ display: "block" }}>
                      {date(t.transactionDate)} ·{" "}
                      {t.createdByName || "Không xác định"}
                    </small>
                  </div>
                  <strong className={t.type === 1 ? "accent" : "danger"}>
                    {t.type === 1 ? "+" : "-"}
                    {money(t.amount, w.currency)}
                  </strong>
                  {(w.canManage || w.role === 2) && <button className="icon-btn" title="Cập nhật giao dịch" onClick={() => { setTransactionEdit(t); setTransactionForm({ type: String(t.type), amount: String(t.amount), description: t.description || "" }); }}><AssetIcon name="edit.png" size={14} /></button>}
                  {(w.canManage || w.role === 2) && <button className="icon-btn" title="Xóa giao dịch" onClick={async () => { if (!window.confirm("Xóa giao dịch này?")) return; await api.delete(`/wallets/${walletId}/transactions/${t.id}`); await Promise.all([wallet.refetch(), stats.refetch(), tx.refetch()]); await qc.invalidateQueries({ queryKey: ["wallets"] }); await qc.invalidateQueries({ queryKey: ["stats", walletId] }); await qc.invalidateQueries({ queryKey: ["tx", walletId] }); }}><AssetIcon name="delete.png" size={14} /></button>}
                </div>
              ))}
            </div>
          ) : (
            <Empty title="Chưa có giao dịch" />
          )}
        </Card>
      </div>
      <Card id="wallet-transfer-card" style={{ marginTop: 16 }}>
        <div
          style={{
            display: "flex",
            justifyContent: "space-between",
            alignItems: "center",
          }}
        >
          <div>
            <h2 className="h2">
              <ArrowLeftRight size={17} /> Chuyển tiền giữa các ví
            </h2>
            <p className="muted" style={{ fontSize: 13 }}>
              Chỉ chuyển giữa các ví cùng loại tiền tệ.
            </p>
          </div>
        </div>
        <VoiceEvidenceBanner
          handoff={transferEvidence}
          liveMissing={[
            ...(!toWalletId
              ? [{ field: "toWalletId", label: "Ví đích", required: true, suggestion: "Chọn ví nhận cùng loại tiền tệ" }]
              : []),
            ...(!transferAmount || Number(transferAmount) <= 0
              ? [{ field: "transferAmount", label: "Số tiền chuyển", required: true, suggestion: "Nhập số tiền cần chuyển lớn hơn 0" }]
              : []),
            ...(!transferDescription.trim()
              ? [{ field: "transferDescription", label: "Mô tả chuyển tiền", required: false, suggestion: "Nhập nội dung chuyển khoản nếu cần" }]
              : []),
          ]}
          checked={transferChecked}
          onCheckMissing={() => {
            setTransferChecked(true);
            focusFirstMissingField("#wallet-transfer-card");
          }}
          onDismiss={() => {
            setTransferEvidence(null);
            setTransferChecked(false);
          }}
        />
        {transfer.error && (
          <div className="inline-error" style={{ marginTop: 14 }}>
            {extractApiError(transfer.error, "Số dư ví nguồn không đủ để chuyển số tiền này.")}
          </div>
        )}
        <div className="form-grid transfer-grid" style={{ marginTop: 16 }}>
          <select
            className={`select ${transferChecked && !toWalletId ? "is-missing" : ""}`}
            value={toWalletId}
            onChange={(e) => setToWalletId(e.target.value)}
          >
            <option value="">Ví đích</option>
            {wallets.data
              ?.filter((x) => x.id !== walletId && x.currency === w.currency)
              .map((x) => (
                <option value={x.id} key={x.id}>
                  {x.name} · {x.currency}
                </option>
              ))}
          </select>
          <input
            className={`input ${transferChecked && (!transferAmount || Number(transferAmount) <= 0) ? "is-missing" : ""}`}
            type="number"
            min="0.01"
            placeholder={`Số tiền (${w.currency})`}
            value={transferAmount}
            onChange={(e) => setTransferAmount(e.target.value)}
          />
          <input
            className={`input ${transferChecked && !transferDescription.trim() ? "is-missing" : ""}`}
            placeholder="Mô tả (không bắt buộc)"
            value={transferDescription}
            onChange={(e) => setTransferDescription(e.target.value)}
          />
          <Button
            disabled={
              !toWalletId ||
              !transferAmount ||
              Number(transferAmount) <= 0 ||
              transfer.isPending
            }
            onClick={() => transfer.mutate()}
          >
            {transfer.isPending ? "Đang chuyển..." : "Chuyển tiền"}
          </Button>
        </div>
        {wallets.data &&
          wallets.data.filter(
            (x) => x.id !== walletId && x.currency === w.currency,
          ).length === 0 && (
            <small
              className="muted"
              style={{ display: "block", marginTop: 12 }}
            >
              Bạn cần có một ví khác cùng {w.currency} để thực hiện chuyển tiền.
            </small>
          )}
      </Card>
      {editOpen && (
        <div
          id="ai-wallet-edit-modal"
          className="overlay"
          style={{ display: "grid", placeItems: "center" }}
        >
          <Card style={{ width: "min(560px,calc(100% - 32px))" }}>
            <h2 className="h2">Chỉnh sửa ví</h2>
            <VoiceEvidenceBanner
              handoff={walletEditEvidence}
              liveMissing={[
                ...(!editForm.name.trim()
                  ? [{ field: "walletName", label: "Tên ví", required: true, suggestion: "Nhập tên ví" }]
                  : []),
                ...(!editForm.type.trim()
                  ? [{ field: "walletType", label: "Loại ví", required: true, suggestion: "Nhập loại ví" }]
                  : []),
                ...(!editForm.currency.trim()
                  ? [{ field: "walletCurrency", label: "Tiền tệ", required: true, suggestion: "Nhập mã tiền tệ" }]
                  : []),
                ...(!editForm.description.trim()
                  ? [{ field: "walletDescription", label: "Mô tả ví", required: false, suggestion: "Bổ sung mô tả ví nếu muốn" }]
                  : []),
              ]}
              checked={walletEditChecked}
              onCheckMissing={() => {
                setWalletEditChecked(true);
                focusFirstMissingField("#ai-wallet-edit-modal");
              }}
              onDismiss={() => {
                setWalletEditEvidence(null);
                setWalletEditChecked(false);
              }}
            />
            <div className="form-grid" style={{ marginTop: 18 }}>
              <label>
                <span className="label">Tên ví</span>
                <input
                  className={`input ${walletEditChecked && !editForm.name.trim() ? "is-missing" : ""}`}
                  value={editForm.name}
                  onChange={(e) =>
                    setEditForm({ ...editForm, name: e.target.value })
                  }
                />
              </label>
              <label>
                <span className="label">Loại ví</span>
                <input
                  className={`input ${walletEditChecked && !editForm.type.trim() ? "is-missing" : ""}`}
                  value={editForm.type}
                  onChange={(e) =>
                    setEditForm({ ...editForm, type: e.target.value })
                  }
                />
              </label>
              <label>
                <span className="label">Tiền tệ</span>
                <input
                  className={`input ${walletEditChecked && !editForm.currency.trim() ? "is-missing" : ""}`}
                  value={editForm.currency}
                  onChange={(e) =>
                    setEditForm({ ...editForm, currency: e.target.value })
                  }
                />
              </label>
              <label>
                <span className="label">Mô tả</span>
                <textarea
                  className={`textarea ${walletEditChecked && !editForm.description.trim() ? "is-missing" : ""}`}
                  value={editForm.description}
                  onChange={(e) =>
                    setEditForm({ ...editForm, description: e.target.value })
                  }
                />
              </label>
              <label style={{ display: "flex", gap: 10, alignItems: "center" }}>
                <input
                  type="checkbox"
                  checked={editForm.allowNegativeBalance}
                  onChange={(e) =>
                    setEditForm({
                      ...editForm,
                      allowNegativeBalance: e.target.checked,
                    })
                  }
                />{" "}
                Cho phép số dư âm
              </label>
              {updateWallet.isError && (
                <div className="inline-error">
                  {extractApiError(updateWallet.error, "Không thể cập nhật ví.")}
                </div>
              )}
              <div className="form-actions">
                <Button variant="ghost" onClick={() => { setEditOpen(false); setWalletEditEvidence(null); setWalletEditChecked(false); }}>
                  Hủy
                </Button>
                <Button
                  disabled={
                    updateWallet.isPending ||
                    !editForm.name.trim() ||
                    !editForm.type.trim() ||
                    !editForm.currency.trim()
                  }
                  onClick={() => updateWallet.mutate()}
                >
                  {updateWallet.isPending ? "Đang lưu..." : "Lưu thay đổi"}
                </Button>
              </div>
            </div>
          </Card>
        </div>
      )}
      {transactionEdit && <div id="ai-tx-edit-modal" className="overlay" style={{ display: "grid", placeItems: "center" }}><Card style={{ width: "min(520px,calc(100% - 32px))" }}><div className="page-header"><h2 className="h2">Cập nhật giao dịch</h2><button className="icon-btn" onClick={() => { setTransactionEdit(null); setTxEditEvidence(null); setTxEditChecked(false); setTxEditError(""); }}>×</button></div><VoiceEvidenceBanner handoff={txEditEvidence} liveMissing={[...(!transactionForm.amount || Number(transactionForm.amount) <= 0 ? [{ field: "transactionAmount", label: "Số tiền", required: true, suggestion: "Nhập số tiền lớn hơn 0" }] : []), ...(!transactionForm.description.trim() ? [{ field: "transactionDescription", label: "Nội dung giao dịch", required: true, suggestion: "Nhập mô tả giao dịch" }] : [])]} checked={txEditChecked} onCheckMissing={() => { setTxEditChecked(true); focusFirstMissingField("#ai-tx-edit-modal"); }} onDismiss={() => { setTxEditEvidence(null); setTxEditChecked(false); }} /><form className="form-grid" onSubmit={async (event) => { event.preventDefault(); setTxEditError(""); try { await api.put(`/wallets/${walletId}/transactions/${transactionEdit.id}`, { type: Number(transactionForm.type), amount: Number(transactionForm.amount), description: transactionForm.description, transactionDate: transactionEdit.transactionDate }); setTransactionEdit(null); setTxEditEvidence(null); setTxEditChecked(false); await Promise.all([tx.refetch(), stats.refetch(), wallet.refetch()]); } catch (err: any) { setTxEditError(extractApiError(err, "Không thể cập nhật giao dịch.")); } }}><label><span className="label">Loại giao dịch</span><select className="select" value={transactionForm.type} onChange={e => setTransactionForm({ ...transactionForm, type: e.target.value })}><option value="1">Thu nhập</option><option value="2">Chi phí</option></select></label><label><span className="label">Số tiền</span><input className={`input ${txEditChecked && (!transactionForm.amount || Number(transactionForm.amount) <= 0) ? "is-missing" : ""}`} type="number" min="0.01" step="0.01" required value={transactionForm.amount} onChange={e => setTransactionForm({ ...transactionForm, amount: e.target.value })} /></label><label><span className="label">Nội dung giao dịch</span><input className={`input ${txEditChecked && !transactionForm.description.trim() ? "is-missing" : ""}`} required value={transactionForm.description} onChange={e => setTransactionForm({ ...transactionForm, description: e.target.value })} /></label>{txEditError && <div className="inline-error">{txEditError}</div>}<div className="form-actions"><Button variant="ghost" type="button" onClick={() => { setTransactionEdit(null); setTxEditEvidence(null); setTxEditChecked(false); setTxEditError(""); }}>Hủy</Button><Button type="submit">Lưu thay đổi</Button></div></form></Card></div>}
    </div>
  );
}
