// Minimal local DevTools helper for the smoke test. Requires Node.js 22+.
// Usage:
//   node cdp.mjs eval <port> "<javascript expression>"
//   node cdp.mjs evalb64 <port> <base64 javascript expression>   (avoids shell quoting issues)
//   node cdp.mjs evalb64filter <port> <url part> <base64 javascript expression>
//   node cdp.mjs key <port> <key> <code> <virtualKeyCode>
//   node cdp.mjs click <port> <x> <y>
//   node cdp.mjs dblclick <port> <x> <y>
//   node cdp.mjs move <port> <x> <y>
//   node cdp.mjs drag <port> <fromX> <fromY> <toX> <toY>
//   node cdp.mjs target <port>
const [command, port, ...rest] = process.argv.slice(2);

async function pageTarget(filter) {
  const response = await fetch(`http://127.0.0.1:${port}/json`);
  const targets = await response.json();
  const pages = targets.filter((t) => t.type === 'page');
  const page = filter
    ? pages.find((t) => t.url.includes(filter))
    : (pages.find((t) => t.url.includes('player.twitch.tv')) || pages[0]);
  if (!page) throw new Error('No page target found on port ' + port + (filter ? ' matching ' + filter : ''));
  return page;
}

async function connect(filter) {
  const target = await pageTarget(filter);
  const ws = new WebSocket(target.webSocketDebuggerUrl);
  let nextId = 0;
  const pending = new Map();
  ws.onmessage = (event) => {
    const message = JSON.parse(event.data);
    if (message.id && pending.has(message.id)) {
      pending.get(message.id)(message);
      pending.delete(message.id);
    }
  };
  ws.onclose = () => {
    // If the page/app exits before answering a command (for example clicking the close button),
    // settle pending requests so the helper exits cleanly instead of hanging.
    for (const resolve of pending.values()) resolve({});
    pending.clear();
  };
  await new Promise((resolve, reject) => {
    ws.onopen = resolve;
    ws.onerror = reject;
  });
  return {
    target,
    send(method, params = {}) {
      return new Promise((resolve) => {
        const id = ++nextId;
        pending.set(id, resolve);
        ws.send(JSON.stringify({ id, method, params }));
      });
    },
    close() { ws.close(); },
  };
}

try {
  if (command === 'target') {
    const target = await pageTarget(rest[0]);
    console.log(JSON.stringify({ url: target.url, title: target.title }));
  } else if (command === 'eval' || command === 'evalb64' || command === 'evalb64filter') {
    const filter = command === 'evalb64filter' ? rest[0] : null;
    const client = await connect(filter);
    const expression = command === 'evalb64filter'
      ? Buffer.from(rest[1] || '', 'base64').toString('utf8')
      : command === 'evalb64'
        ? Buffer.from(rest[0] || '', 'base64').toString('utf8')
        : rest.join(' ');
    const response = await client.send('Runtime.evaluate', {
      expression,
      awaitPromise: true,
      returnByValue: true,
    });
    client.close();
    if (response.result && response.result.exceptionDetails) {
      const details = response.result.exceptionDetails;
      console.error(JSON.stringify(details.exception ? details.exception.description : details.text));
      process.exit(2);
    }
    const value = response.result && response.result.result ? response.result.result.value : undefined;
    console.log(JSON.stringify(value === undefined ? null : value));
  } else if (command === 'key') {
    const [key, code, vk] = rest;
    const client = await connect();
    const base = { key, code, windowsVirtualKeyCode: Number(vk), nativeVirtualKeyCode: Number(vk) };
    await client.send('Input.dispatchKeyEvent', { type: 'rawKeyDown', ...base });
    await client.send('Input.dispatchKeyEvent', { type: 'keyUp', ...base });
    client.close();
    console.log('ok');
  } else if (command === 'click') {
    const x = Number(rest[0]);
    const y = Number(rest[1]);
    const client = await connect();
    await client.send('Input.dispatchMouseEvent', { type: 'mouseMoved', x, y });
    await client.send('Input.dispatchMouseEvent', { type: 'mousePressed', x, y, button: 'left', buttons: 1, clickCount: 1 });
    await client.send('Input.dispatchMouseEvent', { type: 'mouseReleased', x, y, button: 'left', buttons: 0, clickCount: 1 });
    client.close();
    console.log('ok');
  } else if (command === 'dblclick') {
    const x = Number(rest[0]);
    const y = Number(rest[1]);
    const client = await connect();
    const wait = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
    await client.send('Input.dispatchMouseEvent', { type: 'mouseMoved', x, y });
    for (const count of [1, 2]) {
      await client.send('Input.dispatchMouseEvent', { type: 'mousePressed', x, y, button: 'left', buttons: 1, clickCount: count });
      await client.send('Input.dispatchMouseEvent', { type: 'mouseReleased', x, y, button: 'left', buttons: 0, clickCount: count });
      await wait(40);
    }
    await wait(120);
    client.close();
    console.log('ok');
  } else if (command === 'move') {
    const client = await connect();
    await client.send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: Number(rest[0]), y: Number(rest[1]) });
    client.close();
    console.log('ok');
  } else if (command === 'drag') {
    const [x1, y1, x2, y2] = rest.map(Number);
    const client = await connect();
    const wait = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
    await client.send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: x1, y: y1 });
    await client.send('Input.dispatchMouseEvent', { type: 'mousePressed', x: x1, y: y1, button: 'left', buttons: 1, clickCount: 1 });
    await client.send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: (x1 + x2) / 2, y: (y1 + y2) / 2, button: 'left', buttons: 1 });
    await client.send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: x2, y: y2, button: 'left', buttons: 1 });
    await wait(150);
    await client.send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: x2, y: y2, button: 'left', buttons: 0, clickCount: 1 });
    client.close();
    console.log('ok');
  } else {
    console.error('Unknown command: ' + command);
    process.exit(2);
  }
} catch (error) {
  console.error(error && error.message ? error.message : String(error));
  process.exit(1);
}
