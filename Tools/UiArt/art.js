// Draws every sprite of the interface. One palette, one set of shapes: change them here and run build.sh.
const C = {
  ink: '#0A0D12', plate: '#121820', plate2: '#1A222C', line: '#3D4A59', line2: '#66778A', text: '#EDF1F5', mute: '#93A1B0',
  sun: '#F2CB2E', sunTop: '#F8D84E', sunLow: '#E3B71C', ice: '#56C4D3', iceTop: '#74D6E2', iceLow: '#3DAABA', red: '#E0474C', dark: '#10141A',
};
const out = document.getElementById('out'), images = {};
const load = src => images[src] || (images[src] = new Promise((ok, no) => { const i = new Image(); i.onload = () => ok(i); i.onerror = () => no(new Error('no ' + src)); i.src = src; }));

function sprite(name, w, h, draw) {
  const c = document.createElement('canvas'); c.width = w; c.height = h; const g = c.getContext('2d', { willReadFrequently: true });
  g.lineJoin = 'miter'; draw(g, w, h); const a = document.createElement('i'); a.id = name; a.textContent = c.toDataURL('image/png').split(',')[1]; out.appendChild(a); return c;
}
// rectangle with cut corners
function cut(g, x, y, w, h, tl = 0, tr = 0, br = 0, bl = 0) {
  g.beginPath(); g.moveTo(x + tl, y); g.lineTo(x + w - tr, y); if (tr) g.lineTo(x + w, y + tr); g.lineTo(x + w, y + h - br); if (br) g.lineTo(x + w - br, y + h);
  g.lineTo(x + bl, y + h); if (bl) g.lineTo(x, y + h - bl); g.lineTo(x, y + tl); g.closePath();
}
const slant = (g, x, y, w, h, s) => { g.beginPath(); g.moveTo(x + s, y); g.lineTo(x + w, y); g.lineTo(x + w - s, y + h); g.lineTo(x, y + h); g.closePath(); };
const poly = (g, p) => { g.beginPath(); p.forEach(([x, y], i) => i ? g.lineTo(x, y) : g.moveTo(x, y)); g.closePath(); };
const down = (g, y0, y1, a, b) => { const f = g.createLinearGradient(0, y0, 0, y1); f.addColorStop(0, a); f.addColorStop(1, b); return f; };
const fill = (g, f) => { g.fillStyle = f; g.fill(); }, line = (g, s, w) => { g.strokeStyle = s; g.lineWidth = w; g.stroke(); };
const glass = (g, y0, y1, a = .96) => down(g, y0, y1, `rgba(24,31,40,${a})`, `rgba(12,16,22,${a})`);
const text = (g, s, x, y, px, color, align = 'center') => { g.font = px + 'px Bebas'; g.textAlign = align; g.textBaseline = 'alphabetic'; g.fillStyle = color; g.fillText(s, x, y + px * .35); };

