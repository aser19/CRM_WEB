import test from "node:test";
import assert from "node:assert/strict";
import { buildDraftPayload, createDraft, getModok, getVedelmek } from "../src/crmApi.js";

const env = { CRM_API_URL: "https://crm.example.hu", CRM_AI_USERNAME: "test.ai", CRM_AI_PASSWORD: "secret" };
const adat = { ugyfelId: 31, telephelyId: 111, meresTipusId: 5, datum: "2026-12-18", rendszerTipus: "TN", meresiPontok: [{ megnevezes: "Dómakna", mod: "EPH", ertekOhm: 0.18 }, { megnevezes: "Szivattyú", mod: "I/1", vedelemHelye: "TE1", vedelemTipusa: "BE510000", ertekOhm: 0.58 }], avkSorok: [{ helye: "TE1", polusszam: "2", iDn: "30", iDnMertL1: "20" }], hibak: "Megjegyzés" };

test("forwards raw point and RCD arrays unchanged", async () => {
  const fetchImpl = async (url, options) => {
    assert.equal(url, "https://crm.example.hu/api/ai/javaslatok");
    assert.deepEqual(JSON.parse(options.body), { tipus: "meres", adatok: adat });
    return new Response('{"id":42}', { status: 200 });
  };
  assert.deepEqual(await createDraft("meres", adat, env, fetchImpl), { id: 42 });
});

test("rejects computed, oversized and invalid point fields", () => {
  assert.throws(() => buildDraftPayload("meres", { ...adat, meresiPontok: [{ ...adat.meresiPontok[0], minosites: "MEGFELELT" }] }));
  assert.throws(() => buildDraftPayload("meres", { ...adat, meresiPontok: Array(301).fill(adat.meresiPontok[0]) }));
  assert.throws(() => buildDraftPayload("meres", { ...adat, meresiPontok: [{ megnevezes: "x", mod: "EPH", ertekOhm: -1 }] }));
  assert.throws(() => buildDraftPayload("meres", { ...adat, avkSorok: [{ helye: "x", eredmeny: "MF" }] }));
});

test("validates portable equipment fields and row limit", () => {
  const draft = { ugyfelId: 1, telephelyId: 2, meresTipusId: 3, datum: "2026-12-18", hordozhatoEszkozok: [{ megnevezes: "Fúró", szigell: "2,5" }] };
  assert.deepEqual(buildDraftPayload("meres", draft), draft);
  assert.throws(() => buildDraftPayload("meres", { ...draft, hordozhatoEszkozok: Array(301).fill(draft.hordozhatoEszkozok[0]) }));
  assert.throws(() => buildDraftPayload("meres", { ...draft, hordozhatoEszkozok: [{ megnevezes: "Fúró", megtekint: "igen" }] }));
  assert.throws(() => buildDraftPayload("meres", { ...draft, hordozhatoEszkozok: [{ megnevezes: "Fúró", minosites: "MF" }] }));
});

test("uses the protected reference endpoints", async () => {
  const urls = [];
  const fetchImpl = async (url) => { urls.push(url); return new Response("[]", { status: 200 }); };
  await getModok(env, fetchImpl);
  await getVedelmek({ kereses: "BE510000", lap: 1 }, env, fetchImpl);
  assert.deepEqual(urls, ["https://crm.example.hu/api/ai/modok", "https://crm.example.hu/api/ai/tularamvedelem-tipusok?kereses=BE510000&lap=1"]);
});
