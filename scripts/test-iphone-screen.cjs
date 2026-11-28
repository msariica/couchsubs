// SPDX-License-Identifier: AGPL-3.0-only
// Telefon sayfası için harici bağımlılık istemeyen duman testi:
// node scripts/test-iphone-screen.cjs
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const html = fs.readFileSync(path.join(__dirname, '../core/Sources/CouchSubsCore/Resources/second-screen.html'), 'utf8');
const script = html.match(/<script>([\s\S]*?)<\/script>/)?.[1];
assert.ok(script, 'Telefon sayfasında JavaScript bulunmalı');
new vm.Script(script, { filename: 'second-screen.html' });

function element() {
  return {
    textContent: '', className: '', hidden: false,
    style: {}, attributes: {}, listeners: {}, children: [],
    clientWidth: 390, clientHeight: 840, scrollHeight: 20, scrollWidth: 20,
    addEventListener(event, fn) { this.listeners[event] = fn; },
    setAttribute(name, value) { this.attributes[name] = value; },
    appendChild(value) { this.children.push(value); },
  };
}

const ids = ['stage', 'line', 'previous', 'status', 'status-text', 'settings-toggle',
  'settings-panel', 'font-value', 'font-smaller', 'font-larger', 'previous-toggle'];
const elements = Object.fromEntries(ids.map(id => [id, element()]));
elements['settings-panel'].hidden = true;
const storage = new Map();
let source;
class FakeEventSource {
  constructor(url) { this.url = url; this.listeners = {}; source = this; }
  addEventListener(name, fn) { this.listeners[name] = fn; }
}
const document = {
  documentElement: { lang: '' }, visibilityState: 'visible',
  getElementById: id => elements[id],
  createTextNode: text => ({ text }),
  addEventListener() {},
};
vm.runInNewContext(script, {
  document, window: { addEventListener() {} },
  navigator: { language: 'tr-TR' },
  location: { search: '?k=secret-test-token' },
  URLSearchParams, EventSource: FakeEventSource,
  localStorage: {
    getItem: key => storage.get(key) ?? null,
    setItem: (key, value) => storage.set(key, value),
  },
  getComputedStyle: () => ({ lineHeight: '40px' }),
  setTimeout: () => 1, clearTimeout() {},
}, { filename: 'second-screen.html' });

assert.equal(source.url, '/events?viewer=second&k=secret-test-token');
assert.equal(elements['font-value'].textContent, '100%');

function tap(id) {
  let stopped = false;
  elements[id].listeners.click({ stopPropagation() { stopped = true; } });
  assert.ok(stopped, 'Ayar düğmesi tam ekran dokunuşuna karışmamalı');
}
tap('settings-toggle');
assert.equal(elements['settings-panel'].hidden, false);
assert.equal(elements['settings-toggle'].attributes['aria-expanded'], 'true');
tap('font-larger');
assert.equal(elements['font-value'].textContent, '110%');
tap('font-smaller');
assert.equal(elements['font-value'].textContent, '100%');
tap('previous-toggle');
assert.equal(elements.previous.style.display, 'none');
assert.equal(elements['previous-toggle'].attributes['aria-pressed'], 'false');

source.listeners.subtitle({ data: JSON.stringify({ text: 'Lucia: Let\'s go!', duration: 5000 }) });
assert.match(elements.line.className, /on/);
source.listeners.clear();
assert.equal(elements.line.className, '');
assert.deepEqual(JSON.parse(storage.get('couchsubs-second-screen')),
  { fontScale: 1, showPrevious: false });

console.log('iPhone ikinci ekran testi: BAŞARILI');
