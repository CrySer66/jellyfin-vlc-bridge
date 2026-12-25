// Check the generated output without browser dependencies or network access.
import assert from 'node:assert/strict';
import { readFileSync, statSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { join, resolve, sep } from 'node:path';

const root = fileURLToPath(new URL('../outputs/website/', import.meta.url));
const read = file => readFileSync(file, 'utf8');
const locale = name => JSON.parse(read(new URL(`./locales/${name}.json`, import.meta.url)));
const langs = ['fr', 'en', 'es'];
const keys = Object.keys(locale('fr')).sort();
const store = 'https://chromewebstore.google.com/detail/hkjbodgdbjhignhlbecchiigcfigpidp';
const version = process.argv[2] ?? read(new URL('../Directory.Build.props', import.meta.url)).match(/<Version>([^<]+)<\/Version>/)[1];
const installer = `https://github.com/CrySer66/jellyfin-vlc-bridge/releases/download/v${version}/JellyfinVlcBridge-${version}-Setup.exe`;
for (const path of ['', ...langs]) {
  const lang = path || 'fr';
  const data = locale(lang);
  assert.deepEqual(Object.keys(data).sort(), keys, lang);
  const dir = join(root, path);
  const html = read(join(dir, 'index.html'));
  assert.ok(html.includes(`<html lang="${lang}">`));
  assert.ok(!html.includes('{{') && !html.includes('undefined') && !html.includes('\uFFFD'));
  assert.equal(html.includes('src="./language.js"'), !path);
  for (const key of langs) assert.ok(html.includes(`hreflang="${key}"`));
  const links = Array.from(html.matchAll(/(?:href|src)="([^"]+)"/g), m => m[1]);
  for (const url of [store, installer]) assert.equal(links.filter(href => href === url).length, 2, url);
  const ids = Array.from(html.matchAll(/ id="([^"]+)"/g), m => m[1]);
  assert.equal(ids.length, new Set(ids).size);
  for (const href of links) {
    if (href.startsWith('#')) assert.ok(ids.includes(href.slice(1)), href);
    else if (!href.startsWith('https://')) {
      const file = resolve(dir, href.endsWith('/') ? href + 'index.html' : href);
      assert.ok(file.startsWith(resolve(root) + sep) && statSync(file).isFile(), href);
    }
  }
  assert.equal((html.match(/<details>/g) ?? []).length, data.questions.length + data.problems.length);
  const image = `assets/bridge-${lang}.png`;
  assert.equal(links.filter(url => url.endsWith('/' + image)).length, 3, image);
  const png = readFileSync(join(root, image));
  assert.deepEqual([png.readUInt32BE(16), png.readUInt32BE(20)], [1100, 740], image);
  const languageAnswer = data.questions.find(([, body]) =>
    langs.every(code => body.includes(`<strong>${locale(code).lang}</strong>`)));
  assert.ok(languageAnswer && html.includes(languageAnswer[1]), `Windows language selector: ${lang}`);
  assert.ok(html.includes(data.checkBody) && html.includes(data.checkTitle));
  const strings = JSON.parse(read(new URL(`../browser-extension/_locales/${lang}/messages.json`, import.meta.url)));
  assert.ok(html.includes(strings.quickPlayLabel.message), lang);
  assert.ok(html.includes(data.launch) && html.includes(data.play), lang);
  assert.equal((html.match(/<li>/g) ?? []).length, 3);
  assert.equal((html.match(/data-step="/g) ?? []).length, 3);
  assert.ok(!/(?:<script|<img)[^>]+src="https?:/i.test(html));
}
for (const [,file] of read(join(root, 'style.css')).matchAll(/url\((assets\/[^)]+)\)/g)) {
  assert.ok(statSync(join(root,file)).size > 0);
}
console.log('OK: 4 pages, 3 languages, release and store links, local files, guide, FAQ and demo.');
