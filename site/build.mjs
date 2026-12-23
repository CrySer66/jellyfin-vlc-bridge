import { cpSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { join } from 'node:path';
import { icon } from './icons.mjs';

const root = fileURLToPath(new URL('.', import.meta.url));
const read = file => readFileSync(join(root, file), 'utf8');
const output = join(root, '..', 'outputs', 'website');
const template = read('template.html');
const locales = ['fr', 'en', 'es'];
const copy = Object.fromEntries(locales.map(lang => [lang, JSON.parse(read(`locales/${lang}.json`))]));
const github = 'https://github.com/CrySer66/jellyfin-vlc-bridge';
const homeURL = 'https://cryser66.github.io/jellyfin-vlc-bridge/';
const chromeURL = 'https://chromewebstore.google.com/detail/hkjbodgdbjhignhlbecchiigcfigpidp';
const privacyURL = 'https://cryser66.github.io/jellyfin-vlc-bridge-privacy/';

// Development uses the repository version. Deployment passes the latest *published* release.
const number = process.argv[2] ?? read('../Directory.Build.props').match(/<Version>([^<]+)<\/Version>/)[1];
if (!/^\d+\.\d+\.\d+$/.test(number)) throw new Error('Invalid release number');
const release = `${github}/releases/tag/v${number}`;
const setupURL = `${github}/releases/download/v${number}/JellyfinVlcBridge-${number}-Setup.exe`;
const localized = (lang, base) => {
  const t = copy[lang];
  const guideURL = `${github}/blob/main/INSTALLATION${lang === 'fr' ? '' : '.en'}.md`;
  const verifyURL = `${github}/blob/main/docs/VERIFY_DOWNLOADS.md${lang === 'fr' ? '' : '#english-instructions'}`;
  const links = {
    setup: [setupURL, t.setup], store: [chromeURL, t.store], verify: [verifyURL, t.verify],
    privacy: [privacyURL, t.privacy], vlc: ['https://www.videolan.org/vlc/', 'VLC']
  };
  const enrich = value => value.replace(/\{(\w+)\}/g, (_, key) => {
    const [url, label] = links[key];
    return `<a href="${url}">${label}</a>`;
  });
  const accordion = rows => rows.map(([question, answer]) => `
    <details><summary>${question}${icon('plus')}</summary><p>${enrich(answer)}</p></details>`).join('');
  return {
    ...t, lang, base, number, github, homeURL, release, setupURL, chromeURL, privacyURL, verifyURL, guideURL,
    code: lang.toUpperCase(),
    canonical: `${homeURL}${lang}/`,
    alternates: [...locales, 'x-default'].map(key =>
      `<link rel="alternate" hreflang="${key}" href="${homeURL}${key === 'x-default' ? '' : key+'/'}">`).join('\n  '),
    detectLanguage: base === './' ? '<script src="./language.js"></script>' : '',
    languages: locales.map(key => `<a lang="${key}" hreflang="${key}" href="${base}${key}/"${key === lang ? ' aria-current="true"' : ''}>${copy[key].lang}${key === lang ? icon('check') : ''}</a>`).join(''),
    prerequisites: enrich(t.before),
    featureRows: t.benefits.map(([heading, body], index) => `
      <article><span>${icon(['resume','queue','quality'][index])}</span><div><h3>${heading}</h3><p>${body}</p></div></article>`).join(''),
    stepRows: t.steps.map(([heading, body]) => `
      <li><h3>${heading}</h3><p>${enrich(body)}</p></li>`).join(''),
    screenshot: `${base}assets/bridge-${lang === 'fr' ? 'fr' : 'en'}.png`,
    faqRows: accordion(t.questions), problemRows: accordion(t.problems)
  };
};

mkdirSync(output, { recursive: true });
cpSync(join(root,'public'), output, { recursive: true });
for (const path of ['', ...locales]) {
  const data = localized(path || 'fr', path ? '../' : './');
  const html = template.replace(/\{\{([\w.]+)\}\}/g, (_, key) => {
    if (key.startsWith('icon.')) return icon(key.slice(5));
    if (typeof data[key] !== 'string') throw new Error(`Missing ${key} in ${path}`);
    return data[key];
  });
  mkdirSync(join(output,path), { recursive: true });
  writeFileSync(join(output,path,'index.html'), html);
}
writeFileSync(join(output,'sitemap.xml'), '<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n' +
  locales.map(key => `  <url><loc>${homeURL}${key}/</loc></url>`).join('\n') + '\n</urlset>\n');
console.log(`Jellyfin VLC Bridge ${number} — ${locales.join(', ')} — ${output}`);
