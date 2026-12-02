import { chromium } from "playwright";
import { mkdir } from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const outDir = path.resolve(__dirname, "..");

const scenes = [
  { html: "01-name-search.html", png: "01-name-search.png" },
  { html: "02-combined-filters.html", png: "02-combined-filters.png" },
  { html: "03-keybind-only.html", png: "03-keybind-only.png" },
  { html: "04-settings-window.html", png: "04-settings-window.png" },
  { html: "05-filters-window.html", png: "05-filters-window.png" },
  { html: "06-level-tradable.html", png: "06-level-tradable.png" },
];

await mkdir(outDir, { recursive: true });

const browser = await chromium.launch();
const page = await browser.newPage();
await page.setViewportSize({ width: 1280, height: 720 });
page.on("pageerror", (e) => {
  console.error("Page error:", e.message);
  process.exitCode = 1;
});

for (const { html, png } of scenes) {
  const fileUrl = `file://${path.join(__dirname, html)}`;
  await page.goto(fileUrl, { waitUntil: "load" });
  await page.waitForTimeout(100);
  await page.screenshot({
    path: path.join(outDir, png),
    type: "png",
  });
  console.log("Wrote", png);
}

await browser.close();
