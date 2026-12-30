import { z } from "zod";

const optionalText = (max) => z.string().max(max).nullable().optional();
const id = z.number().int().positive().max(2147483647);
export const meresiPontSchema = z.object({
  helyiseg: optionalText(200), megnevezes: z.string().trim().min(1).max(300), mod: z.string().trim().min(1).max(20),
  vedelemHelye: optionalText(100), vedelemTipusa: optionalText(100), aramkorTipus: z.enum(["Eloszto", "Vegaramkor"]).nullable().optional(),
  avk: z.boolean().optional(), avkJele: optionalText(50), ertekOhm: z.number().min(0).max(100000).nullable().optional(), megjegyzes: optionalText(500)
}).strict();
export const avkSchema = z.object({
  helye: z.string().trim().min(1).max(50), tipus: optionalText(100), in: optionalText(10), iDn: optionalText(10), un: optionalText(10), polusszam: optionalText(2),
  iDnMertL1: optionalText(10), iDnMertL2: optionalText(10), iDnMertL3: optionalText(10), t1xL1: optionalText(10), t1xL2: optionalText(10), t1xL3: optionalText(10)
}).strict();
export const hordozhatoEszkozSchema = z.object({
  megnevezes: z.string().trim().min(1).max(300), helyiseg: optionalText(200), tipus: optionalText(200), azonosito: optionalText(200),
  vedelmiOsztaly: z.enum(["", "I", "II", "III"]).nullable().optional(), telj: optionalText(50),
  megtekint: z.enum(["", "MF", "NMF"]).nullable().optional(), folyt: optionalText(100), szigell: optionalText(100),
  szivargo: optionalText(100), megjegyzes: optionalText(500)
}).strict();
const vbfMuszerSchema = z.object({ tipus: optionalText(200), gyariSzam: optionalText(100), kalibralas: optionalText(100) }).strict();
const vbfSchema = z.object({
  vizsgalatTargya: optionalText(1000), vizsgaltBerendezes: optionalText(1000), megrendelo: optionalText(500), vizsgalatIdotartama: optionalText(200),
  megjegyzes: optionalText(500), uzemiKisero: optionalText(1000), kapcsolatTarto: optionalText(1000), felulvizsgaloNev: optionalText(200),
  felulvizsgaloBizonyitvany: optionalText(100), felulvizsgaloKepzes: optionalText(200), segitoFelulvizsgalo: optionalText(200),
  segitoBizonyitvany: optionalText(100), segitoKepzes: optionalText(200), ellenor: optionalText(200), ellenorBizonyitvany: optionalText(100),
  ellenorKepzes: optionalText(200), muszerek: z.array(vbfMuszerSchema).max(20).nullable().optional(),
  kovetkezoFelulvizsgalatTipus: optionalText(30), kovetkezoFelulvizsgalatEgyeb: optionalText(300),
  kovetkezoFelulvizsgalatDatum: z.string().date().nullable().optional(), hataridoTipus: optionalText(30), hataridoEgyeb: optionalText(300),
  minositoIratMegjegyzes: optionalText(1000), sablonErtekek: z.record(z.string().max(100), z.string().max(1000)).optional(),
  sablonMegjegyzesek: z.record(z.string().max(100), z.string().max(2000)).optional(),
  ellenorzesek: z.record(z.string().max(100), z.union([z.string().max(4000), z.boolean()])).optional()
}).strict();
export const meresSchema = z.object({
  ugyfelId: id, telephelyId: id, meresTipusId: id, datum: z.string().date(), megjegyzes: optionalText(1000), eredmeny: optionalText(500),
  kovetkezoDatum: z.string().date().nullable().optional(), vbfAdatok: vbfSchema.nullable().optional(),
  rendszerTipus: z.enum(["TN", "TT", "IT"]).nullable().optional(), meresiPontok: z.array(meresiPontSchema).max(300).nullable().optional(),
  avkSorok: z.array(avkSchema).max(50).nullable().optional(), hordozhatoEszkozok: z.array(hordozhatoEszkozSchema).max(300).nullable().optional(), hibak: optionalText(2000)
}).strict();
