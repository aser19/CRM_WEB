using BiztvillCRM.Shared.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BiztvillCRM.Data;

public class CrmDbContext(DbContextOptions<CrmDbContext> options) : IdentityDbContext<Felhasznalo>(options)
{

    // --- Cégek (tenants) ---
    public DbSet<Ceg> Cegek { get; set; }

    // --- Törzsadatok ---
    public DbSet<Ugyfel> Ugyfelek { get; set; }
    public DbSet<UgyfelCsoport> UgyfelCsoportok { get; set; }
    public DbSet<Telephely> Telephelyek { get; set; }
    public DbSet<Gyarto> Gyartok { get; set; }
    public DbSet<Munkaszam> Munkaszamok { get; set; }
    public DbSet<Eszkoz> Eszkozok { get; set; }
    public DbSet<Terminal> Terminalok { get; set; }
    public DbSet<EszkozTipus> EszkozTipusok { get; set; }
    public DbSet<KarbantartasTipus> KarbantartasTipusok { get; set; }
    public DbSet<KepzesTipus> KepzesTipusok { get; set; }

    // --- Mérések ---
    public DbSet<MeresTipus> MeresTipusok { get; set; }
    public DbSet<Meres> Meresek { get; set; }
    public DbSet<MeresVerzio> MeresVerziok { get; set; }
    public DbSet<Kalibracio> Kalibraciok { get; set; }
    public DbSet<ErintesvedelmiModOsztaly> ErintesvedelmiModOsztalyok { get; set; }  // ÚJ
    public DbSet<TularamvedelemTipus> TularamvedelemTipusok { get; set; }  // ÚJ

    // --- Hitelesítések ---
    public DbSet<Hatosag> Hatosagok { get; set; }
    public DbSet<Hitelesites> Hitelesitesek { get; set; }
    public DbSet<HitelesitesCsoport> HitelesitesCsoportok { get; set; }
    public DbSet<HitelesitesCsoportTag> HitelesitesCsoportTagok { get; set; }

    // --- Kötelező hitelesítések ---
    public DbSet<KotelezoHitelesites> KotelezoHitelesitesek { get; set; }

    // --- Tanúsítványok / Képzések ---
    public DbSet<Tanusitvany> Tanusitvanyok { get; set; }
    public DbSet<Kepzes> Kepzesek { get; set; }

    // --- Karbantartás ---
    public DbSet<Karbantartas> Karbantartasok { get; set; }

    // --- Jogszabályok ---
    public DbSet<Jogszabaly> Jogszabalyok { get; set; }
    public DbSet<MeresTipusJogszabaly> MeresTipusJogszabalyok { get; set; }
    public DbSet<JogszabalyTag> JogszabalyTagek { get; set; }   // ÚJ
    public DbSet<MeresTag> MeresTagek { get; set; }   // ÚJ
    // --- Képzés szabályok ---
    public DbSet<KepzesSzabaly> KepzesSzabalyok { get; set; }
    public DbSet<FelhasznaloErtesitesBeallitas> FelhasznaloErtesitesBeallitasok { get; set; }

    // --- Felülvizsgálók ---
    public DbSet<Felulvizsgalo> Felulvizsgalok { get; set; }
    public DbSet<FelulvizsgaloKepzes> FelulvizsgaloKepzesek { get; set; }
    public DbSet<KepzesTovabbkepzes> KepzesTovabbkepzesek { get; set; }
    public DbSet<MeresTipusKepzesKovetelemeny> MeresTipusKepzesKovetelemenyei { get; set; }

    // --- Email értesítések ---
    public DbSet<SmtpBeallitas> SmtpBeallitasok { get; set; }
    public DbSet<EmailSablon> EmailSablonok { get; set; }
    public DbSet<EmailBeallitas> EmailBeallitasok { get; set; }
    public DbSet<EmailKuldesNaplo> EmailKuldesNaplok { get; set; }
    public DbSet<AlapertelmezettEmailBeallitas> AlapertelmezettEmailBeallitasok { get; set; }

    // --- Munkavédelem ---
    public DbSet<MunkavedelmiOktatas> MunkavedelmiOktatasok { get; set; }
    public DbSet<MunkavedelmiOktatasResztvevo> MunkavedelmiOktatasResztvevok { get; set; }
    public DbSet<Kockazatertekeles> Kockazatertekelesek { get; set; }
    public DbSet<Zonaterkep> Zonaterkepek { get; set; }
    public DbSet<MunkaszamSzamlalo> MunkaszamSzamlalok { get; set; }
    public DbSet<LyukadasjelzoJegyzokonyvSzamlalo> LyukadasjelzoJegyzokonyvSzamlalok { get; set; }
    public DbSet<Helyiseg> Helyisegek { get; set; }

