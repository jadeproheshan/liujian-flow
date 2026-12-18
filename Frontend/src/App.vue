<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted, watch } from "vue";
import { ElMessage, ElMessageBox } from "element-plus";
const clipboard = navigator.clipboard;
const subSearch = ref(""),
  subPage = ref(1);
const subRows = computed<Row[]>(() => {
  const source: Row[] =
    dialog.value === "文件夹管理"
      ? folders.value
      : dialog.value === "版本历史"
        ? details.value.versions
        : details.value.members;
  return (source || []).filter((item) =>
    [item.name, item.username, item.versionNumber]
      .join(" ")
      .toLowerCase()
      .includes(subSearch.value.trim().toLowerCase()),
  );
});
const subVisible = computed(() =>
  subRows.value.slice((subPage.value - 1) * 6, subPage.value * 6),
);
import Canvas from "./Canvas.vue";
import { api, report, ask, confirmAction, date } from "./api";
type Row = Record<string, any>;
const me = ref<Row>(),
  doc = ref<Row>(),
  loading = ref(true),
  canvasKey = ref(0);
const username = ref(""),
  password = ref(""),
  old = ref(""),
  newPass = ref(""),
  passDialog = ref(false);
const tab = ref("mine"),
  search = ref(""),
  range = ref<string[]>([]),
  folder = ref<number>(),
  sort = ref("updatedAt"),
  page = ref(1);
const rows = ref<Row[]>([]),
  folders = ref<Row[]>([]),
  actor = ref(""),
  target = ref("");
const active = ref<Row>({}),
  dialog = ref(""),
  details = ref<Row>({}),
  member = ref(""),
  level = ref("View"),
  expires = ref("");
const title = ref(""),
  dest = ref<number>(),
  file = ref<HTMLInputElement>(),
  accessError = ref("");
