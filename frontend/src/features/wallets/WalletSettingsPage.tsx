import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link, useLocation, useNavigate, useParams } from "react-router-dom";
import { api } from "../../lib/apiClient";
import type { AuditLog, Transfer, Wallet, WalletMember } from "../../lib/types";
import { date, extractApiError, money, unwrapList } from "../../lib/format";
import {
  AssetIcon,
  Button,
  Card,
  Empty,
  ErrorBox,
  Loading,
  PageHeader,
  Select,
} from "../../components/ui";
import { VoiceEvidenceBanner, focusFirstMissingField } from "../ai-agent/VoiceEvidenceBanner";
import type { AiDraftHandoffState, VoiceDraftMissingField } from "../ai-agent/types";

const ROLE_LABELS: Record<number, string> = { 1: "Owner", 2: "Editor", 3: "Viewer" };

const ACTION_LABELS: Record<string, string> = {
  CREATE_WALLET: "Tạo ví",
  UPDATE_WALLET: "Cập nhật ví",
  DELETE_WALLET: "Xóa ví",
  ADD_MEMBER: "Thêm thành viên",
  REMOVE_MEMBER: "Xóa thành viên",
  CHANGE_MEMBER_ROLE: "Đổi quyền thành viên",
  CREATE_TRANSACTION: "Tạo giao dịch",
  UPDATE_TRANSACTION: "Cập nhật giao dịch",
  DELETE_TRANSACTION: "Xóa giao dịch",
  CREATE_TRANSFER: "Chuyển tiền",
};

const ENTITY_LABELS: Record<string, string> = {
  Wallet: "Ví",
  WalletMember: "Thành viên",
  WalletTransaction: "Giao dịch",
  WalletTransfer: "Chuyển tiền",
};

const roleName = (role: number) => ROLE_LABELS[role] || "Viewer";
const actionName = (action: string) => ACTION_LABELS[action] || action;
const entityName = (entity: string) => ENTITY_LABELS[entity] || entity;

