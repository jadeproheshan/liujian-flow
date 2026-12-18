import { ElMessageBox, ElMessage } from "element-plus";
export async function api(path: string, method = "GET", body?: unknown) {
  const response = await fetch("/api/" + path, {
    method,
    headers: { "Content-Type": "application/json", "X-Flow": "1" },
    body: JSON.stringify(body),
    cache: "no-store",
  });
  const data = await response.json().catch(() => null);
  if (!response.ok) {
    if (response.status === 401 && path !== "login")
      window.dispatchEvent(new Event("expired"));
    throw Object.assign(new Error(data?.message || "请求失败，请稍后重试"), {
      version: data?.version,
    });
  }
  return data;
}
export function report(error: unknown) {
  if (error === "cancel" || error === "close") return;
  ElMessage.error(
    error instanceof Error && !(error instanceof TypeError)
      ? error.message
      : "连接失败，请稍后重试",
  );
}
export async function confirmAction(text: string) {
  await ElMessageBox.confirm(text, "请确认", {
    confirmButtonText: "确认",
    cancelButtonText: "取消",
    type: "warning",
  });
}
export async function ask(
  title: string,
  value = "",
  max = 128,
  secret = false,
) {
  const result = await ElMessageBox.prompt(title, "流笺", {
    inputValue: value,
    inputType: secret ? "password" : "text",
    confirmButtonText: "确定",
    cancelButtonText: "取消",
    inputValidator: (input) =>
      (!!input?.trim() &&
        input.length <= max &&
        (!secret || input.length >= 6)) ||
      "请输入 " + (secret ? 6 : 1) + " 到 " + max + " 位内容",
  });
  return result.value.trim();
}
export function date(value: string) {
  return value
    ? new Date(value.endsWith("Z") ? value : value + "Z").toLocaleString(
        "zh-CN",
        { hour12: false },
      )
    : "—";
}
