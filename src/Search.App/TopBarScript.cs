namespace Search.App;

/// <summary>
/// The frosted strip over the top of the page. The app can't blur a page from outside, because the page is a window of
/// its own, so the strip is drawn inside the page: a closed shadow root at the top of the top document, a stack of
/// backdrop blurs whose bottom edge fades out instead of ending on a line. The page's scrolling moves it from
/// full (56px) to minimised (34px, a shorter soft edge), eased each frame. Scrolling up brings it back, and so does the
/// pointer at the top edge. The address pill and its buttons are the app's own (a popup over the page, see
/// MainWindow.TopBar), so a page can't draw a false address in their place: the page only reports how far the bar is
/// minimised ({type:'topbar', p}), and the app tells it when to show the strip and in which look ({type:'topbar.state'}).
/// Values are the ones the user tuned in the prototype (issue #43).
/// </summary>
static class TopBarScript
{
    public const double Strip = 56, Mini = 34, PillWidth = 380, PillMin = 200, Compact = .75;

    public const string Source = """
    (() => {
      if (window.top !== window || document.__searchTopBar) return;
      document.__searchTopBar = true;
      const STRIP = 56, MINI = 34, FEATHER = 26, MINI_FEATHER = .4, BLUR = 18, SAT = 180, TINT = .55;
      const DISTANCE = 220, EASE = .24, SETTLE = 160, NEAR = 14;
      const post = m => { try { chrome.webview.postMessage(m); } catch {} };
      const host = document.createElement('search-topbar');
      host.style.cssText = 'all: initial; position: fixed; left: 0; right: 0; top: 0; height: 0; pointer-events: none; z-index: 2147483646; display: block;';
      const root = host.attachShadow({ mode: 'closed' });
      const sheet = new CSSStyleSheet();
      let layers = '';
      for (let k = 1; k <= 5; k++) {
        const f = Math.pow(2, k - 5), a = k / 5;
        layers += `.l${k} { backdrop-filter: blur(calc(var(--blur) * ${f}))${k === 1 ? ' saturate(var(--sat))' : ''};
          mask-image: linear-gradient(to bottom, #000 0, #000 calc(100% - var(--feather) * ${(a + .2).toFixed(2)}), transparent calc(100% - var(--feather) * ${Math.max(a - .2, 0).toFixed(2)})); }\n`;
      }
      sheet.replaceSync(`
        :host { --blur: ${BLUR}px; --sat: ${SAT}%; --feather: ${FEATHER}px; --tint: 255,255,255; }
        .frost { position: fixed; left: 0; right: 0; top: 0; height: calc(${STRIP}px + var(--feather)); opacity: 0; transition: opacity .2s ease; will-change: transform; }
        .frost.on { opacity: 1; }
        .l { position: absolute; inset: 0; }
        ${layers}
        .tint { background: linear-gradient(to bottom, rgba(var(--tint), ${TINT}) 0, rgba(var(--tint), ${TINT * .8}) calc(100% - var(--feather)), rgba(var(--tint), 0) 100%); }
        @media print { :host { display: none !important; } }
      `);
      root.adoptedStyleSheets = [sheet];
      const frost = document.createElement('div');
      frost.className = 'frost';
      for (const c of ['l1', 'l2', 'l3', 'l4', 'l5', 'tint']) { const d = document.createElement('div'); d.className = 'l ' + c; frost.appendChild(d); }
      root.appendChild(frost);

      let on = false, p = 0, tp = 0, raf = 0, sent = -1, hovering = false, held = false, dir = 0, settleT = 0;
      const last = new WeakMap();
      const reduce = matchMedia('(prefers-reduced-motion: reduce)');
      const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
      const paint = () => {
        const lift = (STRIP - MINI) * p;
        host.style.setProperty('--feather', (FEATHER * (1 - (1 - MINI_FEATHER) * p)) + 'px');
        frost.style.transform = `translateY(${-lift}px)`;
        if (Math.abs(p - sent) > .002 || (p !== sent && (p === 0 || p === 1))) { sent = p; post({ type: 'topbar', p: Math.round(p * 1000) / 1000 }); }
      };
      const goal = () => (hovering || held) ? 0 : tp;
      const tick = () => {
        const g = goal();
        p = reduce.matches ? g : p + (g - p) * EASE;
        if (Math.abs(g - p) < .002) p = g;
        paint();
        raf = p === g ? 0 : requestAnimationFrame(tick);
      };
      const go = () => { if (!raf) raf = requestAnimationFrame(tick); };

      // Any box that scrolls most of the window counts (mail and chat apps scroll a box, not the document); small ones don't.
      addEventListener('scroll', e => {
        const el = e.target === document ? (document.scrollingElement || document.documentElement) : e.target;
        if (!(el instanceof Element)) return;
        if (el !== document.scrollingElement && el !== document.documentElement && el !== document.body && el.clientHeight < innerHeight * .5) return;
        const y = el.scrollTop, before = last.has(el) ? last.get(el) : y, dy = y - before;
        last.set(el, y);
        if (dy) dir = Math.sign(dy);
        if (y <= 0) { tp = 0; go(); return; }
        tp = clamp(tp + dy / DISTANCE, 0, 1);
        clearTimeout(settleT);
        settleT = setTimeout(() => { if (tp > 0 && tp < 1) { tp = dir < 0 ? 0 : 1; go(); } }, SETTLE);
        go();
      }, { capture: true, passive: true });

      addEventListener('mousemove', e => {
        const near = e.clientY < NEAR, away = e.clientY > STRIP + 24;
        if (near && !hovering) { hovering = true; go(); }
        else if (away && hovering) { hovering = false; go(); }
      }, { capture: true, passive: true });
      document.addEventListener('fullscreenchange', () => frost.classList.toggle('on', on && !document.fullscreenElement));

      try {
        chrome.webview.addEventListener('message', e => {
          const m = e.data;
          if (!m || m.type !== 'topbar.state') return;
          on = !!m.on;
          held = !!m.held;
          host.style.setProperty('--tint', m.dark ? '28,28,28' : '255,255,255');
          frost.classList.toggle('on', on && !document.fullscreenElement);
          if (!on) { tp = 0; p = 0; sent = -1; }
          sent = -1;
          go(); paint();
        });
      } catch { return; }

      const mount = () => { (document.documentElement || document).appendChild(host); post({ type: 'topbar.hello' }); };
      if (document.documentElement) mount(); else document.addEventListener('DOMContentLoaded', mount, { once: true });
      // Some pages rebuild <html>'s children; keep the strip in place.
      new MutationObserver(() => { if (document.documentElement && host.parentNode !== document.documentElement) document.documentElement.appendChild(host); })
        .observe(document, { childList: true, subtree: false });
    })();
    """;
}
