// First script on every page of a static copy. The copy is shown in a sandboxed frame without an origin of its own,
// where storage and cookies throw and forms can't be sent.
(function () {
  "use strict";
  var root = self.__tour = document.currentScript.src.replace(/[^/]*$/, "");
  function missing(get) { try { get(); return false; } catch (e) { return true; } }
  function put(on, name, d) { try { Object.defineProperty(on, name, Object.assign({ configurable: true }, d)); } catch (e) {} }
  function storage() {
    var m = new Map(), own = { getItem: function (k) { return m.has(String(k)) ? m.get(String(k)) : null; }, setItem: function (k, v) { m.set(String(k), String(v)); }, removeItem: function (k) { m.delete(String(k)); }, clear: function () { m.clear(); }, key: function (i) { return Array.from(m.keys())[i] ?? null; } };
    return new Proxy(own, {
      get: function (t, k) { return k === "length" ? m.size : k in t ? t[k] : typeof k === "string" && m.has(k) ? m.get(k) : undefined; },
      set: function (t, k, v) { m.set(String(k), String(v)); return true; },
      deleteProperty: function (t, k) { m.delete(String(k)); return true; },
      has: function (t, k) { return k in t || m.has(k); }, ownKeys: function () { return Array.from(m.keys()); },
      getOwnPropertyDescriptor: function (t, k) { return m.has(k) ? { value: m.get(k), writable: true, enumerable: true, configurable: true } : undefined; },
    });
  }
  ["localStorage", "sessionStorage"].forEach(function (n) { if (missing(function () { return self[n].length; })) put(self, n, { value: storage() }); });
  if (missing(function () { return document.cookie; })) {
    var jar = new Map();
    put(document, "cookie", {
      get: function () { return Array.from(jar, function (c) { return c[0] + "=" + c[1]; }).join("; "); },
      set: function (v) { var p = String(v).split(";"), i = p[0].indexOf("="), k = p[0].slice(0, i).trim(); if (/max-age=\s*(0|-)/i.test(v)) jar.delete(k); else jar.set(k, p[0].slice(i + 1).trim()); },
    });
  }
  if (missing(function () { return navigator.serviceWorker && navigator.serviceWorker.controller; }))
    put(navigator, "serviceWorker", { value: { controller: null, ready: new Promise(function () {}), register: function () { return new Promise(function () {}); }, getRegistration: function () { return Promise.resolve(); }, getRegistrations: function () { return Promise.resolve([]); }, addEventListener: function () {}, removeEventListener: function () {} } });
  // The path must stay what it is: every address on the page is relative to it
  ["pushState", "replaceState"].forEach(function (n) { var real = history[n]; history[n] = function (s, t, u) { try { if (u != null) { var to = new URL(u, location.href); u = location.pathname + to.search + to.hash; } return real.call(history, s, t, u); } catch (e) {} }; });

  // A form that filters has a list of the pages it can lead to; any other form does nothing
  function go(form, by) {
    var map; try { map = JSON.parse(form.getAttribute("data-tour") || "null"); } catch (e) {}
    if (!map) return;
    var q = new URLSearchParams(); new FormData(form).forEach(function (v, k) { if (typeof v === "string") q.append(k, v); });
    if (by && by.name) q.append(by.name, by.value);
    var key = function (p) { return Array.from(p).filter(function (e) { return e[1] !== ""; }).map(function (e) { return e.join("="); }).sort().join("&"); }, to = map[key(q)];
    if (to) location.href = root + to;
  }
  function send(form, by) { if (form.dispatchEvent(new SubmitEvent("submit", { bubbles: true, cancelable: true, submitter: by || null }))) go(form, by); }
  HTMLFormElement.prototype.submit = function () { go(this); };
  HTMLFormElement.prototype.requestSubmit = function (by) { send(this, by); };
  addEventListener("click", function (e) {
    var b = e.target.closest && e.target.closest("button, input[type=submit], input[type=image]");
    if (!b || !b.form || (b.tagName === "BUTTON" && b.type !== "submit") || e.defaultPrevented) return;
    e.preventDefault(); if (b.form.noValidate || b.form.reportValidity()) send(b.form, b);
  });
  addEventListener("keydown", function (e) { var t = e.target; if (e.key === "Enter" && !e.defaultPrevented && t.form && t.tagName === "INPUT" && !/^(submit|button|reset|image|checkbox|radio)$/.test(t.type)) { e.preventDefault(); send(t.form); } });
})();