    // --- Jegyzőkönyv sablonok ---
    public DbSet<JegyzokonyvSablonTetel> JegyzokonyvSablonTetelek { get; set; }
    public DbSet<VizsgalatiSablon> VizsgalatiSablonok { get; set; }
    public DbSet<VizsgalatiSablonTetelErtek> VizsgalatiSablonTetelErtekek { get; set; }

    // --- Eszköz sablonok ---
    public DbSet<EszkozSablon> EszkozSablonok { get; set; }
    public DbSet<EszkozSablonAlkatresz> EszkozSablonAlkatreszek { get; set; }

    // --- Automatika futásnaplók ---
    public DbSet<AutomatikaFutasNaplo> AutomatikaFutasNaplok { get; set; }

    // --- Melléklet Jegyzőkönyvek ---
    public DbSet<MellekletJegyzokonyv> MellekletJegyzokonyvek { get; set; }

    // Túláramvédelem - ÁVK
    public DbSet<AvkVedelemTipus> AvkVedelemTipusok { get; set; }

    // Rb védelmi módok
    public DbSet<RbVedelmiMod> RbVedelmiModok { get; set; }

    // --- Lekérdezési tokenek ---
    public DbSet<UgyfelLekerdezesiToken> UgyfelLekerdezesiTokenek { get; set; }

    // --- Mérési csoportok ---
    public DbSet<MeresCsoport> MeresCsoportok { get; set; }
    public DbSet<MeresCsoportTag> MeresCsoportTagok { get; set; }

    // --- Súgó ---
    public DbSet<SugoKategoria> SugoKategoriak { get; set; }
    public DbSet<SugoTema> SugoTemak { get; set; }

    // --- Felhasználó-Cég kapcsolatok ---
    public DbSet<FelhasznaloCeg> FelhasznaloCegek { get; set; }
    public DbSet<AiJavaslat> AiJavaslatok { get; set; }

