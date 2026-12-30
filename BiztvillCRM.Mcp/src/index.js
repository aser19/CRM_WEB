import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { StdioServerTransport } from "@modelcontextprotocol/sdk/server/stdio.js";
import { z } from "zod";
import { getCatalog, createDraft, getModok, getVedelmek } from "./crmApi.js";
import { meresSchema } from "./meresiAdatok.js";

const server = new McpServer({
  name: "biztvillcrm",
  version: "1.0.0"
});

function textResult(value, isError = false) {
  const text = typeof value === "string" ? value : JSON.stringify(value, null, 2);
  return { content: [{ type: "text", text }], ...(isError ? { isError: true } : {}) };
}

function successDraftResult(result) {
  return textResult({
    ...((result && typeof result === "object") ? result : { eredmeny: result }),
    megjegyzes: "A javaslat csak tervezetként került létrehozásra. Jóváhagyáshoz nyissa meg a CRM webes felületét; az MCP adapter nem hagy jóvá vagy ír közvetlenül üzleti adatot."
  });
}

async function catalogHandler({ kereses, lap } = {}) {
  try {
    return textResult(await getCatalog({ kereses, lap }));
  } catch (error) {
    return textResult(`Katalógus lekérési hiba: ${error.message}`, true);
  }
}

server.registerTool("crm_katalogus", {
  title: "CRM katalógus",
  description: "A CRM tenanthez tartozó, csak olvasható kiállító-, ügyfél-, telephely- és referenciaadatok. Mérési javaslat előtt ellenőrizd a kiállítót, ügyfelet, telephelyet és mérés típust. kereses ügyfél- és telephelynevet szűr; lap nulla-alapú oldalszám, oldalanként maximum 500 ügyfél és 500 telephely. Ha csonkolt igaz, a következő lap is lekérhető.",
  inputSchema: z.object({
    kereses: z.string().trim().min(1).max(100).optional(),
    lap: z.number().int().min(0).max(10000).optional()
  }).strict()
}, catalogHandler);

server.registerTool("crm_modok", {
  title: "Érintésvédelmi módok", description: "Aktív mérési módok lekérdezése.", inputSchema: z.object({}).strict()
}, async () => { try { return textResult(await getModok()); } catch (error) { return textResult(error.message, true); } });
server.registerTool("crm_tularamvedelmek", {
  title: "Túláramvédelmi típusok", description: "Aktív túláramvédelmek keresése; csonkolt esetén lapozzon.",
  inputSchema: z.object({ kereses: z.string().trim().min(1).max(100).optional(), lap: z.number().int().min(0).max(10000).optional() }).strict()
}, async (options) => { try { return textResult(await getVedelmek(options)); } catch (error) { return textResult(error.message, true); } });

async function draftHandler(tipus, adatok) {
  try {
    return successDraftResult(await createDraft(tipus, adatok));
  } catch (error) {
    return textResult(`Javaslat létrehozási hiba: ${error.message}`, true);
  }
}

server.registerTool("crm_javaslat", {
  title: "CRM tervezeti javaslat",
  description: "Függőben lévő tervezetet hoz létre. Nincs jóváhagyás vagy közvetlen adatírás; a webes felületen kell jóváhagyni.",
  inputSchema: z.object({
    tipus: z.enum(["ugyfel", "telephely", "meres", "hitelesites"]),
    adatok: z.record(z.string(), z.unknown())
  }).strict()
}, async ({ tipus, adatok }) => draftHandler(tipus, adatok));

server.registerTool("crm_javaslat_ugyfel", {
  title: "CRM ügyféltervezet",
  description: "Új ügyfél függőben lévő tervezete.",
  inputSchema: z.object({
    nev: z.string().min(1), adoszam: z.string().optional(), cim: z.string().optional(), email: z.string().optional(), telefon: z.string().optional()
  }).strict()
}, async (adatok) => draftHandler("ugyfel", adatok));

server.registerTool("crm_javaslat_telephely", {
  title: "CRM telephely-tervezet",
  description: "Új telephely függőben lévő tervezete.",
  inputSchema: z.object({
    ugyfelId: z.number().int().positive().max(2147483647), nev: z.string().min(1), cim: z.string().optional(), kapcsolattarto: z.string().optional(), telefon: z.string().optional(), email: z.string().optional()
  }).strict()
}, async (adatok) => draftHandler("telephely", adatok));

server.registerTool("crm_javaslat_meres", {
  title: "CRM mérés-tervezet",
  description: "Új, tervezett mérés javaslata. Hordozható munkaeszközöknél a hordozhatoEszkozok sorai adhatók meg; jóváhagyás után ellenőrizni kell őket. VBF típusoknál a vbfAdatok mezőben megadhatók a vizsgálat kézzel rögzítendő adatai; az eredmény és határidő nem vált ki emberi felülvizsgálatot. Mérési pontoknál az Ω-minősítés előzetes, a PE és ÁVK kézi ellenőrzést igényel.",
  inputSchema: meresSchema
}, async (adatok) => draftHandler("meres", adatok));

server.registerTool("crm_javaslat_hitelesites", {
  title: "CRM hitelesítés-tervezet",
  description: "Új hitelesítés függőben lévő tervezete.",
  inputSchema: z.object({
    ugyfelId: z.number().int().positive().max(2147483647), telephelyId: z.number().int().positive().max(2147483647), eszkozTipusId: z.number().int().positive().max(2147483647), datum: z.string().min(1), darabszam: z.number().int().min(1).max(100000), eszkozAzonosito: z.string().optional(), megjegyzes: z.string().optional()
  }).strict()
}, async (adatok) => draftHandler("hitelesites", adatok));

const transport = new StdioServerTransport();
await server.connect(transport);
