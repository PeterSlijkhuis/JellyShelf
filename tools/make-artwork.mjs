// Draws the collection artwork: one original 600x900 poster per preset, written to Jellyfin.Plugin.JellyShelf/Artwork.
// Run from the repo root: node tools/make-artwork.mjs   (needs the playwright package and a Chromium)
import { createRequire } from 'node:module';
const { chromium } = createRequire(import.meta.url)('playwright');
import { mkdirSync } from 'node:fs';

const OUT = 'Jellyfin.Plugin.JellyShelf/Artwork';
mkdirSync(OUT, { recursive: true });

// Small seeded random, so the artwork is the same on every run.
function rng(seed) { let s = seed; return () => (s = (s * 16807) % 2147483647) / 2147483647; }

const heart = (x, y, s, fill, op = 1, rot = 0) =>
  `<path transform="translate(${x} ${y}) rotate(${rot}) scale(${s})" d="M0 -8 C-18 -30 -50 -4 0 34 C50 -4 18 -30 0 -8Z" fill="${fill}" opacity="${op}"/>`;
const star = (x, y, r, fill, op = 1) => {
  const p = []; for (let i = 0; i < 10; i++) { const a = -Math.PI / 2 + i * Math.PI / 5, rr = i % 2 ? r * 0.45 : r; p.push(`${(x + rr * Math.cos(a)).toFixed(1)},${(y + rr * Math.sin(a)).toFixed(1)}`); }
  return `<polygon points="${p.join(' ')}" fill="${fill}" opacity="${op}"/>`;
};
const dots = (n, seed, fill, rMin, rMax, yMax = 900, op = 0.8) => { const r = rng(seed); let s = ''; for (let i = 0; i < n; i++) s += `<circle cx="${(r() * 600).toFixed(0)}" cy="${(r() * yMax).toFixed(0)}" r="${(rMin + r() * (rMax - rMin)).toFixed(1)}" fill="${fill}" opacity="${(op * (0.4 + r() * 0.6)).toFixed(2)}"/>`; return s; };
const scatter = (n, seed, fn, yMax = 560) => { const r = rng(seed); let s = ''; for (let i = 0; i < n; i++) s += fn(r() * 600, r() * yMax, r()); return s; };

// The mascot, in its own coordinates: dome top at y=34, tentacles down to about y=310.
const mascot = ({ stops = ['#d9c2ff', '#8f86ff', '#3ab4ee'], eyes = 'dots', tent = ['#a98bff', '#3cc8f5'], face = '#14112b' } = {}) => `
  <defs>
    <radialGradient id="dome" cx="35%" cy="25%" r="85%"><stop offset="0" stop-color="${stops[0]}"/><stop offset="0.45" stop-color="${stops[1]}"/><stop offset="1" stop-color="${stops[2]}"/></radialGradient>
    <linearGradient id="tent" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${tent[0]}"/><stop offset="1" stop-color="${tent[1]}"/></linearGradient>
    <filter id="glow" x="-30%" y="-30%" width="160%" height="160%"><feGaussianBlur stdDeviation="14"/></filter>
  </defs>
  <ellipse cx="190" cy="120" rx="170" ry="110" fill="${stops[1]}" opacity="0.45" filter="url(#glow)"/>
  <g fill="none" stroke="url(#tent)" stroke-width="12" stroke-linecap="round">
    <path d="M110 186 C92 216 128 236 108 268 C94 282 108 296 100 312"/>
    <path d="M150 188 C136 232 168 250 150 296 C140 312 158 320 148 330"/>
    <path d="M200 188 C190 228 222 246 204 290 C196 308 212 318 204 326"/>
    <path d="M248 186 C262 216 232 232 252 262 C262 280 252 292 262 308"/>
    <path d="M286 182 C318 196 322 232 298 246"/>
  </g>
  <path d="M62 180 C62 82 120 34 190 34 C260 34 318 82 318 180 Q296 196 274 180 T230 180 T190 180 T146 180 T102 180 T62 180 Z" fill="url(#dome)"/>
  <path d="M96 78 C118 52 148 44 170 44" fill="none" stroke="#fff" stroke-opacity="0.55" stroke-width="9" stroke-linecap="round"/>
  ${eyes === 'hearts'
    ? heart(150, 122, 0.5, '#e8366f') + heart(230, 122, 0.5, '#e8366f')
    : `<circle cx="150" cy="128" r="12" fill="${face}"/><circle cx="154" cy="124" r="4.5" fill="#fff"/><circle cx="230" cy="128" r="12" fill="${face}"/><circle cx="234" cy="124" r="4.5" fill="#fff"/>`}
  <path d="M176 148 Q190 162 204 148" fill="none" stroke="${face}" stroke-width="6" stroke-linecap="round"/>
  <ellipse cx="124" cy="150" rx="13" ry="8" fill="#ff9ccf" opacity="0.5"/><ellipse cx="256" cy="150" rx="13" ry="8" fill="#ff9ccf" opacity="0.5"/>`;