// ---------------------------------------------------------------- icons, drawn around 0,0 in a box of about 100
const I = {
  play: (g, c) => { poly(g, [[-30, -40], [42, 0], [-30, 40]]); fill(g, c); },
  next: (g, c) => { poly(g, [[-38, -38], [22, 0], [-38, 38]]); fill(g, c); g.fillRect(26, -38, 13, 76); },
  home: (g, c) => { poly(g, [[0, -44], [46, -2], [32, -2], [32, 40], [10, 40], [10, 12], [-10, 12], [-10, 40], [-32, 40], [-32, -2], [-46, -2]]); fill(g, c); },
  restart: (g, c) => { g.beginPath(); g.arc(0, 2, 32, -Math.PI * .28, Math.PI * 1.35); line(g, c, 12); g.save(); g.rotate(-Math.PI * .28); poly(g, [[12, -2], [54, -2], [33, -32]]); fill(g, c); g.restore(); },
  gear: (g, c) => { g.beginPath(); const n = 8; for (let i = 0; i < n * 4; i++) { const a = (i + .5) * Math.PI * 2 / (n * 4), r = i % 4 < 2 ? 44 : 32; g.lineTo(Math.cos(a) * r, Math.sin(a) * r); } g.closePath(); g.moveTo(15, 0); g.arc(0, 0, 15, 0, 7, true); fill(g, c); },
  star: (g, c) => { g.beginPath(); for (let i = 0; i < 10; i++) { const a = -Math.PI / 2 + i * Math.PI / 5, r = i % 2 ? 19 : 46; g.lineTo(Math.cos(a) * r, Math.sin(a) * r + 3); } g.closePath(); fill(g, c); },
  grid: (g, c) => { g.fillStyle = c; g.fillRect(-38, -38, 33, 33); g.fillRect(-38, 5, 33, 33); g.fillRect(5, -38, 33, 33); poly(g, [[21.5, 0], [43, 21.5], [21.5, 43], [0, 21.5]]); fill(g, c); },
  noads: (g, c, slash) => { text(g, 'AD', 0, 0, 52, c); g.beginPath(); g.arc(0, 0, 42, 0, 7); line(g, slash || c, 7); g.beginPath(); g.moveTo(-29, 29); g.lineTo(29, -29); line(g, slash || c, 7); },
  cart: (g, c) => { g.beginPath(); g.moveTo(-46, -32); g.lineTo(-32, -32); g.lineTo(-20, 14); g.lineTo(28, 14); line(g, c, 9); poly(g, [[-27, -22], [42, -22], [32, 6], [-20, 6]]); fill(g, c); for (const x of [-12, 22]) { g.beginPath(); g.arc(x, 31, 8, 0, 7); fill(g, c); } },
  back: (g, c) => { g.beginPath(); g.moveTo(8, -34); g.lineTo(-26, 0); g.lineTo(8, 34); line(g, c, 12); g.fillStyle = c; g.fillRect(-20, -6, 62, 12); },
  left: (g, c) => { g.beginPath(); g.moveTo(16, -38); g.lineTo(-20, 0); g.lineTo(16, 38); line(g, c, 14); },
  right: (g, c) => { g.beginPath(); g.moveTo(-16, -38); g.lineTo(20, 0); g.lineTo(-16, 38); line(g, c, 14); },
  pause: (g, c) => { g.fillStyle = c; g.fillRect(-27, -34, 18, 68); g.fillRect(9, -34, 18, 68); },
  jump: (g, c) => { for (const y of [-26, 14]) { poly(g, [[0, y - 14], [42, y + 26], [42, y + 6 + 40 - 20], [42, y + 44 - 0], [0, y + 6], [-42, y + 44], [-42, y + 26]]); fill(g, c); } },
  shield: (g, c) => { const s = k => { g.beginPath(); g.moveTo(0, -48 * k); g.bezierCurveTo(14 * k, -38 * k, 28 * k, -34 * k, 40 * k, -34 * k); g.bezierCurveTo(41 * k, 2 * k, 30 * k, 32 * k, 0, 50 * k); g.bezierCurveTo(-30 * k, 32 * k, -41 * k, 2 * k, -40 * k, -34 * k); g.bezierCurveTo(-28 * k, -34 * k, -14 * k, -38 * k, 0, -48 * k); g.closePath(); }; s(1); line(g, c, 7); g.save(); s(.72); g.clip(); g.fillStyle = c; g.fillRect(-60, -60, 57, 120); g.globalAlpha = .55; g.fillRect(3, -60, 57, 120); g.restore(); },
  run: (g, c) => { for (const x of [-34, 4]) { poly(g, [[x, -36], [x + 14, -36], [x + 40, 0], [x + 14, 36], [x, 36], [x + 24, 0]]); fill(g, c); } },
  lock: (g, c) => { g.beginPath(); g.arc(0, -14, 21, Math.PI, 0); g.lineTo(21, 4); g.moveTo(-21, 4); g.lineTo(-21, -14); line(g, c, 10); cut(g, -34, 0, 68, 48, 0, 0, 12, 0); fill(g, c); g.globalCompositeOperation = 'destination-out'; g.beginPath(); g.arc(0, 19, 7, 0, 7); g.fill(); g.fillRect(-3, 20, 6, 15); g.globalCompositeOperation = 'source-over'; },
  cash: (g, c) => { cut(g, -46, -29, 92, 58, 12, 0, 12, 0); fill(g, c); text(g, '$', 0, 1, 50, C.dark); g.fillStyle = C.dark; g.fillRect(-36, -4, 9, 8); g.fillRect(27, -4, 9, 8); },
};
const icon = (g, n, x, y, k, c, c2) => { g.save(); g.translate(x, y); g.scale(k, k); I[n](g, c, c2); g.restore(); };
// a separate layer, for icons with holes
const stamp = (g, n, x, y, k, c) => { const l = document.createElement('canvas'); l.width = g.canvas.width; l.height = g.canvas.height; icon(l.getContext('2d'), n, x, y, k, c); g.drawImage(l, 0, 0); };

/** The light drawing of an old round button as a stencil of one colour. */
function stencil(img, color) {
  const c = document.createElement('canvas'), n = c.width = c.height = img.width, g = c.getContext('2d'); g.drawImage(img, 0, 0); const d = g.getImageData(0, 0, n, n), p = d.data, [r, gg, b] = [1, 3, 5].map(i => parseInt(color.slice(i, i + 2), 16));
  for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) { const i = (y * n + x) * 4, l = (p[i] * .3 + p[i + 1] * .6 + p[i + 2] * .1) / 255, far = Math.hypot(x - n / 2, y - n / 2) / n; let a = Math.min(1, Math.max(0, (l - .42) / .22)) * p[i + 3] / 255; if (far > .375) a = 0; p[i] = r; p[i + 1] = gg; p[i + 2] = b; p[i + 3] = a * 255; }
  g.putImageData(d, 0, 0); return c;
}

