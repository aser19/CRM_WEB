-- Meres.VillamNormaAdatokJson oszlop hozzáadása az önálló norma szerinti villámvédelmi mérés adataihoz.
IF NOT EXISTS (
	SELECT 1 FROM sys.columns
	WHERE object_id = OBJECT_ID(N'dbo.Meresek') AND name = 'VillamNormaAdatokJson'
)
BEGIN
	ALTER TABLE dbo.Meresek ADD VillamNormaAdatokJson NVARCHAR(MAX) NULL;
END
GO
