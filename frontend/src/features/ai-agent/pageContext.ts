import type { ShAgentPageContext } from "./types";

const SAFE_ROUTE_REGEX =
  /^\/(dashboard(\?tab=reports)?|notes(\/trash|\/[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})?|todos|wallets(\/[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}(\/settings(\?tab=(members|transfers|audit))?)?)?|notifications|profile)$/;

export function isSafeInternalRoute(path: string | null | undefined): path is string {
  if (!path) return false;
  return SAFE_ROUTE_REGEX.test(path.trim());
}

export function resolvePageContext(pathname: string, search = ""): ShAgentPageContext {
  const path = pathname || "/";
  const params = new URLSearchParams(search);

  if (path === "/dashboard" || path === "/") {
    const isReports = params.get("tab") === "reports";
    return {
      currentPath: path,
      currentSearch: search,
      pageTitle: isReports ? "Tổng quan · Báo cáo" : "Tổng quan",
      activeEntityType: null,
      activeEntityId: null,
      activeTab: isReports ? "reports" : null,
    };
  }

  if (path === "/notes/trash") {
    return {
      currentPath: path,
      currentSearch: search,
      pageTitle: "Thùng rác ghi chú",
      activeEntityType: null,
      activeEntityId: null,
      activeTab: null,
    };
  }

  if (path === "/notes") {
    return {
      currentPath: path,
      currentSearch: search,
      pageTitle: "Danh sách ghi chú",
      activeEntityType: null,
      activeEntityId: null,
      activeTab: null,
    };
  }

  const noteMatch = path.match(/^\/notes\/([0-9a-fA-F-]{36})$/);
  if (noteMatch) {
    return {
      currentPath: path,
      currentSearch: search,
      pageTitle: "Chi tiết ghi chú",
      activeEntityType: "note",
      activeEntityId: noteMatch[1],
      activeTab: null,
    };
  }

  if (path === "/todos") {
    return {
      currentPath: path,
      currentSearch: search,
      pageTitle: "Lịch & Công việc",
      activeEntityType: null,
      activeEntityId: null,
      activeTab: null,
    };
  }

  if (path === "/wallets") {
    return {
      currentPath: path,
      currentSearch: search,
      pageTitle: "Danh sách ví",
      activeEntityType: null,
      activeEntityId: null,
      activeTab: null,
    };
  }

  const walletSettingsMatch = path.match(/^\/wallets\/([0-9a-fA-F-]{36})\/settings$/);
  if (walletSettingsMatch) {
    const tab = params.get("tab") || "members";
    const tabLabel =
      tab === "audit" ? "Nhật ký ví" : tab === "transfers" ? "Chuyển tiền" : "Thành viên ví";
    return {
      currentPath: path,
      currentSearch: search,
      pageTitle: `Cài đặt ví (${tabLabel})`,
      activeEntityType: "wallet",
      activeEntityId: walletSettingsMatch[1],
      activeTab: tab,
    };
  }

  const walletMatch = path.match(/^\/wallets\/([0-9a-fA-F-]{36})$/);
  if (walletMatch) {
    return {
      currentPath: path,
      currentSearch: search,
      pageTitle: "Chi tiết ví",
      activeEntityType: "wallet",
      activeEntityId: walletMatch[1],
      activeTab: null,
    };
  }

  if (path === "/notifications") {
    return {
      currentPath: path,
      currentSearch: search,
      pageTitle: "Thông báo",
      activeEntityType: null,
      activeEntityId: null,
      activeTab: null,
    };
  }

  if (path === "/profile") {
    return {
      currentPath: path,
      currentSearch: search,
      pageTitle: "Hồ sơ cá nhân",
      activeEntityType: null,
      activeEntityId: null,
      activeTab: null,
    };
  }

  return {
    currentPath: path,
    currentSearch: search,
    pageTitle: "SharedNote",
    activeEntityType: null,
    activeEntityId: null,
    activeTab: null,
  };
}