window.addEventListener("hashchange", () => location.reload());
const token = location.hash.startsWith("#/s/") ? location.hash.slice(4) : "";
let timer: number;
const labels: Record<string, string> = {
  mine: "我的流程图",
  shared: "与我共享",
  all: "全局搜索",
  trash: "回收站",
  metadata: "全站文档",
  users: "用户管理",
  roles: "角色权限",
  logs: "操作日志",
};
const names: Record<string, string> = {
  ViewShared: "访问链接",
  Create: "创建",
  EditOwn: "编辑自己的图",
  DeleteOwn: "删除自己的图",
  EditShared: "编辑协作图",
  Share: "分享",
  Transfer: "转交",
  Restore: "还原",
  Users: "管理用户",
  Roles: "角色授权",
  Metadata: "查看元数据",
  Logs: "查看日志",
};
const has = (key: string) => me.value?.permissions.includes(key);
const nav = computed(() => [
  "mine",
  ...(me.value?.role === "User" ? ["shared"] : []),
  "all",
  "trash",
  ...["Metadata", "Users", "Roles", "Logs"]
    .filter(has)
    .map((key) => key.toLowerCase()),
]);
const filtered = computed(() => {
  const contains = (value: unknown, query: string) =>
    String(value ?? "")
      .toLowerCase()
      .includes(query.trim().toLowerCase());
  return rows.value
    .filter((row) => {
      const day = row.createdAt ? date(row.createdAt).split(" ")[0] : "";
      const local = row.createdAt
        ? new Date(
            new Date(row.createdAt.replace(/Z?$/, "Z")).getTime() -
              new Date().getTimezoneOffset() * 60000,
          )
            .toISOString()
            .slice(0, 10)
        : day;
      return (
        contains(
          row.title ?? row.action ?? row.username ?? row.name,
          search.value,
        ) &&
        (!range.value?.length ||
          (local >= range.value[0] && local <= range.value[1])) &&
        (!folder.value ||
          (row.folderId === folder.value && row.ownerId === me.value?.id)) &&
        contains(row.username, actor.value) &&
        contains(
          (row.targetType ?? "") + " " + (row.targetId ?? ""),
          target.value,
        )
      );
    })
    .sort((left, right) =>
      sort.value === "title"
        ? left.title.localeCompare(right.title)
        : String(right[sort.value] ?? "").localeCompare(
            String(left[sort.value] ?? ""),
          ),
    );
});
const visible = computed(() =>
  filtered.value.slice((page.value - 1) * 10, page.value * 10),
);
watch(dialog, () => {
  subSearch.value = "";
  subPage.value = 1;
});
watch(subSearch, () => (subPage.value = 1));
watch(
  subRows,
  () =>
    (subPage.value = Math.min(
      subPage.value,
      Math.max(1, Math.ceil(subRows.value.length / 6)),
    )),
);
watch([search, range, folder, actor, target], () => (page.value = 1));
async function run(work: () => Promise<unknown>) {
  try {
    await work();
  } catch (error) {
    report(error);
  }
}
async function load() {
  const key = tab.value;
  const list =
    key === "all"
      ? (
          await Promise.all([
            api("docs"),
            ...(me.value?.role === "User" ? [api("docs?scope=shared")] : []),
          ])
        ).flat()
      : await api(
          ["users", "roles", "logs"].includes(key)
            ? key
            : key === "metadata"
              ? "docs/metadata"
              : "docs?scope=" + key,
        );
  if (tab.value === key) {
    rows.value = list;
    page.value = Math.min(page.value, Math.max(1, Math.ceil(list.length / 10)));
  }
  folders.value = await api("folders");
}
function go(key: string) {
  tab.value = key;
  search.value = actor.value = target.value = "";
  range.value = [];
  folder.value = undefined;
  sort.value = "updatedAt";
  page.value = 1;
  rows.value = [];
  run(load);
}
async function login() {
  await run(async () => {
    me.value = await api("login", "POST", {
      username: username.value,
      password: password.value,
    });
    password.value = "";
    go("mine");
  });
}
function expired() {
  me.value = undefined;
  doc.value = undefined;
  dialog.value = "";
  rows.value = [];
  passDialog.value = false;
}
async function visit(check = false) {
  try {
    const data = await api("visit/" + token + (check ? "?check=true" : ""));
    if (!check) doc.value = { ...data, public: true };
  } catch {
    clearInterval(timer);
    doc.value = undefined;
    accessError.value = "链接已失效或当前身份无法访问";
  }
}
onMounted(async () => {
  window.addEventListener("expired", expired);
  if (token) {
    await visit();
    if (doc.value) timer = window.setInterval(() => visit(true), 5000);
  } else {
    try {
      me.value = await api("me");
      go("mine");
    } catch {}
  }
  loading.value = false;
});
onUnmounted(() => clearInterval(timer));
async function open(id: number, version?: number) {
  const data = await api(
    "docs/" + id + (version ? "/versions/" + version : ""),
  );
  doc.value = { ...data, id, editable: !version && data.editable };
  canvasKey.value++;
  dialog.value = "";
}
function create() {
  title.value = "";
  dest.value = folder.value;
  dialog.value = "新建流程图";
}
async function submit() {
  const result = await api("docs", "POST", {
    title: title.value,
    folderId: dest.value,
  });
  await open(result.id);
}
async function importFile() {
  const selected = file.value?.files?.[0];
  if (!selected) return;
  file.value!.value = "";
  if (!/\.drawio$/i.test(selected.name) || selected.size > 5242880)
    throw Error("请选择不超过 5 MB 的 .drawio 文件");
  const xml = await selected.text();
  const parsed = new DOMParser().parseFromString(xml, "application/xml");
  if (
    !["mxfile", "mxGraphModel"].includes(parsed.documentElement.tagName) ||
    parsed.querySelector("parsererror") ||
    !parsed.querySelector("diagram,root")
  )
    throw Error("无法识别该流程图");
  doc.value = {
    xml,
    title: selected.name.slice(0, -7).slice(0, 128) || "导入的图",
    editable: true,
    importing: true,
  };
}
async function modify(path: string, method: string, body?: unknown) {
  await api(path, method, body);
  dialog.value = "";
  await load();
  ElMessage.success("操作成功");
}
async function act(row: Row, command: string) {
  active.value = row;
  const path = "docs/" + row.id;
  if (command === "重命名")
    return modify(path, "PATCH", { title: await ask("新标题", row.title) });
  if (command === "移动") {
    dest.value = row.folderId;
    dialog.value = command;
    return;
  }
  if (command === "复制") return modify(path + "/copy", "POST");
  if (command === "还原") return modify(path + "/restore", "POST");
  if (command === "删除" || command === "彻底删除") {
    await confirmAction(
      command === "删除"
        ? "移入回收站并撤销分享链接？"
        : "确定彻底删除这张图及全部历史版本？",
    );
    if (command === "彻底删除")
      await confirmAction("此操作无法恢复，再次确认永久删除？");
    return modify(
      path + (command === "删除" ? "" : "?permanent=true&confirmed=true"),
      "DELETE",
    );
  }
  if (command === "版本历史") {
    details.value = { versions: await api(path + "/versions") };
    dialog.value = command;
    return;
  }
  if (command === "分享") {
    member.value = "";
    expires.value = "";
    await sharing();
    dialog.value = command;
    return;
  }
  if (command === "转交") {
    const recipient = await ask("输入接收人的完整用户名", "", 32);
    await confirmAction(
      "转交给 " + recipient + " 后，你将成为编辑协作者。确定继续？",
    );
    return modify("share/" + row.id + "/transfer", "PUT", {
      username: recipient,
    });
  }
}
async function sharing(suffix = "", method = "GET", body?: unknown) {
  const path = "share/" + active.value.id;
  if (method !== "GET") await api(path + suffix, method, body);
  details.value = await api(path);
}
const link = computed(
  () => location.origin + "/#/s/" + details.value.link?.token,
);
const actions = (row: Row) => {
  if (tab.value === "trash")
    return [
      ...(has("Restore") ? ["还原"] : []),
      ...(has("DeleteOwn") ? ["彻底删除"] : []),
    ];
  const own = row.ownerId === me.value?.id;
  return [
    ...(row.editable && has("Create") ? ["复制"] : []),
    ...(row.editable ? ["版本历史"] : []),
    ...(own && has("EditOwn") ? ["重命名", "移动"] : []),
    ...(own && has("Share") ? ["分享"] : []),
    ...(own && has("Transfer") ? ["转交"] : []),
    ...(own && has("DeleteOwn") ? ["删除"] : []),
  ];
};
async function rollback(number: number) {
  await confirmAction("回滚将追加一个新版本，确定继续？");
  await modify("docs/" + active.value.id + "/rollback/" + number, "POST", {
    xml: "",
    baseVersion: active.value.currentVersion,
  });
}
async function newUser() {
  const name = await ask("新账号用户名", "", 32);
  await modify("users", "POST", {
    username: name,
    password: await ask("初始密码", "", 128, true),
  });
}
async function userAction(row: Row, action: string) {
  const data =
    action === "密码"
      ? { password: await ask("设置新密码", "", 128, true) }
      : action === "角色"
        ? { role: row.role === "Admin" ? "User" : "Admin" }
        : { enabled: !row.isEnabled };
  await confirmAction(
    "确认修改 " + row.username + " 的" + action + "？此账号需重新登录。",
  );
  await modify("users/" + row.id, "PATCH", data);
}
</script>
<template>
  <section v-if="loading" class="center">正在载入…</section>
  <section v-else-if="accessError" class="center">
    <h2>{{ accessError }}</h2>
  </section>
  <Canvas
    v-else-if="doc"
    :key="canvasKey"
    :doc="doc"
    @close="
      doc = undefined;
      run(load);
    "
    @reload="(id) => run(() => open(id || doc!.id))"
  />
  <section v-else-if="!me" class="center login">
    <form @submit.prevent="login">
      <div class="brand"><i>◇</i> 流笺</div>
      <h1>登录工作台</h1>
      <label>用户名</label
      ><el-input
        v-model="username"
        autocomplete="username"
        maxlength="32"
        placeholder="请输入用户名"
      />
      <label>密码</label
      ><el-input
        v-model="password"
        type="password"
        autocomplete="current-password"
        show-password
        placeholder="请输入密码"
      />
      <el-button
        type="primary"
        native-type="submit"
        :disabled="!username.trim() || !password"
        >登录</el-button
      >
      <small>没有账号？请联系管理员创建。</small>
    </form>
  </section>
  <div v-else class="workspace">
    <aside>
      <div class="brand"><i>◇</i> 流笺</div>
      <small>工作空间</small>
      <template v-for="item in nav" :key="item">
        <small
          v-if="
            item === 'metadata' ||
            (item === nav[nav.indexOf('trash') + 1] && item !== 'metadata')
          "
          >系统管理</small
        >
        <button :class="{ selected: tab === item }" @click="go(item)">
          {{ labels[item] }}
        </button>
      </template>
      <div class="push"></div>
      <strong>{{ me.username }}</strong><small>{{
        me.role === "Admin" ? "系统管理员" : "注册用户"
      }}</small>
      <button
        @click="
          old = newPass = '';
          passDialog = true;
        "
      >
        修改密码</button
      ><button
        @click="
          run(async () => {
            await api('logout', 'POST');
            expired();
          })
        "
      >
        退出登录
      </button>
    </aside>
    <main>
      <header>
        <h1>{{ labels[tab] }}</h1>
        <div class="push"></div>
        <template v-if="tab === 'mine'">
          <el-button @click="dialog = '文件夹管理'">文件夹管理</el-button>
          <input
            hidden
            ref="file"
            type="file"
            accept=".drawio"
            @change="run(importFile)"
          />
          <el-button v-if="has('Create')" @click="file?.click()"
            >导入 .drawio</el-button
          >
          <el-button v-if="has('Create')" type="primary" @click="create"
            >＋ 新建流程图</el-button
          ></template
        >
        <el-button v-if="tab === 'users'" type="primary" @click="run(newUser)"
          >新增用户</el-button
        >
      </header>
      <p v-if="tab === 'trash'">删除后保留 30 天。还原不会恢复原分享链接。</p>
      <div class="filters">
        <el-input
          v-model="search"
          clearable
          :placeholder="
            tab === 'logs'
              ? '搜索操作'
              : tab === 'users'
                ? '搜索用户名'
                : tab === 'roles'
                  ? '搜索角色'
                  : '搜索标题'
          "
        />
        <template v-if="tab === 'logs'"
          ><el-input v-model="actor" placeholder="操作人" clearable /><el-input
            v-model="target"
            placeholder="目标类型或编号"
            clearable
        /></template>
        <el-select
          v-if="['mine', 'all'].includes(tab)"
          v-model="folder"
          clearable
          placeholder="个人文件夹"
          ><el-option
            v-for="item in folders"
            :key="item.id"
            :value="item.id"
            :label="item.name"
        /></el-select>
        <el-date-picker
          v-if="!['roles', 'users'].includes(tab)"
          v-model="range"
          type="daterange"
          value-format="YYYY-MM-DD"
          start-placeholder="开始日期"
          end-placeholder="结束日期"
        />
        <el-select v-if="['mine', 'all', 'shared'].includes(tab)" v-model="sort"
          ><el-option label="最近更新" value="updatedAt" /><el-option
            label="最近创建"
            value="createdAt" /><el-option label="按标题" value="title"
        /></el-select>
      </div>
      <el-table
        :key="tab"
        :data="visible"
        :empty-text="
          tab === 'mine'
            ? '暂无结果，调整筛选条件或新建流程图'
            : '暂无记录，请调整筛选条件'
        "
      >
        <template v-if="tab === 'users'">
          <el-table-column prop="username" label="用户名" /><el-table-column
            prop="role"
            label="角色"
          />
          <el-table-column label="状态"
            ><template #default="{ row }">{{
              row.isEnabled ? "正常" : "停用"
            }}</template></el-table-column
          >
          <el-table-column label="管理" width="275"
            ><template #default="{ row }"
              ><template v-if="row.id !== me.id">
                <el-button
                  link
                  type="primary"
                  @click="run(() => userAction(row, '状态'))"
                  >{{ row.isEnabled ? "停用" : "启用" }}</el-button
                >
                <el-button
                  link
                  type="primary"
                  @click="run(() => userAction(row, '角色'))"
                  >{{
                    row.role === "User" ? "提升为管理员" : "降为用户"
                  }}</el-button
                >
                <el-button
                  link
                  type="primary"
                  @click="run(() => userAction(row, '密码'))"
                  >重置密码</el-button
                ></template
              ><span v-else>当前账号</span></template
            ></el-table-column
          >
        </template>
        <template v-else-if="tab === 'roles'">
          <el-table-column prop="name" label="角色" width="110" />
          <el-table-column label="允许的权限范围"
            ><template #default="{ row }"
              ><el-checkbox-group v-model="row.permissions"
                ><el-checkbox
                  v-for="key in row.ceiling"
                  :key="key"
                  :value="key"
                  :disabled="['Users', 'Roles'].includes(key)"
                  >{{ names[key] }}</el-checkbox
                ></el-checkbox-group
              ></template
            ></el-table-column
          >
          <el-table-column label="操作" width="100"
            ><template #default="{ row }"
              ><el-button
                link
                type="primary"
                @click="
                  run(() => modify('roles/' + row.id, 'PUT', row.permissions))
                "
                >保存授权</el-button
              ></template
            ></el-table-column
          >
        </template>
        <template v-else-if="tab === 'logs'"
          ><el-table-column prop="username" label="操作人" /><el-table-column
            prop="action"
            label="操作"
          />
          <el-table-column label="目标"
            ><template #default="{ row }"
              >{{ row.targetType }} {{ row.targetId }}</template
            ></el-table-column
          >
          <el-table-column label="结果"
            ><template #default="{ row }">{{
              row.isSuccess ? "成功" : "失败"
            }}</template></el-table-column
          >
          <el-table-column label="时间" width="200"
            ><template #default="{ row }">{{
              date(row.createdAt)
            }}</template></el-table-column
          ></template
        >
        <template v-else>
          <el-table-column label="标题" min-width="165" show-overflow-tooltip
            ><template #default="{ row }"
              ><strong v-if="['metadata', 'trash'].includes(tab)">{{
                row.title
              }}</strong
              ><el-button
                v-else
                link
                type="primary"
                @click="run(() => open(row.id))"
                >{{ row.title }}</el-button
              ></template
            ></el-table-column
          >
          <el-table-column
            v-if="tab === 'metadata'"
            prop="creator"
            label="创建者"
            width="100"
          />
          <el-table-column prop="owner" label="所有者" width="100" />
          <el-table-column label="大小" width="105"
            ><template #default="{ row }"
              >{{ row.size }} B</template
            ></el-table-column
          >
          <el-table-column
            v-if="tab === 'metadata'"
            label="创建时间"
            width="185"
            ><template #default="{ row }">{{
              date(row.createdAt)
            }}</template></el-table-column
          >
          <el-table-column
            :label="tab === 'trash' ? '删除时间' : '更新时间'"
            width="185"
            ><template #default="{ row }">{{
              date(tab === "trash" ? row.deletedAt : row.updatedAt)
            }}</template></el-table-column
          >
          <el-table-column v-if="tab === 'metadata'" label="状态" width="100"
            ><template #default="{ row }">{{
              row.deletedAt ? "已删除" : "正常"
            }}</template></el-table-column
          >
          <el-table-column v-else label="操作" width="200"
            ><template #default="{ row }">
              <el-button
                v-if="tab !== 'trash'"
                link
                type="primary"
                @click="run(() => open(row.id))"
                >{{ row.editable ? "编辑" : "查看" }}</el-button
              >
              <el-dropdown
                v-if="actions(row).length"
                @command="(key: string) => run(() => act(row, key))"
                ><el-button link>更多 ▾</el-button
                ><template #dropdown
                  ><el-dropdown-menu
                    ><el-dropdown-item
                      v-for="action in actions(row)"
                      :key="action"
                      :command="action"
                      >{{ action }}</el-dropdown-item
                    ></el-dropdown-menu
                  ></template
                ></el-dropdown
              >
            </template></el-table-column
          ></template
        >
      </el-table>
      <el-pagination
        background
        layout="total,prev,pager,next"
        :total="filtered.length"
        :page-size="10"
        v-model:current-page="page"
      />
    </main>
    <el-dialog v-model="passDialog" title="修改密码" width="400"
      ><el-input type="password" placeholder="原密码" v-model="old" /><el-input
        type="password"
        placeholder="新密码，至少 6 位"
        v-model="newPass"
        maxlength="128"
      /><el-button
        type="primary"
        :disabled="!old || newPass.length < 6"
        @click="
          run(async () => {
            await api('password', 'POST', {
              oldPassword: old,
              password: newPass,
            });
            expired();
          })
        "
        >确认并重新登录</el-button
      ></el-dialog
    >
    <el-dialog
      :model-value="!!dialog"
      :title="dialog"
      width="560"
      @close="dialog = ''"
    >
      <template v-if="['新建流程图', '移动'].includes(dialog)">
        <el-input
          v-if="dialog === '新建流程图'"
          v-model="title"
          placeholder="流程图标题"
          autofocus
          maxlength="128"
          show-word-limit
        />
        <el-select v-model="dest" placeholder="根目录" clearable
          ><el-option
            v-for="item in folders"
            :key="item.id"
            :value="item.id"
            :label="item.name"
        /></el-select>
        <el-button
          type="primary"
          :disabled="dialog === '新建流程图' && !title.trim()"
          @click="
            run(() =>
              dialog === '移动'
                ? modify('docs/' + active.id, 'PATCH', {
                    folderId: dest ?? null,
                  })
                : submit(),
            )
          "
          >确认</el-button
        ></template
      >
      <template v-if="['文件夹管理', '版本历史', '分享'].includes(dialog)">
        <el-input
          v-model="subSearch"
          clearable
          :placeholder="
            dialog === '版本历史'
              ? '搜索版本号或保存人'
              : dialog === '分享'
                ? '搜索协作者'
                : '搜索文件夹'
          "
        />
        <el-pagination
          v-if="subRows.length > 6"
          v-model:current-page="subPage"
          layout="prev,pager,next"
          :total="subRows.length"
          :page-size="6"
        />
        <p v-if="subSearch && !subRows.length">没有匹配的记录</p></template
      >
      <template v-if="dialog === '文件夹管理'">
        <el-button
          @click="
            run(async () => {
              await api('folders', 'POST', await ask('文件夹名', '', 64));
              await load();
            })
          "
          >新建文件夹</el-button
        >
        <p v-if="!folders.length">暂无文件夹，可在这里新建。</p>
        <div class="line" v-for="item in subVisible" :key="item.id">
          {{ item.name }}
          <div class="push"></div>
          <el-button
            link
            @click="
              run(async () => {
                await api(
                  'folders/' + item.id,
                  'PUT',
                  await ask('文件夹名', item.name, 64),
                );
                await load();
              })
            "
            >改名</el-button
          >
          <el-button
            link
            type="danger"
            @click="
              run(async () => {
                await confirmAction('删除文件夹后，图将移到根目录。');
                await api('folders/' + item.id, 'DELETE');
                if (folder === item.id) folder = undefined;
                await load();
              })
            "
            >删除</el-button
          >
        </div></template
      >
      <template v-if="dialog === '版本历史'">
        <div class="line" v-for="item in subVisible" :key="item.versionNumber">
          第 {{ item.versionNumber }} 版 · {{ item.username }} ·
          {{ date(item.createdAt) }}
          <div class="push"></div>
          <el-button
            link
            @click="run(() => open(active.id, item.versionNumber))"
            >预览</el-button
          ><el-button
            link
            type="primary"
            @click="run(() => rollback(item.versionNumber))"
            >回滚</el-button
          >
        </div></template
      >
      <template v-if="dialog === '分享'">
        <h3>
          只读链接 · {{ details.state }} · 访问 {{ details.link.visitCount }} 次
        </h3>
        <template v-if="details.state === '有效'"
          ><el-input
            readonly
            :model-value="link"
            @focus="($event.target as HTMLInputElement).select()"
          />
          <p>
            {{
              details.link.expiresAt
                ? date(details.link.expiresAt) + " 到期"
                : "长期有效"
            }}
          </p>
          <el-button
            @click="
              run(async () => {
                if (!clipboard) {
                  await ElMessageBox.prompt('请手动复制访问地址', '分享链接', {
                    inputValue: link,
                  });
                  return;
                }
                await clipboard.writeText(link);
                ElMessage.success('已复制');
              })
            "
            >复制链接</el-button
          >
          <el-button
            @click="
              run(async () => {
                await confirmAction('撤销后旧链接立即失效。');
                await sharing('', 'DELETE');
              })
            "
            >撤销链接</el-button
          ></template
        >
        <template v-else
          ><el-date-picker
            v-model="expires"
            type="datetime"
            placeholder="不选则长期有效"
          /><el-button
            @click="
              run(() =>
                sharing(
                  expires
                    ? '?expires=' +
                        encodeURIComponent(new Date(expires).toISOString())
                    : '',
                  'PUT',
                ),
              )
            "
            >生成链接</el-button
          ></template
        >
        <h3>协作者</h3>
        <div class="line">
          <el-input v-model="member" placeholder="完整用户名" /><el-select
            v-model="level"
            ><el-option label="查看" value="View" /><el-option
              label="编辑"
              value="Edit"
          /></el-select>
          <el-button
            type="primary"
            :disabled="!member.trim()"
            @click="
              run(() => sharing('/member', 'PUT', { username: member, level }))
            "
            >添加或更新</el-button
          >
        </div>
        <p v-if="!details.members.length">尚未添加协作者</p>
        <div class="line" v-for="item in subVisible" :key="item.username">
          {{ item.username }} ·
          {{ item.accessLevel === "Edit" ? "编辑" : "查看" }}
          <div class="push"></div>
          <el-button
            link
            @click="
              member = item.username;
              level = item.accessLevel;
            "
            >改权限</el-button
          >
          <el-button
            link
            type="danger"
            @click="
              run(() =>
                sharing('/member', 'PUT', {
                  username: item.username,
                  level: null,
                }),
              )
            "
            >移除</el-button
          >
        </div></template
      >
    </el-dialog>
  </div>
</template>
