/* Download counter: sum of download_count over all files of all GitHub releases, read in the browser.
   No answer (60 requests per hour per IP, offline) -> the last value from localStorage, or the block stays hidden. */
(() => {
  const el = document.querySelector(".hdl");
  if (!el) return;
  const pr = new Intl.PluralRules(DLC.lang), nf = new Intl.NumberFormat(DLC.lang), KEY = "mt-dl-count";
  function show(n) {
    if (!Number.isInteger(n) || n < 1) return;
    el.querySelector(".hdl-n").textContent = nf.format(n);
    el.querySelector(".hdl-w").textContent = DLC.words[pr.select(n)] || DLC.words.other;
    el.classList.add("on");
  }
  try { show(Number(localStorage.getItem(KEY))); } catch (e) {}
  const page = (p, sum) => fetch(DLC.url + "?per_page=100&page=" + p, { headers: { Accept: "application/vnd.github+json" } })
    .then(r => r.ok ? r.json() : Promise.reject(r.status))
    .then(list => {
      for (const r of list) for (const a of r.assets) sum += a.download_count;
      return list.length === 100 ? page(p + 1, sum) : sum;
    });
  page(1, 0).then(n => { show(n); try { localStorage.setItem(KEY, n); } catch (e) {} }).catch(() => {});
})();
