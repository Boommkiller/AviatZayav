// Сквозная проверка сервера. Запуск из корня репозитория после сборки Debug:
//   node tests/server/smoke.mjs            — проверки API
//   node tests/server/smoke.mjs --export   — то же и выгрузка docs/server/openapi.json
//   node tests/server/smoke.mjs --ui       — снимки окон WPF (нужна сборка client)
// Использует только loopback, временную SQLite и имитацию API электронной приёмной.
import http from 'node:http';
import { spawn } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync, existsSync, mkdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import assert from 'node:assert/strict';

const ui = process.argv.includes('--ui');
const password = ui ? 'Demo-2026!' : 'test-1234';

// ---------- Имитация API электронной приёмной (/api/Auth/login, /api/Auth/me) ----------
const people = {
  'student@demo.test': { id: 1, applicantId: 104, displayName: 'Иванов Иван Иванович', isStudent: true },
  'other@demo.test': { id: 2, applicantId: 105, displayName: 'Петрова Анна Игоревна', isStudent: true },
  'applicant@demo.test': { id: 3, applicantId: 106, displayName: 'Орлов Никита Олегович', isStudent: false },
};
const flags = {}; // email → true | false | 'down' | 'expired'
const summary = email => ({ ...people[email], email, isStudent: flags[email] ?? people[email].isStudent });

const mock = http.createServer((req, res) => {
  let body = '';
  req.on('data', c => body += c).on('end', () => {
    const send = (code, data) => { res.writeHead(code, { 'Content-Type': 'application/json' }); res.end(JSON.stringify(data)); };
    if (req.method === 'POST' && req.url === '/api/Auth/login') {
      const { email, password: pass } = JSON.parse(body || '{}');
      if (!people[email] || pass !== password) return send(401, { errorCode: 'invalid_credentials' });
      return send(200, { token: 'tok-' + email, expiresAt: new Date(Date.now() + 864e5).toISOString(), user: summary(email) });
    }
    if (req.method === 'GET' && req.url === '/api/Auth/me') {
      const email = (req.headers.authorization || '').replace('Bearer tok-', '');
      if (!people[email] || flags[email] === 'expired') return send(401, {});
      if (flags[email] === 'down') return send(503, {});
      return send(200, summary(email));
    }
    send(404, {});
  });
});
await new Promise(r => mock.listen(0, '127.0.0.1', r));

// ---------- Вызовы API AviatZayav ----------
const url = ui ? 'http://127.0.0.1:51888' : 'http://127.0.0.1:51889';
let base = url; // сервер, к которому обращается call()
async function call(path, token = '', data, status = 200, method, raw = false) {
  const headers = { Authorization: 'Bearer ' + token };
  let payload;
  if (data instanceof FormData) payload = data;
  else if (data !== undefined) { payload = JSON.stringify(data); headers['Content-Type'] = 'application/json'; }
  const res = await fetch(base + '/api/v1/' + path, { method: method ?? (data !== undefined ? 'POST' : 'GET'), headers, body: payload });
  const buf = Buffer.from(await res.arrayBuffer());
  assert.equal(res.status, status, `${path}: ${buf.toString().slice(0, 300)}`);
  return raw ? buf : JSON.parse(buf.toString() || 'null');
}
const login = async user => (await call('auth/login', '', { login: user, password })).token;

