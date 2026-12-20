-- Előkészítő séma: önmagában nem hoz létre mérési verziókat.
-- Futtatás előtt mentés és külön tesztadatbázison történő ellenőrzés szükséges.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'[dbo].[MeresVerziok]', N'U') IS NULL
BEGIN
	CREATE TABLE [dbo].[MeresVerziok] (
		[Id] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_MeresVerziok] PRIMARY KEY,
		[MeresId] int NOT NULL,
		[CegId] int NOT NULL,
		[Verzioszam] int NOT NULL,
		[Letrehozva] datetime2 NOT NULL,
		[LetrehozoId] nvarchar(450) NOT NULL,
		[PillanatkepJson] nvarchar(max) NOT NULL,
		CONSTRAINT [FK_MeresVerziok_Meresek_MeresId] FOREIGN KEY ([MeresId]) REFERENCES [dbo].[Meresek] ([Id]),
		CONSTRAINT [FK_MeresVerziok_Cegek_CegId] FOREIGN KEY ([CegId]) REFERENCES [dbo].[Cegek] ([Id]),
		CONSTRAINT [CK_MeresVerziok_Verzioszam] CHECK ([Verzioszam] > 0),
		CONSTRAINT [CK_MeresVerziok_LetrehozoId] CHECK (LEN(LTRIM(RTRIM([LetrehozoId]))) > 0),
		CONSTRAINT [CK_MeresVerziok_PillanatkepJson] CHECK (ISJSON([PillanatkepJson]) = 1)
	);
	CREATE UNIQUE INDEX [IX_MeresVerziok_MeresId_Verzioszam] ON [dbo].[MeresVerziok] ([MeresId], [Verzioszam]);
	CREATE INDEX [IX_MeresVerziok_CegId] ON [dbo].[MeresVerziok] ([CegId]);
END;

EXEC(N'CREATE OR ALTER TRIGGER [dbo].[TR_MeresVerziok_Immutable]
ON [dbo].[MeresVerziok]
AFTER UPDATE, DELETE
AS
BEGIN
	SET NOCOUNT ON;
	THROW 51000, ''A mérési verziók nem módosíthatók és nem törölhetők.'', 1;
END');

COMMIT TRANSACTION;
