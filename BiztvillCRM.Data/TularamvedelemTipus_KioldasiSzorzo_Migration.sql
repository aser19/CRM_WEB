-- ========================================
-- TÚLÁRAMVÉDELEM TÍPUS - EGYEDI KIOLDÁSI SZORZÓ (OLVADÓBIZTOSÍTÉK) MIGRÁCIÓ SQL SCRIPT
-- ========================================
USE [CRM]
GO

SET NOCOUNT ON;
GO

PRINT 'TularamvedelemTipusok - kioldasi szorzo oszlopok migracio inditasa...';
PRINT '';

-- 1. KIOLDASISZORZOELOSZTOARAMKOR OSZLOP
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[TularamvedelemTipusok]') AND name = 'KioldasiSzorzoElosztoAramkor')
BEGIN
	PRINT '1. KioldasiSzorzoElosztoAramkor oszlop hozzaadasa...';
	ALTER TABLE [dbo].[TularamvedelemTipusok] ADD [KioldasiSzorzoElosztoAramkor] decimal(18,2) NULL;
	PRINT '   OK - KioldasiSzorzoElosztoAramkor oszlop hozzaadva';
END
ELSE
	PRINT '1. SKIP - KioldasiSzorzoElosztoAramkor oszlop mar letezik';
GO

-- 2. KIOLDASISZORZOVEGARAMKOR OSZLOP
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[TularamvedelemTipusok]') AND name = 'KioldasiSzorzoVegaramkor')
BEGIN
	PRINT '2. KioldasiSzorzoVegaramkor oszlop hozzaadasa...';
	ALTER TABLE [dbo].[TularamvedelemTipusok] ADD [KioldasiSzorzoVegaramkor] decimal(18,2) NULL;
	PRINT '   OK - KioldasiSzorzoVegaramkor oszlop hozzaadva';
END
ELSE
	PRINT '2. SKIP - KioldasiSzorzoVegaramkor oszlop mar letezik';
GO

-- 3. KARAKTERISZTIKAFELULIRAS OSZLOP BOVITESE (EGYEB ertek befogadasahoz)
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[TularamvedelemTipusok]') AND name = 'KarakterisztikaFeluliras' AND max_length < 20)
BEGIN
	PRINT '3. KarakterisztikaFeluliras oszlop bovitese nvarchar(10)-re...';
	ALTER TABLE [dbo].[TularamvedelemTipusok] ALTER COLUMN [KarakterisztikaFeluliras] nvarchar(10) NULL;
	PRINT '   OK - KarakterisztikaFeluliras oszlop bovitve';
END
ELSE
	PRINT '3. SKIP - KarakterisztikaFeluliras oszlop mar megfelelo meretu';
GO

PRINT '';
PRINT 'TularamvedelemTipusok - kioldasi szorzo migracio befejezve.';
GO