    // --- Üzemeltető modul ---
    public DbSet<UzemeltetoSablon> UzemeltetoSablonok { get; set; }
    public DbSet<UzemeltetoSablonMezo> UzemeltetoSablonMezok { get; set; }
    public DbSet<UzemeltetoAdat> UzemeltetoAdatok { get; set; }
    public DbSet<UzemeltetoSablonFelhasznalo> UzemeltetoSablonFelhasznalok { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --- SugoKategoria / SugoTema ---
        modelBuilder.Entity<SugoKategoria>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Icon).IsRequired().HasMaxLength(50);
        });

        modelBuilder.Entity<SugoTema>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Cim).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Leiras).IsRequired();
            entity.Property(e => e.VideoUrl).HasMaxLength(500);

            entity.HasOne(e => e.SugoKategoria)
                  .WithMany(k => k.Temak)
                  .HasForeignKey(e => e.SugoKategoriaId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // --- Ceg ---
        modelBuilder.Entity<Ceg>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Adoszam).HasMaxLength(20);
            entity.Property(e => e.Email).HasMaxLength(200);
            entity.Property(e => e.Telefon).HasMaxLength(50);
            entity.Property(e => e.Cim).HasMaxLength(500);
            entity.Property(e => e.Weboldal).HasMaxLength(500);
        });

        // --- Felhasznalo ---
        modelBuilder.Entity<Felhasznalo>(entity =>
        {
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Beosztas).HasMaxLength(100);
            entity.Property(e => e.Telefon).HasMaxLength(50);
            entity.HasOne(e => e.Ceg)
                  .WithMany(c => c.Felhasznalok)
                  .HasForeignKey(e => e.CegId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // --- FelhasznaloCeg (many-to-many extra cégek) ---
        modelBuilder.Entity<FelhasznaloCeg>(entity =>
        {
            entity.HasKey(fc => new { fc.FelhasznaloId, fc.CegId });

            entity.HasOne(fc => fc.Felhasznalo)
                  .WithMany(f => f.Cegek)
                  .HasForeignKey(fc => fc.FelhasznaloId);

            entity.HasOne(fc => fc.Ceg)
                  .WithMany(c => c.FelhasznaloCegek)
                  .HasForeignKey(fc => fc.CegId);
        });

        // --- Ugyfel ---
        modelBuilder.Entity<Ugyfel>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Adoszam).HasMaxLength(20);
            entity.Property(e => e.Email).HasMaxLength(200);
            entity.Property(e => e.Telefon).HasMaxLength(50);
            entity.Property(e => e.Cim).HasMaxLength(500);
            entity.HasOne(e => e.Ceg).WithMany(c => c.Ugyfelek).HasForeignKey(e => e.CegId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.UgyfelCsoport).WithMany(g => g.Tagok).HasForeignKey(e => e.UgyfelCsoportId).OnDelete(DeleteBehavior.SetNull);
        });

        // --- UgyfelCsoport ---
        modelBuilder.Entity<UgyfelCsoport>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).HasMaxLength(200);
        });

        // --- Telephely ---
        modelBuilder.Entity<Telephely>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Cim).HasMaxLength(500);
            entity.Property(e => e.Email).HasMaxLength(200);
            entity.Property(e => e.Telefon).HasMaxLength(50);
            entity.Property(e => e.Kapcsolattarto).HasMaxLength(200);
            entity.HasOne(e => e.Ugyfel).WithMany(u => u.Telephelyek).HasForeignKey(e => e.UgyfelId).OnDelete(DeleteBehavior.Restrict);
        });

        // --- Gyarto ---
        modelBuilder.Entity<Gyarto>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Orszag).HasMaxLength(100);
            entity.Property(e => e.Weboldal).HasMaxLength(500);
        });

        // --- Eszkoz ---
        modelBuilder.Entity<Eszkoz>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.GyariSzam).HasMaxLength(100);
            entity.Property(e => e.Tipus).HasMaxLength(100);
            entity.HasOne(e => e.Gyarto).WithMany().HasForeignKey(e => e.GyartoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Ugyfel).WithMany().HasForeignKey(e => e.UgyfelId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Telephely).WithMany().HasForeignKey(e => e.TelephelyId).OnDelete(DeleteBehavior.Restrict);
        });

        // --- Terminal ---
        modelBuilder.Entity<Terminal>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Azonosito).HasMaxLength(100);
            entity.Property(e => e.IpCim).HasMaxLength(50);
            entity.Property(e => e.Megjegyzes).HasMaxLength(1000);
            entity.HasOne(e => e.Telephely).WithMany().HasForeignKey(e => e.TelephelyId).OnDelete(DeleteBehavior.SetNull);
        });

        // --- MeresTipus ---
        modelBuilder.Entity<MeresTipus>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Leiras).HasMaxLength(1000);
            entity.Property(e => e.SablonId).HasMaxLength(100);
            entity.Property(e => e.JegyzokonyvPrefix).HasMaxLength(20).HasDefaultValue("JKV");

            // ✅ ÚJ: OCR Model ID konfiguráció
            entity.Property(e => e.OcrModelId).HasMaxLength(100);
        });

        // --- KepzesTipus ---
        modelBuilder.Entity<KepzesTipus>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Label).HasMaxLength(50);
            // Stabil, rendszer által használt azonosító kód (pl. "VVN_NEM_BIZONYITVANY"),
            // amely a Nev mezőtől függetlenül azonosítja a logikailag fontos képzéstípusokat.
            entity.Property(e => e.Kod).HasMaxLength(50);
            entity.Property(e => e.Leiras).HasMaxLength(1000);
        });

        // --- Meres ---
        modelBuilder.Entity<Meres>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Eredmeny).HasMaxLength(500);
            entity.Property(e => e.Megjegyzes).HasMaxLength(1000);
            entity.HasOne(e => e.Ugyfel).WithMany().HasForeignKey(e => e.UgyfelId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Telephely).WithMany().HasForeignKey(e => e.TelephelyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.MeresTipus).WithMany().HasForeignKey(e => e.MeresTipusId).OnDelete(DeleteBehavior.Restrict);
            // Many-to-many a tagekkel
            entity.HasMany(e => e.Tagek)
                  .WithMany()
                  .UsingEntity(j => j.ToTable("MeresTagKapcsolatok"));
            entity.Ignore(e => e.KulsoJegyzokonyvPathsLista);
        });

        // --- MeresVerzio ---
        modelBuilder.Entity<MeresVerzio>(entity =>
        {
            entity.ToTable("MeresVerziok", table =>
            {
                table.UseSqlOutputClause(false);
                table.HasCheckConstraint("CK_MeresVerziok_Verzioszam", "[Verzioszam] > 0");
                table.HasCheckConstraint("CK_MeresVerziok_LetrehozoId", "LEN(LTRIM(RTRIM([LetrehozoId]))) > 0");
                table.HasCheckConstraint("CK_MeresVerziok_PillanatkepJson", "ISJSON([PillanatkepJson]) = 1");
            });
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.MeresId, e.Verzioszam }).IsUnique();
            entity.Property(e => e.LetrehozoId).HasMaxLength(450).IsRequired();
            entity.Property(e => e.PillanatkepJson).IsRequired();
            entity.HasOne(e => e.Meres).WithMany().HasForeignKey(e => e.MeresId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Ceg).WithMany().HasForeignKey(e => e.CegId).OnDelete(DeleteBehavior.Restrict);
        });

        // --- MeresTag ---   ÚJ
        modelBuilder.Entity<MeresTag>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Szin).IsRequired().HasMaxLength(20);
        });

        // --- Kalibracio ---
        modelBuilder.Entity<Kalibracio>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Bizonyitvany).HasMaxLength(200);
            entity.Property(e => e.Elvegzo).HasMaxLength(200);
            entity.Property(e => e.Megjegyzes).HasMaxLength(1000);
            entity.HasOne(e => e.Eszkoz).WithMany().HasForeignKey(e => e.EszkozId).OnDelete(DeleteBehavior.Restrict);
        });

        // --- Hatosag ---
        modelBuilder.Entity<Hatosag>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Rovidites).HasMaxLength(100);  // <-- 20-ról 100-ra növelve
            entity.Property(e => e.Cim).HasMaxLength(500);
            entity.Property(e => e.Weboldal).HasMaxLength(500);
        });

        // --- EszkozTipus ---
        modelBuilder.Entity<EszkozTipus>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
        });

        // --- Hitelesites ---
        modelBuilder.Entity<Hitelesites>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Megjegyzes).HasMaxLength(1000);
            entity.HasOne(e => e.Ugyfel).WithMany().HasForeignKey(e => e.UgyfelId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.Telephely).WithMany().HasForeignKey(e => e.TelephelyId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.EszkozTipus).WithMany().HasForeignKey(e => e.EszkozTipusId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Hatosag).WithMany().HasForeignKey(e => e.HatosagId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.Munkaszam).WithMany().HasForeignKey(e => e.MunkaszamId).OnDelete(DeleteBehavior.SetNull);
            entity.Ignore(e => e.LyukadasjelzoAdatok);
            entity.Ignore(e => e.JegyzokonyvPathsLista);
        });

        // --- Tanusitvany ---
        modelBuilder.Entity<Tanusitvany>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Szam).HasMaxLength(100);
            entity.Property(e => e.Megjegyzes).HasMaxLength(1000);
            entity.HasOne(e => e.Ugyfel).WithMany().HasForeignKey(e => e.UgyfelId).OnDelete(DeleteBehavior.Restrict);
        });

        // --- Kepzes ---
        modelBuilder.Entity<Kepzes>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.BizonyitvanySzam).HasMaxLength(100);
            entity.Property(e => e.TovabbkepzesSzam).HasMaxLength(100);
            entity.Property(e => e.FelujtoKepzesSzam).HasMaxLength(100);
            entity.Property(e => e.Megjegyzes).HasMaxLength(1000);
            entity.HasOne(e => e.KepzesTipus).WithMany(t => t.Kepzesek).HasForeignKey(e => e.KepzesTipusId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.Ceg).WithMany().HasForeignKey(e => e.CegId).OnDelete(DeleteBehavior.Restrict);
        });

        // --- KarbantartasTipus ---
        modelBuilder.Entity<KarbantartasTipus>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Leiras).HasMaxLength(1000);
        });

        // --- Karbantartas (frissített) ---
        modelBuilder.Entity<Karbantartas>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Leiras).HasMaxLength(1000);
            entity.Property(e => e.Elvegzo).HasMaxLength(200);
            entity.HasOne(e => e.Ceg).WithMany().HasForeignKey(e => e.CegId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Ugyfel).WithMany().HasForeignKey(e => e.UgyfelId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Telephely).WithMany().HasForeignKey(e => e.TelephelyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.KarbantartasTipus).WithMany().HasForeignKey(e => e.KarbantartasTipusId).OnDelete(DeleteBehavior.Restrict);
        });

        // --- Jogszabaly ---
        modelBuilder.Entity<Jogszabaly>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Szam).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Cim).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Leiras).HasMaxLength(2000);
            entity.Property(e => e.Url).HasMaxLength(500);
            entity.Property(e => e.Megjegyzes).HasMaxLength(1000);
            // Many-to-many a tagekkel
            entity.HasMany(e => e.Tagek)
                  .WithMany()
                  .UsingEntity(j => j.ToTable("JogszabalyTagKapcsolatok"));
        });

        // --- JogszabalyTag ---   ÚJ
        modelBuilder.Entity<JogszabalyTag>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Szin).IsRequired().HasMaxLength(20);
        });

        // KepzesSzabaly konfigurálása
        modelBuilder.Entity<KepzesSzabaly>(entity =>
        {
            entity.ToTable("KepzesSzabalyok");

            entity.HasOne(s => s.ForrasKepzesTipus)
                  .WithMany(k => k.ForrasSzabalyok)
                  .HasForeignKey(s => s.ForrasKepzesTipusId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(s => s.CelKepzesTipus)
                  .WithMany(k => k.CelSzabalyok)
                  .HasForeignKey(s => s.CelKepzesTipusId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Ugyanaz a szabály ne lehessen kétszer
            entity.HasIndex(s => new { s.Tipus, s.ForrasKepzesTipusId, s.CelKepzesTipusId })
                  .IsUnique();
        });

        modelBuilder.Entity<FelhasznaloErtesitesBeallitas>(entity =>
        {
            entity.ToTable("FelhasznaloErtesitesBeallitasok");
            entity.HasIndex(e => e.FelhasznaloId).IsUnique();
        });

        // --- Felulvizsgalo ---
        modelBuilder.Entity<Felulvizsgalo>(entity =>
        {
            entity.ToTable("Felulvizsgalok");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Email).HasMaxLength(200);
            entity.Property(e => e.Telefon).HasMaxLength(50);
            entity.Property(e => e.Megjegyzes).HasMaxLength(1000);
            entity.HasOne(e => e.Ceg).WithMany().HasForeignKey(e => e.CegId).OnDelete(DeleteBehavior.Restrict);
        });

        // --- FelulvizsgaloKepzes ---
        modelBuilder.Entity<FelulvizsgaloKepzes>(entity =>
        {
            entity.ToTable("FelulvizsgaloKepzesek");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.BizonyitvanySzam).HasMaxLength(100);
            entity.Property(e => e.Megjegyzes).HasMaxLength(1000);
            
            entity.HasOne(e => e.Felulvizsgalo)
                  .WithMany(f => f.Kepzesek)
                  .HasForeignKey(e => e.FelulvizsgaloId)
                  .OnDelete(DeleteBehavior.Cascade);
                  
            entity.HasOne(e => e.KepzesTipus)
                  .WithMany()
                  .HasForeignKey(e => e.KepzesTipusId)
                  .OnDelete(DeleteBehavior.SetNull);
            
            // Egy felülvizsgálónak egy képzéstípusból csak egy lehet
            entity.HasIndex(e => new { e.FelulvizsgaloId, e.KepzesTipusId }).IsUnique();
        });

        // --- KepzesTovabbkepzes ---
        modelBuilder.Entity<KepzesTovabbkepzes>(entity =>
        {
            entity.ToTable("KepzesTovabbkepzesek");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.BizonyitvanySzam).HasMaxLength(100);
            entity.Property(e => e.Hely).HasMaxLength(200);
            entity.Property(e => e.Megjegyzes).HasMaxLength(1000);
            
            entity.HasOne(e => e.FelulvizsgaloKepzes)
                  .WithMany(k => k.Tovabbkepzesek)
                  .HasForeignKey(e => e.FelulvizsgaloKepzesId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // --- MeresTipusKepzesKovetelemeny ---
        modelBuilder.Entity<MeresTipusKepzesKovetelemeny>(entity =>
        {
            entity.ToTable("MeresTipusKepzesKovetelemenyei");
            entity.HasKey(e => e.Id);
            
            entity.HasOne(e => e.MeresTipus)
                  .WithMany(m => m.KepzesKovetelemenyei)
                  .HasForeignKey(e => e.MeresTipusId)
                  .OnDelete(DeleteBehavior.Cascade);
                  
            entity.HasOne(e => e.KepzesTipus)
                  .WithMany()
                  .HasForeignKey(e => e.KepzesTipusId)
                  .OnDelete(DeleteBehavior.Restrict);
            
            entity.Property(e => e.SablonLabel).HasMaxLength(50);
            
            // Ugyanaz a képzés ne legyen kétszer ugyanazon mérés típusnál
            entity.HasIndex(e => new { e.MeresTipusId, e.KepzesTipusId }).IsUnique();
        });

        // Seed adatok az EszkozTipus-hoz:
        modelBuilder.Entity<EszkozTipus>().HasData(
            new EszkozTipus { Id = 1, Nev = "Kútoszlop", Aktiv = true, Letrehozva = new DateTime(2024, 1, 1) },
            new EszkozTipus { Id = 2, Nev = "Szintmérő", Aktiv = true, Letrehozva = new DateTime(2024, 1, 1) },
            new EszkozTipus { Id = 3, Nev = "Átfolyásmérő", Aktiv = true, Letrehozva = new DateTime(2024, 1, 1) },
            new EszkozTipus { Id = 4, Nev = "Tartály", Aktiv = true, Letrehozva = new DateTime(2024, 1, 1) }
        );

        // Seed adatok a KarbantartasTipus-hoz:
        modelBuilder.Entity<KarbantartasTipus>().HasData(
            new KarbantartasTipus { Id = 1, Nev = "Eseti karbantartás", IsmetlodesHonap = 0, Aktiv = true, Letrehozva = new DateTime(2024, 1, 1) },
            new KarbantartasTipus { Id = 2, Nev = "Negyedéves karbantartás", IsmetlodesHonap = 3, Aktiv = true, Letrehozva = new DateTime(2024, 1, 1) },
            new KarbantartasTipus { Id = 3, Nev = "Féléves karbantartás", IsmetlodesHonap = 6, Aktiv = true, Letrehozva = new DateTime(2024, 1, 1) },
            new KarbantartasTipus { Id = 4, Nev = "Éves karbantartás", IsmetlodesHonap = 12, Aktiv = true, Letrehozva = new DateTime(2024, 1, 1) }
        );

        // Seed adatok a KepzesTipus-hoz:
        modelBuilder.Entity<KepzesTipus>().HasData(
            new KepzesTipus { Id = 1, Nev = "Alapító okirat szerinti képzés", Aktiv = true, Letrehozva = new DateTime(2024, 1, 1) },
            new KepzesTipus { Id = 2, Nev = "ISO 9001:2015 átállási képzés", Aktiv = true, Letrehozva = new DateTime(2024, 1, 1) },
            new KepzesTipus { Id = 3, Nev = "Minőségügyi auditor képzés", Aktiv = true, Letrehozva = new DateTime(2024, 1, 1) },
            new KepzesTipus { Id = 4, Nev = "Vezetői képzés", Aktiv = true, Letrehozva = new DateTime(2024, 1, 1) }
        );

        // --- SmtpBeallitas ---
        modelBuilder.Entity<SmtpBeallitas>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SzerverCim).IsRequired().HasMaxLength(200);
            entity.Property(e => e.FelhasznaloNev).HasMaxLength(200);
            entity.Property(e => e.Jelszo).HasMaxLength(500);
            entity.Property(e => e.KuldoNev).HasMaxLength(200);
            entity.Property(e => e.KuldoEmail).HasMaxLength(200);
        });

        // --- EmailSablon ---
        modelBuilder.Entity<EmailSablon>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Targy).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Szoveg).IsRequired();
            entity.HasOne(e => e.Ceg).WithMany().HasForeignKey(e => e.CegId).OnDelete(DeleteBehavior.Cascade);
        });

        // --- EmailBeallitas ---
        modelBuilder.Entity<EmailBeallitas>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EgyediEmailCimek).HasMaxLength(2000);
            entity.HasOne(e => e.Ceg).WithMany().HasForeignKey(e => e.CegId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => e.CegId).IsUnique(); // Egy cégnek egy beállítása lehet
        });

        // --- EmailKuldesNaplo ---
        modelBuilder.Entity<EmailKuldesNaplo>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Cimzett).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Targy).HasMaxLength(500);
            entity.Property(e => e.Hiba).HasMaxLength(2000);
            entity.HasIndex(e => e.Kuldve);
        });

        // --- MunkaszamSzamlalo ---
        modelBuilder.Entity<MunkaszamSzamlalo>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.CegId, e.Ev }).IsUnique();
            entity.HasOne(e => e.Ceg)
                  .WithMany()
                  .HasForeignKey(e => e.CegId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // --- LyukadasjelzoJegyzokonyvSzamlalo ---
        modelBuilder.Entity<LyukadasjelzoJegyzokonyvSzamlalo>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.CegId, e.Ev }).IsUnique();
            entity.HasOne(e => e.Ceg)
                  .WithMany()
                  .HasForeignKey(e => e.CegId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Helyiseg konfigurálása
        modelBuilder.Entity<Helyiseg>(entity =>
        {
            entity.ToTable("Helyisegek");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Letrehozva).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasOne(e => e.Telephely).WithMany().HasForeignKey(e => e.TelephelyId).OnDelete(DeleteBehavior.Restrict);
        });

        // EszkozSablon konfiguráció
        modelBuilder.Entity<EszkozSablon>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Megnevezes).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Tipus).HasMaxLength(100);
            entity.Property(e => e.Azonosito).HasMaxLength(100);
            entity.Property(e => e.VedelmiOsztaly).HasMaxLength(10);
            entity.Property(e => e.Telj).HasMaxLength(20);
            entity.Property(e => e.Megtekint).HasMaxLength(10);
            
            // ✅ MÓDOSÍTOTT: CegId nullable, NULL = globális sablon
            entity.HasOne(e => e.Ceg)
                .WithMany()
                .HasForeignKey(e => e.CegId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(false);  // ✅ NULLABLE

            entity.HasIndex(e => new { e.CegId, e.Megnevezes });
        });

        // EszkozSablonAlkatresz konfiguráció
        modelBuilder.Entity<EszkozSablonAlkatresz>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Megnevezes).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Tipus).HasMaxLength(100);
            entity.Property(e => e.Azonosito).HasMaxLength(100);
            
            entity.HasOne(e => e.EszkozSablon)
                .WithMany(s => s.Alkatreszek)
                .HasForeignKey(e => e.EszkozSablonId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.EszkozSablonId, e.Sorrend });
        });

        // --- AutomatikaFutasNaplo --- (ÚJ)
        modelBuilder.Entity<AutomatikaFutasNaplo>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Hiba).HasMaxLength(2000);
            entity.HasIndex(e => e.FutasiIdo).IsDescending();
            entity.HasIndex(e => new { e.Sikeres, e.FutasiIdo });
        });

        // --- ErintesvedelmiModOsztaly ---
        modelBuilder.Entity<ErintesvedelmiModOsztaly>(entity =>
        {
            entity.ToTable("ErintesvedelmiModOsztalyok");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Leiras).HasMaxLength(500);
        });

        // Seed adatok az ErintesvedelmiModOsztaly-hoz:
        modelBuilder.Entity<ErintesvedelmiModOsztaly>().HasData(
            new ErintesvedelmiModOsztaly 
            { 
                Id = 1, 
                Nev = "I/0Ω", 
                Leiras = "I. védelmi osztály, 0 ohm ellenállás", 
                Aktiv = true, 
                Sorrend = 1, 
                Letrehozva = new DateTime(2024, 1, 1) 
            },
            new ErintesvedelmiModOsztaly 
            { 
                Id = 2, 
                Nev = "II/Ω", 
                Leiras = "II. védelmi osztály (kettős vagy megerősített szigetelés)", 
                Aktiv = true, 
                Sorrend = 2, 
                Letrehozva = new DateTime(2024, 1, 1) 
            },
            new ErintesvedelmiModOsztaly 
            { 
                Id = 3, 
                Nev = "III/Ω", 
                Leiras = "III. védelmi osztály (SELV/PELV - kisfeszültség)", 
                Aktiv = true, 
                Sorrend = 3, 
                Letrehozva = new DateTime(2024, 1, 1) 
            },
            new ErintesvedelmiModOsztaly 
            { 
                Id = 4, 
                Nev = "I/0Ω", 
                Leiras = "I. védelmi osztály - alternatív", 
                Aktiv = true, 
                Sorrend = 4, 
                Letrehozva = new DateTime(2024, 1, 1) 
            }
        );

        // --- TularamvedelemTipus ---
        modelBuilder.Entity<TularamvedelemTipus>(entity =>
        {
            entity.ToTable("TularamvedelemTipusok");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.Nev).IsUnique();
            entity.Property(e => e.Leiras).HasMaxLength(500);
            entity.Property(e => e.NevlegesAram).HasPrecision(10, 2);
            entity.Property(e => e.KarakterisztikaFeluliras).HasMaxLength(10); // ÚJ - "EGYEB" is belefér
            entity.Property(e => e.KioldasiSzorzoElosztoAramkor).HasPrecision(18, 2);
            entity.Property(e => e.KioldasiSzorzoVegaramkor).HasPrecision(18, 2);
            entity.Ignore(e => e.Karakterisztika);        // számított, nem tárolt
            entity.Ignore(e => e.KikapcsolasiSzorzo);    // számított, nem tárolt
            entity.Ignore(e => e.MaxHurokimpedancia);     // számított, nem tárolt
            entity.Ignore(e => e.Ia);                     // számított, nem tárolt
            entity.Ignore(e => e.EgyediSzorzo);           // számított, nem tárolt
        });

                // --- MeresCsoport ---
        modelBuilder.Entity<MeresCsoport>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(150);
            entity.Property(e => e.Leiras).HasMaxLength(500);

            entity.HasOne(e => e.FoMeresTipus)
                .WithMany()
                .HasForeignKey(e => e.FoMeresTipusId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // --- MeresCsoportTag ---
        modelBuilder.Entity<MeresCsoportTag>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Megjegyzes).HasMaxLength(500);

            entity.HasOne(e => e.MeresCsoport)
                .WithMany(c => c.Tagok)
                .HasForeignKey(e => e.MeresCsoportId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.MeresTipus)
                .WithMany()
                .HasForeignKey(e => e.MeresTipusId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new { e.MeresCsoportId, e.MeresTipusId }).IsUnique();
        });

        // Seed adatok
        modelBuilder.Entity<TularamvedelemTipus>().HasData(
            new TularamvedelemTipus 
            { 
                Id = 1, 
                Nev = "A9Z422316", 
                NevlegesAram = 16, 
                Leiras = "Schneider Electric 16A típusú védőkapcsoló",
                Aktiv = true, 
                Letrehozva = new DateTime(2024, 1, 1) 
            },
            new TularamvedelemTipus 
            { 
                Id = 2, 
                Nev = "TDK-C16", 
                NevlegesAram = 16, 
                Aktiv = true, 
                Letrehozva = new DateTime(2024, 1, 1) 
            },
            new TularamvedelemTipus 
            { 
                Id = 3, 
                Nev = "TDK-C25", 
                NevlegesAram = 25, 
                Aktiv = true, 
                Letrehozva = new DateTime(2024, 1, 1) 
            }
        );

        // --- HitelesitesCsoport ---
        modelBuilder.Entity<HitelesitesCsoport>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(150);
            entity.Property(e => e.Leiras).HasMaxLength(500);

            entity.HasOne(e => e.FoEszkozTipus)
                .WithMany()
                .HasForeignKey(e => e.FoEszkozTipusId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // --- HitelesitesCsoportTag ---
        modelBuilder.Entity<HitelesitesCsoportTag>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Megjegyzes).HasMaxLength(500);

            entity.HasOne(e => e.HitelesitesCsoport)
                .WithMany(c => c.Tagok)
                .HasForeignKey(e => e.HitelesitesCsoportId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.EszkozTipus)
                .WithMany()
                .HasForeignKey(e => e.EszkozTipusId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new { e.HitelesitesCsoportId, e.EszkozTipusId }).IsUnique();
        });

        // --- FelhasznaloCeg (many-to-many) ---
        modelBuilder.Entity<FelhasznaloCeg>(entity =>
        {
            entity.HasKey(fc => new { fc.FelhasznaloId, fc.CegId });

            entity.HasOne(fc => fc.Felhasznalo)
                  .WithMany(f => f.Cegek)
                  .HasForeignKey(fc => fc.FelhasznaloId);

            entity.HasOne(fc => fc.Ceg)
                  .WithMany(c => c.FelhasznaloCegek)
                  .HasForeignKey(fc => fc.CegId);
        });

        // --- UzemeltetoSablon ---
        modelBuilder.Entity<UzemeltetoSablon>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Leiras).HasMaxLength(1000);
            entity.Property(e => e.JogszabalyiHivatkozas).HasMaxLength(500);

            entity.HasOne(e => e.Ceg)
                .WithMany()
                .HasForeignKey(e => e.CegId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.LetrehozoFelhasznalo)
                .WithMany()
                .HasForeignKey(e => e.LetrehozoFelhasznaloId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => e.CegId);
            entity.HasIndex(e => e.Aktiv);
        });

        // --- UzemeltetoSablonMezo ---
        modelBuilder.Entity<UzemeltetoSablonMezo>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.MezoNev).IsRequired().HasMaxLength(200);
            entity.Property(e => e.MezoTipus).IsRequired().HasMaxLength(50);
            entity.Property(e => e.AlapErtek).HasMaxLength(500);
            entity.Property(e => e.Sugo).HasMaxLength(500);
            entity.Property(e => e.ValidaciosSzabaly).HasMaxLength(500);

            entity.HasOne(e => e.UzemeltetoSablon)
                .WithMany(s => s.Mezok)
                .HasForeignKey(e => e.UzemeltetoSablonId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.UzemeltetoSablonId, e.Sorrend });
        });

        // --- UzemeltetoAdat ---
        modelBuilder.Entity<UzemeltetoAdat>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Statusz).IsRequired().HasMaxLength(50);
            entity.Property(e => e.MezoErtekekJson).IsRequired();
            entity.Property(e => e.Megjegyzes).HasMaxLength(1000);

            entity.HasOne(e => e.UzemeltetoSablon)
                .WithMany(s => s.Adatok)
                .HasForeignKey(e => e.UzemeltetoSablonId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Ceg)
                .WithMany()
                .HasForeignKey(e => e.CegId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.RogzitoFelhasznalo)
                .WithMany()
                .HasForeignKey(e => e.RogzitoFelhasznaloId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => e.CegId);
            entity.HasIndex(e => e.UzemeltetoSablonId);
            entity.HasIndex(e => e.RogzitesDatum);
            entity.HasIndex(e => e.KovetkezoEsedekesseg);
            entity.HasIndex(e => e.Aktiv);
        });

        // --- UzemeltetoSablonFelhasznalo ---
        modelBuilder.Entity<UzemeltetoSablonFelhasznalo>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasOne(e => e.UzemeltetoSablon)
                .WithMany(s => s.Uzemeltetok)
                .HasForeignKey(e => e.UzemeltetoSablonId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Felhasznalo)
                .WithMany(f => f.UzemeltetoSablonok)
                .HasForeignKey(e => e.FelhasznaloId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.HozzarendeloFelhasznalo)
                .WithMany()
                .HasForeignKey(e => e.HozzarendeloFelhasznaloId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new { e.UzemeltetoSablonId, e.FelhasznaloId }).IsUnique();
            entity.HasIndex(e => e.Aktiv);
        });
    }
}
