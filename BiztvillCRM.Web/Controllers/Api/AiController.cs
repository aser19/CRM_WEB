using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using BiztvillCRM.Data;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;
using BiztvillCRM.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace BiztvillCRM.Web.Controllers.Api;

[ApiController]
[AllowAnonymous]
[EnableRateLimiting("ai")]
[Route("api/ai")]
public sealed class AiController(CrmDbContext db, UserManager<Felhasznalo> users, SignInManager<Felhasznalo> signIn,
    AiJavaslatService service, IWebHostEnvironment env, ILogger<AiController> logger) : ControllerBase
{
    public sealed class JavaslatRequest
    {
        [Required, StringLength(30)] public string Tipus { get; set; } = "";
        [Required] public JsonElement Adatok { get; set; }
    }

    private async Task<(Felhasznalo Ai, Felhasznalo Owner)?> BejelentkezesAsync()
    {
        if (!Request.IsHttps && !(env.IsDevelopment() && HttpContext.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip))) return null;
        if (!AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out var header) || !string.Equals(header.Scheme, "Basic", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(header.Parameter)) return null;
        string decoded;
        try { decoded = new UTF8Encoding(false, true).GetString(Convert.FromBase64String(header.Parameter)); }
        catch (FormatException) { return null; }
        catch (DecoderFallbackException) { return null; }
        var separator = decoded.IndexOf(':');
        if (separator <= 0 || separator == decoded.Length - 1) return null;
        var ai = await users.FindByNameAsync(decoded[..separator]);
        if (ai is null || !ai.Aktiv || !ai.LockoutEnabled) return null;
        var aiRoles = await users.GetRolesAsync(ai);
        if (aiRoles.Count != 1 || aiRoles[0] != nameof(FelhasznaloSzerepkor.Ai)) return null;
        if (!(await signIn.CheckPasswordSignInAsync(ai, decoded[(separator + 1)..], lockoutOnFailure: true)).Succeeded) return null;
        var ownerClaims = (await users.GetClaimsAsync(ai)).Where(c => c.Type == "crm:ai_owner").ToList();
        if (ownerClaims.Count != 1) return null;
        var owner = await users.FindByIdAsync(ownerClaims[0].Value);
        if (owner is null || !owner.Aktiv || owner.CegId != ai.CegId) return null;
        return (ai, owner);
    }

    [HttpGet("katalogus")]
    public async Task<IActionResult> Katalogus([FromQuery, StringLength(100)] string? kereses = null, [FromQuery, Range(0, 10000)] int lap = 0)
    {
        var login = await BejelentkezesAsync();
        if (login is null) return Unauthorized();
        var owner = login.Value.Owner;
        var cegId = owner.CegId;
        var ugyfelekJog = await service.JogosultAsync(owner, cegId, ModulJogosultsag.Ugyfelek);
        var meresJog = await service.JogosultAsync(owner, cegId, ModulJogosultsag.Meresek);
        var hitelesitesJog = await service.JogosultAsync(owner, cegId, ModulJogosultsag.Hitelesitesek);
        if (!ugyfelekJog && !meresJog && !hitelesitesJog) return StatusCode(StatusCodes.Status403Forbidden);
        var ugyfelQuery = db.Ugyfelek.AsNoTracking().Where(u => u.CegId == cegId && u.Aktiv);
        var telephelyQuery = db.Telephelyek.AsNoTracking().Where(t => t.Aktiv && t.Ugyfel != null && t.Ugyfel.CegId == cegId && t.Ugyfel.Aktiv);
        if (!string.IsNullOrWhiteSpace(kereses))
        {
            var keresett = kereses.Trim();
            ugyfelQuery = ugyfelQuery.Where(u => u.Nev.Contains(keresett));
            telephelyQuery = telephelyQuery.Where(t => t.Nev.Contains(keresett));
        }
        var ugyfelek = await ugyfelQuery.OrderBy(u => u.Nev).ThenBy(u => u.Id).Skip(lap * 500).Take(501).Select(u => new { u.Id, u.Nev, u.Adoszam, u.Cim, u.Email, u.Telefon }).ToListAsync();
        var telephelyek = await telephelyQuery.OrderBy(t => t.Nev).ThenBy(t => t.Id).Skip(lap * 500).Take(501).Select(t => new { t.Id, t.UgyfelId, t.Nev, t.Cim, t.Kapcsolattarto, t.Telefon, t.Email }).ToListAsync();
        var meresTipusok = meresJog ? await db.MeresTipusok.AsNoTracking().Where(t => t.Aktiv && t.FoMeres).OrderBy(t => t.Nev).Select(t => new { t.Id, t.Nev, t.SablonId }).ToListAsync() : [];
        var eszkozTipusok = hitelesitesJog ? await db.EszkozTipusok.AsNoTracking().Where(t => t.Aktiv).OrderBy(t => t.Nev).Select(t => new { t.Id, t.Nev }).ToListAsync() : [];
        var kiallito = meresJog ? await db.Cegek.AsNoTracking().Where(c => c.Id == cegId && c.Aktiv).Select(c => new { c.Id, c.Nev, c.Adoszam, c.Cim, c.Email, c.Telefon, Weboldal = c.Weboldal }).SingleOrDefaultAsync() : null;
        return Ok(new { Kiallito = kiallito, Ugyfelek = ugyfelek.Take(500), Telephelyek = telephelyek.Take(500), MeresTipusok = meresTipusok, EszkozTipusok = eszkozTipusok, Csonkolt = ugyfelek.Count > 500 || telephelyek.Count > 500 });
    }

    [HttpGet("modok")]
    public async Task<IActionResult> Modok()
    {
        var login = await BejelentkezesAsync();
        if (login is null) return Unauthorized();
        if (!await service.JogosultAsync(login.Value.Owner, login.Value.Owner.CegId, ModulJogosultsag.Meresek)) return StatusCode(StatusCodes.Status403Forbidden);
        return Ok(await db.ErintesvedelmiModOsztalyok.AsNoTracking().Where(x => x.Aktiv).OrderBy(x => x.Sorrend).Select(x => new { x.Nev, x.VanAvk, x.VanPeFolyt }).ToListAsync());
    }

    [HttpGet("tularamvedelem-tipusok")]
    public async Task<IActionResult> TularamvedelemTipusok([FromQuery, StringLength(100)] string? kereses = null, [FromQuery, Range(0, 10000)] int lap = 0)
    {
        var login = await BejelentkezesAsync();
        if (login is null) return Unauthorized();
        if (!await service.JogosultAsync(login.Value.Owner, login.Value.Owner.CegId, ModulJogosultsag.Meresek)) return StatusCode(StatusCodes.Status403Forbidden);
        var query = db.TularamvedelemTipusok.AsNoTracking().Where(x => x.Aktiv);
        if (!string.IsNullOrWhiteSpace(kereses)) query = query.Where(x => x.Nev.Contains(kereses.Trim()));
        var tipusok = await query.OrderBy(x => x.Nev).ThenBy(x => x.Id).Skip(lap * 100).Take(101).ToListAsync();
        return Ok(new { Tipusok = tipusok.Take(100).Select(x => new { x.Nev, x.FelulvizsgalasraVar, x.EgyediSzorzo }), Csonkolt = tipusok.Count > 100 });
    }

    [HttpPost("javaslatok")]
    [RequestSizeLimit(262144)]
    public async Task<IActionResult> Javaslat([FromBody] JavaslatRequest request)
    {
        var login = await BejelentkezesAsync();
        if (login is null) return Unauthorized();
        try
        {
            var owner = login.Value.Owner;
            if (!await service.JogosultAsync(owner, owner.CegId, AiJavaslatService.Modul(request.Tipus))) return StatusCode(StatusCodes.Status403Forbidden);
            if (request.Adatok.ValueKind != JsonValueKind.Object) return BadRequest("Az adatoknak JSON objektumnak kell lennie.");
            var json = request.Adatok.GetRawText();
            var adat = AiJavaslatService.Olvas(request.Tipus, json);
            await service.EllenorizKapcsolatokatAsync(adat, owner.CegId);
            var javaslat = new AiJavaslat { CegId = owner.CegId, TulajdonosId = owner.Id, AiFelhasznaloId = login.Value.Ai.Id, Tipus = request.Tipus, AdatokJson = json, Letrehozva = DateTime.UtcNow };
            db.AiJavaslatok.Add(javaslat);
            await db.SaveChangesAsync();
            logger.LogInformation("AI javaslat létrehozva: {Id}, {Tipus}, AI {AiId}, tulajdonos {OwnerId}, cég {CegId}", javaslat.Id, javaslat.Tipus, javaslat.AiFelhasznaloId, owner.Id, owner.CegId);
            return Ok(new { javaslat.Id, javaslat.Statusz, Uzenet = "Javaslat mentve, webes jóváhagyásra vár. Nem hozott létre végleges rekordot." });
        }
        catch (ValidationException ex) { return BadRequest(ex.Message); }
    }
}
