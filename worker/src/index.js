// Marstek Tray — site reviews. Cloudflare Worker + D1.
//   GET  /api/reviews          approved reviews + average (public, CORS only for ORIGINS)
//   POST /api/reviews          new review: Turnstile token checked here, one review per device (a repeat replaces it),
//                              rate limit per IP, stays hidden until the author approves it
//   GET  /moder                moderation page; the key is in the link's #fragment, never in the page or in git
//   GET/POST /api/moder        list / approve / reject / delete (header X-Moder-Key)
// Raw IPs and device ids are never stored — only HMAC with the HASH_SALT secret.

const LANGS = ["uk", "en", "pl", "de"];
const TEXT_MIN = 5, TEXT_MAX = 1000, NAME_MAX = 40;
const RATE = [[10 * 60e3, 5], [24 * 3600e3, 20]];   // POST attempts per IP: 5 in 10 min, 20 a day
const SAME_IP_WINDOW = 24 * 3600e3;                 // a new browser on the same IP within a day replaces, not adds
const enc = new TextEncoder();

export default {
  async fetch(req, env, ctx) {
    const url = new URL(req.url);
    const p = url.pathname.replace(/\/+$/, "") || "/";
    try {
      if (p === "/api/reviews") {
        if (req.method === "OPTIONS") return preflight(req, env);
        if (req.method === "GET") return withCors(req, env, await list(env));
        if (req.method === "POST") return withCors(req, env, await submit(req, env, ctx));
        return json({ error: "method" }, 405);
      }
      if (p === "/moder") return new Response(MODER_HTML, { headers: pageHeaders("text/html; charset=utf-8") });
      if (p === "/moder.js") return new Response(MODER_JS, { headers: pageHeaders("text/javascript; charset=utf-8") });
      if (p === "/api/moder") return await moder(req, env);
      if (p === "/") return new Response("Marstek Tray reviews API\n", { headers: { "content-type": "text/plain; charset=utf-8" } });
      return json({ error: "not_found" }, 404);
    } catch (e) {
      console.log("error", e && e.stack || e);
      return withCors(req, env, json({ error: "server" }, 500));
    }
  },
};

// ---------- helpers ----------
function json(obj, status = 200, extra = {}) {
  return new Response(JSON.stringify(obj), { status, headers: { "content-type": "application/json; charset=utf-8", "cache-control": "no-store", ...extra } });
}
function origins(env) { return String(env.ORIGINS || "").split(",").map(s => s.trim()).filter(Boolean); }
function allowed(req, env) { const o = req.headers.get("Origin"); return o && origins(env).includes(o) ? o : null; }
function withCors(req, env, res) {
  const o = allowed(req, env);
  const r = new Response(res.body, res);
  r.headers.append("Vary", "Origin");
  if (o) r.headers.set("Access-Control-Allow-Origin", o);
  return r;
}
function preflight(req, env) {
  const o = allowed(req, env);
  if (!o) return new Response(null, { status: 403, headers: { Vary: "Origin" } });
  return new Response(null, { status: 204, headers: {
    "Access-Control-Allow-Origin": o, "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
    "Access-Control-Allow-Headers": "Content-Type", "Access-Control-Max-Age": "86400", Vary: "Origin" } });
}
function pageHeaders(type) {
  return { "content-type": type, "cache-control": "no-store", "x-robots-tag": "noindex, nofollow", "x-frame-options": "DENY",
    "referrer-policy": "no-referrer", "x-content-type-options": "nosniff",
    "content-security-policy": "default-src 'none'; script-src 'self'; style-src 'unsafe-inline'; connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'" };
}
async function hmac(env, s) {
  const key = await crypto.subtle.importKey("raw", enc.encode(env.HASH_SALT || ""), { name: "HMAC", hash: "SHA-256" }, false, ["sign"]);
  const sig = await crypto.subtle.sign("HMAC", key, enc.encode(s));
  return [...new Uint8Array(sig)].map(b => b.toString(16).padStart(2, "0")).join("");
}
async function sameSecret(a, b) {   // constant time
  if (!a || !b) return false;
  const [x, y] = await Promise.all([crypto.subtle.digest("SHA-256", enc.encode(a)), crypto.subtle.digest("SHA-256", enc.encode(b))]);
  return crypto.subtle.timingSafeEqual(x, y);
}
// plain text only: no HTML, no control / bidi characters, tidy spaces; the page also shows it as text
function clean(s, oneLine) {
  s = String(s == null ? "" : s).normalize("NFC");
  s = s.replace(/<[^>]*>?/g, " ");
  s = s.replace(/[\u0000-\u0008\u000B\u000C\u000E-\u001F\u007F-\u009F​-‏‪-‮⁠-⁩﻿]/g, "");
  s = s.replace(/\r\n?/g, "\n");
  if (oneLine) s = s.replace(/\s+/g, " ");
  s = s.split("\n").map(l => l.replace(/[ \t ]+/g, " ").trim()).join("\n").replace(/\n{3,}/g, "\n\n");
  return s.trim();
}
const len = s => [...s].length;
const day = ms => new Date(ms).toISOString().slice(0, 10);

