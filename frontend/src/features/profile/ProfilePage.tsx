import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useLocation, useNavigate } from "react-router-dom";
import { api } from "../../lib/apiClient";
import type { ApiResponse, User } from "../../lib/types";
import { extractApiError, initials } from "../../lib/format";
import {
  Button,
  Card,
  ErrorBox,
  Loading,
  PageHeader,
} from "../../components/ui";
import { VoiceEvidenceBanner } from "../ai-agent/VoiceEvidenceBanner";
import type { AiDraftHandoffState } from "../ai-agent/types";

export function ProfilePage() {
  const location = useLocation();
  const navigate = useNavigate();
  const qc = useQueryClient();
  const [pendingDraft, setPendingDraft] = useState<AiDraftHandoffState | null>(null);
  const [aiEvidence, setAiEvidence] = useState<AiDraftHandoffState | null>(null);
  const q = useQuery({
    queryKey: ["me"],
    queryFn: async () => {
      const r = await api.get<ApiResponse<User>>("/users/me");
      return r.data.data;
    },
  });

  const [form, setForm] = useState({
    fullName: "",
    address: "",
    dateOfBirth: "",
    avatarUrl: "",
  });

  useEffect(() => {
    const aiDraft = (location.state as { aiDraft?: AiDraftHandoffState } | null)?.aiDraft;
    if (!aiDraft || aiDraft.intent !== "update_profile") return;
    setPendingDraft(aiDraft);
    navigate(location.pathname + location.search, { replace: true, state: null });
  }, [location.pathname, location.search, location.state, navigate]);

  useEffect(() => {
    if (!q.data) return;
    const base = {
      fullName: q.data.fullName || "",
      address: q.data.address || "",
      dateOfBirth: q.data.dateOfBirth ? q.data.dateOfBirth.slice(0, 10) : "",
      avatarUrl: q.data.avatarUrl || "",
    };
    if (pendingDraft && pendingDraft.intent === "update_profile") {
      setForm({
        ...base,
        fullName: pendingDraft.draft.profileFullName?.trim()
          ? pendingDraft.draft.profileFullName
          : base.fullName,
        address: pendingDraft.draft.profileAddress?.trim()
          ? pendingDraft.draft.profileAddress
          : base.address,
        dateOfBirth: pendingDraft.draft.profileDateOfBirth?.trim()
          ? pendingDraft.draft.profileDateOfBirth.slice(0, 10)
          : base.dateOfBirth,
      });
      setAiEvidence(pendingDraft);
      setPendingDraft(null);
    } else {
      setForm(base);
    }
  }, [q.data, pendingDraft]);

  const initialFullName = q.data?.fullName || "";
  const initialAddress = q.data?.address || "";
  const initialDob = q.data?.dateOfBirth
    ? q.data.dateOfBirth.slice(0, 10)
    : "";
  const initialAvatar = q.data?.avatarUrl || "";

  const isDirty =
    form.fullName !== initialFullName ||
    form.address !== initialAddress ||
    form.dateOfBirth !== initialDob ||
    form.avatarUrl !== initialAvatar;

  const save = useMutation({
    mutationFn: async () => {
      const res = await api.put<ApiResponse<User>>("/users/me", {
        fullName: form.fullName.trim() || null,
        address: form.address.trim() || null,
        dateOfBirth: form.dateOfBirth.trim() || null,
        avatarUrl: form.avatarUrl.trim() || null,
      });
      return res.data.data;
    },
    onSuccess: (updatedUser) => {
      setAiEvidence(null);
      qc.setQueryData(["me"], updatedUser);
      qc.invalidateQueries({ queryKey: ["me"] });
    },
  });

  if (q.isLoading)
    return (
      <div className="content">
        <Loading />
      </div>
    );
  if (q.isError || !q.data)
    return (
      <div className="content">
        <ErrorBox onRetry={() => q.refetch()} />
      </div>
    );

  const displayFullName = form.fullName || q.data.fullName || q.data.username;

  return (
    <div className="content profile-v1">
      <PageHeader eyebrow="" title="Hồ sơ cá nhân" />
      <Card style={{ maxWidth: 720 }}>
        <div
          style={{
            display: "flex",
            alignItems: "center",
            gap: 18,
            paddingBottom: 24,
            borderBottom: "1px solid var(--border)",
            marginBottom: 24,
          }}
        >
          <div
            className="avatar"
            style={{ width: 72, height: 72, fontSize: 24 }}
          >
            {initials(displayFullName)}
          </div>
          <div>
            <h2 className="h2">{displayFullName}</h2>
            <p className="muted" style={{ margin: "6px 0 0" }}>
              {q.data.email}
            </p>
          </div>
        </div>
        <form
          className="form-grid"
          onSubmit={(e) => {
            e.preventDefault();
            if (isDirty) save.mutate();
          }}
        >
          <VoiceEvidenceBanner handoff={aiEvidence} onDismiss={() => setAiEvidence(null)} />
          <label>
            <span className="label">Họ và tên</span>
            <input
              className={`input ${aiEvidence && !form.fullName.trim() ? "is-missing" : ""}`}
              value={form.fullName}
              placeholder="Nhập họ và tên..."
              onChange={(e) => setForm({ ...form, fullName: e.target.value })}
            />
          </label>
          <label>
            <span className="label">Địa chỉ</span>
            <input
              className={`input ${aiEvidence && !form.address.trim() ? "is-missing" : ""}`}
              value={form.address}
              placeholder="Nhập địa chỉ..."
              onChange={(e) => setForm({ ...form, address: e.target.value })}
            />
          </label>
          <label>
            <span className="label">Ngày sinh</span>
            <input
              className={`input ${aiEvidence && !form.dateOfBirth.trim() ? "is-missing" : ""}`}
              type="date"
              value={form.dateOfBirth}
              onChange={(e) =>
                setForm({ ...form, dateOfBirth: e.target.value })
              }
            />
          </label>
          {save.isError && (
            <div className="inline-error">
              {extractApiError(save.error, "Không thể cập nhật hồ sơ.")}
            </div>
          )}
          <div className="form-actions">
            <Button type="submit" disabled={!isDirty || save.isPending}>
              {save.isPending ? "Đang lưu..." : "Lưu thay đổi"}
            </Button>
          </div>
        </form>
      </Card>
    </div>
  );
}