const T = {
  christmas: {
    title: 'Christmas', sub: 'and winter',
    bg: ['#14234d', '#3b1f6b'],
    deco: () => dots(70, 11, '#fff', 1.5, 5, 900, 0.9) + scatter(9, 5, (x, y, r) => star(x, y, 9 + r * 9, '#cfe9ff', 0.8)),
    mascot: {},
    acc: `<path d="M112 96 Q146 4 236 24 Q256 62 270 100 Q190 70 112 96Z" fill="#e23b3b"/>
          <rect x="102" y="90" width="176" height="28" rx="14" fill="#fff"/><circle cx="244" cy="24" r="17" fill="#fff"/>`,
    front: `<rect x="0" y="780" width="600" height="120" fill="#fff" opacity="0.1"/>`
  },
  halloween: {
    title: 'Halloween', sub: '',
    bg: ['#2a0f45', '#e8730c'],
    deco: () => `<circle cx="470" cy="150" r="80" fill="#ffd27a" opacity="0.9"/>` + scatter(8, 3, (x, y, r) => `<path transform="translate(${x} ${y}) scale(${0.5 + r * 0.6})" d="M0 0 C10 -16 30 -14 40 0 C30 -6 20 -4 15 6 C10 -4 -10 -4 -15 6 C-20 -4 -30 -6 -40 0 C-30 -14 -10 -16 0 0Z" fill="#1a0a2e" opacity="0.8"/>`, 360),
    mascot: { stops: ['#e6ffd0', '#9be36b', '#2fbf8a'], tent: ['#9be36b', '#2fbf8a'] },
    acc: `<ellipse cx="190" cy="62" rx="128" ry="20" fill="#2b1a4a"/><path d="M146 58 L196 -64 L240 58Z" fill="#2b1a4a"/><rect x="150" y="38" width="88" height="16" fill="#f58a1f"/>`,
    front: ''
  },
  thanksgiving: {
    title: 'Thanksgiving', sub: '',
    bg: ['#5a2d0c', '#d9822b'],
    deco: () => scatter(16, 9, (x, y, r) => `<ellipse transform="translate(${x} ${y + 40}) rotate(${r * 360})" rx="${12 + r * 10}" ry="${6 + r * 5}" fill="${['#f2a33a', '#c8501f', '#e8c15a'][Math.floor(r * 3)]}" opacity="0.85"/>`, 860),
    mascot: { stops: ['#fff0d6', '#ffbf6e', '#f58a4c'], tent: ['#ffbf6e', '#f58a4c'] },
    acc: `<path d="M136 72 L146 -6 L240 -6 L250 72Z" fill="#26180f"/><rect x="138" y="44" width="110" height="16" fill="#f2a33a"/><rect x="178" y="42" width="26" height="20" rx="3" fill="none" stroke="#ffd27a" stroke-width="4"/><ellipse cx="193" cy="74" rx="112" ry="16" fill="#26180f"/>`,
    front: ''
  },
  valentine: {
    title: 'Valentine', sub: '',
    bg: ['#7a1d57', '#ff6f91'],
    deco: () => scatter(22, 21, (x, y, r) => heart(x, y + 20, 0.35 + r * 0.7, '#fff', 0.35 + r * 0.4, r * 40 - 20), 880),
    mascot: { eyes: 'hearts', stops: ['#ffe3ee', '#ff9fc0', '#c77dff'], tent: ['#ff9fc0', '#c77dff'] },
    acc: heart(190, 30, 0.9, '#e8366f'),
    front: ''
  },
  newyear: {
    title: 'New Year', sub: '',
    bg: ['#0b1030', '#2c1a63'],
    deco: () => scatter(40, 7, (x, y, r) => `<rect transform="translate(${x} ${y + 30}) rotate(${r * 360})" width="${6 + r * 8}" height="${3 + r * 4}" fill="${['#ffd54a', '#ff6f91', '#3cc8f5', '#c77dff'][Math.floor(r * 4)]}"/>`, 860) + star(100, 140, 16, '#ffd54a') + star(510, 230, 12, '#ffd54a'),
    mascot: {},
    acc: `<path d="M146 90 L196 -50 L240 90Z" fill="#ffd54a"/><circle cx="196" cy="-52" r="13" fill="#ff6f91"/><path d="M160 66 L232 66 M171 38 L222 38" stroke="#fff" stroke-width="7" opacity="0.8"/>`,
    front: ''
  },
  horror: {
    title: 'Horror', sub: 'night',
    bg: ['#0c0c14', '#6b0f1a'],
    deco: () => `<circle cx="470" cy="160" r="90" fill="#e9e4d0" opacity="0.92"/><circle cx="440" cy="140" r="14" fill="#cfc9b0"/><circle cx="500" cy="190" r="9" fill="#cfc9b0"/>` + scatter(7, 13, (x, y, r) => `<path transform="translate(${x} ${y}) scale(${0.6 + r * 0.6})" d="M0 0 C10 -16 30 -14 40 0 C30 -6 20 -4 15 6 C10 -4 -10 -4 -15 6 C-20 -4 -30 -6 -40 0 C-30 -14 -10 -16 0 0Z" fill="#000" opacity="0.8"/>`, 420),
    mascot: { stops: ['#e6e6ee', '#9d9db8', '#5a5a80'], tent: ['#9d9db8', '#5a5a80'], face: '#0a0a12' },
    acc: `<path d="M150 112 L166 140 L182 112Z M198 112 L214 140 L230 112Z" fill="#fff"/>`,
    front: ''
  },
  romcom: {
    title: 'Romcom', sub: '',
    bg: ['#ff7aa8', '#7a6bff'],
    deco: () => scatter(18, 31, (x, y, r) => heart(x, y + 20, 0.3 + r * 0.6, '#fff', 0.3 + r * 0.35, r * 50 - 25), 880),
    mascot: { eyes: 'hearts' },
    acc: '',
    front: ''
  },
  scifi: {
    title: 'Sci-fi', sub: '',
    bg: ['#050b24', '#12306b'],
    deco: () => dots(90, 17, '#fff', 0.8, 3, 900, 0.9) + `<circle cx="480" cy="170" r="84" fill="#3cc8f5" opacity="0.9"/><ellipse cx="480" cy="170" rx="132" ry="22" fill="none" stroke="#c77dff" stroke-width="8" opacity="0.9" transform="rotate(-18 480 170)"/>`,
    mascot: { stops: ['#c9fff2', '#6fe0d2', '#3a9bee'], tent: ['#6fe0d2', '#3a9bee'] },
    acc: `<path d="M62 180 C62 82 120 34 190 34 C260 34 318 82 318 180" fill="none" stroke="#fff" stroke-opacity="0.65" stroke-width="7"/><line x1="190" y1="34" x2="190" y2="-20" stroke="#fff" stroke-width="5"/><circle cx="190" cy="-26" r="9" fill="#ff6f91"/>`,
    front: ''
  },
  family: {
    title: 'Family', sub: 'night',
    bg: ['#3aa7ff', '#ffd27a'],
    deco: () => scatter(8, 4, (x, y, r) => `<g transform="translate(${x} ${y + 30})"><ellipse rx="${20 + r * 8}" ry="${26 + r * 8}" fill="${['#ff6f91', '#ffd54a', '#7be0a0', '#c77dff'][Math.floor(r * 4)]}" opacity="0.8"/><path d="M0 34 Q8 70 -4 110" stroke="#fff" stroke-width="2" fill="none" opacity="0.7"/></g>`, 700) + `<circle cx="90" cy="110" r="52" fill="#fff" opacity="0.7"/>`,
    mascot: {},
    acc: '',
    front: ''
  },
  actioncomedy: {
    title: 'Action comedy', sub: '',
    bg: ['#ff3d2e', '#ffb02e'],
    deco: () => { const p = []; for (let i = 0; i < 24; i++) { const a = i * Math.PI / 12, r = i % 2 ? 190 : 340; p.push(`${(300 + r * Math.cos(a)).toFixed(0)},${(430 + r * Math.sin(a)).toFixed(0)}`); } return `<polygon points="${p.join(' ')}" fill="#fff" opacity="0.22"/>`; },
    mascot: {},
    acc: `<rect x="112" y="106" width="70" height="40" rx="14" fill="#14112b"/><rect x="198" y="106" width="70" height="40" rx="14" fill="#14112b"/><rect x="176" y="116" width="28" height="8" fill="#14112b"/><path d="M122 114 l22 0 M208 114 l22 0" stroke="#fff" stroke-width="5" opacity="0.6"/>`,
    front: ''
  },
  documentary: {
    title: 'Documentary', sub: '',
    bg: ['#0e3b2e', '#c9a35a'],
    deco: () => `<path d="M0 640 Q150 560 300 640 T600 640 V900 H0Z" fill="#000" opacity="0.18"/><path d="M0 720 Q150 650 300 720 T600 720 V900 H0Z" fill="#000" opacity="0.18"/>` + dots(30, 23, '#fff', 1, 3, 400, 0.6),
    mascot: { stops: ['#e4f6d2', '#8fd08a', '#3a9b8e'], tent: ['#8fd08a', '#3a9b8e'] },
    acc: `<g transform="translate(262 196)"><rect width="96" height="58" rx="10" fill="#26261f"/><rect x="62" y="-12" width="30" height="16" rx="4" fill="#26261f"/><circle cx="36" cy="30" r="20" fill="#3a3a30"/><circle cx="36" cy="30" r="12" fill="#6fa8c9"/><circle cx="30" cy="25" r="4" fill="#fff" opacity="0.8"/></g>`,
    front: ''
  }
};

