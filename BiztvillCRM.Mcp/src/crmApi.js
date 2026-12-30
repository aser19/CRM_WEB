import { meresSchema } from "./meresiAdatok.js";

const REQUIRED_ENV = ["CRM_API_URL", "CRM_AI_USERNAME", "CRM_AI_PASSWORD"];

function missingEnvironment(env = process.env) {
  return REQUIRED_ENV.filter((name) => !env[name]?.trim());
}

function isLoopbackHostname(hostname) {
  return hostname === "localhost" || hostname === "127.0.0.1" || hostname === "::1" || hostname === "[::1]";
}

export function createCrmConfig(env = process.env) {
  const missing = missingEnvironment(env);
  if (missing.length) {
    throw new Error(`Hiányzó környezeti változók: ${missing.join(", ")}`);
  }

  let baseUrl;
  try {
    baseUrl = new URL(env.CRM_API_URL.trim());
  } catch {
    throw new Error("CRM_API_URL érvénytelen URL.");
  }

  if (baseUrl.protocol !== "https:" && !(baseUrl.protocol === "http:" && isLoopbackHostname(baseUrl.hostname))) {
    throw new Error("CRM_API_URL csak HTTPS lehet; HTTP csak loopback fejlesztési címhez engedélyezett.");
  }
  if (baseUrl.username || baseUrl.password) throw new Error("CRM_API_URL nem tartalmazhat hitelesítési adatokat.");

  baseUrl.hash = "";
  baseUrl.search = "";
  baseUrl.pathname = baseUrl.pathname.replace(/\/+$/, "") + "/";

  return {
    baseUrl,
    username: env.CRM_AI_USERNAME,
    password: env.CRM_AI_PASSWORD
  };
}

function readTextAndJson(text) {
  if (!text) return null;
  try {
    return JSON.parse(text);
  } catch {
    return text;
  }
}

function redact(text, secret) {
  if (!text || !secret) return text;
  return text.split(secret).join("[REDACTED]");
}

async function crmRequest(config, path, options = {}, fetchImpl = globalThis.fetch) {
  const url = new URL(path.replace(/^\/+/, ""), config.baseUrl).toString();
  const authorization = `Basic ${Buffer.from(`${config.username}:${config.password}`, "utf8").toString("base64")}`;

  let response;
  try {
    response = await fetchImpl(url, {
      ...options,
      redirect: "error",
      headers: {
        Accept: "application/json",
        ...(options.body ? { "Content-Type": "application/json" } : {}),
        Authorization: authorization,
        ...options.headers
      },
      signal: options.signal ?? AbortSignal.timeout(30000)
    });
  } catch (error) {
    const message = error?.name === "AbortError" || error?.name === "TimeoutError" ? "A CRM-kérés időtúllépés miatt megszakadt." : "Nem sikerült kapcsolódni a CRM API-hoz.";
    throw new Error(message);
  }

  const text = await response.text();
  const data = readTextAndJson(text);
  if (!response.ok) {
    let detail = null;
    if (typeof data === "object" && data !== null) {
      detail = data.message ?? data.error ?? data.title ?? null;
    } else if (typeof data === "string" && data.length) {
      detail = data;
    }
    const safeDetail = redact(redact(detail ? String(detail) : null, authorization), config.password)?.slice(0, 500);
    throw new Error(`CRM API hiba (${response.status}${response.statusText ? ` ${response.statusText}` : ""})${safeDetail ? `: ${safeDetail}` : "."}`);
  }

  return data;
}

function requireText(value, label) {
  if (typeof value !== "string" || !value.trim()) throw new Error(`${label} kötelező szöveg.`);
  return value.trim();
}

function optionalText(value) {
  if (value === undefined || value === null || value === "") return undefined;
  if (typeof value !== "string") throw new Error("Az opcionális mező nem szöveg.");
  return value.trim();
}

function requireId(value, label) {
  if (!Number.isInteger(value) || value < 1 || value > 2147483647) throw new Error(`${label} pozitív egész azonosító kell legyen.`);
  return value;
}

