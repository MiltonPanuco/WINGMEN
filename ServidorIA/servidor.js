// Servidor intermedio OPCIONAL para la IA de la cita de "Flores y Plomería".
// - La clave de la API vive solo aquí (variable ANTHROPIC_API_KEY), nunca en el juego.
// - Tope diario de tokens para todos, y límite por jugador (por minuto y por día), por instalación y por IP.
// - Fuerza el modelo y el max_tokens: el juego no puede pedir más.
// - Sin clave, o con MODO_PRUEBA=1, no gasta nada.
// El juego lo usa si escribes la URL en StreamingAssets/servidor_ia.txt o en la variable WINGMEN_IA_URL.
import http from "node:http";
import fs from "node:fs";

// .env sencillo (sin dependencias)
if (fs.existsSync(".env"))
  for (const l of fs.readFileSync(".env", "utf8").split(/\r?\n/)) {
    const m = l.match(/^\s*([A-Z_]+)\s*=\s*(.*)\s*$/);
    if (m && !(m[1] in process.env)) process.env[m[1]] = m[2];
  }

const num = (k, d) => (process.env[k] && !isNaN(+process.env[k]) ? +process.env[k] : d);
export const cfg = {
  clave: (process.env.ANTHROPIC_API_KEY || "").trim(),
  puerto: num("PUERTO", 8787),
  modelo: process.env.MODELO || "claude-opus-5-5",
  tokensDia: num("LIMITE_TOKENS_DIA", 1_000_000),
  porMinuto: num("PETICIONES_POR_MINUTO", 10),
  porDia: num("PETICIONES_POR_DIA", 150),
  maxTokens: num("MAX_TOKENS", 2048),
  prueba: process.env.MODO_PRUEBA === "1",
};

// ---- Uso del día (se guarda en uso.json para sobrevivir reinicios) ----
const hoy = () => new Date().toISOString().slice(0, 10);
let uso = { dia: hoy(), tokens: 0, jugadores: {} };
try { const u = JSON.parse(fs.readFileSync("uso.json", "utf8")); if (u.dia === hoy()) uso = u; } catch {}
const guardar = () => { try { fs.writeFileSync("uso.json", JSON.stringify(uso)); } catch {} };
function alDia() { if (uso.dia !== hoy()) uso = { dia: hoy(), tokens: 0, jugadores: {} }; }

// Revisa los límites de una llave (jugador o IP). Devuelve el motivo si no se permite.
export function revisar(llave, ahora = Date.now()) {
  alDia();
  if (uso.tokens >= cfg.tokensDia) return "Se acabó el presupuesto de IA de hoy";
  const j = (uso.jugadores[llave] ??= { dia: 0, minuto: [] });
  j.minuto = j.minuto.filter((t) => ahora - t < 60_000);
  if (j.minuto.length >= cfg.porMinuto) return "Demasiadas peticiones por minuto";
  if (j.dia >= cfg.porDia) return "Llegaste al límite de hoy";
  return null;
}
export function anotar(llave, ahora = Date.now()) {
  const j = (uso.jugadores[llave] ??= { dia: 0, minuto: [] });
  j.minuto.push(ahora); j.dia++;
}

let cliente = null;
async function llamar(cuerpo) {
  if (cfg.prueba)
    return { id: "msg_prueba", type: "message", role: "assistant", model: cfg.modelo, stop_reason: "end_turn",
      content: [{ type: "text", text: JSON.stringify({ respuesta: "(modo prueba) Jaja, qué lindo.", tipo: "Neutral", sospecha: 0 }) }],
      usage: { input_tokens: 0, output_tokens: 0 } };
  if (!cliente) {
    const { default: Anthropic } = await import("@anthropic-ai/sdk");
    cliente = new Anthropic({ apiKey: cfg.clave });
  }
  return await cliente.messages.create(cuerpo);
}

function responder(res, codigo, obj) {
  res.writeHead(codigo, { "content-type": "application/json" });
  res.end(JSON.stringify(obj));
}
const error = (res, codigo, msg) => responder(res, codigo, { type: "error", error: { type: "wingmen_limite", message: msg } });

export const servidor = http.createServer(async (req, res) => {
  if (req.method === "GET" && req.url === "/salud") {
    alDia();
    return responder(res, 200, { ok: true, conClave: !!cfg.clave, prueba: cfg.prueba, tokensHoy: uso.tokens, tope: cfg.tokensDia });
  }
  if (req.method !== "POST" || req.url !== "/v1/messages") return error(res, 404, "No existe");
  if (!cfg.clave && !cfg.prueba) return error(res, 503, "El servidor no tiene clave: el juego usa sus respuestas normales");

  const jugador = String(req.headers["x-wingmen-jugador"] || "").slice(0, 64) || "anonimo";
  const ip = req.socket.remoteAddress || "?";
  for (const llave of ["j:" + jugador, "ip:" + ip]) {
    const motivo = revisar(llave);
    if (motivo) return error(res, 429, motivo);
  }

  let texto = "";
  for await (const parte of req) { texto += parte; if (texto.length > 200_000) return error(res, 413, "Petición muy grande"); }
  let cuerpo;
  try { cuerpo = JSON.parse(texto); } catch { return error(res, 400, "JSON inválido"); }
  if (!Array.isArray(cuerpo.messages)) return error(res, 400, "Faltan los mensajes");
  // El servidor manda: modelo fijo, tope de salida y nada de herramientas
  cuerpo.model = cfg.modelo;
  cuerpo.max_tokens = Math.min(+cuerpo.max_tokens || cfg.maxTokens, cfg.maxTokens);
  delete cuerpo.tools; delete cuerpo.stream;

  anotar("j:" + jugador); anotar("ip:" + ip);
  try {
    const r = await llamar(cuerpo);
    const u = r.usage || {};
    uso.tokens += (u.input_tokens || 0) + (u.output_tokens || 0) + (u.cache_creation_input_tokens || 0) + (u.cache_read_input_tokens || 0);
    guardar();
    responder(res, 200, r);
  } catch (e) {
    const codigo = e?.status && e.status >= 400 ? e.status : 502;
    console.error("Error de la API:", codigo, e?.message);
    error(res, codigo, "La IA no respondió");
  }
});

if (process.argv[1] && process.argv[1].endsWith("servidor.js"))
  servidor.listen(cfg.puerto, () =>
    console.log(`Servidor IA en http://localhost:${cfg.puerto}  ·  ${cfg.clave ? "con clave" : cfg.prueba ? "MODO PRUEBA" : "SIN CLAVE (no gasta nada)"}  ·  tope ${cfg.tokensDia} tokens/día`));