const svg = (key) => {
  const t = T[key];
  const big = t.title.length > 10;
  return `<svg xmlns="http://www.w3.org/2000/svg" width="600" height="900" viewBox="0 0 600 900">
  <defs><linearGradient id="bg" x1="0" y1="0" x2="0.4" y2="1"><stop offset="0" stop-color="${t.bg[0]}"/><stop offset="1" stop-color="${t.bg[1]}"/></linearGradient>
  <linearGradient id="bar" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#c77dff"/><stop offset="1" stop-color="#3cc8f5"/></linearGradient></defs>
  <rect width="600" height="900" fill="url(#bg)"/>
  ${t.deco()}
  <g transform="translate(-23 202) scale(1.7)">${mascot(t.mascot)}${t.acc}</g>
  ${t.front}
  <rect x="60" y="786" width="480" height="6" rx="3" fill="url(#bar)"/>
  <text x="300" y="${big ? 850 : 858}" text-anchor="middle" font-family="Poppins, 'Segoe UI', 'Helvetica Neue', Arial, sans-serif" font-weight="800" font-size="${big ? 62 : 84}" fill="#fff" letter-spacing="-1" style="paint-order:stroke" stroke="rgba(0,0,0,0.25)" stroke-width="6">${t.title}</text>
  ${t.sub ? `<text x="300" y="886" text-anchor="middle" font-family="Poppins, 'Segoe UI', Arial, sans-serif" font-weight="500" font-size="26" fill="#fff" style="paint-order:stroke" stroke="rgba(0,0,0,0.3)" stroke-width="5">${t.sub}</text>` : ''}
</svg>`;
};

const browser = await chromium.launch();
const page = await browser.newPage({ viewport: { width: 600, height: 900 } });
for (const key of Object.keys(T)) {
  await page.setContent(`<body style="margin:0">${svg(key)}</body>`);
  await page.screenshot({ type: 'jpeg', quality: 88, path: `${OUT}/${key}.jpg`, clip: { x: 0, y: 0, width: 600, height: 900 } });
}
await browser.close();
console.log(Object.keys(T).join(' '));