// ---------------------------------------------------------------- colour grading: magenta and violet become cold steel, skin and warm lamps stay
const lin = v => v <= .04045 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4, gam = v => v <= 0 ? 0 : v >= 1 ? 1 : v <= .0031308 ? v * 12.92 : 1.055 * v ** (1 / 2.4) - .055;
const smooth = (a, b, x) => { x = Math.min(1, Math.max(0, (x - a) / (b - a))); return x * x * (3 - 2 * x); };
const LIN = Float32Array.from({ length: 256 }, (_, i) => lin(i / 255));
/** Soft stencil of a polygon given in parts of the picture. */
function mask(w, h, points) { const c = document.createElement('canvas'); c.width = w; c.height = h; const g = c.getContext('2d'); g.filter = 'blur(7px)'; poly(g, points.map(([x, y]) => [x * w, y * h])); fill(g, '#fff'); return g.getImageData(0, 0, w, h).data; }
function grade(g, w, h, o = {}) {
  const { chroma = .82, light = 1 } = o, logo = o.logo ? mask(w, h, o.logo) : null, d = g.getImageData(0, 0, w, h), p = d.data;
  for (let i = 0; i < p.length; i += 4) {
    const r = LIN[p[i]], gr = LIN[p[i + 1]], bl = LIN[p[i + 2]];
    const l = Math.cbrt(.4122214708 * r + .5363325363 * gr + .0514459929 * bl), m = Math.cbrt(.2119034982 * r + .6806995451 * gr + .1073969566 * bl), s = Math.cbrt(.0883024619 * r + .2817188376 * gr + .6299787005 * bl);
    let L = .2104542553 * l + .793617785 * m - .0040720468 * s, a = 1.9779984951 * l - 2.428592205 * m + .4505937099 * s, b = .0259040371 * l + .7827717662 * m - .8086757660 * s;
    const pink = Math.max(0, a), cold = 1 - smooth(-.015, .05, b); // 1 = magenta, violet, blue; 0 = skin, red, yellow
    let a2 = a * (1 - cold) + cold * (Math.min(a, 0) + pink * .02 - Math.max(0, -b) * .22), b2 = b * (1 - cold) + cold * (b * .46 - pink * .07);
    if (logo) { // the pink word of the title becomes yellow
      const k = logo[i + 3] / 255 * smooth(.06, .13, pink) * smooth(-.16, -.09, b);
      a2 += k * (.004 - a2); b2 += k * (.165 * smooth(.2, .75, L) - b2); L += k * .10 * smooth(.4, .7, L);
    }
    a2 *= chroma; b2 *= chroma; L *= light;
    const l3 = (L + .3963377774 * a2 + .2158037573 * b2) ** 3, m3 = (L - .1055613458 * a2 - .0638541728 * b2) ** 3, s3 = (L - .0894841775 * a2 - 1.291485548 * b2) ** 3;
    p[i] = gam(4.0767416621 * l3 - 3.3077115913 * m3 + .2309699292 * s3) * 255; p[i + 1] = gam(-1.2684380046 * l3 + 2.6097574011 * m3 - .3413193965 * s3) * 255; p[i + 2] = gam(-.0041960863 * l3 - .7034186147 * m3 + 1.707614701 * s3) * 255;
  }
  g.putImageData(d, 0, 0);
}