function buildDraftPayload(tipus, adatok) {
  if (!adatok || typeof adatok !== "object" || Array.isArray(adatok)) {
    throw new Error("Az adatok mezőnek JSON objektumnak kell lennie.");
  }

  const allowedFields = {
    ugyfel: ["nev", "adoszam", "cim", "email", "telefon"],
    telephely: ["ugyfelId", "nev", "cim", "kapcsolattarto", "telefon", "email"],
    meres: ["ugyfelId", "telephelyId", "meresTipusId", "datum", "megjegyzes", "eredmeny", "kovetkezoDatum", "vbfAdatok", "rendszerTipus", "meresiPontok", "avkSorok", "hordozhatoEszkozok", "hibak"],
    hitelesites: ["ugyfelId", "telephelyId", "eszkozTipusId", "datum", "darabszam", "eszkozAzonosito", "megjegyzes"]
  };
  if (!Object.hasOwn(allowedFields, tipus)) throw new Error('Érvénytelen tipus. Elfogadott értékek: "ugyfel", "telephely", "meres", "hitelesites".');
  const unknown = Object.keys(adatok).filter(key => !allowedFields[tipus].includes(key));
  if (unknown.length) throw new Error(`Nem támogatott mezők: ${unknown.join(", ")}`);

  const payloads = {
    ugyfel: () => {
      const result = { nev: requireText(adatok.nev, "nev") };
      for (const key of ["adoszam", "cim", "email", "telefon"]) {
        const value = optionalText(adatok[key]);
        if (value !== undefined) result[key] = value;
      }
      return result;
    },
    telephely: () => {
      const result = {
        ugyfelId: requireId(adatok.ugyfelId, "ugyfelId"),
        nev: requireText(adatok.nev, "nev")
      };
      for (const key of ["cim", "kapcsolattarto", "telefon", "email"]) {
        const value = optionalText(adatok[key]);
        if (value !== undefined) result[key] = value;
      }
      return result;
    },
    meres: () => meresSchema.parse(adatok),
    hitelesites: () => {
      const darabszam = adatok.darabszam;
      if (!Number.isInteger(darabszam) || darabszam < 1 || darabszam > 100000) throw new Error("darabszam 1 és 100000 közötti egész szám kell legyen.");
      const result = {
        ugyfelId: requireId(adatok.ugyfelId, "ugyfelId"),
        telephelyId: requireId(adatok.telephelyId, "telephelyId"),
        eszkozTipusId: requireId(adatok.eszkozTipusId, "eszkozTipusId"),
        datum: requireText(adatok.datum, "datum"),
        darabszam
      };
      for (const key of ["eszkozAzonosito", "megjegyzes"]) {
        const value = optionalText(adatok[key]);
        if (value !== undefined) result[key] = value;
      }
      return result;
    }
  };

  return payloads[tipus]();
}

export async function getCatalog(options = {}, env = process.env, fetchImpl = globalThis.fetch) {
  const kereses = options.kereses === undefined || options.kereses === null
    ? undefined
    : requireText(options.kereses, "kereses");
  if (kereses !== undefined && kereses.length > 100) {
    throw new Error("kereses legfeljebb 100 karakter lehet.");
  }

  const lap = options.lap;
  if (lap !== undefined && (!Number.isInteger(lap) || lap < 0 || lap > 10000)) {
    throw new Error("lap 0 és 10000 közötti egész szám kell legyen.");
  }

  const query = new URLSearchParams();
  if (kereses !== undefined) query.set("kereses", kereses);
  if (lap !== undefined) query.set("lap", String(lap));
  const queryString = query.toString();
  const path = `api/ai/katalogus${queryString ? `?${queryString}` : ""}`;

  const config = createCrmConfig(env);
  return await crmRequest(config, path, { method: "GET" }, fetchImpl);
}

export async function getModok(env = process.env, fetchImpl = globalThis.fetch) {
  return crmRequest(createCrmConfig(env), "api/ai/modok", { method: "GET" }, fetchImpl);
}

export async function getVedelmek(options = {}, env = process.env, fetchImpl = globalThis.fetch) {
  const query = new URLSearchParams();
  if (options.kereses !== undefined) {
    const text = requireText(options.kereses, "kereses");
    if (text.length > 100) throw new Error("kereses legfeljebb 100 karakter lehet.");
    query.set("kereses", text);
  }
  if (options.lap !== undefined) {
    if (!Number.isInteger(options.lap) || options.lap < 0 || options.lap > 10000) throw new Error("Érvénytelen lap.");
    query.set("lap", String(options.lap));
  }
  const suffix = query.toString();
  return crmRequest(createCrmConfig(env), `api/ai/tularamvedelem-tipusok${suffix ? `?${suffix}` : ""}`, { method: "GET" }, fetchImpl);
}

export async function createDraft(tipus, adatok, env = process.env, fetchImpl = globalThis.fetch) {
  const config = createCrmConfig(env);
  const adatokTisztitva = buildDraftPayload(tipus, adatok);
  return await crmRequest(config, "api/ai/javaslatok", {
    method: "POST",
    body: JSON.stringify({ tipus, adatok: adatokTisztitva })
  }, fetchImpl);
}

export { buildDraftPayload };
