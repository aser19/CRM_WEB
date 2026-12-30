-- Futtatás előtt mentés és külön tesztadatbázison történő ellenőrzés szükséges.
-- A MeresVerzio_Migration.sql után futtatandó; annak újbóli futtatása visszaállítja a régi triggert.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'[dbo].[MeresVerziok]', N'U') IS NULL
	THROW 51001, 'Előbb a mérési verziók migrációját kell futtatni.', 1;

EXEC(N'CREATE OR ALTER TRIGGER [dbo].[TR_MeresVerziok_Immutable]
ON [dbo].[MeresVerziok]
AFTER UPDATE, DELETE
AS
BEGIN
	SET NOCOUNT ON;
	IF EXISTS (SELECT 1 FROM inserted)
		THROW 51000, ''A mérési verziók nem módosíthatók.'', 1;
	IF TRY_CONVERT(int, SESSION_CONTEXT(N''MeresMasolatTorlesId'')) IS NULL
	   OR EXISTS (SELECT 1 FROM deleted WHERE MeresId <> TRY_CONVERT(int, SESSION_CONTEXT(N''MeresMasolatTorlesId'')))
		THROW 51000, ''A mérési verziók csak a másolat törlésekor törölhetők.'', 1;
END');

EXEC(N'CREATE OR ALTER PROCEDURE [dbo].[MeresMasolatVerziokTorlese]
	@FoMeresId int,
	@MeresId int
AS
BEGIN
	SET NOCOUNT ON;
	IF @@TRANCOUNT = 0
		THROW 51002, ''A verziók törléséhez tranzakció szükséges.'', 1;
	IF @FoMeresId IS NULL OR @FoMeresId <= 0 OR @MeresId IS NULL OR @MeresId <= 0
		THROW 51003, ''Érvénytelen mérésazonosító.'', 1;
	IF NOT EXISTS (SELECT 1 FROM dbo.Meresek WHERE Id=@FoMeresId AND UPPER(RIGHT(RTRIM(Megjegyzes), 6))=N''- COPY'')
		THROW 51005, ''Csak megjelölt másolat verziói törölhetők.'', 1;
	IF @MeresId <> @FoMeresId AND NOT EXISTS
		(SELECT 1 FROM dbo.MellekletJegyzokonyvek WHERE MeresId=@FoMeresId AND MellekletMeresId=@MeresId)
		THROW 51006, ''A mérés nem tartozik a másolathoz.'', 1;
	IF SESSION_CONTEXT(N''MeresMasolatTorlesId'') IS NOT NULL
		THROW 51004, ''Már folyamatban van egy másolat törlése.'', 1;
	BEGIN TRY
		EXEC sys.sp_set_session_context @key=N''MeresMasolatTorlesId'', @value=@MeresId;
		DELETE FROM dbo.MeresVerziok WHERE MeresId=@MeresId;
		EXEC sys.sp_set_session_context @key=N''MeresMasolatTorlesId'', @value=NULL;
	END TRY
	BEGIN CATCH
		EXEC sys.sp_set_session_context @key=N''MeresMasolatTorlesId'', @value=NULL;
		THROW;
	END CATCH
END');

COMMIT TRANSACTION;
