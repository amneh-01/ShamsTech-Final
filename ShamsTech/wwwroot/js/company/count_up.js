/* =====================================================
   SHAMSTECH JO - NUMBER COUNTER (js/count_up.js)
   The 4 numbers in the company home cards count up from 0
   to their value when the page opens (like a counter).
   - Works with any value, keeps the thousands comma (21,400).
   - If company_home.js changes a number later, the counter
     animates from the old value to the new one.
   - Skipped when the visitor asked for reduced motion.
   ===================================================== */
(function () {
  var els = [].slice.call(document.querySelectorAll('.company-kpi-num'));
  if (!els.length) return;
  var reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  var fmt = new Intl.NumberFormat('en-US');
  var num = function (t) { return parseFloat(String(t).replace(/[^\d.]/g, '')) || 0; };

  function animate(el, from, to) {
    var start = null, dur = 1300;
    el._busy = true;
    function step(ts) {
      if (start === null) start = ts;
      var p = Math.min((ts - start) / dur, 1), e = 1 - Math.pow(1 - p, 3);          // ease-out
      el.textContent = fmt.format(Math.round(from + (to - from) * e));
      if (p < 1) requestAnimationFrame(step); else { el.textContent = fmt.format(to); el._busy = false; el._last = to; }
    }
    requestAnimationFrame(step);
  }

  function begin() {
    els.forEach(function (el) {
      var target = num(el.textContent); el._last = target;
      if (!reduce && target > 0) animate(el, 0, target);
      // a later change of the number (done by company_home.js) is animated too
      new MutationObserver(function () {
        if (el._busy) return;
        var t = num(el.textContent);
        if (t !== el._last && !reduce) { var old = el._last; el.textContent = fmt.format(old); animate(el, old, t); } else el._last = t;
      }).observe(el, { childList: true, characterData: true, subtree: true });
    });
  }
  // wait for company_home.js to put the real values, then count
  if (document.readyState === 'complete') setTimeout(begin, 100); else window.addEventListener('load', function () { setTimeout(begin, 100); });
})();
