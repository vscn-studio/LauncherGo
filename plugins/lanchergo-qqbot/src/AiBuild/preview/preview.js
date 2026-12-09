import { createLocalPreview } from "./local-building.js";
import { assetsFromFiles } from "./local-game-assets.js";

const canvas = document.querySelector("#canvas");
const status = document.querySelector("#status");
let view;
let data;
let assets;
let drag;

async function draw() {
  view?.dispose();
  view = undefined;
  if (!data) return;
  const controller = new AbortController();
  try {
    view = await createLocalPreview(canvas, data, assets, controller.signal);
    status.textContent = `尺寸 ${data.dimensions.join(" × ")} · ${data.indices.length.toLocaleString()} 个方块 · ${data.materials} 种材料` +
      (assets ? `\n资源目录 ${assets.name} · 游戏版本 ${assets.version || "未识别"} · 缺失纹理 ${view.missingTextures}` : "\n尚未选择游戏资源，使用材质颜色预览。");
  } catch (error) {
    status.textContent = `预览失败：${error.message}`;
  }
}

document.querySelector("#blueprint").addEventListener("change", async (event) => {
  try {
    data = JSON.parse(await event.target.files[0].text());
    document.querySelector("#title").textContent = data.name || "AI 建筑蓝图预览";
    await draw();
  } catch (error) { status.textContent = `蓝图数据无效：${error.message}`; }
});
document.querySelector("#assets").addEventListener("change", async (event) => {
  try { assets = assetsFromFiles(event.target.files); await draw(); }
  catch { status.textContent = "资源目录无效，请选中包含 game、survival 等目录的 assets 文件夹。"; }
});
document.querySelector("#reset").addEventListener("click", () => view?.reset());
document.querySelector("#zoomIn").addEventListener("click", () => view?.zoomBy(1.2));
document.querySelector("#zoomOut").addEventListener("click", () => view?.zoomBy(1 / 1.2));
canvas.addEventListener("pointerdown", (event) => { drag = [event.clientX, event.clientY]; canvas.setPointerCapture(event.pointerId); });
canvas.addEventListener("pointermove", (event) => {
  if (!drag || !view) return;
  view.rotate((event.clientX - drag[0]) * 0.008, (drag[1] - event.clientY) * 0.008);
  drag = [event.clientX, event.clientY];
});
canvas.addEventListener("pointerup", () => { drag = undefined; });
canvas.addEventListener("wheel", (event) => { event.preventDefault(); view?.zoomBy(event.deltaY < 0 ? 1.1 : 1 / 1.1); }, { passive: false });
window.addEventListener("resize", () => view?.draw());
