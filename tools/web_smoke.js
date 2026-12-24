// Kiểm tra nhanh bản web trong Chromium không giao diện (bước 6 của tools/check.sh).
// Bấm qua mọi màn, đi một nước cờ tướng và chờ máy đáp, mở Cờ úp, đánh hết một ván Tam cúc bằng nút Gợi ý,
// vào một chặng Hành trình; ở hai cỡ màn (máy tính 1280x800, điện thoại ngang 844x390 cảm ứng).
// Trượt nếu có lỗi trong console, lỗi trang, hay một bước không tới được. Ảnh chụp lưu vào thư mục tham số thứ hai.
// Dùng: node tools/web_smoke.js http://127.0.0.1:5080/ artifacts/web-smoke
const { chromium } = require('playwright');
const fs = require('fs');

async function run(browser, url, dir, name, opts) {
  const ctx = await browser.newContext(opts);
  const p = await ctx.newPage();
  const errors = [];
  p.on('console', m => { if (m.type() === 'error') errors.push(m.text()); });
  p.on('pageerror', e => errors.push(e.message));
  const btn = s => p.locator('button.btn', { hasText: s }).first();
  const ready = async () => {
    await btn('Sẵn sàng').click();
    await p.getByText('Chờ bàn...', { exact: true }).waitFor({ state: 'detached', timeout: 15000 });
  };
  const shot = n => p.screenshot({ path: `${dir}/${name}-${n}.png` });
  const step = async (label, fn) => {
    try { await fn(); } catch (e) { throw new Error(`[${name}] ${label}: ${e.message.split('\n')[0]}`); }
  };
  await (async () => {
    await p.goto(url);
    await p.waitForSelector('.stage', { timeout: 60000 });
    await p.evaluate(() => document.fonts.ready);
  })();

  await step('giới thiệu', async () => { await shot('intro'); await btn('Về menu').click(); });
  await step('cài đặt', async () => {
    await btn('Cài đặt').click(); await btn('Khó').click(); await shot('settings'); await btn('Trở lại').click();
  });
  await step('bộ sưu tập', async () => {
    await btn('Bộ sưu tập').click(); await btn('Cờ tướng').click(); await shot('collection'); await btn('Trở lại').click();
  });

  // Cờ tướng: Pháo phải bình giữa, chờ máy đáp. Toạ độ ô tính từ bàn cờ trên trang.
  await step('cờ tướng', async () => {
    await p.getByText('Vào chơi', { exact: true }).first().click();
    await p.locator('button.btn').filter({ hasText: /^Cờ tướng$/ }).first().click();
    await ready();
    await p.waitForFunction(() => document.body.innerText.includes('Lượt bạn'), null, { timeout: 15000 });
    // Ô bàn cờ suy từ chỗ quân lúc đầu ván: hàng dưới cùng có đủ 9 cột, hàng thứ hai từ dưới là hai Pháo đỏ.
    const pt = await p.evaluate(() => {
      const r = [...document.querySelectorAll('.piece')].map(e => e.getBoundingClientRect()).map(b => [b.left + b.width / 2, b.top + b.height / 2]);
      const uniq = a => [...new Set(a.map(v => Math.round(v)))];
      const ys = uniq(r.map(c => c[1])).sort((a, b) => b - a);
      const xs = uniq(r.filter(c => Math.round(c[1]) === ys[0]).map(c => c[0])).sort((a, b) => a - b);
      return { from: [xs[7], ys[1]], to: [xs[4], ys[1]] };
    });
    await p.mouse.click(...pt.from); await p.waitForTimeout(250); await p.mouse.click(...pt.to);
    await p.waitForFunction(() => document.body.innerText.includes('Máy đang nghĩ'), null, { timeout: 3000 });
    await p.waitForFunction(() => document.body.innerText.includes('Lượt bạn'), null, { timeout: 30000 });
    await shot('cotuong');
    await btn('Tuỳ chọn').click(); await btn('Về menu').click();
  });
  await step('cờ úp', async () => {
    // Rời ván thì về màn của trò (như bản Unity), nên chọn chế độ khác ngay tại đây.
    await btn('Cờ úp').click(); await ready();
    await p.waitForFunction(() => document.body.innerText.includes('Cờ úp ·'), null, { timeout: 15000 });
    await shot('coup');
    await btn('Tuỳ chọn').click(); await btn('Về menu').click();
  });

  // Tam cúc: đánh hết một ván bằng Gợi ý, tới bảng điểm.
  await step('tam cúc ván lẻ', async () => {
    await btn('Về menu').click();
    await p.getByText('Vào chơi', { exact: true }).nth(1).click();
    await btn('Ván lẻ').click(); await ready();
    const play = p.locator('button.btn', { hasText: 'Đánh →' }), hide = p.locator('button.btn', { hasText: '← Úp' });
    let turns = 0;
    for (let i = 0; i < 300 && !(await p.getByText('Ván mới', { exact: true }).isVisible().catch(() => false)); i++) {
      await p.waitForTimeout(400);
      if (!(await play.count())) continue;
      await btn('Menu').click();
      const hint = btn('Gợi ý nước bài');
      if (!(await hint.isEnabled())) { await btn('Menu').click(); continue; }
      await hint.click();
      await p.waitForTimeout(500);
      if (await play.isEnabled().catch(() => false)) await play.click();
      else if (await hide.isEnabled().catch(() => false)) await hide.click();
      if (++turns === 2) await shot('tamcuc');
    }
    if (!(await p.getByText('Ván mới', { exact: true }).isVisible())) throw new Error('không tới bảng điểm');
    await shot('tamcuc-end');
    await btn('Về menu').click();
    await p.locator('button.btn', { hasText: 'Hành trình' }).waitFor();
  });
  await step('hành trình', async () => {
    await btn('Hành trình').click(); await ready();
    await p.locator('.popup button.btn:not([disabled])').first().click({ timeout: 15000 });
    await p.waitForFunction(() => document.body.innerText.includes('mạng 3'), null, { timeout: 15000 });
    await shot('run');
  });
  await ctx.close();
  if (errors.length) throw new Error(`[${name}] lỗi console:\n  ` + errors.join('\n  '));
  console.log(`[${name}] qua`);
}

(async () => {
  const [url, dir] = process.argv.slice(2);
  fs.mkdirSync(dir, { recursive: true });
  const browser = await chromium.launch();
  try {
    await run(browser, url, dir, 'desktop', { viewport: { width: 1280, height: 800 } });
    await run(browser, url, dir, 'phone', { viewport: { width: 844, height: 390 }, hasTouch: true, isMobile: true });
  } finally { await browser.close(); }
})().catch(e => { console.error(e.message); process.exit(1); });
