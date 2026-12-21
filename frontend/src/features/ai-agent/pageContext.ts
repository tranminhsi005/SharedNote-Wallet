import type { ShAgentPageContext } from "./types";

const SAFE_ROUTE_REGEX =
  /^\/(dashboard(\?tab=reports)?|notes(\/trash|\/[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})?|todos|wallets(\/[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}(\/settings(\?tab=(members|transfers|audit))?)?)?|notifications|profile)$/;

export function isSafeInternalRoute(path: string | null | undefined): path is string {
  if (!path) return false;
  return SAFE_ROUTE_REGEX.test(path.trim());
}

const STATIC_PAGE_TITLES: Record<string, string> = {
  "/notes/trash": "Thùng rác ghi chú",
  "/notes": "Danh sách ghi chú",
  "/todos": "Lịch & Công việc",
  "/wallets": "Danh sách ví",
  "/notifications": "Thông báo",
  "/profile": "Hồ sơ cá nhân",
};

function createContext(
  currentPath: string,
  currentSearch: string,
  pageTitle: string,
  extra?: Partial<Pick<ShAgentPageContext, "activeEntityType" | "activeEntityId" | "activeTab">>,
): ShAgentPageContext {
  return {
    currentPath,
    currentSearch,
    pageTitle,
    activeEntityType: extra?.activeEntityType ?? null,
    activeEntityId: extra?.activeEntityId ?? null,
    activeTab: extra?.activeTab ?? null,
  };
}

export function resolvePageContext(pathname: string, search = ""): ShAgentPageContext {
  const path = pathname || "/";
  const params = new URLSearchParams(search);

  if (path === "/dashboard" || path === "/") {
    const isReports = params.get("tab") === "reports";
    return createContext(
      path,
      search,
      isReports ? "Tổng quan · Báo cáo" : "Tổng quan",
      { activeTab: isReports ? "reports" : null },
    );
  }

  const staticTitle = STATIC_PAGE_TITLES[path];
  if (staticTitle) {
    return createContext(path, search, staticTitle);
  }

  const noteMatch = path.match(/^\/notes\/([0-9a-fA-F-]{36})$/);
  if (noteMatch) {
    return createContext(path, search, "Chi tiết ghi chú", {
      activeEntityType: "note",
      activeEntityId: noteMatch[1],
    });
  }

  const walletSettingsMatch = path.match(/^\/wallets\/([0-9a-fA-F-]{36})\/settings$/);
  if (walletSettingsMatch) {
    const tab = params.get("tab") || "members";
    const tabLabel =
      tab === "audit" ? "Nhật ký ví" : tab === "transfers" ? "Chuyển tiền" : "Thành viên ví";
    return createContext(path, search, `Cài đặt ví (${tabLabel})`, {
      activeEntityType: "wallet",
      activeEntityId: walletSettingsMatch[1],
      activeTab: tab,
    });
  }

  const walletMatch = path.match(/^\/wallets\/([0-9a-fA-F-]{36})$/);
  if (walletMatch) {
    return createContext(path, search, "Chi tiết ví", {
      activeEntityType: "wallet",
      activeEntityId: walletMatch[1],
    });
  }

  return createContext(path, search, "SharedNote");
}