// ---------- public ----------
async function list(env) {
  const { results } = await env.DB.prepare(
    "SELECT id, stars, text, name, lang, updated FROM reviews WHERE status = 'approved' ORDER BY updated DESC LIMIT 100").all();
  const st = await env.DB.prepare(
    "SELECT stars, COUNT(*) AS n FROM reviews WHERE status = 'approved' GROUP BY stars").all();
  const dist = [0, 0, 0, 0, 0];
  let n = 0, sum = 0;
  for (const r of st.results) { dist[r.stars - 1] = r.n; n += r.n; sum += r.n * r.stars; }
  return json({
    count: n, avg: n ? Math.round(sum / n * 10) / 10 : 0, dist,
    items: results.map(r => ({ id: r.id, stars: r.stars, text: r.text, name: r.name, lang: r.lang, date: day(r.updated) })),
  }, 200, { "cache-control": "public, max-age=60" });
}

async function submit(req, env, ctx) {
  if (!allowed(req, env)) return json({ error: "origin" }, 403);
  if (!(req.headers.get("content-type") || "").includes("application/json")) return json({ error: "type" }, 415);
  const raw = await req.text();
  if (raw.length > 8192) return json({ error: "too_big" }, 413);
  let b;
  try { b = JSON.parse(raw); } catch { return json({ error: "bad_json" }, 400); }
  if (!b || typeof b !== "object") return json({ error: "bad_json" }, 400);

  const now = Date.now();
  const ipRaw = req.headers.get("CF-Connecting-IP") || "0.0.0.0";
  const ip = await hmac(env, "ip:" + ipRaw);

  // rate limit per IP (attempts, before anything expensive)
  for (const [win, max] of RATE) {
    const r = await env.DB.prepare("SELECT COUNT(*) AS n FROM hits WHERE ip = ? AND ts > ?").bind(ip, now - win).first();
    if (r.n >= max) return json({ error: "rate" }, 429, { "retry-after": String(Math.ceil(win / 1000)) });
  }
  await env.DB.prepare("INSERT INTO hits (ip, ts) VALUES (?, ?)").bind(ip, now).run();
  if (Math.random() < 0.05) ctx.waitUntil(env.DB.prepare("DELETE FROM hits WHERE ts < ?").bind(now - 2 * 24 * 3600e3).run());

  // honeypot: bots fill the hidden field — answer as usual, store nothing
  if (b.website) return json({ ok: true, replaced: false });

  const stars = Number(b.stars);
  if (!Number.isInteger(stars) || stars < 1 || stars > 5) return json({ error: "stars" }, 400);
  const text = clean(b.text, false);
  // a rating alone is fine; a written text needs at least TEXT_MIN characters and a name
  if (text && (len(text) < TEXT_MIN || len(text) > TEXT_MAX)) return json({ error: "text" }, 400);
  const name = clean(b.name, true);
  if (len(name) > NAME_MAX || (text && !name)) return json({ error: "name" }, 400);
  const lang = LANGS.includes(b.lang) ? b.lang : "uk";
  const devRaw = String(b.device || "");
  if (!/^[A-Za-z0-9-]{16,64}$/.test(devRaw)) return json({ error: "device" }, 400);

  // Turnstile: a token is required and is checked here, on the server
  const token = String(b.token || "");
  if (!token || token.length > 2048) return json({ error: "captcha" }, 403);
  const fd = new FormData();
  fd.append("secret", env.TURNSTILE_SECRET || "");
  fd.append("response", token);
  fd.append("remoteip", ipRaw);
  const v = await (await fetch("https://challenges.cloudflare.com/turnstile/v0/siteverify", { method: "POST", body: fd })).json();
  if (!v.success) return json({ error: "captcha", codes: v["error-codes"] || [] }, 403);
  if (env.TURNSTILE_HOST && v.hostname !== env.TURNSTILE_HOST) return json({ error: "captcha", codes: ["hostname"] }, 403);

  // one review per device; a new browser on the same IP within a day counts as the same person
  const device = await hmac(env, "dev:" + devRaw);
  let old = await env.DB.prepare("SELECT id FROM reviews WHERE device = ? ORDER BY updated DESC LIMIT 1").bind(device).first();
  if (!old) old = await env.DB.prepare("SELECT id FROM reviews WHERE ip = ? AND updated > ? ORDER BY updated DESC LIMIT 1").bind(ip, now - SAME_IP_WINDOW).first();
  if (old) {
    await env.DB.prepare("UPDATE reviews SET device = ?, ip = ?, stars = ?, text = ?, name = ?, lang = ?, status = 'pending', updated = ?, moderated = NULL WHERE id = ?")
      .bind(device, ip, stars, text, name, lang, now, old.id).run();
    return json({ ok: true, replaced: true });
  }
  await env.DB.prepare("INSERT INTO reviews (device, ip, stars, text, name, lang, status, created, updated) VALUES (?, ?, ?, ?, ?, ?, 'pending', ?, ?)")
    .bind(device, ip, stars, text, name, lang, now, now).run();
  return json({ ok: true, replaced: false });
}