async function test() {
  const s = await login('student@demo.test'), t = await login('staff'), f = await login('finance'), o = await login('other@demo.test');
  await call('auth/login', '', { login: 'student@demo.test', password: 'bad' }, 401);
  await call('auth/login', '', { login: 'applicant@demo.test', password }, 403);
  await call('auth/login', '', { login: 'student', password }, 401);
  await call('awards', s, undefined, 403);
  assert.equal((await call('services', s)).length, 3);
  assert.equal((await call('me', s)).user.name, 'Иванов Иван Иванович');
  const board = await call('dashboard', s);
  assert.equal(board.unread, 0);
  assert.deepEqual(Object.keys(board).sort(), ['applications', 'payments', 'registry', 'unread']);
  await call('news', s, undefined, 404, undefined, true);
  console.log('PASS external login, local students removed, roles, profile, dashboard');

  let a = await call('applications', s, { serviceId: 2, reason: 'test' });
  const p = 'applications/' + a.id;
  await call(p, o, undefined, 404);
  for (const [flag, code] of [[false, 403], ['down', 503], ['expired', 401]]) {
    flags['student@demo.test'] = flag;
    await call(p + '/submit', s, { version: a.version }, code);
    assert.equal((await call(p, s)).item.state, 'Черновик');
  }
  delete flags['student@demo.test'];
  console.log('PASS students API: not a student, unavailable, expired token keep draft');

  a = await call(p + '/submit', s, { version: a.version });
  assert.equal(a.state, 'На доработке');
  a = await call(p, s, { version: a.version, serviceId: 2, reason: 'fixed' }, 200, 'PATCH');
  const png = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=', 'base64');
  const upload = (blob, code = 200) => {
    const form = new FormData();
    form.append('file', new Blob([blob], { type: 'image/png' }), 'demo.png');
    return call(`${p}/documents?version=${a.version}`, s, form, code);
  };
  const blank = await call(p + '/blank', s, undefined, 200, undefined, true);
  assert.equal(blank.subarray(0, 2).toString(), 'PK');
  await call(p + '/blank', o, undefined, 404);
  await upload(Buffer.from('invalid'), 400);
  a = await upload(png);
  const q = 'documents/' + a.documentId;
  await call(q, o, undefined, 404); await call(q, f, undefined, 403);
  const b = await call(p + '/submit', s, { version: a.version });
  assert.ok(b.check === 'Ручная проверка' && b.state === 'На рассмотрении', JSON.stringify(b));
  await call(p + '/submit', s, { version: a.version }, 409);
  assert.deepEqual(await call(q, t, undefined, 200, undefined, true), png);
  assert.equal((await call('applications?state=' + encodeURIComponent('На рассмотрении'), t))[0].check, b.check);
  console.log('PASS blank .docx, wrong upload, replacement, manual fallback, ownership, stale submission');

  const decision = { state: 'Одобрено', comment: 'test', amount: 12500, start: '2026-01-01', end: '2026-02-28', version: b.version };
  await call(p + '/decision', s, decision, 403); await call(p + '/decision', t, decision); await call(p + '/decision', t, decision, 409);
  const award = (await call('awards', f))[0], pay = `awards/${award.id}/payments`;

  // Студент перестал числиться: при его следующем действии статус сохраняется и блокирует начисление
  flags['student@demo.test'] = false;
  const c = await call('applications', s, { serviceId: 3, reason: 'check' });
  await call(`applications/${c.id}/submit`, s, { version: c.version }, 403);
  await call(pay, f, { period: '2026-01-01' }, 403);
  delete flags['student@demo.test'];
  const s2 = await login('student@demo.test');
  await call(pay, f, { period: '2026-03-01' }, 400);
  const one = await call(pay, f, { period: '2026-01-01' });
  await call(pay, f, { period: '2026-01-02' }, 409);
  await call(pay, f, { period: '2026-02-02' });
  const confirm = `payments/${one.id}/confirm`;
  await call(confirm, f, {}); await call(confirm, f, {}, 409);
  assert.equal((await call('payments', s2)).length, 2);
  assert.equal((await call('payments', o)).length, 0);
  const n = await call('notifications', s2);
  for (let i = 0; i < 2; i++) await call(`notifications/${n[0].id}/read`, s2, {}, 200, 'PATCH');
  assert.equal((await call('dashboard', s2)).unread, n.length - 1);
  console.log('PASS approval, changed eligibility, payments, duplicate and unread count');

  a = await call('applications', s2, { serviceId: 1, reason: 'test' });
  assert.equal((await call(`applications/${a.id}/submit`, s2, a)).check, 'Ручная проверка');
  await call('auth/logout', s2, {}); await call('me', s2, undefined, 401);
  console.log('PASS academic manual check and logout');
}

