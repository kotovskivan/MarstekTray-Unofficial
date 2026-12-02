/* (копия для программы: + волна BATTERY от процента, perenos/stancii-volna.py)
   Рисунки станций Marstek 1 в 1 по официальным фото (inputs/marstek-foto-2026-12-02/<модель>/, источники — istochniki.tsv).
   Тот же способ, что в redizajn/A/stanciya.js: SVG строкой из JS, вид строго спереди, свои градиенты, без фото внутри.
   Пропорции сняты с фото по сетке 5 % (рамка корпуса по пикселям). От себя ничего: что не видно на фото спереди — не рисуем.
   FOTO.draw(key, {soc, status, grid, backup, solar, online, labels, id}) -> <svg>…</svg>;  FOTO.models — список с подписями и фото. */
"use strict";
const FOTO = (() => {
  let seq = 0;
  const f = v => (+v).toFixed(1);
  const R = (x, y, w, h, fill, rx, extra) => '<rect x="' + f(x) + '" y="' + f(y) + '" width="' + f(w) + '" height="' + f(h) + '"' + (rx ? ' rx="' + f(rx) + '"' : "") + ' fill="' + fill + '"' + (extra || "") + '/>';
  const T = (x, y, s, txt, fill, extra) => '<text x="' + f(x) + '" y="' + f(y) + '" font-size="' + f(s) + '" fill="' + fill + '" text-anchor="middle" font-family="Segoe UI, Arial, sans-serif" text-rendering="geometricPrecision"' + (extra || "") + '>' + txt + '</text>';
  const LIT = "#f4f6fa", DIM = "#2a2b2f";

  // общий каркас: viewBox с полями под ножки и тень, defs с id на каждый вызов
  function wrap(W, H, label, body, o) {
    const p = (o.id || "fs") + (++seq);
    const defs = '<defs>' +
      '<linearGradient id="' + p + 'g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1d1e21"/><stop offset=".14" stop-color="#0d0d0f"/><stop offset="1" stop-color="#070708"/></linearGradient>' +
      '<linearGradient id="' + p + 's" x1="0" x2="1"><stop offset="0" stop-color="#2a2b2e"/><stop offset=".18" stop-color="#7b7d82"/><stop offset=".4" stop-color="#8e9095"/><stop offset=".7" stop-color="#55575c"/><stop offset="1" stop-color="#26272a"/></linearGradient>' +
      '<linearGradient id="' + p + 'k" x1="0" x2="1"><stop offset="0" stop-color="#1b1c1f"/><stop offset=".3" stop-color="#43454a"/><stop offset=".62" stop-color="#34363b"/><stop offset="1" stop-color="#18191c"/></linearGradient>' +
      '<linearGradient id="' + p + 'f" x1="0" x2="1"><stop offset="0" stop-color="#111214"/><stop offset=".38" stop-color="#3b3d41"/><stop offset="1" stop-color="#101113"/></linearGradient>' +
      '<linearGradient id="' + p + 'a" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#9a9ca1"/><stop offset=".5" stop-color="#85878c"/><stop offset="1" stop-color="#6c6e73"/></linearGradient>' +
      '<linearGradient id="' + p + 'm" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#626569"/><stop offset="1" stop-color="#46484c"/></linearGradient>' +
      '<filter id="' + p + 'l" x="-30%" y="-600%" width="160%" height="1300%"><feGaussianBlur stdDeviation="1.2" result="b"/><feMerge><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge></filter>' +
      '<filter id="' + p + 'h" x="-20%" y="-300%" width="140%" height="700%"><feGaussianBlur stdDeviation="5"/></filter>' +
      '</defs>';
    const ids = { g: "url(#" + p + "g)", s: "url(#" + p + "s)", k: "url(#" + p + "k)", ft: "url(#" + p + "f)", al: "url(#" + p + "a)", gm: "url(#" + p + "m)", glow: ' filter="url(#' + p + 'l)"', blur: ' filter="url(#' + p + 'h)"' };
    const padX = W * 0.04, padT = 4, padB = H * 0.08;
    return '<svg viewBox="' + f(-padX) + ' ' + (-padT) + ' ' + f(W + 2 * padX) + ' ' + f(H + padT + padB) + '" xmlns="http://www.w3.org/2000/svg" role="img" aria-label="' + label + '">' + defs + body(ids) + '</svg>';
  }
  const shadow = (I, cx, y, rx) => '<ellipse cx="' + f(cx) + '" cy="' + f(y) + '" rx="' + f(rx) + '" ry="' + f(Math.max(3, rx * 0.03)) + '" fill="#000" opacity=".5"' + I.blur + '/>';
  // ножка-цилиндр с сужением книзу (Venus A / D / Jupiter C Plus)
  const leg = (I, cx, y, wt, wb, h) => '<path d="M' + f(cx - wt / 2) + ' ' + f(y) + 'h' + f(wt) + 'l' + f(-(wt - wb) / 2) + ' ' + f(h - 2) + 'q0 2 -2 2h' + f(-(wb - 4)) + 'q-2 0 -2 -2z" fill="' + I.ft + '"/>';
  // маленькая плоская ножка (настенные / напольные коробки)
  const pad = (x, y, w, h) => R(x, y, w, h, "#141517", 1.2);
  // ряд индикаторов: bars [[x, w, label], ...], bi — индекс полосы BATTERY (горит на soc %), lit — какие горят
  function leds(I, o, y, bars, bi, lit, h, ls, ly) {
    const soc = Math.max(0, Math.min(100, o.soc == null ? 67 : o.soc));
    let s = "";
    bars.forEach(([x, w, lab], i) => {
      s += R(x, y, w, h, DIM, h / 2);
      if (i === bi) {
        const p = w * soc / 100, rest = w - p;
        if (p > 0) s += R(x, y, Math.max(h, p), h, LIT, h / 2, I.glow);
        // волна от процента (Ваня 02.12): разрядка — гаснет от 100 % к %, зарядка — бежит от % к 100 %; 1,7 с
        if (rest > 1 && o.online !== false && (o.status === "discharging" || o.status === "charging")) {
          const r = f(rest + h / 2), dis = o.status === "discharging";
          s += '<rect class="st-bat" x="' + f(x + p - h / 2) + '" y="' + f(y) + '" width="' + (dis ? r : 0) + '" height="' + f(h) + '" rx="' + f(h / 2) + '" fill="' + LIT + '"' + I.glow + '>' +
               '<animate attributeName="width" dur="1.7s" repeatCount="indefinite" calcMode="linear" ' +
               (dis ? 'keyTimes="0;0.05;0.91;1" values="' + r + ';' + r + ';0;0"' : 'keyTimes="0;0.09;0.95;1" values="0;0;' + r + ';' + r + '"') + '/></rect>';
        }
      }
      else if (lit && lit[i]) s += R(x, y, w, h, LIT, h / 2, I.glow);
      if (lab && o.labels !== false && ls) s += T(x + w / 2, y + (ly || h + ls * 1.9), ls, lab, "#c4c5c9", ' letter-spacing="' + f(ls * 0.15) + '"');
    });
    return s;
  }
  const litOf = o => ({ grid: !!o.grid, backup: (o.backup || 0) > 0, solar: (o.solar || 0) > 0, wifi: o.online !== false });
  const logo = (x, y, s, fill, ls) => T(x, y, s, "MARSTEK", fill, ' font-weight="700" letter-spacing="' + f(ls == null ? s * 0.16 : ls) + '"');
  // доли ширины -> координаты
  const fx = (W, a, b, lab) => [W * a, W * (b - a), lab];

  /* ---------- Venus A  (фото: venus-a/marstek-4.png, Ваня: marstek-2026-12-02-vybor-A/venus-a-foto-realnoe.png; спереди = venus-e-pro/marstek-3.png) ----------
     корпус 504×210 (2,4 : 1), по бокам стойки на всю высоту (матовый алюминий), верхняя панель 34 %, светлый шов,
     ряд GRID · BACKUP · BATTERY (длинная) · PV · WIFI на 17 %, черточка над BATTERY, MARSTEK на 83 %, ножки под внутренним краем стоек. */
  function venusA(o, pro) {
    const W = 504, H = 210, pw = 30, S = 72, l = litOf(o);
    return wrap(W, H + 28, pro ? "Venus E Pro" : "Venus A", I => {
      let s = shadow(I, W / 2, H + 30, W / 2);
      s += leg(I, 26, H, 30, 20, 30) + leg(I, W - 26, H, 30, 20, 30);
      s += R(pw - 4, 0, W - 2 * pw + 8, H, I.g);
      s += '<polygon points="' + [pw - 4 + ",0", W * .30 + ",0", W * .50 + "," + H, pw - 4 + "," + H].join(" ") + '" fill="#fff" opacity=".055"/>';
      s += R(pw - 4, 0, W - 2 * pw + 8, 1.6, "#55575c");
      s += R(0, S, W, 4, "#8a8c91") + R(0, S, W, 1.2, "#b4b6ba") + R(0, S + 4, W, 1, "#1a1b1d");
      [0, W - pw].forEach(x => {
        s += R(x, 0, pw, S, I.s, 4) + R(x, S + 4, pw, H - S - 4, I.s, 4);
      });
      s += R(W / 2 - 9.5, 22.5, 19, 3.4, "#9fa1a5", 1.7) + R(W / 2 - 8, 23.3, 16, 1.8, "#e3e4e7", .9);
      s += leds(I, o, 34, [fx(W, .125, .17, "GRID"), fx(W, .21, .255, "BACKUP"), fx(W, .30, .71, "BATTERY"), fx(W, .75, .79, "PV"), fx(W, .835, .88, "WIFI")], 2,
        [l.grid, l.backup, 0, l.solar, l.wifi], 3.2, 6.4);
      s += logo(W / 2, 180, 19.5, "#e6e6e9", 1.1);
      return s;
    }, o);
  }

  /* ---------- Venus D (фото: venus-d/marstek-1.png — блок без доп. батарей) ----------
     плоский широкий корпус 3,45 : 1, серебристые стойки 3 % по бокам, сплошное черное стекло без шва,
     GRID · BACKUP · BATTERY · PV · WIFI на 32 %, MARSTEK на 85 %, толстые черные ножки. */
  function venusD(o) {
    const W = 520, H = 150, pw = 16, l = litOf(o), g = W - 2 * pw;
    return wrap(W, H + 34, "Venus D", I => {
      let s = shadow(I, W / 2, H + 36, W / 2);
      s += leg(I, 22, H, 34, 30, 34) + leg(I, W - 22, H, 34, 30, 34);
      s += R(pw - 2, 0, g + 4, H, I.g);
      s += R(0, 0, W, 2.4, "#9a9ca1");
      s += R(0, 0, pw, H, I.s, 3) + R(W - pw, 0, pw, H, I.s, 3);
      const X = a => pw + g * a;
      s += R(X(.48), 36, g * .035, 2.4, "#4c4d52", 1.2);
      s += leds(I, o, 48, [[X(.144), g * .041, "GRID"], [X(.225), g * .04, "BACKUP"], [X(.30), g * .383, "BATTERY"], [X(.724), g * .04, "PV"], [X(.805), g * .04, "WIFI"]], 2,
        [l.grid, l.backup, 0, l.solar, l.wifi], 3, 5);
      s += logo(W / 2, 129, 14, "#b3b3b7", 2.2);
      return s;
    }, o);
  }

  /* ---------- Venus E Gen 3.0 (фото: venus-e-3/marstek-1.png, marstekenergy-1.jpg) ----------
     0,75 : 1; слева алюминиевая колонна 16 % (окошко-экран, ряд мелких подписей, ниша розетки), справа черное стекло со скругленными правыми углами;
     WARN · GRID · BACKUP · BATTERY · CT · WIFI · BT на 13 %, шов на 27 %, MARSTEK на 91 %. */
  function venusE3old(o) {
    const W = 300, H = 400, c = 50, l = litOf(o), g = W - c + 4, gx = c - 4;
    return wrap(W, H + 14, "Venus E 3.0", I => {
      let s = shadow(I, W / 2, H + 15, W / 2);
      s += pad(14, H - 2, 12, 15) + pad(W - 34, H - 2, 12, 15);
      s += '<path d="M' + gx + ' 0H' + (W - 26) + 'a26 26 0 0 1 26 26V' + (H - 26) + 'a26 26 0 0 1 -26 26H' + gx + 'z" fill="' + I.g + '"/>';
      s += '<polygon points="' + [gx + 150 + ",0", W - 30 + ",0", gx + 60 + "," + H, gx + "," + H, gx + ",300"].join(" ") + '" fill="#fff" opacity=".03"/>';
      s += '<path d="M20 0H' + c + 'V' + H + 'H20a20 20 0 0 1 -20 -20V20A20 20 0 0 1 20 0z" fill="' + I.s + '"/>';
      s += R(8, 34, 34, 42, "#0b0c0e", 4) + R(11, 37, 28, 36, "#141519", 2) + T(25, 58, 4.4, "MARSTEK", "#6d6e73", ' font-weight="700"');
      s += R(9, 82, 6, 1.4, "#3a3b3f") + R(22, 82, 6, 1.4, "#3a3b3f") + R(35, 82, 6, 1.4, "#3a3b3f");
      s += R(10, 90, 30, 48, "#0c0d0f", 4) + R(14, 95, 22, 38, "#17181b", 3);
      s += R(gx, 108, g, 1.3, "#7e8085");
      const X = a => gx + g * a;
      s += R(X(.50), 44, g * .04, 1.8, "#4c4d52", .9);
      s += leds(I, o, 50, [[X(.20), g * .026, "WARN"], [X(.255), g * .025, "GRID"], [X(.306), g * .033, "BACKUP"], [X(.365), g * .312, "BATTERY"], [X(.71), g * .019, "CT"], [X(.758), g * .019, "WIFI"], [X(.806), g * .02, "BT"]], 3,
        [0, l.grid, l.backup, 0, 0, l.wifi, 0], 2, 3.2);
      s += logo(X(.52), 366, 11, "#b9b9bd", 1.6);
      return s;
    }, o);
  }

  /* ---------- Venus C / Venus E Gen 2 (фото: venus-c-e/big-18_….jpg, gen2-na-stene.jpg — marstekenergy.com/pages/venus-c-e) ----------
     0,76 : 1, матовая черная коробка с узкими темными боками, 3 + BATTERY + 3 индикатора на 12 % (первый — красный WARN),
     тонкий шов на 24 %, маленький MARSTEK на 90 %, снизу колесики-опоры. */
  function venusCE(o) {
    const W = 260, H = 342, l = litOf(o);
    return wrap(W, H + 22, "Venus C / E (Gen 2)", I => {
      let s = shadow(I, W / 2, H + 22, W / 2);
      [[22], [W - 40]].forEach(([x]) => { s += R(x + 4, H, 10, 8, "#1b1c1e") + '<circle cx="' + (x + 9) + '" cy="' + (H + 14) + '" r="7" fill="#0f1011"/><circle cx="' + (x + 9) + '" cy="' + (H + 14) + '" r="3" fill="#2a2b2e"/>'; });
      s += R(0, 0, W, H, "#1a1b1e", 4) + R(5, 0, W - 10, H, "#111214", 3);
      s += R(5, 82, W - 10, 1.2, "#5f6166");
      const X = a => 5 + (W - 10) * a, g = W - 10;
      s += R(X(.495), 36, g * .05, 1.6, "#4c4d52", .8);
      s += leds(I, o, 42, [[X(.255), g * .03, "WARN"], [X(.30), g * .03, "GRID"], [X(.345), g * .035, "BACKUP"], [X(.40), g * .26, "BATTERY"], [X(.69), g * .025, "CT"], [X(.735), g * .025, "WIFI"], [X(.78), g * .025, "BT"]], 3,
        [0, l.grid, l.backup, 0, 0, l.wifi, 0], 2, 3);
      s += R(X(.255), 42, g * .03, 2, "#c8473f", 1, I.glow);
      s += logo(W / 2, 309, 8, "#a6a6aa", 1.6);
      return s;
    }, o);
  }

  // экран с цифрами Venus E 4.0 / E Max: «−8.88  100.  8.88»
  const segs = (cx, y, k) => T(cx - 52 * k, y, 7 * k, "−8.88", "#cfd0d4", ' font-weight="300"') + T(cx, y + 2 * k, 15 * k, "100.", "#e8e9ec", ' font-weight="300" letter-spacing="' + f(k) + '"') +
    T(cx + 52 * k, y, 7 * k, "8.88", "#cfd0d4", ' font-weight="300"') + R(cx - 28 * k, y - 11 * k, 1.2 * k, 3 * k, "#9c9da1") + R(cx + 27 * k, y - 11 * k, 1.2 * k, 3 * k, "#9c9da1");

  /* ---------- Venus E 4.0 (фото: venus-e-4/marstekenergy-4.jpg, -1.jpg) ----------
     0,72 : 1, стекло во весь перед со скруглением ~6 %, экран-цифры на 17 %, шов на 30 %, диагональный блик (правый верх светлее), MARSTEK ярко на 88 %. */
  function venusE4(o) {
    const W = 260, H = 362;
    return wrap(W, H + 8, "Venus E 4.0", I => {
      let s = shadow(I, W / 2, H + 8, W / 2);
      s += pad(26, H - 2, 26, 7) + pad(W - 52, H - 2, 26, 7);
      s += R(0, 0, W, H, "#55575c", 16) + R(1.5, 1.5, W - 3, H - 3, I.g, 15);
      s += '<path d="M8 1.5H' + (W - 16) + 'a14.5 14.5 0 0 1 14.5 14.5V' + (H - 1.5) + 'H' + f(W * .86) + 'z" fill="#fff" opacity=".07"/>';
      s += R(1.5, 110, W - 3, 1.2, "#7a7c81");
      s += segs(W * .52, 64, 1.05);
      s += logo(W * .52, 320, 12, "#e4e4e7", 1.4);
      return s;
    }, o);
  }

  /* ---------- Venus E Max (фото: venus-e-max/marstekenergy-4.jpg) ----------
     0,57 : 1, стекло скругление ~8 %, экран-цифры на 14 %, шов на 24 %, диагональный блик (левый верх светлее), MARSTEK на 90 %. */
  function venusEMax(o) {
    const W = 240, H = 418;
    return wrap(W, H + 6, "Venus E Max", I => {
      let s = shadow(I, W / 2, H + 6, W / 2);
      s += pad(30, H - 2, 18, 6) + pad(W - 48, H - 2, 18, 6);
      s += R(0, 0, W, H, "#45474b", 20) + R(1.5, 1.5, W - 3, H - 3, I.g, 19);
      s += '<path d="M20 1.5H' + f(W * .88) + 'L' + f(W * .30) + ' ' + (H - 1.5) + 'H20a18.5 18.5 0 0 1 -18.5 -18.5V20A18.5 18.5 0 0 1 20 1.5z" fill="#fff" opacity=".07"/>';
      s += R(1.5, 100, W - 3, 1.2, "#76787d");
      s += segs(W / 2, 61, 1);
      s += logo(W / 2, 377, 11, "#bcbcc0", 1.4);
      return s;
    }, o);
  }

  /* ---------- Venus E Mini (фото: venus-e-mini/marstekenergy-2.jpg, marstek-2.png) ----------
     0,63 : 1, стекло со скруглением ~9 %, справа выглядывает алюминиевый бок, 3 + BATTERY + 3 на 12 %, шов на 25 %,
     сильный диагональный блик слева, MARSTEK серым на 87 %. */
  function venusEMini(o) {
    const W = 240, H = 380, l = litOf(o), g = W - 8;
    return wrap(W, H + 7, "Venus E Mini", I => {
      let s = shadow(I, W / 2, H + 7, W / 2);
      s += pad(30, H - 2, 14, 7) + pad(W - 46, H - 2, 14, 7);
      s += R(0, 0, W, H, I.s, 24) + R(0, 0, g, H, I.g, 22);
      s += '<path d="M22 0H' + f(g * .92) + 'L' + f(g * .16) + ' ' + H + 'H22a22 22 0 0 1 -22 -22V22A22 22 0 0 1 22 0z" fill="#fff" opacity=".075"/>';
      s += R(0, 94, g, 1.2, "#7a7c81");
      const X = a => g * a;
      s += leds(I, o, 45, [[X(.17), g * .04, "WARN"], [X(.24), g * .035, "GRID"], [X(.305), g * .045, "BACKUP"], [X(.38), g * .21, "BATTERY"], [X(.62), g * .035, "CT"], [X(.69), g * .03, "WIFI"], [X(.77), g * .03, "BT"]], 3,
        [0, l.grid, l.backup, 0, 0, l.wifi, 0], 2, 3.2);
      s += logo(X(.51), 330, 10, "#6f6f74", 1.4);
      return s;
    }, o);
  }

  /* ---------- Venus E Pro: спереди как Venus A (фото venus-e-pro/marstek-3.png) — ребра радиатора только на крышке, спереди не видны ---------- */
  const venusEPro = o => venusA(o, true);

  /* ---------- Venus G (фото: venus-g/marstekenergy-3.jpg, -2.jpg — блок + 2 батареи) ----------
     0,67 : 1, глянцевое черное стекло, темная стойка по левому краю, швы на 28 % и 64 %, ряд 3 + BATTERY + 3 на 8 %, MARSTEK на модулях 2 и 3. */
  function venusG(o) {
    const W = 266, H = 390, l = litOf(o);
    return wrap(W, H + 10, "Venus G", I => {
      let s = shadow(I, W / 2, H + 10, W / 2);
      [12, 60, W - 70, W - 22].forEach(x => { s += pad(x, H - 2, 10, 11); });
      s += R(0, 0, W, H, I.g, 2);
      s += '<path d="M14 0H' + f(W * .62) + 'L' + f(W * .30) + ' ' + H + 'H14z" fill="#fff" opacity=".06"/>';
      s += R(0, 0, 13, H, I.k, 2);
      s += R(13, 109, W - 13, 1.4, "#3c3e42") + R(13, 250, W - 13, 1.4, "#3c3e42");
      const X = a => W * a;
      s += leds(I, o, 31, [[X(.20), W * .03, ""], [X(.25), W * .03, ""], [X(.31), W * .03, ""], [X(.36), W * .28, ""], [X(.66), W * .03, ""], [X(.71), W * .03, ""], [X(.76), W * .03, ""]], 3,
        [l.grid, l.backup, 0, 0, l.solar, l.wifi, 0], 1.8, 0);
      s += logo(W / 2, 231, 8, "#b0b0b4", 1.2) + logo(W / 2, 367, 8, "#b0b0b4", 1.2);
      return s;
    }, o);
  }

  /* ---------- Venus X (фото: venus-x/marstekenergy-1.jpg) ----------
     высокая, ~0,39 : 1; слева алюминиевая колонна (видна передняя кромка с отверстием), стекло со скруглением справа ~14 %,
     4 + BATTERY + 4 на 12 %, шов на 23 %, MARSTEK серым на 82 %, снизу 3 ножки. */
  function venusXold(o) {
    const W = 160, H = 412, c = 22, l = litOf(o), g = W - c;
    return wrap(W, H + 10, "Venus X", I => {
      let s = shadow(I, W / 2, H + 10, W / 2);
      [10, W * .52, W - 22].forEach(x => { s += pad(x, H - 2, 10, 11); });
      s += '<path d="M' + c + ' 0H' + (W - 22) + 'a22 22 0 0 1 22 22V' + (H - 22) + 'a22 22 0 0 1 -22 22H' + c + 'z" fill="' + I.g + '"/>';
      s += '<path d="M12 0H' + c + 'V' + H + 'H12a12 12 0 0 1 -12 -12V12A12 12 0 0 1 12 0z" fill="' + I.s + '"/>';
      s += '<circle cx="11" cy="26" r="3.2" fill="#1a1b1e"/>';
      s += R(c, 95, g, 1.2, "#7a7c81");
      const X = a => c + g * a, b = [];
      [.18, .24, .30, .36].forEach(a => b.push([X(a), g * .035, ""]));
      b.push([X(.42), g * .18, ""]);
      [.63, .69, .75, .81].forEach(a => b.push([X(a), g * .035, ""]));
      s += leds(I, o, 48, b, 4, [0, l.grid, l.backup, 0, 0, l.solar, l.wifi, 0, 0], 1.6, 0);
      s += logo(X(.55), 341, 7, "#8f8f94", 1);
      return s;
    }, o);
  }


  /* ---------- Venus E Gen 3.0 — строго спереди (Ваня 02.12: «не правильно ты на лицо вывел бок») ----------
     серебристая колонна с окошком и розеткой — это БОКОВАЯ стенка (фото сняты в 3/4), на лице ее нет.
     Лицо = черное стекло 480 × 624 мм (габарит marstek.de / инструкция: 480 × 153 × 624), правые углы скруглены сильнее,
     слева тонкая серебристая кромка; WARN · GRID · BACKUP · BATTERY · CT · WIFI · BT на 13 %, шов на 27 %, MARSTEK на 91 %, 2 ножки. */
  function venusE3(o) {
    const W = 300, H = 390, l = litOf(o);
    return wrap(W, H + 14, "Venus E 3.0", I => {
      let s = shadow(I, W / 2, H + 15, W / 2);
      s += pad(18, H - 2, 12, 15) + pad(W - 30, H - 2, 12, 15);
      s += R(0, 0, W - 10, H, I.s, 12);
      s += '<path d="M14 0H' + (W - 28) + 'a28 28 0 0 1 28 28V' + (H - 28) + 'a28 28 0 0 1 -28 28H14a10 10 0 0 1 -10 -10V10A10 10 0 0 1 14 0z" fill="' + I.g + '"/>';
      s += '<path d="M' + (W * .42) + ' 0H' + (W - 40) + 'L' + (W * .30) + ' ' + H + 'H14a10 10 0 0 1 -10 -10V' + (H * .72) + 'z" fill="#fff" opacity=".03"/>';
      const g = W - 4, X = a => 4 + g * a;
      s += R(4, H * .27, g, 1.3, "#7e8085");
      s += R(X(.50), 44, g * .04, 1.8, "#4c4d52", .9);
      s += leds(I, o, 50, [[X(.20), g * .026, "WARN"], [X(.255), g * .025, "GRID"], [X(.306), g * .033, "BACKUP"], [X(.365), g * .312, "BATTERY"], [X(.71), g * .019, "CT"], [X(.758), g * .019, "WIFI"], [X(.806), g * .02, "BT"]], 3,
        [0, l.grid, l.backup, 0, 0, l.wifi, 0], 2.2, 3.6);
      s += logo(X(.52), H * .91, 12, "#d2d2d6", 1.4);
      return s;
    }, o);
  }

  /* ---------- Venus X — строго спереди (Ваня 02.12: «не попал») ----------
     серебро с разъемами — боковая стенка. Лицо = черное стекло, все углы скруглены (фото venus-x/marstekenergy-5.jpg почти анфас),
     500 × 1127 мм (габарит из сравнения balkonstrom.com, на сайте Marstek размера нет; фото анфас дает 0,42 — сходится);
     4 + BATTERY + 4 на 10 %, шов на 20 %, MARSTEK на 91 %, тонкая серебристая кромка слева. */
  function venusX(o) {
    const W = 170, H = 383, l = litOf(o);
    return wrap(W, H + 10, "Venus X", I => {
      let s = shadow(I, W / 2, H + 10, W / 2);
      s += pad(14, H - 2, 12, 11) + pad(W - 26, H - 2, 12, 11);
      s += R(0, 2, W - 8, H - 2, I.s, 16);
      s += R(3, 0, W - 3, H, I.g, 18);
      s += '<path d="M' + (W * .40) + ' 0H' + (W * .78) + 'L' + (W * .36) + ' ' + H + 'H21a18 18 0 0 1 -18 -18V' + (H * .62) + 'z" fill="#fff" opacity=".03"/>';
      const g = W - 3, X = a => 3 + g * a, b = [];
      s += R(3, H * .20, g, 1.2, "#7a7c81");
      [.18, .235, .29, .345].forEach(a => b.push([X(a), g * .035, ""]));
      b.push([X(.40), g * .20, ""]);
      [.635, .69, .745, .80].forEach(a => b.push([X(a), g * .035, ""]));
      s += R(X(.485), H * .10 - 5, g * .03, 1.4, "#4c4d52", .7);
      s += leds(I, o, H * .10, b, 4, [0, l.grid, l.backup, 0, 0, l.solar, l.wifi, 0, 0], 1.8, 0);
      s += logo(X(.5), H * .91, 8, "#b4b4b8", 1);
      return s;
    }, o);
  }

  /* ---------- V6000 (фото: v6000/marstekenergy-2.jpg) ----------
     0,44 : 1, черный прямоугольник почти без скруглений, маленький экран на 5–9 % (круг 100 % и 4 значения), MARSTEK на 86 %, серебристые винтовые опоры. */
  function v6000(o) {
    const W = 200, H = 438;
    return wrap(W, H + 14, "V6000", I => {
      let s = shadow(I, W / 2, H + 14, W / 2);
      [6, W - 18].forEach(x => { s += R(x + 4, H, 4, 8, "#9a9ca1") + R(x, H + 8, 12, 4, "#b8babe", 1.5); });
      s += R(0, 0, W, H, "#121315", 2) + R(0, 0, W, H, I.g, 2, ' opacity=".6"');
      s += R(64, 20, 72, 22, "#0a0a0b", 2) + R(66, 22, 68, 18, "#101113", 1.5);
      s += '<circle cx="100" cy="31" r="7" fill="none" stroke="#d8d9dc" stroke-width=".8"/>' + T(100, 32.8, 4.6, "100", "#e8e9ec");
      [[70, 26], [70, 34], [113, 26], [113, 34]].forEach(([x, y]) => { s += R(x, y, 16, 4, "#3a3b3f", .8) + R(x + 1, y + 1, 9, 2, "#c9cacd", .5); });
      s += T(76, 18, 3, "MARSTEK", "#a0a0a4", ' font-weight="700"');
      s += logo(100, 377, 9, "#cfcfd3", 1.4);
      return s;
    }, o);
  }

  /* ---------- MARS I SE (фото: mars-i-se/marstekenergy-2.jpg) ----------
     0,47 : 1, скругленный черный корпус (верх ~12 %), 5 точек + BATTERY + 5 точек на 6 %, шов на 11 %, светлая полоса блика слева, MARSTEK на 89 %. */
  function marsSE(o) {
    const W = 210, H = 450, l = litOf(o);
    return wrap(W, H + 12, "MARS I SE", I => {
      let s = shadow(I, W / 2, H + 12, W / 2);
      s += pad(W * .17, H - 4, 16, 16) + pad(W * .78, H - 4, 16, 16);
      s += R(W - 2, H * .4, 4, 12, "#202124", 1.5);
      s += R(0, 0, W, H, I.g, 26);
      s += '<path d="M26 0H' + f(W * .48) + 'L' + f(W * .52) + ' ' + H + 'H24a24 24 0 0 1 -24 -24V26A26 26 0 0 1 26 0z" fill="#fff" opacity=".06"/>';
      s += R(0, 47, W, 1.1, "#76787d");
      const b = [];
      [.17, .21, .25, .29, .33].forEach(a => b.push([W * a, 3, ""]));
      b.push([W * .38, W * .2, ""]);
      [.62, .66, .70, .74, .78].forEach(a => b.push([W * a, 3, ""]));
      s += leds(I, o, 25, b, 5, [0, l.grid, l.backup, 0, 0, 0, l.solar, l.wifi, 0, 0, 0], 1.4, 0);
      s += logo(W / 2, 402, 8, "#b6b6ba", 1.2);
      return s;
    }, o);
  }

  /* ---------- MARS I PLUS (фото: mars-i-plus/marstekenergy-1.jpg) ----------
     0,5 : 1, черный прямоугольник, экран 40 % ширины на 5–17 %, MARSTEK на 31 %, швы на 38 % и 68 %, «5120» на модулях батарей. */
  function marsPlus(o) {
    const W = 200, H = 402;
    return wrap(W, H + 8, "MARS I PLUS", I => {
      let s = shadow(I, W / 2, H + 8, W / 2);
      s += pad(10, H - 2, 8, 9) + pad(W - 18, H - 2, 8, 9);
      s += R(W - 1, 10, 4, 12, "#1c1d20", 1);
      s += R(0, 0, W, H, I.g, 1.5);
      s += '<path d="M0 0H' + f(W * .58) + 'L' + f(W * .45) + ' ' + H + 'H0z" fill="#fff" opacity=".04"/>';
      s += R(60, 20, 80, 48, "#2a2b2e", 2) + R(62, 22, 76, 44, "#08090a", 1.5);
      s += '<circle cx="100" cy="40" r="9" fill="none" stroke="#3aa9d6" stroke-width="1.2"/>' + T(100, 42, 5, "11.25", "#d8d9dc");
      [[66, 27], [66, 37], [66, 47], [118, 27], [118, 37], [118, 47]].forEach(([x, y]) => { s += R(x, y, 15, 5, "#1b1c1f", .8) + R(x + 1, y + 1.5, 9, 2, "#9fa1a5", .5); });
      s += R(66, 57, 68, 5, "#16171a", .8);
      s += logo(100, 129, 9.5, "#d4d4d8", 1.6);
      s += R(0, 154, W, 1.1, "#2c2d31") + R(0, 274, W, 1.1, "#2c2d31");
      s += T(100, 254, 12, "5120", "#b8b9bc", ' font-weight="300"') + T(100, 380, 12, "5120", "#b8b9bc", ' font-weight="300"');
      return s;
    }, o);
  }

  /* ---------- Saturn B2500-D (фото: b2500-d/marstek-1.png, marstekenergy-1.jpg) ----------
     0,69 : 1, серый корпус-«капсула» со скруглением ~20 %, внутри темная панель с вертикальной решеткой,
     по центру шов с зеленой полоской (26–48 % высоты), серая табличка MARSTEK на 72 %, светлая нижняя кромка. */
  function b2500(o) {
    const W = 240, H = 350;
    return wrap(W, H + 6, "Saturn B2500-D", I => {
      let s = shadow(I, W / 2, H + 6, W / 2);
      s += pad(40, H - 2, 18, 6) + pad(W - 58, H - 2, 18, 6);
      s += R(0, 0, W, H, I.gm, 46);
      s += R(13, 15, W - 26, H - 30, "#26282b", 36);
      let gr = "";
      for (let x = 30; x < W - 30; x += 4.4) gr += R(x, 30, 1.6, H - 72, "#17181a");
      s += '<g opacity=".95">' + gr + '</g>';
      s += R(W / 2 - 1.2, 22, 2.4, H - 48, "#3d3f43", 1.2);
      s += R(W / 2 - 1.6, H * .26, 3.2, H * .22, "#3ddc84", 1.6, I.glow);
      s += R(26, H - 44, W - 52, 14, "#6b6d72", 7) + R(26, H - 44, W - 52, 2, "#8a8c90", 1);
      s += R(W / 2 - 22, H * .70, 44, 11, "#6a6c70", 1.5) + T(W / 2, H * .70 + 8, 6.4, "MARSTEK", "#3b3c40", ' font-weight="700" letter-spacing=".6"');
      return s;
    }, o);
  }

  /* ---------- Jupiter C Plus (фото: jupiter-c-plus/marstek-5.png) ----------
     1,86 : 1, серый алюминиевый корпус, по центру сенсорный экран в темной рамке (24–80 % высоты), белый MARSTEK внизу, 4 черные ножки. */
  function jupiterCPlus(o) {
    const W = 410, H = 220;
    return wrap(W, H + 34, "Jupiter C Plus", I => {
      let s = shadow(I, W / 2, H + 36, W / 2);
      s += leg(I, 14, H, 18, 13, 34) + leg(I, W - 14, H, 18, 13, 34);
      s += R(0, 0, W, H, I.al, 6) + R(0, 0, W, 2, "#b3b5b9", 1);
      s += R(W * .43, H * .24, W * .14, H * .56, "#3b3d41", 7) + R(W * .43 + 6, H * .24 + 8, W * .14 - 12, H * .56 - 16, "#07080a", 3);
      const sx = W * .43 + 9, sw = W * .14 - 18;
      s += T(W / 2, H * .24 + 17, 4.4, "MARSTEK", "#e2e3e6", ' font-weight="700"');
      [0, 1, 2, 3].forEach(i => { s += R(sx, H * .24 + 22 + i * 18, sw, 14, "#14161a", 1.5) + R(sx + sw - 16, H * .24 + 27 + i * 18, 13, 3, "#3ab7d8", 1); });
      s += '<circle cx="' + f(sx + sw - 10) + '" cy="' + f(H * .24 + 100) + '" r="7" fill="none" stroke="#3ab7d8" stroke-width="1.4"/>';
      s += logo(W / 2, H * .94, 14, "#f2f2f4", 2);
      return s;
    }, o);
  }

  /* ---------- Jupiter C / E (фото: jupiter-c-e/marstekenergy-1.jpg) ----------
     0,55 : 1, графитовый корпус; левая полоса 28 %: сенсорный экран сверху (2–33 %) и перфорация ниже; справа черная панель с MARSTEK вертикально у правого края. */
  function jupiterCE(o) {
    const W = 200, H = 360, c = 56;
    return wrap(W, H + 6, "Jupiter C / E", I => {
      let s = shadow(I, W / 2, H + 6, W / 2);
      s += pad(14, H - 2, 14, 6) + pad(W - 28, H - 2, 14, 6);
      s += R(0, 0, W, H, "#2c2d31", 10);
      s += R(c, 0, W - c - 6, H, "#111214", 2);
      s += R(5, 7, c - 10, 112, "#050607", 3) + T(c / 2, 18, 3.6, "MARSTEK", "#d0d1d4", ' font-weight="700"');
      [0, 1, 2, 3, 4].forEach(i => { s += R(9, 24 + i * 18, c - 18, 13, "#121417", 1.5) + R(c - 22, 29 + i * 18, 11, 2.6, "#38b6d6", 1); });
      let dots = "";
      for (let y = 132; y < H - 12; y += 5) for (let x = 9; x < c - 6; x += 5) dots += '<circle cx="' + (x + ((y / 5) % 2 ? 2.5 : 0)) + '" cy="' + y + '" r="1.1" fill="#141517"/>';
      s += dots;
      s += T(W - 22, H * .78, 7, "MARSTEK", "#5e5f63", ' letter-spacing="3" transform="rotate(90 ' + f(W - 22) + ' ' + f(H * .78) + ')"');
      return s;
    }, o);
  }

  /* ---------- V500 (фото: v500/marstekenergy-1.jpg, -2.jpg) ----------
     0,6 : 1, темный корпус со скруглением ~11 %, AC IN · AC OUT · BATTERY · WARN · PV · WIFI/BT на 13 %, шов на 24 %,
     диагональ: правый нижний треугольник — глянец, левый верх матовый; MARSTEK серым на 87 %. */
  function v500(o) {
    const W = 230, H = 384, l = litOf(o);
    return wrap(W, H + 6, "V500", I => {
      let s = shadow(I, W / 2, H + 6, W / 2);
      s += pad(30, H - 2, 16, 6) + pad(W - 46, H - 2, 16, 6);
      s += R(0, 0, W, H, "#2a2b2e", 26);
      s += '<path d="M' + W + ' ' + f(H * .2) + 'V' + (H - 26) + 'a26 26 0 0 1 -26 26H' + f(W * .30) + 'z" fill="#0c0c0e"/>';
      s += R(0, 92, W, 1.2, "#6e7075");
      const X = a => W * a;
      s += leds(I, o, 48, [[X(.24), W * .06, "AC IN"], [X(.33), W * .06, "AC OUT"], [X(.42), W * .2, "BATTERY"], [X(.65), W * .04, "WARN"], [X(.72), W * .04, "PV"], [X(.79), W * .05, "WIFI/BT"]], 2,
        [l.grid, l.backup, 0, 0, l.solar, l.wifi], 2, 3);
      s += logo(X(.58), 337, 10, "#6d6d72", 1.4);
      return s;
    }, o);
  }

  /* ---------- M5000 (фото: m5000/marstekenergy-3.jpg, -1.png — тележка с колесами на фото отдельная, не рисую) ----------
     ~1 : 1, графитовая рама, белая передняя крышка, экран сверху по центру, вертикальная ручка-защелка слева. */
  function m5000(o) {
    const W = 300, H = 300;
    return wrap(W, H + 6, "M5000", I => {
      let s = shadow(I, W / 2, H + 6, W / 2);
      s += R(0, 0, W, H, "#2c2d31", 12);
      s += R(14, 14, W - 28, H - 28, "#f4f4f5", 10) + R(14, 14, W - 28, H - 28, "none", 10, ' stroke="#d4d5d8" stroke-width="1.2"');
      s += R(W * .44, 30, W * .26, 34, "#1b1c1f", 3) + R(W * .44 + 3, 33, W * .26 - 6, 28, "#0a0b0c", 2);
      s += '<circle cx="' + f(W * .62) + '" cy="47" r="7" fill="none" stroke="#e05a3a" stroke-width="1.3"/>';
      s += R(W * .2, 130, 12, 46, "#c9cacd", 5) + R(W * .2 + 3, 134, 6, 38, "#e9eaec", 3);
      return s;
    }, o);
  }

  const models = [
    { key: "venus-a", name: "Venus A", draw: venusA, group: 1, src: "marstek.de/products/marstek-venus-a", fotos: ["venus-a/marstek-4.png", "../marstek-2026-12-02-vybor-A/venus-a-foto-realnoe.png", "venus-a/marstek-5.png"], cur: true },
    { key: "venus-e-pro", name: "Venus E Pro", draw: venusEPro, group: 1, src: "marstek.de/products/marstek-venus-e-pro · marstekenergy.com/products/venus-e-pro", fotos: ["venus-e-pro/marstek-3.png", "venus-e-pro/marstek-1.png", "venus-e-pro/marstekenergy-2.jpg"], note: "Спереди один в один с Venus A (ребра радиатора — только на крышке). Отличить по рисунку нельзя — только по подписи." },
    { key: "venus-d", name: "Venus D", draw: venusD, group: 1, src: "marstek.de/products/marstek-venus-d · marstekenergy.com/products/marstek-venus-d", fotos: ["venus-d/marstek-1.png", "venus-d/marstek-3.png", "venus-d/marstekenergy-4.webp"], note: "Нарисован сам блок; с доп. батареями снизу добавляются черные модули (фото 2–3)." },
    { key: "venus-e-3", name: "Venus E Gen 3.0", draw: venusE3, was: venusE3old, group: 1, src: "marstekenergy.com/products/marstek-venus-e-gen-3 · marstek.de/products/venus-e-3", fotos: ["venus-e-3/marstek-1.png", "venus-e-3/marstekenergy-1.jpg", "venus-e-3/marstekenergy-2.jpg"], note: "Перерисовано 02.12: серебристая колонна с окошком и розеткой — боковая стенка (фото в 3/4), на лице ее нет. Лицо 480 × 624 мм (marstek.de). В «было» колонна стояла на лице — неверно." },
    { key: "venus-c-e", name: "Venus C / Venus E (Gen 2)", draw: venusCE, group: 1, src: "marstekenergy.com/pages/venus-c-e", fotos: ["venus-c-e/big-18_6bf079f0-a944-465b-92cd-6bc95b9115dc.jpg", "venus-c-e/gen2-na-stene.jpg", "venus-c-e/big-17_d3aa1f4b-7ab1-4c42-984d-85227921aa7b.jpg"], note: "Venus C и Venus E Gen 2 выглядят одинаково (C меньше: 450×550 мм против 520×640). В магазине их уже нет — фото со страницы-описания." },
    { key: "venus-e-4", name: "Venus E 4.0", draw: venusE4, group: 1, src: "marstekenergy.com/products/marstek-venus-e-4-0", fotos: ["venus-e-4/marstekenergy-4.jpg", "venus-e-4/marstekenergy-1.jpg", "venus-e-4/marstekenergy-6.jpg"] },
    { key: "venus-e-mini", name: "Venus E Mini", draw: venusEMini, group: 1, src: "marstekenergy.com/products/marstek-venus-e-mini · marstek.de/products/marstek-venus-e-mini", fotos: ["venus-e-mini/marstekenergy-2.jpg", "venus-e-mini/marstek-2.png", "venus-e-mini/marstekenergy-5.jpg"] },
    { key: "venus-e-max", name: "Venus E Max", draw: venusEMax, group: 1, src: "marstekenergy.com/products/marstek-venus-max", fotos: ["venus-e-max/marstekenergy-4.jpg", "venus-e-max/marstekenergy-1.jpg", "venus-e-max/marstekenergy-6.jpg"] },
    { key: "venus-g", name: "Venus G", draw: venusG, group: 2, src: "marstekenergy.com/products/marstek-venus-g", fotos: ["venus-g/marstekenergy-3.jpg", "venus-g/marstekenergy-2.jpg", "venus-g/marstekenergy-1.jpg"], note: "Подписи под индикаторами на фото не читаются — нарисованы без подписей." },
    { key: "venus-x", name: "Venus X", draw: venusX, was: venusXold, group: 2, src: "marstekenergy.com/products/marstek-venus-x", fotos: ["venus-x/marstekenergy-5.jpg", "venus-x/marstekenergy-1.jpg", "venus-x/marstekenergy-4.jpg"], note: "Перерисовано 02.12 по фото почти анфас (на стене): серебро с разъемами — боковая стенка. Пропорции 500 × 1127 мм — габарит из сравнения balkonstrom.com (на сайте Marstek нет), фото анфас дает 0,42 — сходится. Ножек на этом фото не видно, взял с фото 2." },
    { key: "v6000", name: "V6000", draw: v6000, group: 2, src: "marstekenergy.com/products/marstek-v6000", fotos: ["v6000/marstekenergy-2.jpg", "v6000/marstekenergy-1.jpg", "v6000/marstekenergy-6.jpg"] },
    { key: "mars-i-se", name: "MARS I SE", draw: marsSE, group: 2, src: "marstekenergy.com/products/marstek-mars-i-se", fotos: ["mars-i-se/marstekenergy-2.jpg", "mars-i-se/marstekenergy-1.jpg", "mars-i-se/marstekenergy-3.jpg"] },
    { key: "mars-i-plus", name: "MARS I PLUS", draw: marsPlus, group: 2, src: "marstekenergy.com/products/marstek-mars-i-plus-single-phase", fotos: ["mars-i-plus/marstekenergy-1.jpg", "mars-i-plus/marstekenergy-2.jpg", "mars-i-plus/marstekenergy-4.jpg"] },
    { key: "b2500-d", name: "Saturn B2500-D", draw: b2500, group: 2, src: "marstekenergy.com/products/marstek-b2500-micro-energy-storage-system · marstek.de/products/saturn-b2500-d", fotos: ["b2500-d/marstek-1.png", "b2500-d/marstekenergy-1.jpg", "b2500-d/marstek-3.png"] },
    { key: "jupiter-c-plus", name: "Jupiter C Plus", draw: jupiterCPlus, group: 2, src: "marstekenergy.com/products/marstek-jupiter-c-plus-all-in-one · marstek.de/products/jupiter-c-plus", fotos: ["jupiter-c-plus/marstek-5.png", "jupiter-c-plus/marstek-6.png", "jupiter-c-plus/marstekenergy-6.jpg"] },
    { key: "jupiter-c-e", name: "Jupiter C / E", draw: jupiterCE, group: 2, src: "marstekenergy.com/products/marstek-jupiter-all-in-one-balcony-energy-storage-system", fotos: ["jupiter-c-e/marstekenergy-1.jpg", "jupiter-c-e/marstekenergy-2.jpg", "jupiter-c-e/marstekenergy-4.jpg"], note: "Строго спереди фото нет — ширина передней стенки прикинута по фото под углом." },
    { key: "v500", name: "Solar Generator V500", draw: v500, group: 3, src: "marstekenergy.com/products/marstek-solar-generator-v500", fotos: ["v500/marstekenergy-1.jpg", "v500/marstekenergy-2.jpg", "v500/marstekenergy-5.jpg"] },
    { key: "m5000", name: "Solar Generator M5000", draw: m5000, group: 3, src: "marstekenergy.com/products/m5000", fotos: ["m5000/marstekenergy-3.jpg", "m5000/marstekenergy-1.png", "m5000/marstekenergy-6.jpg"], note: "Рисую саму станцию без тележки с колесами. Строго спереди фото нет — самый неточный рисунок из всех." },
  ];
  const byKey = {};
  models.forEach(m => byKey[m.key] = m);
  const st0 = o => Object.assign({ soc: 67, status: "discharging", backup: 218, grid: 0, solar: 0, online: true }, o || {});
  return { models, was: (key, o) => byKey[key].was(st0(o)), draw: (key, o) => byKey[key].draw(Object.assign({ soc: 67, status: "discharging", backup: 218, grid: 0, solar: 0, online: true }, o || {})) };
})();
