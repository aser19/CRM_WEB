# Copilot Instructions

## Project Guidelines
- User's preferred terminal shell is powershell.exe and workspace root is C:\Users\Ádám\source\repos\CRM_WEB. Use Blazor context and Visual Studio 2026.
- User prefers manual SQL script files for schema modifications instead of EF Core migrations, following the existing *_Migration.sql file convention in the BiztvillCRM.Data folder with idempotent IF NOT EXISTS checks.
- When debugging production API 500 errors in CRM_WEB, check for invalid JSON stored in path-list columns (e.g. Hitelesitesek.MunkalapPaths/BizonyitvanyPaths). Unescaped backslashes in Windows file paths stored as JSON can throw JsonException. Getters deserializing such JSON should be wrapped in try/catch.
- For túláramvédelmi EGYEB/olvadóbiztosíték (gL/gG fuse) types, the two circuit-type fields (KioldasiSzorzoElosztoAramkor / KioldasiSzorzoVegaramkor) store tripping multipliers (szorzó) read directly from the manufacturer's datasheet, NOT direct Zs max Ω values. Zs max is computed as Zs max = 230V / (In × szorzó). Do not change this to direct Ω storage again.

## Mobile Application Guidelines
- When developing the mobile (Android) application from the Blazor web CRM, include only read-only access to logs and authentications (certificates); editing and admin interfaces must remain accessible only via the web.

## Measurement Protocols Guidelines
- For melléklet (attachment) type measurement protocols (AVK, RB, SZI, etc.) in JegyzokonyvSzerkeszto.razor, each type needs: a dedicated standalone editor page (e.g. XySzerkeszto.razor) reached via a Lepes2XyTovabbAsync method and a TipusKod-conditional button in the wizard's step 2, plus its own QuestPDF-based IXyPdfService for PDF export (not Word) registered in Program.cs. 
- JegyzokonyvFormRouter.razor is currently an unused/orphan component, not the real wiring point.

## Razor Maintainability
- Keep each Razor page at or below 1200 lines; target below 800 lines for large forms by extracting focused components or separate pages. This is a maintainability and change-isolation limit, not a claim that source line count alone improves runtime performance.

## Overcurrent Protection Guidelines
- For túláramvédelmi (overcurrent protection) device types in CRM_WEB, "olvadóbiztosíték" (fuse) types use a special KarakterisztikaFeluliras value "EGYEB" with two manually entered kioldási szorzó (tripping multiplier) values taken directly from the manufacturer's gL/gG datasheet: one for elosztó áramkör (distribution circuit, 5s disconnection) and one for végáramkör (final circuit, 0.4s disconnection). Zs max is computed the same way as for A/B/C/D: Zs max = 230V / (In × szorzó). The measurement point (MeresiPontSor.AramkorTipus) must record which circuit type applies so validation picks the correct multiplier/field.
- For "túláramvédelmi relé" (overcurrent protection relay) types, the KarakterisztikaFeluliras value is "EGYEB" with a single manually entered kioldási szorzó value. The measurement point must record the relay type for validation.

- A felhasználónak magyar nyelven válaszoljon a rendszer, és minden felhasználói felület magyar nyelvű legyen.