export function WalletSettingsPage() {
  const { walletId } = useParams();
  const location = useLocation();
  const navigate = useNavigate();
  const [tab, setTab] = useState<"members" | "transfers" | "audit">("members");
  const [email, setEmail] = useState("");
  const [role, setRole] = useState("2");
  const [aiEvidence, setAiEvidence] = useState<AiDraftHandoffState | null>(null);
  const [aiChecked, setAiChecked] = useState(false);
  const queryClient = useQueryClient();

  useEffect(() => {
    const searchTab = new URLSearchParams(location.search).get("tab");
    const aiDraft = (location.state as { aiDraft?: AiDraftHandoffState } | null)?.aiDraft;
    const resolvedTab = aiDraft?.draft?.walletSettingsTab ?? searchTab;
    if (resolvedTab === "members" || resolvedTab === "transfers" || resolvedTab === "audit") {
      setTab(resolvedTab);
    }

    if (!aiDraft) return;
    if (aiDraft.intent === "share_wallet") {
      setTab("members");
      setEmail(aiDraft.draft.shareUsernameOrEmail ?? "");
      setRole(aiDraft.draft.walletRole ? String(aiDraft.draft.walletRole) : "");
      setAiEvidence(aiDraft);
      setAiChecked(false);
    }
    navigate(location.pathname + location.search, { replace: true, state: null });
  }, [location.pathname, location.search, location.state, navigate]);

  const missingFields: VoiceDraftMissingField[] = [];
  if (aiEvidence) {
    if (!email.trim()) {
      missingFields.push({
        field: "shareUsernameOrEmail",
        label: "Người nhận chia sẻ",
        required: true,
        suggestion: "Nhập username hoặc email người nhận",
      });
    }
    if (!role) {
      missingFields.push({
        field: "walletRole",
        label: "Quyền truy cập",
        required: true,
        suggestion: "Chọn Editor hoặc Viewer",
      });
    }
  }
  const wallet = useQuery({
    queryKey: ["wallets", walletId],
    queryFn: async () => {
      const response = await api.get<any>(`/wallets/${walletId}`);
      return response.data.data ?? response.data;
    },
  });
  const members = useQuery({
    queryKey: ["members", walletId],
    queryFn: async () => unwrapList<WalletMember>((await api.get(`/wallets/${walletId}/members`)).data),
    enabled: tab === "members",
  });
  const transfers = useQuery({
    queryKey: ["transfers", walletId],
    queryFn: async () => unwrapList<Transfer>((await api.get(`/wallets/${walletId}/transfers`)).data),
    enabled: tab === "transfers",
  });
  const audit = useQuery({
    queryKey: ["audit", walletId],
    queryFn: async () =>
      unwrapList<AuditLog>(
        (
          await api.get(`/wallets/${walletId}/audit-logs`, {
            params: { page: 1, pageSize: 100 },
          })
        ).data,
      ),
    enabled: tab === "audit",
  });
  const canManage = (wallet.data as Wallet | undefined)?.canManage === true;
  const mutation = useMutation({
    mutationFn: async () =>
      api.post(`/wallets/${walletId}/members`, {
        usernameOrEmail: email,
        role: Number(role),
      }),
    onSuccess: () => {
      setEmail("");
      setAiEvidence(null);
      queryClient.invalidateQueries({ queryKey: ["members", walletId] });
    },
  });
  const remove = async (path: string) => {
    if (!canManage) return;
    await api.delete(path);
    queryClient.invalidateQueries({ queryKey: ["members", walletId] });
  };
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
  const currentWallet = wallet.data as Wallet;
  const tabs: Array<["members" | "transfers" | "audit", string]> = [
    ["members", "Thành viên"],
    ["transfers", "Lịch sử chuyển tiền"],
    ...(canManage ? [["audit", "Nhật ký hoạt động"] as ["audit", string]] : []),
  ];
  return (
    <div className="content">
      <PageHeader
        eyebrow={currentWallet.name}
        title="Quản lý ví"
        action={
          <Link to={`/wallets/${walletId}`} className="btn btn-ghost">
            Quay lại ví
          </Link>
        }
      />
      <div
        style={{ display: "flex", gap: 8, flexWrap: "wrap", marginBottom: 18 }}
      >
        {tabs.map(([id, label]) => (
          <button
            key={id}
            className={`btn ${tab === id ? "btn-secondary" : "btn-ghost"}`}
            onClick={() => setTab(id)}
          >
            {label}
          </button>
        ))}
      </div>
      {tab === "members" && (
        <div className="grid two-grid">
          <Card id="ai-share-wallet-card">
            <h2 className="h2">Chia sẻ ví</h2>
            <VoiceEvidenceBanner
              handoff={aiEvidence}
              liveMissing={missingFields}
              checked={aiChecked}
              onCheckMissing={() => {
                setAiChecked(true);
                focusFirstMissingField("#ai-share-wallet-card");
              }}
              onDismiss={() => {
                setAiEvidence(null);
                setAiChecked(false);
              }}
            />
            <div className="form-grid" style={{ marginTop: 16 }}>
              <input
                className={`input ${aiChecked && !email.trim() ? "is-missing" : ""}`}
                placeholder="Username hoặc email"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
              />
              <label>
                <span className="label">Quyền truy cập</span>
                <Select
                  className={aiChecked && !role ? "is-missing" : ""}
                  value={role}
                  onChange={(event) => setRole(event.target.value)}
                >
                  <option value="" disabled>-- Chọn vai trò --</option>
                  <option value="2">Editor</option>
                  <option value="3">Viewer</option>
                </Select>
              </label>
              {mutation.isError && (
                <div className="inline-error">
                  {extractApiError(mutation.error, "Không thể chia sẻ ví với người dùng này.")}
                </div>
              )}
              <Button
                disabled={!email.trim() || !role || !canManage || mutation.isPending}
                onClick={() => mutation.mutate()}
              >
                <AssetIcon name="share.png" size={15} /> Chia sẻ ví
              </Button>
            </div>
          </Card>
          <Card>
            {members.isLoading ? (
              <Loading />
            ) : (
              <div className="list">
                {members.data?.map((member: WalletMember) => (
                  <div className="list-row" key={member.userId}>
                    <div className="grow">
                      <strong>{member.fullName || member.username}</strong>
                      <small className="muted" style={{ display: "block" }}>
                        {member.username}
                      </small>
                    </div>
                    <span className="badge">{roleName(member.role)}</span>
                    <button
                      className="icon-btn"
                      disabled={!canManage}
                      onClick={() =>
                        void remove(
                          `/wallets/${walletId}/members/${member.userId}`,
                        )
                      }
                    >
                      <AssetIcon name="delete.png" size={15} />
                    </button>
                  </div>
                ))}
              </div>
            )}
          </Card>
        </div>
      )}
      {tab === "transfers" && (
        <Card>
          <h2 className="h2">Lịch sử chuyển tiền</h2>
          {transfers.isLoading ? (
            <Loading />
          ) : transfers.data?.length ? (
            <div className="table-wrap" style={{ marginTop: 14 }}>
              <table className="table">
                <thead>
                  <tr>
                    <th>Thời gian</th>
                    <th>Người thực hiện</th>
                    <th>Từ ví</th>
                    <th>Đến ví</th>
                    <th>Số tiền</th>
                    <th>Mô tả</th>
                  </tr>
                </thead>
                <tbody>
                  {transfers.data.map((transfer: Transfer) => (
                    <tr key={transfer.id}>
                      <td>{date(transfer.transferDate)}</td>
                      <td>{transfer.createdByName || "Không xác định"}</td>
                      <td>
                        {transfer.fromWalletName || transfer.fromWalletId}
                      </td>
                      <td>{transfer.toWalletName || transfer.toWalletId}</td>
                      <td className="accent">
                        {money(transfer.amount, currentWallet.currency)}
                      </td>
                      <td>{transfer.description || "—"}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : (
            <Empty title="Chưa có lịch sử chuyển tiền" />
          )}
        </Card>
      )}
      {tab === "audit" && (
        <Card>
          <h2 className="h2">Nhật ký hoạt động</h2>
          {audit.isLoading ? (
            <Loading />
          ) : audit.data?.length ? (
            <div className="table-wrap" style={{ marginTop: 14 }}>
              <table className="table">
                <thead>
                  <tr>
                    <th>Thời gian</th>
                    <th>Người thực hiện</th>
                    <th>Hoạt động</th>
                    <th>Đối tượng</th>
                  </tr>
                </thead>
                <tbody>
                  {audit.data.map((entry: AuditLog) => (
                    <tr key={entry.id}>
                      <td>{date(entry.createdAt)}</td>
                      <td>{entry.userName || "Không xác định"}</td>
                      <td className="accent">{actionName(entry.action)}</td>
                      <td>{entityName(entry.entityType)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : (
            <Empty title="Chưa có nhật ký hoạt động" />
          )}
        </Card>
      )}
    </div>
  );
}
