// Vẽ các file SVG ra PNG nền trong suốt bằng Chromium (Playwright cho Node).
// Cách dùng: node tools/render_svg.js <ra.png> <rộng> <cao> <vào.svg> [<ra2.png> <rộng> <cao> <vào2.svg> ...]
const fs = require('fs');
const { chromium } = require('playwright');
(async () => {
  const args = process.argv.slice(2);
  const browser = await chromium.launch();
  for (let i = 0; i + 3 < args.length + 1; i += 4) {
    const [out, w, h, src] = [args[i], +args[i + 1], +args[i + 2], args[i + 3]];
    const svg = fs.readFileSync(src, 'utf8');
    // Chặn mọi tải mạng và script: chỉ vẽ hình.
    const page = await browser.newPage({ viewport: { width: w, height: h }, javaScriptEnabled: false });
    await page.route('**/*', r => r.abort());
    await page.setContent(`<html><body style="margin:0;background:transparent"><div style="width:${w}px;height:${h}px">${svg}</div>` +
      `<style>svg{width:100%;height:100%;display:block}</style></body></html>`);
    await page.screenshot({ path: out, omitBackground: true });
    await page.close();
  }
  await browser.close();
})().catch(e => { console.error(e); process.exit(1); });
