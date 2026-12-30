import test from "node:test";
import assert from "node:assert/strict";
import http from "node:http";
import { fileURLToPath } from "node:url";
import { Client } from "@modelcontextprotocol/sdk/client/index.js";
import { StdioClientTransport } from "@modelcontextprotocol/sdk/client/stdio.js";

test("stdio MCP exposes numeric draft tools and forwards proposals to the CRM", async (t) => {
  const requests = [];
  const api = http.createServer(async (req, res) => {
    const chunks = [];
    for await (const chunk of req) chunks.push(chunk);
    requests.push({ method: req.method, url: req.url, auth: req.headers.authorization, body: Buffer.concat(chunks).toString() });
    res.writeHead(200, { "Content-Type": "application/json" });
    res.end(req.method === "GET" ? JSON.stringify({ ugyfelek: [{ id: 1, nev: "Teszt" }], csonkolt: false }) : JSON.stringify({ id: 42, statusz: "Fuggoben" }));
  });
  await new Promise(resolve => api.listen(0, "127.0.0.1", resolve));
  t.after(() => new Promise(resolve => api.close(resolve)));
  const transport = new StdioClientTransport({
    command: process.execPath,
    args: [fileURLToPath(new URL("../src/index.js", import.meta.url))],
    env: { ...process.env, CRM_API_URL: `http://127.0.0.1:${api.address().port}`, CRM_AI_USERNAME: "test.ai", CRM_AI_PASSWORD: "test-password" }
  });
  const client = new Client({ name: "verification", version: "1.0.0" });
  await client.connect(transport);
  t.after(() => client.close());

  const tools = await client.listTools();
  const meresTool = tools.tools.find(tool => tool.name === "crm_javaslat_meres");
  assert.ok(meresTool);
  assert.equal(meresTool.inputSchema.properties.ugyfelId.type, "integer");
  assert.ok(!tools.tools.some(tool => /torles|delete|jovahagy/i.test(tool.name)));

  const catalog = await client.callTool({ name: "crm_katalogus", arguments: { kereses: "Teszt", lap: 1 } });
  assert.notEqual(catalog.isError, true);
  assert.match(catalog.content[0].text, /Teszt/);
  const adatok = { ugyfelId: 1, telephelyId: 2, meresTipusId: 3, datum: "2026-12-18", eredmeny: "Ellenőrzendő", vbfAdatok: { vizsgalatTargya: "Főelosztó", muszerek: [{ tipus: "Műszertípus", gyariSzam: "123", kalibralas: "2026-11" }], ellenorzesek: { Ellen5_Me_A: "MF" } }, rendszerTipus: "TN", meresiPontok: [{ megnevezes: "Dómakna", mod: "EPH", ertekOhm: 0.18 }], avkSorok: [{ helye: "TE1", polusszam: "2", iDnMertL1: "20" }] };
  const draft = await client.callTool({ name: "crm_javaslat_meres", arguments: adatok });
  assert.notEqual(draft.isError, true);
  assert.match(draft.content[0].text, /Fuggoben/);
  const hordozhato = { ugyfelId: 1, telephelyId: 2, meresTipusId: 4, datum: "2026-12-18", hordozhatoEszkozok: [{ megnevezes: "Fúró", vedelmiOsztaly: "II", szigell: "2,5" }] };
  const hordozhatoDraft = await client.callTool({ name: "crm_javaslat_meres", arguments: hordozhato });
  assert.notEqual(hordozhatoDraft.isError, true);
  assert.deepEqual(JSON.parse(requests[2].body), { tipus: "meres", adatok: hordozhato });
  const invalid = await client.callTool({ name: "crm_javaslat_meres", arguments: { ...hordozhato, hordozhatoEszkozok: [{ megnevezes: "Fúró", vedelmiOsztaly: "IV" }] } });
  assert.equal(invalid.isError, true);
  assert.equal(requests.length, 3);
  assert.equal(requests[0].url, "/api/ai/katalogus?kereses=Teszt&lap=1");
  assert.equal(requests[0].auth, `Basic ${Buffer.from("test.ai:test-password").toString("base64")}`);
  assert.equal(requests[1].method, "POST");
  assert.deepEqual(JSON.parse(requests[1].body), { tipus: "meres", adatok });
});
