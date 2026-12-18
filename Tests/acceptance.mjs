import assert from "node:assert/strict";
if (process.env.FLOW_TEST_DB !== "disposable")
  throw Error("仅限独立测试库，确认后设置 FLOW_TEST_DB=disposable");
const cookies = {};
async function call(who, path, method = "GET", body, expected = 200) {
  const res = await fetch("http://127.0.0.1:5186/api/" + path, {
    method,
    headers: {
      "Content-Type": "application/json",
      "X-Flow": "1",
      Cookie: cookies[who] || "",
    },
    body: JSON.stringify(body),
  });
  if (res.headers.has("set-cookie"))
    cookies[who] = res.headers.get("set-cookie").split(";")[0];
  const value = await res.text();
  if (res.status != expected && !(res.status == 204 && expected == 200))
    throw Error([who, path, method, res.status, value.slice(0, 250)].join(" "));
  return value ? JSON.parse(value) : null;
}
for (const username of ["alice", "bob", "admin"])
  await call(username, "login", "POST", {
    username,
    password: username + "123",
  });
const alice = call.bind(null, "alice"),
  bob = call.bind(null, "bob"),
  guest = call.bind(null, "guest"),
  admin = call.bind(null, "admin");
const { id } = await alice("docs", "POST", { title: "验收 " + Date.now() });
console.log("created", id);
const path = "docs/" + id,
  share = "share/" + id;
const { xml } = await alice(path);
await alice("docs");
await admin("docs/metadata");
await admin(path, "GET", undefined, 403);
await bob(path, "GET", undefined, 403);
await alice(share + "/member", "PUT", { username: "bob", level: "Edit" });
await bob("docs?scope=shared");
const race = await Promise.allSettled([
  alice(path, "PUT", { xml, baseVersion: 1 }),
  bob(path, "PUT", { xml, baseVersion: 1 }),
]);
assert.equal(race.filter((item) => item.status == "fulfilled").length, 1);
assert.match(
  race.find((item) => item.status == "rejected").reason.message,
  /409/,
);
console.log("conflict ok");
await alice(share, "PUT");
const { link } = await alice(share);
const visit = "visit/" + link.token;
await guest(visit);
await guest(
  "visit/" +
    link.token.replace(/[a-zA-Z]/, (letter) =>
      letter == letter.toUpperCase()
        ? letter.toLowerCase()
        : letter.toUpperCase(),
    ),
  "GET",
  undefined,
  404,
);
await admin(visit, "GET", undefined, 403);
await alice(share, "DELETE");
await guest(visit, "GET", undefined, 404);
console.log("share ok");
for (let baseVersion = 2; baseVersion <= 21; baseVersion++)
  await bob(path, "PUT", { baseVersion, xml });
const list = await alice(path + "/versions");
assert.equal(list.length, 20);
await alice(path + "/rollback/3", "POST", { baseVersion: 22, xml: "" });
await alice(share + "/transfer", "PUT", { username: "bob" });
assert((await alice(path)).editable);
await bob(path, "DELETE");
await alice(path, "GET", undefined, 403);
await bob(path + "/restore", "POST");
await bob(path, "DELETE");
await bob(path + "?permanent=true&confirmed=true", "DELETE");
await admin("logs");
await admin("roles");
await admin("users");
await alice("logout", "POST");
await alice("me", "GET", undefined, 401);
const name = "test" + Date.now();
await admin("users", "POST", { username: name, password: "test123" });
const user = (await admin("users")).find((item) => item.username === name);
await call(name, "login", "POST", { username: name, password: "test123" });
await admin("users/" + user.id, "PATCH", { enabled: false });
await call(name, "me", "GET", undefined, 401);
await admin("users/" + user.id, "PATCH", { enabled: true });
const role = (await admin("roles")).find((item) => item.name === "User");
await admin(
  "roles/" + role.id,
  "PUT",
  role.permissions.filter((key) => key !== "Create"),
);
await bob("docs", "POST", { title: "禁止创建" }, 403);
await admin("roles/" + role.id, "PUT", role.permissions);
await bob("folders", "POST", name);
const folder = (await bob("folders")).find((item) => item.name === name);
const large =
  "<mxGraphModel>中文🙂" +
  " ".repeat(
    5242880 - Buffer.byteLength("<mxGraphModel>中文🙂</mxGraphModel>"),
  ) +
  "</mxGraphModel>";
const imported = await bob("docs/import", "POST", {
  title: name,
  folderId: folder.id,
  xml: large,
});
const item = "docs/" + imported.id;
assert.equal((await bob(item)).xml, large);
await bob(item, "PUT", { xml: large + " ", baseVersion: 1 }, 400);
await bob("folders/" + folder.id, "DELETE");
assert.equal(
  (await bob("docs")).find((row) => row.id === imported.id).folderId,
  null,
);
await bob(item, "DELETE");
await bob(item + "?permanent=true&confirmed=true", "DELETE");
console.log("PASS including 5MB, folder, user and roles");
