#!/usr/bin/env node
// AI generated
//
// Takes README screenshots of the desktop UI at a fixed size and pixel density.
//
// Launches Dollop under XWayland with GDK_SCALE (Wayland GTK3 ignores GDK_SCALE), makes the
// window floating and sizes it so the page gets exactly --size CSS pixels, then captures the
// webview's content through WebKit's remote inspector (enabled on :9222 in Debug builds).
// If Dollop is already running with the inspector up, it attaches to it instead.
//
// Images are saved as WebP via ImageMagick; --keep-png also saves the lossless original.
//
// Requires: Linux + Sway, ImageMagick (`magick`), a Debug build, and the frontend dev server
// (`just frontend-dev`).
//
// Usage: node scripts/screenshot.mjs [--size 1280x800] [--scale 2] [--out docs/screenshots]
//                                    [--quality 85] [--keep-png] [--no-resize]
// Then arrange the app, type a name at the prompt and press Enter to capture. Ctrl+D quits.

import { spawn, execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, statSync, writeFileSync } from 'node:fs';
import { createInterface } from 'node:readline';
import path from 'node:path';
import { parseArgs } from 'node:util';

let app; // the `dotnet run` process, when this script launched Dollop

const { values: opts } = parseArgs({
  options: {
    size: { type: 'string', default: '1280x800' },
    scale: { type: 'string', default: '2' },
    out: { type: 'string', default: 'docs/screenshots' },
    quality: { type: 'string', default: '85' },
    'keep-png': { type: 'boolean', default: false },
    'no-resize': { type: 'boolean', default: false },
  },
});

const [width, height] = opts.size.split('x').map(Number);
const scale = Number(opts.scale);
const quality = Number(opts.quality);
if (!width || !height || !scale) die('Invalid --size or --scale');
if (!(quality >= 1 && quality <= 100)) die('--quality must be between 1 and 100');
try { execFileSync('magick', ['-version'], { stdio: 'ignore' }); } catch { die('ImageMagick (`magick`) is required to save WebP.'); }

const INSPECTOR = 'http://127.0.0.1:9222';
const FRONTEND = 'http://localhost:1420';
const WINDOW = '[title="^Dollop$"]';

const sleep = ms => new Promise(r => setTimeout(r, ms));

function die(message) {
  console.error(`error: ${message}`);
  cleanup();
  process.exit(1);
}

const reachable = url => fetch(url).then(() => true, () => false);

// Inside a toolbox/distrobox container swaymsg usually lives on the host.
function swaymsg(...args) {
  const local = (() => {
    try { execFileSync('sh', ['-c', 'command -v swaymsg'], { stdio: 'ignore' }); return true; } catch { return false; }
  })();
  const [cmd, argv] = local || !existsSync('/run/.containerenv')
    ? ['swaymsg', args]
    : ['flatpak-spawn', ['--host', 'swaymsg', ...args]];
  return execFileSync(cmd, argv, { encoding: 'utf8' });
}