// ---------- moderation ----------
async function moder(req, env) {
  if (!env.MODER_KEY || env.MODER_KEY.length < 24) return json({ error: "not_configured" }, 503);
  if (!(await sameSecret(req.headers.get("X-Moder-Key") || "", env.MODER_KEY))) return json({ error: "key" }, 403);
  if (req.method === "GET") {
    const { results } = await env.DB.prepare(
      "SELECT id, stars, text, name, lang, status, created, updated FROM reviews ORDER BY CASE status WHEN 'pending' THEN 0 ELSE 1 END, updated DESC LIMIT 500").all();
    return json({ items: results.map(r => ({ ...r, created: day(r.created), updated: day(r.updated), edited: r.created !== r.updated })) });
  }
  if (req.method === "POST") {
    let b; try { b = await req.json(); } catch { return json({ error: "bad_json" }, 400); }
    const id = Number(b && b.id);
    if (!Number.isInteger(id)) return json({ error: "id" }, 400);
    const st = { approve: "approved", reject: "rejected" }[b.action];
    if (st) await env.DB.prepare("UPDATE reviews SET status = ?, moderated = ? WHERE id = ?").bind(st, Date.now(), id).run();
    else if (b.action === "delete") await env.DB.prepare("DELETE FROM reviews WHERE id = ?").bind(id).run();
    else return json({ error: "action" }, 400);
    return json({ ok: true });
  }
  return json({ error: "method" }, 405);
}

const MODER_HTML = `<!doctype html>
<html lang="uk"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="robots" content="noindex, nofollow"><title>Відгуки — модерація</title>
<style>
:root{--bg:#202020;--s:#2b2b2b;--s2:#2d2d2d;--line:rgba(255,255,255,.1);--t:#fff;--m:#c5c5c5;--f:#9d9d9d;--acc:#315a80;--ok:#6ccb5f;--bad:#ff99a4;--star:#ffc83d;color-scheme:dark}
*{box-sizing:border-box;margin:0;padding:0}
body{background:var(--bg);color:var(--t);font:15px/1.55 "Segoe UI",system-ui,sans-serif;padding:24px 16px 60px}
main{max-width:820px;margin:0 auto}
h1{font-size:24px;font-weight:600}
.sum{color:var(--m);margin-top:4px}
.tabs{display:flex;gap:4px;margin:20px 0 14px;flex-wrap:wrap}
.tabs button{background:var(--s2);color:var(--m);border:1px solid var(--line);border-radius:6px;padding:7px 14px;font:inherit;cursor:pointer}
.tabs button.on{background:var(--acc);color:#fff}
.r{background:var(--s);border:1px solid var(--line);border-radius:8px;padding:14px 16px;margin-top:10px}
.h{display:flex;gap:10px;align-items:center;flex-wrap:wrap;color:var(--f);font-size:13.5px}
.h .st{color:var(--star);font-size:17px;letter-spacing:1px}
.h b{color:var(--t);font-weight:600;font-size:15px}
.x{white-space:pre-wrap;word-break:break-word;margin-top:8px}
.b{display:flex;gap:8px;margin-top:12px;flex-wrap:wrap}
.b button{border:1px solid var(--line);border-radius:6px;padding:7px 14px;font:inherit;cursor:pointer;background:var(--s2);color:var(--t)}
.b .yes{background:#2f7a3a;border-color:#3d9449}
.b .no{color:var(--bad)}
.b .del{margin-left:auto;color:var(--f)}
.empty,.err{color:var(--m);padding:24px 0}
.err{color:var(--bad)}
</style></head>
<body><main><h1>Відгуки — модерація</h1><p class="sum" id="sum"></p>
<div class="tabs" id="tabs"></div><div id="list"><p class="empty">Завантаження…</p></div></main>
<script src="moder.js"></script></body></html>`;