// ---------------------------------------------------------------- plates
function plates() {
  sprite('panel', 512, 512, g => {
    cut(g, 6, 6, 500, 500, 46, 0, 46, 0); fill(g, glass(g, 0, 512, .97)); line(g, C.line, 3);
    g.beginPath(); g.moveTo(6, 74); g.lineTo(6, 52); g.lineTo(52, 6); g.lineTo(74, 6); line(g, C.sun, 6);
    g.beginPath(); g.moveTo(506, 440); g.lineTo(506, 460); g.lineTo(460, 506); g.lineTo(440, 506); line(g, C.line2, 6);
    g.fillStyle = C.line2; for (let i = 0; i < 3; i++) g.fillRect(486 - i * 12, 18, 6, 6);
  });
  for (const [n, s, w] of [['card', C.line, 3], ['card_selected', C.sun, 5]]) sprite(n, 320, 320, g => { cut(g, 6, 6, 308, 308, 0, 0, 34, 0); fill(g, glass(g, 0, 320)); line(g, s, w); g.fillStyle = n === 'card' ? C.ice : C.sun; g.fillRect(4, 4, 34, 6); });
  sprite('button_main', 512, 144, g => sunny(g, 4, 4, 504, 136, 36));
  sprite('button_alt', 512, 144, g => steel(g, 4, 4, 504, 136, 36));
  sprite('button_buy', 512, 144, g => icy(g, 4, 4, 504, 136, 36));
  sprite('header', 1024, 144, g => { cut(g, 4, 10, 1016, 124, 0, 40, 0, 40); fill(g, down(g, 10, 134, C.sunTop, C.sunLow)); g.fillStyle = C.dark; g.fillRect(30, 60, 10, 24); g.fillRect(46, 60, 10, 24); g.fillRect(984, 60, 10, 24); g.fillRect(968, 60, 10, 24); });
  sprite('hud_panel', 512, 112, g => { cut(g, 4, 4, 504, 104, 0, 0, 30, 0); fill(g, glass(g, 0, 112, .88)); line(g, C.line, 3); g.fillStyle = C.sun; g.fillRect(3, 3, 7, 106); });
  sprite('hud_strip', 512, 112, g => { cut(g, 4, 4, 504, 104, 0, 0, 30, 0); fill(g, glass(g, 0, 112, .88)); line(g, C.line, 3); });
  sprite('hud_tag', 256, 64, g => { cut(g, 2, 2, 252, 60, 0, 0, 18, 0); fill(g, C.sun); });
  sprite('hud_bar_bg', 768, 72, g => { slant(g, 3, 3, 762, 66, 26); fill(g, 'rgba(10,13,18,.92)'); line(g, C.line2, 3); });
  sprite('hud_bar_fill', 744, 48, g => { slant(g, 1, 1, 742, 46, 18); fill(g, down(g, 0, 48, C.iceTop, C.iceLow)); });
  sprite('hud_bar_lag', 744, 48, g => { slant(g, 1, 1, 742, 46, 18); fill(g, C.red); });
  sprite('hud_bar_ticks', 744, 48, g => { for (let i = 1; i < 10; i++) { const x = 9 + i * 72.6; g.beginPath(); g.moveTo(x + 9, 0); g.lineTo(x - 9, 48); line(g, 'rgba(10,13,18,.55)', 3); } });
  sprite('hud_pip_on', 128, 128, g => { poly(g, [[64, 18], [110, 64], [64, 110], [18, 64]]); fill(g, C.sun); poly(g, [[64, 46], [82, 64], [64, 82], [46, 64]]); fill(g, C.dark); });
  sprite('hud_pip_off', 128, 128, g => { poly(g, [[64, 22], [106, 64], [64, 106], [22, 64]]); fill(g, 'rgba(10,13,18,.8)'); line(g, C.line2, 6); });
  sprite('hud_portrait', 256, 256, g => { cut(g, 12, 12, 232, 232, 40, 0, 0, 0); const f = g.createRadialGradient(150, 110, 10, 128, 128, 190); f.addColorStop(0, '#33414F'); f.addColorStop(1, '#10151C'); fill(g, f); line(g, C.line2, 4); g.beginPath(); g.moveTo(12, 84); g.lineTo(12, 52); g.lineTo(52, 12); g.lineTo(84, 12); line(g, C.sun, 7); });
  sprite('enemy_bar_bg', 256, 40, g => { slant(g, 2, 2, 252, 36, 10); fill(g, 'rgba(8,10,14,.88)'); line(g, 'rgba(147,161,176,.75)', 2.5); });
  sprite('enemy_bar_fill', 244, 28, g => { slant(g, 0, 0, 244, 28, 7); fill(g, down(g, 0, 28, '#ffffff', '#d6d6d6')); });
  sprite('slider_bg', 512, 48, g => { g.beginPath(); g.rect(3, 3, 506, 42); fill(g, 'rgba(8,11,15,.95)'); line(g, C.line, 3); });
  sprite('slider_fill', 500, 36, g => { for (let i = 0; i < 20; i++) { g.fillStyle = C.ice; g.fillRect(6 + i * 24.5, 6, 21, 24); } });
  sprite('warn_arrow', 256, 128, g => { [.45, .72, 1].forEach((a, i) => { const x = 22 + i * 74; poly(g, [[x, 14], [x + 28, 14], [x + 66, 64], [x + 28, 114], [x, 114], [x + 38, 64]]); g.globalAlpha = a; line(g, 'rgba(10,13,18,.75)', 8); fill(g, C.sun); }); });
  sprite('icon_cash', 128, 128, g => icon(g, 'cash', 64, 64, 1.2, C.sun));
  sprite('box', 64, 64, g => { g.beginPath(); g.rect(3, 3, 58, 58); fill(g, 'rgba(12,16,22,.95)'); line(g, C.line2, 4); });
}
function sunny(g, x, y, w, h, c) { cut(g, x, y, w, h, 0, 0, c, 0); fill(g, down(g, y, y + h, C.sunTop, C.sunLow)); g.fillStyle = 'rgba(16,20,26,.9)'; g.fillRect(x + 12, y + h - 14, 26, 4); }
function icy(g, x, y, w, h, c) { cut(g, x, y, w, h, 0, 0, c, 0); fill(g, down(g, y, y + h, C.iceTop, C.iceLow)); g.fillStyle = 'rgba(16,20,26,.9)'; g.fillRect(x + 12, y + h - 14, 26, 4); }
function steel(g, x, y, w, h, c) { cut(g, x + 1.5, y + 1.5, w - 3, h - 3, 0, 0, c, 0); fill(g, glass(g, y, y + h, .95)); line(g, '#4C5B6C', 3); g.fillStyle = C.ice; g.fillRect(x, y, 8, h); }

