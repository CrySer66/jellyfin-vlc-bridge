// Optional regeneration only. Requires sharp and ffmpeg with libx264.
// The offline playback probe uses the checked-in, silent MP4.
const sharp = require('sharp');
const { spawn } = require('node:child_process');
const { once } = require('node:events');
const path = require('node:path');
const fps = 24, seconds = 6;
const output = path.join(__dirname, '../src/JellyfinVlcBridge.Core/PlaybackSample.mp4');

function frame(index) {
  const ratio = index / (fps * seconds - 1);
  const t = index / fps;
  const bars = Array.from({ length: 41 }, (_, i) => {
    const h = 6 + (24 + 14 * Math.cos(i * .6 + t * 5)) * (1 - Math.abs(20 - i) / 21);
    return `<rect x="${156 + i * 12}" y="${182 - h}" width="5" height="${h * 2}" rx="2.5" fill="${i/40 <= ratio ? '#ffa25d' : '#8465da'}"/>`;
  }).join('');
  return Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="800" height="450" viewBox="0 0 800 450">
    <defs>
      <radialGradient id="sky" cx="50%" cy="35%" r="66%"><stop stop-color="#473071"/><stop offset="1" stop-color="#111120"/></radialGradient>
      <linearGradient id="bar"><stop stop-color="#926aff"/><stop offset="1" stop-color="#ffc38b"/></linearGradient>
    </defs>
    <rect width="800" height="450" fill="url(#sky)"/>
    ${bars}
    <circle cx="400" cy="182" r="85" fill="#1b172e" stroke="#58428a" stroke-width="2"/>
    <circle cx="400" cy="182" r="74" fill="none" stroke="#b396ff" stroke-width="4" stroke-linecap="round" stroke-dasharray="${465 * ratio} 480" transform="rotate(-90 400 182)"/>
    <path d="M392 139Q400 128 408 139L445 211Q449 220 438 220H362Q351 220 355 211Z" fill="#17132b" stroke="#b396ff" stroke-width="7"/>
    <path d="M396 162Q400 156 404 162L425 206H375Z" fill="#ff963e"/>
    <path d="M390 175H410L413 182H387Z M383 190H417L420 197H380Z" fill="white"/>
    <rect x="368" y="205" width="64" height="7" rx="3.5" fill="#ff963e"/>
    <text x="400" y="326" text-anchor="middle" fill="#f3f1ff" font-family="Segoe UI, sans-serif" font-size="38" font-weight="bold">Jellyfin <tspan fill="#ffaa5e">VLC</tspan> Bridge</text>
    <rect x="160" y="380" width="480" height="5" rx="2.5" fill="#393250"/>
    <rect x="160" y="380" width="${480 * ratio}" height="5" rx="2.5" fill="url(#bar)"/>
    <circle cx="${160 + 480 * ratio}" cy="382.5" r="6" fill="white"/>
  </svg>`);
}

async function build() {
  const encoder = spawn(process.argv[2] || 'ffmpeg', ['-v', 'error', '-nostdin', '-y',
    '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', '800x450', '-r', String(fps), '-i', 'pipe:0',
    '-an', '-c:v', 'libx264', '-crf', '19', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', output],
    { stdio: ['pipe', 'inherit', 'inherit'], windowsHide: true });
  const done = once(encoder, 'close');
  for (let i = 0; i < fps * seconds; i++) {
    const pixels = await sharp(frame(i)).removeAlpha().raw().toBuffer();
    if (!encoder.stdin.write(pixels)) await once(encoder.stdin, 'drain');
  }
  encoder.stdin.end();
  if ((await done)[0] !== 0) throw new Error('Failed to build sample');
}
build().catch(error => { console.error(error); process.exitCode = 1; });
