import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../lib/apiClient";
import type { ApiResponse, User } from "../../lib/types";
import { initials } from "../../lib/format";
import {
  Button,
  Card,
  ErrorBox,
  Loading,
  PageHeader,
} from "../../components/ui";

export function ProfilePage() {
  const qc = useQueryClient();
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
    if (q.data) {
      setForm({
        fullName: q.data.fullName || "",
        address: q.data.address || "",
        dateOfBirth: q.data.dateOfBirth ? q.data.dateOfBirth.slice(0, 10) : "",
        avatarUrl: q.data.avatarUrl || "",
      });
    }
  }, [q.data]);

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
          <label>
            <span className="label">Họ và tên</span>
            <input
              className="input"
              value={form.fullName}
              placeholder="Nhập họ và tên..."
              onChange={(e) => setForm({ ...form, fullName: e.target.value })}
            />
          </label>
          <label>
            <span className="label">Địa chỉ</span>
            <input
              className="input"
              value={form.address}
              placeholder="Nhập địa chỉ..."
              onChange={(e) => setForm({ ...form, address: e.target.value })}
            />
          </label>
          <label>
            <span className="label">Ngày sinh</span>
            <input
              className="input"
              type="date"
              value={form.dateOfBirth}
              onChange={(e) =>
                setForm({ ...form, dateOfBirth: e.target.value })
              }
            />
          </label>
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
