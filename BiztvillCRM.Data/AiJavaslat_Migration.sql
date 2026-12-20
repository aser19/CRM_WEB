IF OBJECT_ID(N'[dbo].[AiJavaslatok]', N'U') IS NULL
BEGIN
	CREATE TABLE [dbo].[AiJavaslatok] (
		[Id] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_AiJavaslatok] PRIMARY KEY,
		[CegId] int NOT NULL,
		[TulajdonosId] nvarchar(450) NOT NULL,
		[AiFelhasznaloId] nvarchar(450) NOT NULL,
		[Tipus] nvarchar(30) NOT NULL,
		[AdatokJson] nvarchar(max) NOT NULL,
		[Statusz] nvarchar(20) NOT NULL,
		[Letrehozva] datetime2 NOT NULL,
		[Elbiralva] datetime2 NULL,
		[ElbiraloId] nvarchar(450) NULL,
		[LetrehozottRekordId] int NULL
	);
	CREATE INDEX [IX_AiJavaslatok_TulajdonosId_Statusz] ON [dbo].[AiJavaslatok] ([TulajdonosId], [Statusz]);
END;
