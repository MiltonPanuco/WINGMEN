// Prueba los límites sin gastar nada (MODO_PRUEBA): node prueba.js
process.env.MODO_PRUEBA = "1";
process.env.PETICIONES_POR_MINUTO = "3";
process.env.PUERTO = "0";
process.chdir(new URL(".", import.meta.url).pathname.replace(/^\/([A-Za-z]:)/, "$1"));
const fs = await import("node:fs");
try { fs.unlinkSync("uso.json"); } catch {}
const { servidor } = await import("./servidor.js");
await new Promise((r) => servidor.listen(0, r));
const url = `http://127.0.0.1:${servidor.address().port}`;
const pedir = (jugador) => fetch(url + "/v1/messages", { method: "POST", headers: { "content-type": "application/json", "x-wingmen-jugador": jugador },
  body: JSON.stringify({ model: "otro-modelo-caro", max_tokens: 99999, messages: [{ role: "user", content: "hola" }] }) });
let ok = true;
const esperar = (cond, msg) => { console.log((cond ? "OK   " : "FALLA") + "  " + msg); ok &&= cond; };
const r1 = await pedir("a"); const j1 = await r1.json();
esperar(r1.status === 200 && j1.model === "claude-opus-5-5", "responde y fuerza el modelo");
await pedir("a"); await pedir("a");
const r4 = await pedir("a");
esperar(r4.status === 429, "bloquea la 4ª petición del minuto (límite 3)");
const salud = await (await fetch(url + "/salud")).json();
esperar(salud.prueba === true, "/salud dice que está en modo prueba");
servidor.close();
try { fs.unlinkSync("uso.json"); } catch {}
process.exit(ok ? 0 : 1);
