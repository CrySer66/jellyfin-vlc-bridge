// Optional design-time export. The Windows and Chrome builds use checked-in files.
const { copyFileSync, mkdirSync } = require('node:fs');
const { join } = require('node:path');
const sharp = require('sharp');

const root = join(__dirname, '..');
const source = join(root, 'site/public/assets');
const extension = join(root, 'browser-extension');
async function exportBrand() {
  mkdirSync(join(extension, 'icons'), { recursive: true });
  const logo = join(source, 'bridge.svg');
  for (const size of [16, 32, 48, 128]) {
    await sharp(logo, { density: 600 }).resize(size, size, {
      fit: 'contain', background: { r: 0, g: 0, b: 0, alpha: 0 }
    }).png().toFile(join(extension, 'icons', 'icon' + size + '.png'));
  }
  const cover = join(source, 'horizon.webp');
  // WPF on Windows 10 needs a decoder that works without the WebP extension.
  await sharp(cover).resize(1440).jpeg({ quality: 91 }).toFile(join(root, 'installer/Horizon.jpg'));
  await sharp(cover).resize(880).webp({ quality: 86 }).toFile(join(extension, 'horizon.webp'));
  for (const file of ['plus-jakarta-sans-latin-wght-normal.woff2', 'Plus-Jakarta-Sans-OFL.txt']) {
    copyFileSync(join(source, file), join(extension, file));
  }
}
exportBrand().catch(error => { console.error(error); process.exitCode = 1; });
