// Inline icons keep the controls independent of external scripts and fonts.
const paths = {
  globe: '<circle cx="12" cy="12" r="9.5"/><ellipse cx="12" cy="12" rx="4" ry="9.5"/><path d="M3 12h18"/>',
  down: '<path d="m6 9 6 6 6-6"/>',
  right: '<path d="m9 6 6 6-6 6"/>',
  external: '<path d="M5 19 19 5M6 5h13v13"/>',
  up: '<path d="M12 20V4m-7 7 7-7 7 7"/>',
  menu: '<path d="M3 6h18M3 12h18M3 18h18"/>',
  close: '<path d="m5 5 14 14M5 19 19 5"/>',
  plus: '<path d="M4 12h16M12 4v16"/>',
  back: '<path d="M20 12H4m7-7-7 7 7 7"/>',
  full: '<path d="M3 9V3h6m6 0h6v6M3 15v6h6m6 0h6v-6"/>',
  check: '<path d="m5 12 4 4L19 6"/>',
  play: '<path fill="currentColor" stroke="none" d="M6 4.7A1.7 1.7 0 0 1 8.6 3.2l12 7.3a1.75 1.75 0 0 1 0 3l-12 7.3A1.7 1.7 0 0 1 6 19.3Z"/>',
  windows: '<path fill="currentColor" stroke="none" d="M1 1h10.3v10.3H1zM12.7 1H23v10.3H12.7zM1 12.7h10.3V23H1zM12.7 12.7H23V23H12.7z"/>',
  chrome: '<g stroke="none"><circle r="11.5" cx="12" cy="12" fill="#fff"/><path fill="#ed4939" d="M2.04 6.25A11.5 11.5 0 0 1 22.39 7H12a5 5 0 0 0-4.33 7.5Z"/><path fill="#ffca28" d="M22.39 7a11.5 11.5 0 0 1-10.4 16.5l4.34-9A5 5 0 0 0 12 7Z"/><path fill="#26aa54" d="M12 23.5A11.5 11.5 0 0 1 2.04 6.25L7.67 14.5a5 5 0 0 0 8.66 0Z"/><circle cx="12" cy="12" r="5.2" fill="#fff"/><circle cx="12" cy="12" r="4.15" fill="#3281f5"/></g>',
  github: '<path fill="currentColor" stroke="none" d="M12 .7a11.6 11.6 0 0 0-3.66 22.6c.58.1.79-.25.79-.56v-2.16c-3.22.7-3.9-1.36-3.9-1.36-.53-1.34-1.3-1.7-1.3-1.7-1.06-.72.08-.71.08-.71 1.17.08 1.78 1.2 1.78 1.2 1.04 1.77 2.72 1.26 3.38.96.1-.75.4-1.26.74-1.55-2.57-.29-5.28-1.29-5.28-5.73 0-1.27.45-2.3 1.2-3.12-.12-.29-.52-1.47.11-3.07 0 0 .98-.31 3.2 1.19a11 11 0 0 1 5.84 0c2.21-1.5 3.18-1.19 3.18-1.19.64 1.6.24 2.78.12 3.07.74.82 1.19 1.85 1.19 3.12 0 4.45-2.72 5.43-5.3 5.72.42.36.79 1.06.79 2.15v3.18c0 .31.2.67.8.56A11.6 11.6 0 0 0 12 .7Z"/>',
  resume: '<path d="M3.3 10a9 9 0 1 1 1.15 7M3 4v6h6"/><path fill="currentColor" stroke="none" d="M10 8.9q0-1 1-.5l5 3.1q1 .5 0 1l-5 3.1q-1 .5-1-.5z"/>',
  queue: '<rect x="2" y="8" width="20" height="13" rx="3"/><path d="M5 5h14M8 2h8"/><path fill="currentColor" stroke="none" d="M10 11.6q0-.8.8-.4l4.5 2.8q.8.5 0 1l-4.5 2.8q-.8.4-.8-.4z"/>',
  quality: '<rect x="1.5" y="4.5" width="21" height="15" rx="3"/><path d="M8.8 15.5v-7l-4 4.8h5.7M14 8.5v7m4.7-7L14 12.8m1.7-1.5 3.4 4.2"/>'
};
export function icon(name) {
  if (!paths[name]) throw new Error('Unknown icon ' + name);
  return '<svg class="icon ' + name + '" aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round">' + paths[name] + '</svg>';
}
