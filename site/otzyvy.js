/* «Відгуки»: reads approved reviews from the Worker, sends a new one with a Turnstile token (invisible).
   RVC (texts + api + sitekey + lang) is set by sobrat.py. Everything from the server is shown as text, never as HTML. */
(() => {
  const C = RVC, root = document.getElementById("reviews");
  if (!root) return;
  if (!C.api) { root.hidden = true; const h = document.querySelector(".hrate"); if (h) h.hidden = true; return; }
  const $ = s => root.querySelector(s);
  const form = $(".rvf"), pick = $(".rvpick"), ta = form.elements.text, msg = $(".rvmsg"), btn = form.querySelector('button[type="submit"]');
  const nf = new Intl.NumberFormat(C.lang, { minimumFractionDigits: 1, maximumFractionDigits: 1 });
  const pr = new Intl.PluralRules(C.lang);
  const df = new Intl.DateTimeFormat(C.lang, { day: "numeric", month: "long", year: "numeric" });
  const STAR = root.querySelector(".rvpick svg").outerHTML;
  const store = { get(k) { try { return localStorage.getItem(k); } catch (e) { return null; } }, set(k, v) { try { localStorage.setItem(k, v); } catch (e) {} } };
  const word = n => C.count[pr.select(n)] || C.count.other;

  // stars bar: grey row + clipped yellow row
  function starsEl(v) {
    const s = document.createElement("span"); s.className = "stars"; s.setAttribute("aria-hidden", "true");
    s.innerHTML = STAR.repeat(5) + '<span class="on">' + STAR.repeat(5) + "</span>";
    s.lastChild.style.width = (v / 5 * 100) + "%";
    return s;
  }

  // ---------- list + average ----------
  let all = [], shown = 0;
  function card(r) {
    const a = document.createElement("article"); a.className = "rvi";
    const h = document.createElement("div"); h.className = "rvh";
    const st = starsEl(r.stars); st.setAttribute("aria-hidden", "false"); st.setAttribute("role", "img"); st.setAttribute("aria-label", C.star_n[r.stars - 1]);
    const b = document.createElement("b"); b.textContent = r.name || C.anon;
    const d = document.createElement("span"); d.className = "rvd";
    let ds = r.date; try { ds = df.format(new Date(r.date + "T12:00:00Z")); } catch (e) {}
    d.textContent = ds + (r.lang && r.lang !== C.lang ? " · " + (C.short[r.lang] || r.lang.toUpperCase()) : "");
    h.append(st, b, d);
    a.append(h);
    if (r.text) { const p = document.createElement("p"); p.textContent = r.text; a.append(p); }
    return a;
  }
  function more() {
    const L = $(".rvlist");
    all.slice(shown, shown + 6).forEach(r => L.append(card(r)));
    shown = Math.min(all.length, shown + 6);
    $(".rvmw").hidden = shown >= all.length;
  }
  $(".rvmore").addEventListener("click", more);
  // rating line under the download buttons (hero): stars + average + count, or «leave the first review»
  const hr = document.querySelector(".hrate");
  function hero(d) {
    if (!hr) return;
    if (d && d.count) {
      hr.querySelector(".stars .on").style.width = (d.avg / 5 * 100) + "%";
      hr.querySelector(".hr-n").textContent = nf.format(d.avg);
      hr.querySelector(".hr-c").textContent = d.count + " " + word(d.count);
      hr.setAttribute("aria-label", nf.format(d.avg) + " " + C.of5 + " · " + d.count + " " + word(d.count));
    } else {
      hr.classList.add("first");
      hr.querySelector(".hr-c").textContent = d ? C.first : C.nav;
    }
    hr.classList.add("on");
  }
  function summary(d) {
    const cnt = $(".rvcnt");
    hero(d);
    if (!d.count) return;
    $(".rvavg").textContent = nf.format(d.avg);
    $(".rvs .stars .on").style.width = (d.avg / 5 * 100) + "%";
    cnt.className = "rvcnt"; cnt.textContent = d.count + " " + word(d.count);
    const max = Math.max(...d.dist, 1);
    for (let i = 1; i <= 5; i++) {
      root.querySelector('[data-bar="' + i + '"]').style.width = (d.dist[i - 1] / max * 100) + "%";
      root.querySelector('[data-n="' + i + '"]').textContent = d.dist[i - 1];
    }
    // schema.org: rating only when there are approved reviews
    const ld = document.querySelector('script[type="application/ld+json"]');
    if (ld) try {
      const j = JSON.parse(ld.textContent);
      j.aggregateRating = { "@type": "AggregateRating", ratingValue: d.avg, ratingCount: d.count, bestRating: 5, worstRating: 1 };
      ld.textContent = JSON.stringify(j);
    } catch (e) {}
  }
  fetch(C.api + "/api/reviews").then(r => r.ok ? r.json() : Promise.reject(r.status)).then(d => {
    summary(d); all = d.items || []; more();
  }).catch(() => { hero(null); const c = $(".rvcnt"); c.className = "rvcnt"; c.textContent = C.load_err; });

  const say = (t, cls) => { msg.textContent = t; msg.className = "rvmsg" + (cls ? " " + cls : ""); };

  // ---------- star picker ----------
  let val = 0;
  // hover = preview (paler), click = choice; a choice or typing clears an old error
  const clearErr = () => { if (msg.classList.contains("err")) say(""); };
  pick.addEventListener("change", e => { val = +e.target.value; pick.dataset.show = val; delete pick.dataset.hov; clearErr(); });
  pick.querySelectorAll("label").forEach((l, i) => {
    l.addEventListener("mouseenter", () => { pick.dataset.show = i + 1; if (i + 1 !== val) pick.dataset.hov = "1"; else delete pick.dataset.hov; });
  });
  pick.addEventListener("mouseleave", () => { pick.dataset.show = val; delete pick.dataset.hov; });
  // the name is required only when there is a text: the hint next to «Name» says which it is now
  const nm = form.elements.name;
  const nameHint = () => { const need = !!ta.value.trim(); $(".rvnopt").textContent = "· " + (need ? C.req : C.opt); nm.setAttribute("aria-required", need); };
  ta.addEventListener("input", () => { nameHint(); clearErr(); });
  nm.addEventListener("input", clearErr);
  nameHint();
  if (store.get("mt-rv-sent")) $(".rvagain").hidden = false;

  // ---------- Turnstile: loaded only when the person starts using the form ----------
  let tsP = null, tsId = null, tsWait = null;
  function tsLoad() {
    if (tsP) return tsP;
    tsP = new Promise((res, rej) => {
      window.mtTsReady = res;
      const s = document.createElement("script");
      s.src = "https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit&onload=mtTsReady";
      s.async = true; s.onerror = () => { tsP = null; rej(new Error("ts-load")); };
      document.head.append(s);
    }).then(() => {
      tsId = window.turnstile.render("#rv-ts", {
        sitekey: C.sitekey, action: "review", execution: "execute", appearance: "interaction-only", language: C.lang,
        callback: t => { if (tsWait) tsWait.res(t); },
        "error-callback": () => { if (tsWait) tsWait.rej(new Error("ts")); return true; },
      });
    });
    return tsP;
  }
  form.addEventListener("focusin", () => { tsLoad().catch(() => {}); }, { once: true });
  form.addEventListener("pointerdown", () => { tsLoad().catch(() => {}); }, { once: true });
  async function token() {
    await tsLoad();
    return new Promise((res, rej) => {
      const t = setTimeout(() => rej(new Error("ts-timeout")), 45000);
      tsWait = { res: v => { clearTimeout(t); res(v); }, rej: e => { clearTimeout(t); rej(e); } };
      window.turnstile.reset(tsId);
      window.turnstile.execute(tsId);
    });
  }
  function device() {
    let d = store.get("mt-rv-dev");
    if (!d) { d = (crypto.randomUUID ? crypto.randomUUID() : Array.from(crypto.getRandomValues(new Uint8Array(16)), b => b.toString(16).padStart(2, "0")).join("")); store.set("mt-rv-dev", d); }
    return d;
  }

  // ---------- send ----------
  form.addEventListener("submit", async e => {
    e.preventDefault();
    if (!val) return say(C.e_stars, "err");
    const text = ta.value.trim();
    if (text && [...text].length < 5) { ta.focus(); return say(C.e_text, "err"); }
    if (text && !nm.value.trim()) { nm.focus(); return say(C.e_name, "err"); }
    btn.disabled = true; btn.textContent = C.sending; say("");
    try {
      let tk;
      try { tk = await token(); } catch (x) { return say(C.e_captcha, "err"); }
      let r;
      try {
        r = await fetch(C.api + "/api/reviews", { method: "POST", headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ stars: val, text: ta.value, name: form.elements.name.value, website: form.elements.website.value, lang: C.lang, device: device(), token: tk }) });
      } catch (x) { return say(C.e_net, "err"); }
      const j = await r.json().catch(() => ({}));
      if (r.ok && j.ok) {
        say(j.replaced ? C.ok_rep : C.ok_new, "ok");
        store.set("mt-rv-sent", "1");
        form.reset(); val = 0; pick.dataset.show = 0; nameHint(); $(".rvagain").hidden = true;
      } else say({ captcha: C.e_captcha, rate: C.e_rate, text: C.e_text, name: C.e_name, stars: C.e_stars }[j.error] || C.e_net, "err");
    } finally { btn.disabled = false; btn.textContent = C.send; }
  });
})();