// ---------------------------------------------------------------- round buttons of the fight
function round(name, n, look, art) {
  sprite(name, n, n, (g) => {
    const m = n / 2, r = m - n * .045; g.beginPath(); g.arc(m, m, r, 0, 7);
    if (look === 'sun') { fill(g, down(g, 0, n, C.sunTop, C.sunLow)); g.beginPath(); g.arc(m, m, r - n * .035, 0, 7); line(g, 'rgba(16,20,26,.55)', n * .008); }
    else {
      fill(g, 'rgba(14,18,25,.72)'); line(g, 'rgba(147,161,176,.55)', n * .012); g.lineCap = 'butt';
      for (const a of [-.25, .75]) { g.beginPath(); g.arc(m, m, r, Math.PI * (a - .16), Math.PI * (a + .16)); line(g, look === 'ice' ? C.ice : look === 'gold' ? C.sun : C.text, n * .026); }
    }
    art(g, m, look === 'sun' ? C.dark : C.text);
  });
}
async function controls() {
  const glove = await load('src/icons/btn_punch.png'), boot = await load('src/icons/btn_kick.png');
  round('btn_punch', 384, 'sun', (g, m, c) => g.drawImage(stencil(glove, c), 8, 8, 368, 368));
  round('btn_kick', 256, 'text', (g, m, c) => g.drawImage(stencil(boot, c), 0, 0, 256, 256));
  round('btn_ult_hurricane', 256, 'gold', (g, m, c) => { // the boot inside a whirl
    g.save(); g.translate(m, m); g.lineCap = 'butt';
    for (let i = 0; i < 3; i++) { g.save(); g.rotate(i * Math.PI * 2 / 3 - .5); g.beginPath(); g.arc(0, 0, 94, 0, Math.PI * .6); g.arc(12, 9, 88, Math.PI * .6, -.1, true); g.closePath(); fill(g, C.sun); g.restore(); }
    g.restore(); g.drawImage(stencil(boot, c), 41, 41, 174, 174);
  });
  const simple = { btn_jump: ['jump', 256], btn_defend: ['shield', 256, 'ice'], btn_run: ['run', 256], btn_pause: ['pause', 192], btn_back: ['back', 192], btn_left: ['left', 192], btn_right: ['right', 192], btn_home: ['home', 256], btn_next: ['next', 256], btn_restart: ['restart', 256], btn_resume: ['play', 256], btn_settings: ['gear', 256] };
  for (const [n, [i, s, look]] of Object.entries(simple)) round(n, s, look || 'text', (g, m, c) => icon(g, i, m, m, s / 256 * 1.15, c));
  sprite('joystick', 512, 512, g => {
    g.beginPath(); g.arc(256, 256, 238, 0, 7); fill(g, 'rgba(14,18,25,.45)'); line(g, 'rgba(147,161,176,.5)', 4); g.beginPath(); g.arc(256, 256, 150, 0, 7); line(g, 'rgba(147,161,176,.22)', 3);
    for (let i = 0; i < 4; i++) { g.save(); g.translate(256, 256); g.rotate(i * Math.PI / 2); poly(g, [[0, -214], [22, -182], [-22, -182]]); fill(g, 'rgba(237,241,245,.85)'); g.rotate(Math.PI / 4); g.beginPath(); g.arc(0, 0, 238, -Math.PI / 2 - .2, -Math.PI / 2 + .2); line(g, C.ice, 8); g.restore(); }
  });
  sprite('joystick_handle', 256, 256, g => { g.beginPath(); g.arc(128, 128, 114, 0, 7); fill(g, down(g, 14, 242, '#33404E', '#171E27')); line(g, C.ice, 6); g.beginPath(); g.arc(128, 128, 70, 0, 7); line(g, 'rgba(147,161,176,.4)', 3); g.beginPath(); g.arc(128, 128, 12, 0, 7); fill(g, C.ice); });
}

