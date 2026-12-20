import test from "node:test";
import assert from "node:assert/strict";
import { buildDraftPayload, createCrmConfig, getCatalog, createDraft } from "../src/crmApi.js";

const env = {
  CRM_API_URL: "https://crm.example.hu",
  CRM_AI_USERNAME: "adapter-user",
  CRM_AI_PASSWORD: "adapter-secret"
};

test("requires HTTPS or loopback HTTP", () => {
  assert.throws(() => createCrmConfig({ ...env, CRM_API_URL: "http://example.com" }), /HTTPS|loopback/);
  assert.doesNotThrow(() => createCrmConfig({ ...env, CRM_API_URL: "http://localhost:5000" }));
});

test("trims fields and rejects unsupported draft properties", () => {
  assert.deepEqual(buildDraftPayload("ugyfel", {
    nev: " Teszt Ügyfél ", adoszam: "123"
  }), { nev: "Teszt Ügyfél", adoszam: "123" });
  assert.throws(() => buildDraftPayload("ugyfel", { nev: "Teszt", extra: "tilos" }), /Nem támogatott/);
  assert.throws(() => buildDraftPayload("constructor", {}), /Érvénytelen/);
});

test("validates positive darabszam", () => {
  assert.throws(() => buildDraftPayload("hitelesites", {
    ugyfelId: 1, telephelyId: 2, eszkozTipusId: 3, datum: "2026-12-18", darabszam: 0
  }), /darabszam/);
});

test("catalog sends Basic authorization", async () => {
  const fetchImpl = async (url, options) => {
    assert.equal(url, "https://crm.example.hu/api/ai/katalogus");
    assert.equal(options.method, "GET");
    assert.equal(options.headers.Authorization, `Basic ${Buffer.from("adapter-user:adapter-secret").toString("base64")}`);
    return new Response(JSON.stringify({ ugyfelek: [] }), { status: 200, headers: { "Content-Type": "application/json" } });
  };
  assert.deepEqual(await getCatalog({}, env, fetchImpl), { ugyfelek: [] });
});

test("catalog sends bounded search and zero-based page", async () => {
  const fetchImpl = async (url, options) => {
    assert.equal(url, "https://crm.example.hu/api/ai/katalogus?kereses=Budapest&lap=2");
    assert.equal(options.method, "GET");
    return new Response(JSON.stringify({ ugyfelek: [], telephelyek: [], Csonkolt: true }), { status: 200 });
  };
  assert.deepEqual(await getCatalog({ kereses: "Budapest", lap: 2 }, env, fetchImpl), {
    ugyfelek: [], telephelyek: [], Csonkolt: true
  });
});

test("catalog rejects negative lap and overly long search", async () => {
  await assert.rejects(() => getCatalog({ lap: -1 }, env), /lap/);
  await assert.rejects(() => getCatalog({ lap: 10001 }, env), /lap/);
  await assert.rejects(() => getCatalog({ kereses: "x".repeat(101) }, env), /100/);
});

test("draft posts the exact contract and is not an update/delete", async () => {
  const fetchImpl = async (url, options) => {
    assert.equal(url, "https://crm.example.hu/api/ai/javaslatok");
    assert.equal(options.method, "POST");
    assert.deepEqual(JSON.parse(options.body), {
      tipus: "meres",
      adatok: { ugyfelId: 1, telephelyId: 2, meresTipusId: 3, datum: "2026-12-18" }
    });
    return new Response(JSON.stringify({ id: "draft-1", status: "pending" }), { status: 200 });
  };
  assert.deepEqual(await createDraft("meres", {
    ugyfelId: 1, telephelyId: 2, meresTipusId: 3, datum: "2026-12-18"
  }, env, fetchImpl), { id: "draft-1", status: "pending" });
});

test("HTTP failure is explicit and never exposes Basic credentials", async () => {
  const fetchImpl = async () => new Response("adapter-secret", { status: 500, statusText: "Server Error" });
  await assert.rejects(
    () => getCatalog({}, env, fetchImpl),
    (error) => error.message.includes("500") && !error.message.includes("adapter-secret")
  );
});
