// Execution Phase 3: captures desktop and mobile screenshots of the locally
// generated email previews (tools/EmailPreview). Synthetic data only; reads
// local files, sends nothing.
//
// Usage (from repo root):
//   dotnet run --project tools/EmailPreview/EmailPreview.csproj
//   node tests/e2e/email-preview-screenshots.mjs [previewDir]
import { chromium } from 'playwright';
import { existsSync, mkdirSync, readdirSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const previewDir = resolve(process.argv[2] || 'artifacts/email-previews');
const outDir = join(previewDir, 'screenshots');
if (!existsSync(previewDir)) throw new Error(`Preview directory not found: ${previewDir}`);
mkdirSync(outDir, { recursive: true });

const viewports = { desktop: { width: 900, height: 900 }, mobile: { width: 390, height: 844 } };
const browser = await chromium.launch();
let count = 0;
const problems = [];
try {
  for (const [name, viewport] of Object.entries(viewports)) {
    const context = await browser.newContext({ viewport, deviceScaleFactor: name === 'mobile' ? 2 : 1, javaScriptEnabled: false });
    const page = await context.newPage();
    for (const lang of ['tr', 'en', 'ar']) {
      const dir = join(previewDir, lang);
      for (const file of readdirSync(dir).filter((f) => f.endsWith('.html')).sort()) {
        await page.goto(pathToFileURL(join(dir, file)).href);
        const check = await page.evaluate(() => {
          const logo = document.querySelector('img');
          return {
            dir: document.documentElement.getAttribute('dir'),
            overflow: document.documentElement.scrollWidth > window.innerWidth + 1,
            logoLoaded: !!logo && logo.complete && logo.naturalWidth > 0,
            scripts: document.querySelectorAll('script').length
          };
        });
        if (check.overflow) problems.push(`${name}/${lang}/${file}: horizontal overflow`);
        if (!check.logoLoaded) problems.push(`${name}/${lang}/${file}: logo not loaded`);
        if (check.scripts) problems.push(`${name}/${lang}/${file}: contains <script>`);
        if ((lang === 'ar') !== (check.dir === 'rtl')) problems.push(`${name}/${lang}/${file}: wrong dir=${check.dir}`);
        await page.screenshot({ path: join(outDir, `${lang}-${file.replace('.html', '')}-${name}.png`), fullPage: true });
        count++;
      }
    }
    await context.close();
  }
} finally {
  await browser.close();
}
console.log(`Captured ${count} screenshots into ${outDir}`);
if (problems.length) {
  console.error('Layout problems:\n' + problems.join('\n'));
  process.exit(1);
}