// Демо-режим приёмной: отдельный сервер с StudentsApi__Mode=Demo, внешний API не нужен
async function demoTest(env) {
  base = 'http://127.0.0.1:51887';
  const dir = mkdtempSync(join(tmpdir(), 'aviat-demo-'));
  const demo = spawn('dotnet', ['server/Api/bin/Debug/net8.0/Api.dll', '--urls', base],
    { env: { ...env, StudentsApi__Mode: 'Demo', StudentsApi__BaseUrl: 'http://127.0.0.1:9', DemoPassword: 'Demo-2026!', Storage: dir }, stdio: 'ignore' });
  try {
    for (let i = 0; i < 70; i++) { try { await fetch(base + '/swagger/v1/swagger.json'); break; } catch { await new Promise(r => setTimeout(r, 250)); } }
    const t = (await call('auth/login', '', { login: 'student@demo.local', password: 'Demo-2026!' })).token;
    await call('auth/login', '', { login: 'student@demo.local', password: 'bad' }, 401);
    await call('auth/login', '', { login: 'applicant@demo.local', password: 'Demo-2026!' }, 403);
    const me = await call('me', t);
    assert.ok(me.user.name === 'Иванов Иван Иванович' && me.group === 'ИСП-21-1', JSON.stringify(me));
    assert.equal((await call('dashboard', t)).registry, 'Демо-приёмная');
    const a = await call('applications', t, { serviceId: 3, reason: 'затоплением квартиры' });
    assert.equal((await call(`applications/${a.id}/submit`, t, { version: a.version })).state, 'На доработке');
    console.log('PASS demo mode: demo student, group, refusal for applicant, status recheck');
  } finally {
    demo.kill(); base = url;
    await new Promise(r => setTimeout(r, 500));
    try { rmSync(dir, { recursive: true, force: true }); } catch { }
  }
}

const tmp = mkdtempSync(join(tmpdir(), 'aviat-'));
const env = Object.fromEntries(Object.entries(process.env).filter(([k]) => !/^(analysis__|gigachat__|studentsapi__|connectionstrings__)/i.test(k)));
Object.assign(env, { StudentsApi__BaseUrl: `http://127.0.0.1:${mock.address().port}`, DemoPassword: password, Storage: tmp });
if (ui) env.AVIAT_SERVER = url;
const proc = spawn('dotnet', ['server/Api/bin/Debug/net8.0/Api.dll', '--urls', url], { env, stdio: 'ignore' });
let exit = 0;
try {
  let spec;
  for (let i = 0; i < 70 && !spec; i++) {
    if (proc.exitCode !== null) throw new Error('startup');
    try { spec = await (await fetch(url + '/swagger/v1/swagger.json')).json(); }
    catch { await new Promise(r => setTimeout(r, 250)); }
  }
  if (!spec) throw new Error('API did not start');
  console.log(Object.keys(spec.paths).length, 'OpenAPI paths');
  assert.ok(!('/api/v1/news' in spec.paths));
  if (process.argv.includes('--export')) writeFileSync('docs/server/openapi.json', JSON.stringify(spec, null, 2));

  if (ui) {
    const out = resolve('docs/screens');
    if (!existsSync(out)) mkdirSync(out, { recursive: true });
    // Асинхронный запуск: имитация API студентов должна отвечать, пока работает окно
    const wpf = spawn('dotnet', ['client/bin/Debug/net8.0-windows/Permaviat.dll', '--verify', out], { env, stdio: 'inherit' });
    const timer = setTimeout(() => wpf.kill(), 90000);
    const code = await new Promise(r => wpf.on('exit', r));
    clearTimeout(timer);
    if (code !== 0) throw new Error('WPF verify failed, см. docs/screens/error.txt');
    console.log('PASS WPF', out);
  } else { await test(); await demoTest(env); }
} catch (e) {
  console.error(e.message); exit = 1;
} finally {
  proc.kill(); mock.close();
  await new Promise(r => setTimeout(r, 500));
  try { rmSync(tmp, { recursive: true, force: true }); } catch { }
}
process.exit(exit);