// ---------------------------------------------------------------- words
/** A leaning word, sliced and shifted a little like a broken screen. */
function word(g, s, x, y, px, color, edge = 'rgba(8,10,14,.95)', ghost = null, rim = .07, slip = .022) {
  const w = g.canvas.width, h = g.canvas.height, l = document.createElement('canvas'); l.width = w; l.height = h; const q = l.getContext('2d'); q.setTransform(1, 0, -.18, 1, x + y * .18, y); q.font = px + 'px Bebas'; q.textAlign = 'center'; q.lineJoin = 'miter'; q.miterLimit = 3;
  const b = px * .35; q.strokeStyle = edge; q.lineWidth = px * rim * 2; q.strokeText(s, 0, b); if (ghost) { q.fillStyle = ghost; q.fillText(s, px * .035, b); } q.fillStyle = color; q.fillText(s, 0, b);
  for (const [a, k, dx] of [[0, .36, 0], [.36, .42, px * slip], [.42, .67, 0], [.67, .71, -px * slip * .7], [.71, 1, 0]]) { const y0 = Math.round((y - px * .5) + a * px), y1 = Math.round((y - px * .5) + k * px), from = a === 0 ? 0 : y0, to = k === 1 ? h : y1; g.drawImage(l, 0, from, w, to - from, dx, from, w, to - from); }
}
function words() {
  for (let i = 0; i < 10; i++) sprite('combo_' + i, 232, 300, g => word(g, String(i), 116, 150, 330, C.text, undefined, null, .035));
  sprite('combo_hits', 520, 300, g => word(g, 'HITS', 260, 190, 190, C.sun, undefined, null, .05));
  sprite('title_complete', 1100, 200, g => word(g, 'LEVEL COMPLETE', 550, 100, 178, C.text, undefined, C.ice, .05));
  sprite('title_failed', 900, 200, g => word(g, 'LEVEL FAILED', 450, 100, 178, C.text, undefined, C.red, .05));
}

