// The page side of search-cli (docs/CLI.md): reads the page as a list of roles and names with refs
// (@eN), finds elements for actions, and reports where to click. Installed on demand by Search
// under a key that changes every run; it holds no secrets, and a page that finds it learns only
// which elements an agent was shown.
(function (KEY, START) {
  if (window[KEY]) return window[KEY];
  const A = { next: START, first: START, doc: Math.random().toString(36).slice(2, 10) };
  const byRef = new Map();      // number -> WeakRef(element)
  const refOf = new WeakMap();  // element -> number

  const INTERACTIVE = new Set(['button', 'link', 'textbox', 'searchbox', 'checkbox', 'radio', 'combobox', 'listbox', 'option',
    'menuitem', 'menuitemcheckbox', 'menuitemradio', 'tab', 'switch', 'slider', 'spinbutton', 'treeitem', 'gridcell']);
  const STRUCTURE = new Set(['heading', 'navigation', 'main', 'banner', 'contentinfo', 'complementary', 'form', 'dialog', 'alertdialog',
    'region', 'list', 'listitem', 'table', 'row', 'cell', 'columnheader', 'rowheader', 'img', 'paragraph', 'alert', 'status', 'iframe', 'group', 'search', 'article']);

  function norm(s) { return (s || '').replace(/\s+/g, ' ').trim(); }
  function clip(s, n) { s = norm(s); return s.length > n ? s.slice(0, n) + '…' : s; }

  function role(el) {
    const r = (el.getAttribute('role') || '').trim().split(/\s+/)[0];
    if (r && r !== 'presentation' && r !== 'none') return r;
    const tag = el.localName;
    switch (tag) {
      case 'a': case 'area': return el.hasAttribute('href') ? 'link' : '';
      case 'button': case 'summary': return 'button';
      case 'select': return el.multiple || el.size > 1 ? 'listbox' : 'combobox';
      case 'option': return 'option';
      case 'textarea': return 'textbox';
      case 'img': return el.getAttribute('alt') === '' ? '' : 'img';
      case 'h1': case 'h2': case 'h3': case 'h4': case 'h5': case 'h6': return 'heading';
      case 'nav': return 'navigation';
      case 'main': return 'main';
      case 'header': return el.closest('article,section,aside,main,nav') ? '' : 'banner';
      case 'footer': return el.closest('article,section,aside,main,nav') ? '' : 'contentinfo';
      case 'aside': return 'complementary';
      case 'form': return labelled(el) ? 'form' : '';
      case 'section': return labelled(el) ? 'region' : '';
      case 'dialog': return 'dialog';
      case 'ul': case 'ol': return 'list';
      case 'li': return 'listitem';
      case 'table': return 'table';
      case 'tr': return 'row';
      case 'td': return 'cell';
      case 'th': return 'columnheader';
      case 'p': return 'paragraph';
      case 'iframe': return 'iframe';
      case 'progress': return 'progressbar';
      case 'article': return 'article';
      case 'input': {
        const t = (el.getAttribute('type') || 'text').toLowerCase();
        if (t === 'hidden') return '';
        if (t === 'checkbox') return 'checkbox';
        if (t === 'radio') return 'radio';
        if (t === 'range') return 'slider';
        if (t === 'number') return 'spinbutton';
        if (t === 'search') return 'searchbox';
        if (['submit', 'button', 'reset', 'image'].includes(t)) return 'button';
        return 'textbox';
      }
    }
    if (el.isContentEditable && (!el.parentElement || !el.parentElement.isContentEditable)) return 'textbox';
    return '';
  }

  function labelled(el) { return !!(norm(el.getAttribute('aria-label')) || el.getAttribute('aria-labelledby') || norm(el.getAttribute('title'))); }

  function textOf(el) { return norm(el.innerText !== undefined ? el.innerText : el.textContent); }

  // A label's own words: a <select> inside it would otherwise lend it every option's text.
  function labelText(l) {
    const c = l.cloneNode(true);
    for (const x of c.querySelectorAll('select,textarea,input,button,option')) x.remove();
    return norm(c.textContent);
  }

  function name(el) {
    const by = el.getAttribute('aria-labelledby');
    if (by) {
      const doc = el.ownerDocument;
      const t = by.split(/\s+/).map(id => { const x = doc.getElementById(id); return x ? textOf(x) : ''; }).join(' ');
      if (norm(t)) return norm(t);
    }
    const aria = el.getAttribute('aria-label');
    if (aria && norm(aria)) return norm(aria);
    const tag = el.localName;
    if (tag === 'input' || tag === 'textarea' || tag === 'select') {
      const t = (el.getAttribute('type') || '').toLowerCase();
      if (['submit', 'button', 'reset'].includes(t)) return norm(el.value || (t === 'submit' ? 'Submit' : t === 'reset' ? 'Reset' : ''));
      if (t === 'image') return norm(el.alt || el.value);
      if (el.labels && el.labels.length) return norm([...el.labels].map(labelText).join(' '));
      const wrap = el.closest('label'); if (wrap) return labelText(wrap);
      return norm(el.getAttribute('placeholder') || el.getAttribute('title') || '');
    }
    if (tag === 'img' || tag === 'area') return norm(el.getAttribute('alt') || el.getAttribute('title') || '');
    if (tag === 'iframe') return norm(el.getAttribute('title') || el.getAttribute('name') || '');
    if (tag === 'fieldset') { const lg = el.querySelector('legend'); if (lg) return textOf(lg); }
    if (tag === 'table') { const c = el.querySelector('caption'); if (c) return textOf(c); }
    const r = role(el);
    if (['button', 'link', 'heading', 'option', 'tab', 'menuitem', 'menuitemcheckbox', 'menuitemradio', 'treeitem', 'cell', 'columnheader', 'rowheader', 'switch', 'checkbox', 'radio', 'listitem', 'gridcell'].includes(r) || clickable(el)) {
      let t = textOf(el);
      if (!t) { const img = el.querySelector('img[alt]'); if (img) t = norm(img.alt); }
      if (!t) { const svg = el.querySelector('svg title'); if (svg) t = norm(svg.textContent); }
      if (t) return t;
    }
    return norm(el.getAttribute('title') || '');
  }

  function clickable(el) {
    if (el.hasAttribute('onclick')) return true;
    const ti = el.getAttribute('tabindex');
    if (ti !== null && +ti >= 0 && !['body', 'html'].includes(el.localName)) return true;
    return false;
  }

  function visible(el) {
    if (el.checkVisibility && !el.checkVisibility({ checkOpacity: true, checkVisibilityCSS: true })) return false;
    const r = el.getBoundingClientRect();
    return r.width > 0 || r.height > 0 || el.localName === 'option';
  }

  function disabled(el) {
    return el.disabled === true || el.getAttribute('aria-disabled') === 'true' || !!el.closest('fieldset[disabled]');
  }

  function states(el, r) {
    const s = [];
    const tag = el.localName;
    if (tag === 'h1' || tag === 'h2' || tag === 'h3' || tag === 'h4' || tag === 'h5' || tag === 'h6') s.push('level=' + tag[1]);
    else if (r === 'heading' && el.getAttribute('aria-level')) s.push('level=' + el.getAttribute('aria-level'));
    if (tag === 'input' && ['checkbox', 'radio'].includes(el.type)) { if (el.checked) s.push('checked'); if (el.indeterminate) s.push('mixed'); }
    else if (el.getAttribute('aria-checked') === 'true') s.push('checked');
    else if (el.getAttribute('aria-checked') === 'mixed') s.push('mixed');
    if (el.getAttribute('aria-pressed') === 'true') s.push('pressed');
    if (el.getAttribute('aria-selected') === 'true' || (tag === 'option' && el.selected)) s.push('selected');
    const ex = el.getAttribute('aria-expanded'); if (ex) s.push('expanded=' + ex);
    if (tag === 'details') s.push('expanded=' + el.open);
    if (disabled(el)) s.push('disabled');
    if (el.required || el.getAttribute('aria-required') === 'true') s.push('required');
    if (tag === 'input' && ['date', 'time', 'datetime-local', 'month', 'week', 'color', 'email', 'password', 'tel', 'url', 'number', 'file'].includes(el.type)) s.push('type=' + el.type);
    if (el.ownerDocument.activeElement === el && el !== el.ownerDocument.body) s.push('focused');
    return s;
  }

  function value(el, r) {
    const tag = el.localName;
    if (tag === 'input') {
      if (['checkbox', 'radio', 'submit', 'button', 'reset', 'image', 'hidden'].includes(el.type)) return null;
      if (el.type === 'password') return el.value ? '•'.repeat(Math.min(el.value.length, 8)) : null;
      if (el.type === 'file') return el.files && el.files.length ? [...el.files].map(f => f.name).join(', ') : null;
      return el.value || null;
    }
    if (tag === 'textarea') return el.value || null;
    if (tag === 'select') return [...el.selectedOptions].map(o => norm(o.label || o.text)).join(', ') || null;
    if (r === 'textbox' && el.isContentEditable) return clip(textOf(el), 200) || null;
    if (r === 'slider' || r === 'spinbutton' || r === 'progressbar') return el.getAttribute('aria-valuetext') || el.getAttribute('aria-valuenow') || (el.value !== undefined ? String(el.value) : null);
    return null;
  }

  function refFor(el) {
    let n = refOf.get(el);
    if (n === undefined) { n = A.next++; refOf.set(el, n); byRef.set(n, new WeakRef(el)); }
    return n;
  }

  function* kids(node) {
    if (node.shadowRoot) yield* node.shadowRoot.children;
    if (node.localName === 'slot') { const a = node.assignedElements(); if (a.length) { yield* a; return; } }
    yield* node.children;
    if (node.localName === 'iframe') {
      try { const d = node.contentDocument; if (d && d.documentElement) yield d.documentElement; } catch (e) { }
    }
  }

  // Every element that matters, in page order, with how deep it sits among the ones listed.
  A.snap = function (o) {
    o = o || {};
    const nodes = [];
    let root = document.documentElement;
    if (o.scope) { root = find(o.scope); }
    let seen = 0;
    const hidden = new Set(['script', 'style', 'noscript', 'template', 'head', 'meta', 'link', 'svg']);
    (function walk(el, depth, inDialogHidden) {
      if (++seen > 30000) return;
      if (hidden.has(el.localName)) return;
      if (el.getAttribute && (el.getAttribute('aria-hidden') === 'true' || el.hidden || el.inert)) return;
      const r = role(el);
      const interactive = r && INTERACTIVE.has(r) || (!r && clickable(el));
      let listed = false;
      if (o.depth !== undefined && depth > o.depth) return;
      if (interactive || (!o.interactive && r && STRUCTURE.has(r))) {
        if (visible(el) || (r === 'option' && el.closest('select'))) {
          const n = { role: r || 'clickable', name: clip(name(el), 300), states: states(el, r), depth: o.interactive ? 0 : depth };
          const v = value(el, r); if (v) n.value = v;
          if (interactive) n.ref = refFor(el);
          if (!o.interactive && !interactive && ['paragraph', 'listitem', 'cell', 'alert', 'status'].includes(r)) {
            const t = textOf(el);
            if (!n.name && t) n.text = clip(t, 300);
            if (!n.name && !t) return;
          }
          if (r === 'iframe') { try { if (!el.contentDocument) n.states.push('cross-origin, not read'); } catch (e) { n.states.push('cross-origin, not read'); } }
          nodes.push(n);
          listed = true;
        }
        else if (!visible(el) && el.localName !== 'details') return;
      }
      if (interactive && r !== 'listbox' && r !== 'combobox' && el.localName !== 'select') return; // what's inside a button is its name
      if (el.localName === 'select' && o.interactive) return;
      for (const k of kids(el)) walk(k, listed ? depth + 1 : depth);
    })(root, 0);
    // A full snapshot also has the page's own words where no element above holds them.
    return { nodes, url: location.href, title: document.title, doc: A.doc, next: A.next };
  };

  function fail(code, msg) { const e = new Error(msg); e.code = code; throw e; }

  function deref(n) {
    const w = byRef.get(n);
    const el = w && w.deref();
    if (el && el.isConnected) return el;
    if (n < A.first) fail('vocab_superseded', `@e${n} is from a page this tab has left (it navigated or reloaded). Run snapshot -i again`);
    if (n >= A.next) fail('unknown_ref', `No snapshot gave @e${n}. Use a ref from the latest snapshot -i`);
    fail('stale_ref', `@e${n} is gone from the page (the page redrew it). Run snapshot -i again`);
  }

  function allDocs() {
    const out = [document];
    for (let i = 0; i < out.length; i++) for (const f of out[i].querySelectorAll('iframe')) { try { if (f.contentDocument) out.push(f.contentDocument); } catch (e) { } }
    return out;
  }

  function all(sel) {
    const s = sel.trim();
    const m = /^@?(?:ref=)?e(\d+)$/.exec(s);
    if (m) return [deref(+m[1])];
    const nth = /\s*>>\s*nth=(-?\d+)\s*$/.exec(s);
    if (nth) { const list = all(s.slice(0, nth.index)); const i = +nth[1]; const el = list[i < 0 ? list.length + i : i]; return el ? [el] : []; }
    let pick;
    if (/^text=/.test(s)) {
      let q = s.slice(5), exact = false;
      if (/^".*"$/.test(q)) { q = q.slice(1, -1); exact = true; }
      q = norm(q).toLowerCase();
      pick = el => { const t = textOf(el).toLowerCase(); return exact ? t === q : t.includes(q); };
      // the smallest element that holds the text, not every ancestor
      const out = [];
      for (const d of allDocs()) for (const el of d.querySelectorAll('body *')) {
        if (!pick(el)) continue;
        if ([...el.children].some(c => pick(c))) continue;
        out.push(el);
      }
      return out;
    }
    if (/^role=/.test(s)) {
      const rm = /^role=([\w-]+)(?:\[name=(?:"([^"]*)"|'([^']*)'|([^\]]*))\])?$/.exec(s);
      if (!rm) fail('bad_value', 'Write role=button or role=button[name="Save"]');
      const want = rm[1], nm = rm[2] ?? rm[3] ?? rm[4];
      pick = el => role(el) === want && (nm === undefined || name(el).toLowerCase().includes(norm(nm).toLowerCase()));
    } else if (/^label=/.test(s)) {
      const q = norm(s.slice(6).replace(/^"|"$/g, '')).toLowerCase();
      pick = el => ['input', 'textarea', 'select'].includes(el.localName) && name(el).toLowerCase().includes(q) || (el.isContentEditable && name(el).toLowerCase().includes(q));
    } else if (/^placeholder=/.test(s)) {
      const q = norm(s.slice(12).replace(/^"|"$/g, '')).toLowerCase();
      pick = el => (el.getAttribute('placeholder') || '').toLowerCase().includes(q);
    } else if (/^testid=/.test(s)) {
      const q = s.slice(7).replace(/^"|"$/g, '');
      pick = el => el.getAttribute('data-testid') === q;
    } else if (/^xpath=/.test(s) || s.startsWith('//') || s.startsWith('(//')) {
      const x = s.replace(/^xpath=/, '');
      const out = [];
      const it = document.evaluate(x, document, null, XPathResult.ORDERED_NODE_SNAPSHOT_TYPE, null);
      for (let i = 0; i < it.snapshotLength; i++) if (it.snapshotItem(i).nodeType === 1) out.push(it.snapshotItem(i));
      return out;
    } else {
      const out = [];
      for (const d of allDocs()) { try { out.push(...d.querySelectorAll(s)); } catch (e) { fail('bad_value', `Not a selector: ${s} (${e.message})`); } }
      return out;
    }
    const out = [];
    for (const d of allDocs()) for (const el of d.querySelectorAll('*')) if (pick(el)) out.push(el);
    return out;
  }

  function find(sel) {
    const list = all(sel);
    if (!list.length) fail('not_found', `Nothing on the page matches ${sel}`);
    return list.find(visible) || list[0];
  }
  A.find = find;

  function describe(el) { const r = role(el); const n = name(el); return `${r || el.localName}${n ? ' "' + clip(n, 60) + '"' : ''}`; }

  // Where to click: the element's centre in the top page's CSS pixels, after scrolling it into view.
  A.point = function (sel, o) {
    o = o || {};
    const el = find(sel);
    if (!o.noScroll) el.scrollIntoView({ block: 'center', inline: 'center', behavior: 'instant' });
    let r = el.getBoundingClientRect();
    if (r.width === 0 && r.height === 0) fail('not_visible', `${describe(el)} has no size on the page (hidden?)`);
    let x = r.left + r.width / 2, y = r.top + r.height / 2;
    let w = el.ownerDocument.defaultView;
    while (w && w !== window && w.frameElement) {
      const fr = w.frameElement.getBoundingClientRect();
      const cs = getComputedStyle(w.frameElement);
      x += fr.left + parseFloat(cs.borderLeftWidth) + parseFloat(cs.paddingLeft);
      y += fr.top + parseFloat(cs.borderTopWidth) + parseFloat(cs.paddingTop);
      w = w.parent;
    }
    const out = { x, y, ref: refFor(el), what: describe(el) };
    if (el.ownerDocument === document) {
      const top = document.elementFromPoint(x, y);
      if (top && top !== el && !el.contains(top) && !(top.shadowRoot && top.contains(el)) && !top.contains(el)) out.covered = describe(top);
    }
    if (disabled(el)) out.disabled = true;
    return out;
  };

  // Ready to put text in: focused, and (for fill) everything in it selected, so typing replaces it.
  A.focus = function (sel, replace) {
    const el = find(sel);
    el.scrollIntoView({ block: 'center', behavior: 'instant' });
    if (el.localName === 'select') fail('bad_value', `${describe(el)} is a dropdown: use select ${sel} <value>`);
    const tag = el.localName;
    const t = (el.type || '').toLowerCase();
    if (tag === 'input' && ['checkbox', 'radio', 'submit', 'button', 'reset', 'image', 'file'].includes(t)) fail('bad_value', `${describe(el)} doesn't take text`);
    if (disabled(el)) fail('disabled', `${describe(el)} is disabled`);
    el.focus();
    if (el.ownerDocument.activeElement !== el && !el.contains(el.ownerDocument.activeElement)) {
      // a wrapper around the real field
      const inner = el.querySelector('input,textarea,[contenteditable=""],[contenteditable="true"]');
      if (inner) { inner.focus(); return A.focus(inner === el ? sel : '@e' + refFor(inner), replace); }
    }
    const native = tag === 'input' && ['date', 'time', 'datetime-local', 'month', 'week', 'color', 'range'].includes(t);
    if (replace && !native) {
      if (tag === 'input' || tag === 'textarea') el.select();
      else if (el.isContentEditable) { const s = el.ownerDocument.getSelection(); const rg = el.ownerDocument.createRange(); rg.selectNodeContents(el); s.removeAllRanges(); s.addRange(rg); }
    } else if (!replace && (tag === 'input' || tag === 'textarea')) {
      try { const n = el.value.length; el.setSelectionRange(n, n); } catch (e) { }
    }
    return { ref: refFor(el), native, what: describe(el) };
  };

  // Fields Chromium draws itself (date, colour, range) take their value straight, with the events a person's choice sends.
  A.setValue = function (sel, text) {
    const el = find(sel);
    const proto = Object.getPrototypeOf(el);
    const desc = Object.getOwnPropertyDescriptor(proto, 'value');
    if (desc && desc.set) desc.set.call(el, text); else el.value = text;
    el.dispatchEvent(new Event('input', { bubbles: true }));
    el.dispatchEvent(new Event('change', { bubbles: true }));
    return el.value;
  };

  A.valueOf = function (sel) { const el = find(sel); return el.isContentEditable ? textOf(el) : (el.value ?? textOf(el)); };

  A.select = function (sel, values) {
    const el = find(sel);
    if (el.localName !== 'select') fail('bad_value', `${describe(el)} isn't a dropdown (<select>): click it, then click the option`);
    if (disabled(el)) fail('disabled', `${describe(el)} is disabled`);
    const opts = [...el.options];
    const chosen = [];
    for (const v of values) {
      const o = opts.find(o => o.value === v) || opts.find(o => norm(o.label || o.text) === norm(v)) || opts.find(o => norm(o.label || o.text).toLowerCase() === norm(v).toLowerCase());
      if (!o) fail('not_found', `${describe(el)} has no option "${v}". It has: ${opts.slice(0, 20).map(o => '"' + norm(o.label || o.text) + '"').join(', ')}`);
      chosen.push(o);
    }
    if (!el.multiple && chosen.length > 1) fail('bad_value', `${describe(el)} takes one option`);
    el.focus();
    for (const o of opts) o.selected = chosen.includes(o);
    el.dispatchEvent(new Event('input', { bubbles: true }));
    el.dispatchEvent(new Event('change', { bubbles: true }));
    return chosen.map(o => norm(o.label || o.text));
  };

  A.checked = function (sel) {
    const el = find(sel);
    if (el.localName === 'input') return el.checked;
    const a = el.getAttribute('aria-checked') ?? el.getAttribute('aria-pressed');
    if (a === null) { const inner = el.querySelector('input[type=checkbox],input[type=radio]'); if (inner) return inner.checked; }
    return a === 'true';
  };

  A.get = function (what, sel, arg) {
    switch (what) {
      case 'url': return location.href;
      case 'title': return document.title;
      case 'count': return all(sel).length;
    }
    const el = find(sel);
    switch (what) {
      case 'text': return el.innerText ?? el.textContent;
      case 'html': return el.outerHTML;
      case 'value': return el.isContentEditable ? textOf(el) : (el.value ?? null);
      case 'attr': return el.getAttribute(arg);
      case 'box': { const r = el.getBoundingClientRect(); return { x: Math.round(r.left), y: Math.round(r.top), width: Math.round(r.width), height: Math.round(r.height) }; }
      case 'ref': return '@e' + refFor(el);
    }
    fail('bad_value', 'get takes text, html, value, attr, box, count, title, url');
  };

  A.is = function (what, sel) {
    const list = all(sel);
    if (what === 'visible') return list.some(visible);
    if (!list.length) fail('not_found', `Nothing on the page matches ${sel}`);
    const el = list.find(visible) || list[0];
    if (what === 'enabled') return !disabled(el);
    if (what === 'checked') return A.checked('@e' + refFor(el));
    if (what === 'focused') return el.ownerDocument.activeElement === el;
    fail('bad_value', 'is takes visible, enabled, checked, focused');
  };

  // The readable text of the page (or one part), with each control's ref inline so an agent can act on what it reads.
  A.read = function (sel, max) {
    const root = sel ? find(sel) : (document.querySelector('main,[role=main]') || document.body);
    if (!root) return '';
    let t = (root.innerText || '').replace(/\n{3,}/g, '\n\n').trim();
    if (max && t.length > max) t = t.slice(0, max) + `\n… ${t.length - max} more characters: read -s <css> for one part, or --max ${t.length}`;
    return t;
  };

  A.box = function (sel) {
    const el = find(sel);
    el.scrollIntoView({ block: 'center', behavior: 'instant' });
    const r = el.getBoundingClientRect();
    return { x: r.left + scrollX, y: r.top + scrollY, width: r.width, height: r.height };
  };

  A.textHas = function (q) { return (document.body ? document.body.innerText : '').toLowerCase().includes(String(q).toLowerCase()); };

  // Resolves once the page has gone `ms` without a change to its elements, or after `max`.
  A.quiet = function (ms, max) {
    return new Promise(res => {
      let t; const done = () => { ob.disconnect(); clearTimeout(t); clearTimeout(cap); res(true); };
      const ob = new MutationObserver(() => { clearTimeout(t); t = setTimeout(done, ms); });
      ob.observe(document, { subtree: true, childList: true, attributes: true, characterData: true });
      t = setTimeout(done, ms);
      const cap = setTimeout(done, max);
    });
  };

  // Every call comes through here, so a failure is an answer with a code instead of a page exception.
  A.call = function (fn, args) {
    try {
      const v = A[fn].apply(null, args || []);
      if (v && typeof v.then === 'function') return v.then(x => ({ ok: true, value: x, doc: A.doc, next: A.next }), e => ({ ok: false, code: e.code || 'page_error', error: String(e.message || e) }));
      return { ok: true, value: v, doc: A.doc, next: A.next };
    } catch (e) {
      return { ok: false, code: e.code || 'page_error', error: String(e.message || e), doc: A.doc };
    }
  };

  Object.defineProperty(window, KEY, { value: A, enumerable: false, configurable: false, writable: false });
  return A;
})