// The inspector's index page lists one row per inspectable page with its WebSocket path.
async function findPageSocket() {
  const html = await fetch(INSPECTOR).then(r => r.text(), () => '');
  const rows = [...html.matchAll(/targeturl">([^<]*)<[\s\S]*?(socket\/\d+\/\d+\/WebPage)/g)];
  const row = rows.find(([, url]) => url.startsWith(FRONTEND));
  return row && `ws://127.0.0.1:9222/${row[2]}`;
}

// WebKit's remote protocol wraps page commands in Target.sendMessageToTarget.
async function connect(socketUrl) {
  const ws = new WebSocket(socketUrl);
  const pending = new Map();
  let nextId = 0;
  let targetId;

  await new Promise((resolve, reject) => {
    ws.onerror = () => reject(new Error('Could not connect to the inspector'));
    ws.onclose = () => {
      for (const p of pending.values()) p.reject(new Error('Inspector connection closed'));
      pending.clear();
    };
    ws.onmessage = event => {
      const msg = JSON.parse(event.data);
      if (msg.method === 'Target.targetCreated' && msg.params.targetInfo.type === 'page') {
        targetId = msg.params.targetInfo.targetId;
        resolve();
      } else if (msg.method === 'Target.dispatchMessageFromTarget') {
        settle(JSON.parse(msg.params.message));
      } else if (msg.error) {
        settle(msg);
      }
    };
  });

  function settle(reply) {
    const p = pending.get(reply.id);
    if (!p) return;
    pending.delete(reply.id);
    if (reply.error) p.reject(new Error(reply.error.message));
    else p.resolve(reply.result);
  }

  const call = (method, params = {}) => new Promise((resolve, reject) => {
    const id = ++nextId;
    pending.set(id, { resolve, reject });
    ws.send(JSON.stringify({
      id,
      method: 'Target.sendMessageToTarget',
      params: { targetId, message: JSON.stringify({ id, method, params }) },
    }));
  });

  const evaluate = async expression => {
    const r = await call('Runtime.evaluate', { expression, returnByValue: true });
    if (r.wasThrown) throw new Error(`Evaluation failed: ${JSON.stringify(r.result)}`);
    return r.result.value;
  };

  return { call, evaluate, close: () => ws.close() };
}

function cleanup() {
  if (app && app.exitCode === null) {
    try { process.kill(-app.pid, 'SIGTERM'); } catch { /* already gone */ }
  }
}
process.on('SIGINT', () => { cleanup(); process.exit(130); });

// --- Launch or attach ---------------------------------------------------------------------

let socketUrl = await findPageSocket();

if (socketUrl) {
  console.log('Attaching to the running Dollop instance.');
} else {
  if (await reachable(INSPECTOR)) die('The inspector is up but shows no Dollop page yet. Try again in a moment.');
  if (!(await reachable(FRONTEND))) die(`Frontend dev server isn't running on ${FRONTEND}. Start it with \`just frontend-dev\`.`);

  console.log(`Launching Dollop at ${scale}x…`);
  app = spawn('dotnet', ['run', '--project', 'src/Dollop'], {
    env: { ...process.env, GDK_BACKEND: 'x11', GDK_SCALE: String(scale) },
    stdio: ['ignore', 'ignore', 'inherit'],
    detached: true, // own process group, so cleanup() also stops the Dollop child of `dotnet run`
  });

  const deadline = Date.now() + 180_000; // first run includes a build
  while (!(socketUrl = await findPageSocket())) {
    if (app.exitCode !== null) die(`Dollop exited early (code ${app.exitCode}).`);
    if (Date.now() > deadline) die('Timed out waiting for the inspector on :9222.');
    await sleep(500);
  }
}

const page = await connect(socketUrl);
const viewport = async () => JSON.parse(await page.evaluate('JSON.stringify([innerWidth, innerHeight, devicePixelRatio])'));

// --- Size the window ----------------------------------------------------------------------

if (!opts['no-resize']) {
  // Sway caps floating windows at the output size by default; a 2x window is usually bigger.
  swaymsg('floating_maximum_size -1 x -1');
  swaymsg(`${WINDOW} floating enable`);

  // Window size is in X pixels; correct for borders/title bar using the measured viewport.
  let [, , dpr] = await viewport();
  let w = width * dpr, h = height * dpr;
  for (let attempt = 0; attempt < 4; attempt++) {
    swaymsg(`${WINDOW} resize set width ${w} px height ${h} px`);
    await sleep(400);
    const [iw, ih] = await viewport();
    if (iw === width && ih === height) break;
    w += (width - iw) * dpr;
    h += (height - ih) * dpr;
  }
}

const [iw, ih, dpr] = await viewport();
console.log(`Viewport: ${iw}x${ih} CSS px at ${dpr}x → ${iw * dpr}x${ih * dpr} px images.`);
if (dpr !== scale) console.warn(`warning: devicePixelRatio is ${dpr}, not ${scale}. Was the running instance started without GDK_SCALE?`);
if (!opts['no-resize'] && (iw !== width || ih !== height)) console.warn(`warning: couldn't size the viewport to exactly ${width}x${height}.`);
if (!opts['no-resize']) console.log('Note: floating_maximum_size was lifted for this session; `swaymsg reload` restores your config.');

// --- Capture loop -------------------------------------------------------------------------

mkdirSync(opts.out, { recursive: true });
console.log(`\nArrange the app, then type a file name and press Enter to capture (saved to ${opts.out}/). Ctrl+D quits.`);

const rl = createInterface({ input: process.stdin, output: process.stdout, prompt: 'name> ' });
let closed = false;
rl.on('close', () => { closed = true; });
rl.on('SIGINT', () => rl.close()); // readline swallows Ctrl+C otherwise
let counter = 1;
rl.prompt();
for await (const line of rl) {
  try {
    const name = line.trim().replace(/\.(png|webp)$/i, '').replace(/[^\w.-]+/g, '-') || `screenshot-${counter}`;
    const base = path.join(opts.out, name);
    const [vw, vh] = await viewport();
    const { dataURL } = await page.call('Page.snapshotRect', { x: 0, y: 0, width: vw, height: vh, coordinateSystem: 'Viewport' });
    const png = Buffer.from(dataURL.slice(dataURL.indexOf(',') + 1), 'base64');
    const dims = `${png.readUInt32BE(16)}x${png.readUInt32BE(20)}`;

    execFileSync('magick', ['png:-', '-quality', String(quality), `${base}.webp`], { input: png });
    const kb = file => `${Math.round(statSync(file).size / 1024)} KB`;
    console.log(`Saved ${base}.webp (${dims}, ${kb(`${base}.webp`)})`);

    if (opts['keep-png']) {
      writeFileSync(`${base}.png`, png);
      console.log(`Saved ${base}.png (${kb(`${base}.png`)})`);
    }
    counter++;
  } catch (err) {
    console.error(`Capture failed: ${err.message}`);
  }
  if (!closed) rl.prompt();
}

page.close();
cleanup();
