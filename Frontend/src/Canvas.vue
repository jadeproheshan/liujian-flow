<script setup lang="ts">
import { ref, onMounted, onUnmounted } from "vue";
import { ElMessage, ElMessageBox } from "element-plus";
import { api, report } from "./api";
const props = defineProps<{ doc: any }>();
const emit = defineEmits(["close", "saved", "reload"]);
const frame = ref<HTMLIFrameElement>();
const dirty = ref(false),
  ready = ref(false),
  busy = ref(false);
const version = ref(props.doc.currentVersion);
const edit = props.doc.editable;
const editorUrl =
  "/draw/index.html?pwa=0&embed=1&proto=json&offline=1&local=1&lang=zh&ui=kennedy&spin=1&noExitBtn=1&saveAndExit=0&noSaveBtn=1&plugins=0&libraries=0&math=0&stealth=1&noSplash=1";
function send(data: object) {
  frame.value?.contentWindow?.postMessage(
    JSON.stringify(data),
    location.origin,
  );
}
function loaded() {
  if (!edit)
    frame.value?.contentWindow?.postMessage(props.doc.xml, location.origin);
}
function trim() {
  const root = frame.value?.contentDocument;
  if (!root || root.querySelector("#flow-style")) return;
  const style = root.createElement("style");
  style.id = "flow-style";
  style.textContent =
    ".geMenubarContainer,.geMenubar,.geStatus,.geSidebarFooter,.geButtonContainer,.geFooterContainer,.geDiagramContainer a{display:none!important}";
  root.head.append(style);
  root.addEventListener("keydown", shortcut, true);
  root.addEventListener(
    "click",
    (event) => {
      if ((event.target as Element).closest('a[href^="http"]'))
        event.preventDefault();
    },
    true,
  );
}
function shortcut(event: KeyboardEvent) {
  if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "s") {
    event.preventDefault();
    event.stopImmediatePropagation();
    save();
  }
}
function save() {
  if (edit && ready.value && !busy.value)
    send({ action: "export", format: "xml" });
}
async function persist(xml: string) {
  if (busy.value) return;
  busy.value = true;
  try {
    let baseVersion = version.value;
    while (true) {
      try {
        const result = await api("docs/" + props.doc.id, "PUT", {
          xml,
          baseVersion,
        });
        version.value = result.version;
        dirty.value = false;
        emit("saved", version.value);
        ElMessage.success("已保存第 " + version.value + " 版");
        break;
      } catch (error: any) {
        if (!error.version) throw error;
        const overwrite = await ElMessageBox.confirm(
          "其他人已保存第 " + error.version + " 版。覆盖将保留对方的历史版本。",
          "版本冲突",
          {
            confirmButtonText: "覆盖并保存",
            cancelButtonText: "放弃修改并重载",
            distinguishCancelAndClose: true,
          },
        ).catch((reason) => reason);
        if (overwrite === "cancel") {
          dirty.value = false;
          emit("reload");
          break;
        }
        if (overwrite !== "confirm") break;
        baseVersion = error.version;
      }
    }
  } catch (error) {
    report(error);
  } finally {
    busy.value = false;
  }
}
function download(url: string, format: string) {
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = props.doc.title + "." + format;
  anchor.click();
}
async function exportFile(format: string) {
  try {
    const latest = await api("docs/" + props.doc.id + "/export", "POST");
    if (format === "drawio") {
      const url = URL.createObjectURL(
        new Blob([latest.xml], { type: "application/xml" }),
      );
      download(url, format);
      setTimeout(() => URL.revokeObjectURL(url), 2000);
    } else send({ action: "export", format, scale: 1, border: 12 });
  } catch (error) {
    report(error);
  }
}
async function receive(event: MessageEvent) {
  if (
    !edit ||
    event.origin !== location.origin ||
    event.source !== frame.value?.contentWindow
  )
    return;
  let msg;
  try {
    msg = JSON.parse(event.data);
  } catch {
    return;
  }
  if (msg.event === "init") {
    trim();
    send({
      action: "load",
      xml: props.doc.xml,
      autosave: 1,
      title: props.doc.title,
    });
  }
  if (msg.event === "load") {
    ready.value = true;
    if (props.doc.importing && !msg.error && !msg.message?.error) {
      try {
        const result = await api("docs/import", "POST", {
          title: props.doc.title,
          xml: props.doc.xml,
        });
        emit("reload", result.id);
      } catch (error) {
        report(error);
        emit("close");
      }
    }
  }
  // 内核变更事件只标记未保存，不自动向后端写入。
  if (msg.event === "autosave") dirty.value = true;
  if (msg.event === "save" || (msg.event === "export" && msg.format === "xml"))
    await persist(msg.xml);
  else if (msg.event === "export" && msg.data) download(msg.data, msg.format);
  if (msg.event === "error" || msg.error)
    ElMessage.error("无法加载或导出，请检查图文件");
}
function close() {
  if (!dirty.value || confirm("有未保存的修改，确定离开？")) emit("close");
}
function guard(event: BeforeUnloadEvent) {
  if (dirty.value) {
    event.preventDefault();
    event.returnValue = true;
  }
}
onMounted(() => {
  window.addEventListener("message", receive);
  window.addEventListener("beforeunload", guard);
  window.addEventListener("keydown", shortcut);
});
onUnmounted(() => {
  window.removeEventListener("message", receive);
  window.removeEventListener("beforeunload", guard);
  window.removeEventListener("keydown", shortcut);
});
function full() {
  frame.value?.requestFullscreen();
}
</script>
<template>
  <div class="canvas">
    <header>
      <el-button v-if="!doc.public" @click="close">← 返回</el-button
      ><b>{{ doc.title }}</b>
      <span>{{
        edit ? (dirty ? "有未保存修改" : "第 " + version + " 版") : "只读预览"
      }}</span>
      <div class="push"></div>
      <template v-if="edit && !doc.importing">
        <el-dropdown @command="exportFile"
          ><el-button :disabled="!ready">导出 ▾</el-button
          ><template #dropdown
            ><el-dropdown-menu>
              <el-dropdown-item
                v-for="format in ['png', 'svg', 'drawio']"
                :key="format"
                :command="format"
                >{{
                  format === "drawio" ? "原文件 .drawio" : format.toUpperCase()
                }}</el-dropdown-item
              >
            </el-dropdown-menu></template
          ></el-dropdown
        >
        <el-button
          type="primary"
          :disabled="!ready"
          :loading="busy"
          @click="save"
          >保存</el-button
        ></template
      >
      <el-button v-else @click="full">全屏</el-button>
    </header>
    <iframe
      ref="frame"
      title="流程图画布"
      :src="edit ? editorUrl : '/view.html?pwa=0'"
      @load="loaded"
    ></iframe>
  </div>
</template>