// ---------------------------------------------------------------- menu
function menuButtons() {
  const list = { mb_play: ['play', 'PLAY', 'sun'], mb_next: ['next', 'NEXT', 'sun'], mb_resume: ['play', 'RESUME', 'sun'], mb_buy: ['cart', 'BUY', 'ice'], mb_shop: ['cart', 'SHOP', 'ice'], mb_settings: ['gear', 'SETTINGS'], mb_noads: ['noads', 'REMOVE ADS'], mb_more: ['grid', 'MORE GAMES'], mb_rate: ['star', 'RATE US'], mb_restart: ['restart', 'RESTART'], mb_retry: ['restart', 'RESTART', 'sun'], mb_home: ['home', 'HOME'] };
  for (const [n, [i, s, look]] of Object.entries(list)) sprite(n, 504, 188, g => {
    const x = 8, y = 20, w = 488, h = 148, dark = !!look, c = look ? C.dark : C.text; (look === 'sun' ? sunny : look === 'ice' ? icy : steel)(g, x, y, w, h, 34);
    g.fillStyle = dark ? 'rgba(16,20,26,.14)' : 'rgba(255,255,255,.045)'; g.fillRect(x + (dark ? 0 : 8), y + 2, dark ? 120 : 112, h - 4); g.fillStyle = dark ? 'rgba(16,20,26,.35)' : C.line; g.fillRect(x + 120, y + 22, 3, h - 44);
    icon(g, i, x + 62, y + h / 2, .74, dark ? c : C.ice); let px = look ? 92 : 72; g.font = px + 'px Bebas'; const room = 326, tw = g.measureText(s).width; if (tw > room) px *= room / tw; text(g, s, x + 128 + 172, y + h / 2 + 2, px, c);
  });
  sprite('mb_exit', 357, 242, g => { steel(g, 36, 30, 168, 104, 28); icon(g, 'back', 120, 82, .8, C.text); });
  sprite('header_bar', 1024, 136, g => { const f = g.createLinearGradient(0, 0, 0, 136); for (const [t, a] of [[0, .94], [.35, .8], [.7, .35], [1, 0]]) f.addColorStop(t, `rgba(7,9,13,${a})`); g.fillStyle = f; g.fillRect(0, 0, 1024, 136); });
  sprite('frame_select', 306, 306, g => { cut(g, 15, 15, 276, 276, 0, 0, 46, 0); line(g, C.sun, 9); g.fillStyle = C.sun; g.fillRect(15, 15, 58, 16); });
  sprite('tag_ads', 226, 136, g => { cut(g, 5, 14, 216, 108, 0, 0, 26, 0); fill(g, C.dark); line(g, C.sun, 5); icon(g, 'play', 54, 68, .5, C.sun); text(g, 'ADS', 136, 71, 84, C.sun); });
}
const heroes = [['Kai', '#3F78C9'], ['Rick', '#C79A2B'], ['Alex', '#A8612F'], ['Jin', '#3B9A68']];
async function menuPictures() {
  const head = {}; for (const [n] of heroes) head[n] = await load(`src/heads/${n}.png`);
  let i = 1; for (const [n, tint] of heroes.slice(0, 3)) sprite('face_' + i++, 300, 300, g => {
    cut(g, 6, 6, 288, 288, 0, 0, 44, 0); g.save(); g.clip(); g.fillStyle = down(g, 0, 300, '#26313D', '#10151C'); g.fillRect(0, 0, 300, 300); const f = g.createRadialGradient(190, 90, 10, 150, 150, 210); f.addColorStop(0, tint); f.addColorStop(1, tint + '00'); g.globalAlpha = .42; g.fillStyle = f; g.fillRect(0, 0, 300, 300); g.globalAlpha = 1;
    g.drawImage(head[n], 6, 10, 290, 290); g.restore(); cut(g, 6, 6, 288, 288, 0, 0, 44, 0); line(g, '#566678', 5);
  });
  const soft = n => { const h = head[n], c = document.createElement('canvas'); c.width = h.width; c.height = h.height; const q = c.getContext('2d'); q.drawImage(h, 0, 0); q.globalCompositeOperation = 'destination-in'; for (const [x, y, k] of [[0, h.height, .24], [h.width, 0, .10]]) { const f = x ? q.createLinearGradient(0, 0, h.width, 0) : q.createLinearGradient(0, h.height, 0, 0); f.addColorStop(0, '#0000'); f.addColorStop(k, '#000f'); q.fillStyle = f; q.fillRect(0, 0, h.width, h.height); } return c; };
  const card = (name, title, art) => sprite(name, 534, 740, g => { cut(g, 8, 8, 518, 724, 0, 0, 44, 0); fill(g, glass(g, 0, 740, .98)); line(g, '#46556A', 4); g.save(); cut(g, 10, 10, 514, 720, 0, 0, 44, 0); g.clip(); g.fillStyle = 'rgba(255,255,255,.04)'; g.fillRect(8, 8, 518, 104); art(g); g.restore(); g.fillStyle = C.sun; g.fillRect(8, 6, 96, 8); g.fillStyle = C.line; g.fillRect(10, 110, 514, 3); text(g, title, 267, 64, 54, C.text); });
  const glow = (g, y = 340) => { const f = g.createRadialGradient(267, y, 20, 267, y, 270); f.addColorStop(0, 'rgba(86,120,150,.38)'); f.addColorStop(1, 'rgba(86,120,150,0)'); g.fillStyle = f; g.fillRect(0, 113, 534, 620); };
  const fade = (g, from, to) => { const f = g.createLinearGradient(0, from, 0, to); f.addColorStop(0, 'rgba(14,18,25,0)'); f.addColorStop(1, 'rgba(14,18,25,1)'); g.fillStyle = f; g.fillRect(8, from, 518, 740 - from); };
  card('shop_noads', 'REMOVE ADS', g => { glow(g); icon(g, 'noads', 267, 345, 3.2, C.text, C.red); });
  card('shop_chars', 'ALL CHARACTERS', g => { glow(g); g.drawImage(soft('Rick'), 0, 140, 310, 310); g.drawImage(soft('Alex'), 226, 140, 310, 310); g.drawImage(soft('Kai'), 98, 240, 340, 340); fade(g, 500, 580); });
  const t = [await stage('town'), await stage('harbor'), await stage('club')];
  const thumb = (g, c, x, y, w, h) => { cut(g, x, y, w, h, 0, 0, 24, 0); g.save(); g.clip(); g.drawImage(c, x, y, w, h); g.restore(); cut(g, x, y, w, h, 0, 0, 24, 0); line(g, C.mute, 4); };
  card('shop_levels', 'ALL LEVELS', g => { glow(g); thumb(g, t[1], 40, 146, 270, 180); thumb(g, t[2], 222, 262, 270, 180); thumb(g, t[0], 72, 384, 270, 180); });
  card('shop_all', 'EVERYTHING', g => { glow(g); g.drawImage(soft('Rick'), 0, 130, 300, 300); g.drawImage(soft('Alex'), 236, 130, 300, 300); g.drawImage(soft('Kai'), 82, 190, 370, 370); fade(g, 440, 560); thumb(g, t[0], 60, 474, 150, 100); icon(g, 'noads', 420, 524, 1.05, C.text, C.red); });
}
// ---------------------------------------------------------------- pictures of the levels
const Stages = { town: ['town_ramen', 'sky_town', .02, .56], harbor: ['harbor_stack', 'sky_harbor', .05, .72], harbornight: ['harbor_cargo', 'sky_night', 0, .62], roofs: ['roof_hut', 'sky_old', 0, .6], club: ['club_wall', null, 0, .66], metro: ['metro_wall', null, .05, .66] };
const ready = {};
async function stage(n) {
  if (ready[n]) return ready[n]; const [wall, sky, from, part] = Stages[n], dir = '../../Assets/Art/Textures/Neon/Stages/', w = await load(dir + wall + '.png'), s = sky && await load(dir + sky + '.png');
  const c = document.createElement('canvas'); c.width = 576; c.height = 384; const g = c.getContext('2d', { willReadFrequently: true }); if (s) g.drawImage(s, 0, 0, s.width * .5, s.height, 0, 0, 576, 384); const sw = w.width * part, sh = sw * 384 / 576; g.drawImage(w, w.width * from, w.height - sh, sw, sh, 0, 0, 576, 384); grade(g, 576, 384, { chroma: .9, light: 1.06 }); return ready[n] = c;
}
async function levels() {
  const shape = g => cut(g, 6, 20, 388, 404, 0, 0, 34, 0);
  for (const n of Object.keys(Stages)) { const p = await stage(n); sprite('level_' + n, 400, 444, g => { shape(g); g.save(); g.clip(); g.drawImage(p, 6 - 28, 20, 465, 310); g.fillStyle = C.dark; g.fillRect(0, 330, 400, 120); g.restore(); shape(g); line(g, C.mute, 5); g.fillStyle = C.sun; g.fillRect(6, 327, 388, 6); }); }
  sprite('level_locked', 400, 444, g => { shape(g); fill(g, down(g, 20, 424, '#1A212A', '#0E1218')); g.save(); g.clip(); for (let x = -300; x < 400; x += 26) { g.beginPath(); g.moveTo(x, 330); g.lineTo(x + 310, 20); line(g, 'rgba(147,161,176,.06)', 8); } g.fillStyle = '#0C1015'; g.fillRect(0, 330, 400, 120); g.restore(); shape(g); line(g, C.line, 5); g.fillStyle = C.line; g.fillRect(6, 328, 388, 4); stamp(g, 'lock', 200, 172, 1.35, '#7C8B9B'); });
}
async function backdrops(only) {
  const dir = new URLSearchParams(location.search).get('old'); // folder with the pictures as they were before the grading
  const list = { key_menu: { chroma: .95, light: .97, logo: LOGO.key_menu }, key_loading: { chroma: .95, light: .97, logo: LOGO.key_loading }, bg_garage: { light: .95, chroma: .75 }, bg_map: { light: .82, chroma: .7 }, bg_screen: { light: .72, chroma: .6 } };
  for (const [n, o] of Object.entries(list)) { const p = await load(`${dir}/Menu/${n}.png`); sprite(n, p.width, p.height, (g, w, h) => { g.drawImage(p, 0, 0); grade(g, w, h, o); }); }
}
// outline of the pink word of the title, in a picture of 868 x 434; it goes round the hair of the second fighter
const LOGO = { key_menu: [[512, 118], [640, 92], [736, 98], [744, 184], [712, 180], [690, 168], [668, 190], [600, 202], [518, 220]], key_loading: [[504, 88], [620, 58], [786, 42], [798, 158], [752, 156], [712, 146], [672, 162], [600, 178], [508, 196]] };
for (const n in LOGO) LOGO[n] = LOGO[n].map(([x, y]) => [x / 868, y / 434]);

(async () => {
  try {
    const f = new FontFace('Bebas', "url('../../Assets/Art/UI/Fonts/Bebas-Regular.ttf')"); await f.load(); document.fonts.add(f);
    const what = new URLSearchParams(location.search).get('what') || 'all';
    if (what !== 'backdrops') { plates(); await controls(); words(); menuButtons(); await menuPictures(); await levels(); for (const n of ['Kai', 'Rick', 'Alex', 'Jin', 'Riot', 'Jax', 'Kao', 'Brick', 'Blaze', 'Vexa', 'Krane', 'Zero']) { const h = await load(`src/heads/${n}.png`); sprite('head_' + n, 256, 256, g => { g.imageSmoothingQuality = 'high'; g.drawImage(h, 0, 0, 256, 256); }); } }
    if (what !== 'plates') await backdrops();
  } catch (e) { const a = document.createElement('i'); a.id = 'ERROR'; a.textContent = e.stack; out.appendChild(a); }
  document.title = 'done';
})();