const MODER_JS = `(() => {
const KEY = decodeURIComponent(location.hash.slice(1));
const NAMES = { pending: "Нові", approved: "Опубліковані", rejected: "Відхилені" };
let items = [], tab = "pending";
const $ = id => document.getElementById(id);
const el = (t, cls, txt) => { const e = document.createElement(t); if (cls) e.className = cls; if (txt != null) e.textContent = txt; return e; };
async function api(method, body) {
  const r = await fetch("api/moder", { method, headers: { "X-Moder-Key": KEY, "Content-Type": "application/json" }, body: body ? JSON.stringify(body) : undefined });
  if (r.status === 403) throw new Error("Неправильне посилання (ключ не підходить).");
  if (!r.ok) throw new Error("Помилка сервера " + r.status);
  return r.json();
}
async function load() {
  try { items = (await api("GET")).items; draw(); }
  catch (e) { $("list").replaceChildren(el("p", "err", e.message)); }
}
function draw() {
  const ap = items.filter(i => i.status === "approved");
  const avg = ap.length ? (ap.reduce((s, i) => s + i.stars, 0) / ap.length).toFixed(1) : "—";
  $("sum").textContent = "На сайті: " + ap.length + " · середня " + avg;
  const tabs = $("tabs"); tabs.replaceChildren();
  for (const k of ["pending", "approved", "rejected"]) {
    const b = el("button", k === tab ? "on" : "", NAMES[k] + " (" + items.filter(i => i.status === k).length + ")");
    b.onclick = () => { tab = k; draw(); }; tabs.append(b);
  }
  const L = $("list"); L.replaceChildren();
  const rows = items.filter(i => i.status === tab);
  if (!rows.length) L.append(el("p", "empty", tab === "pending" ? "Нових відгуків немає." : "Порожньо."));
  for (const i of rows) {
    const r = el("div", "r");
    const h = el("div", "h");
    h.append(el("span", "st", "★".repeat(i.stars) + "☆".repeat(5 - i.stars)), el("b", "", i.name || "Анонімний користувач"),
      el("span", "", i.lang.toUpperCase() + " · " + i.updated + (i.edited ? " · змінений (перший " + i.created + ")" : "")));
    const b = el("div", "b");
    const act = (label, cls, action, ask) => { const x = el("button", cls, label); x.onclick = async () => {
      if (ask && !confirm(ask)) return;
      x.disabled = true;
      try { await api("POST", { id: i.id, action }); await load(); } catch (e) { alert(e.message); x.disabled = false; } }; b.append(x); };
    if (i.status !== "approved") act("Опублікувати", "yes", "approve");
    if (i.status !== "rejected") act(i.status === "approved" ? "Зняти з сайту" : "Відхилити", "no", "reject");
    act("Видалити зовсім", "del", "delete", "Видалити відгук назавжди? Тоді ця людина зможе написати новий.");
    r.append(h, el("p", "x", i.text || "(тільки оцінка, без тексту)"), b); L.append(r);
  }
}
if (!KEY) $("list").replaceChildren(el("p", "err", "Відкрий сторінку за секретним посиланням."));
else load();
})();`;
