IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE TABLE [CodigosOtp] (
        [Id] uniqueidentifier NOT NULL,
        [UsuarioId] uniqueidentifier NOT NULL,
        [Proposito] nvarchar(20) NOT NULL,
        [CodigoHash] nvarchar(100) NOT NULL,
        [ExpiraEn] datetime2 NOT NULL,
        [Usado] bit NOT NULL,
        [Intentos] int NOT NULL,
        [CreadoEn] datetime2 NOT NULL,
        CONSTRAINT [PK_CodigosOtp] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE TABLE [Socios] (
        [Id] uniqueidentifier NOT NULL,
        [NumeroSocio] nvarchar(20) NOT NULL,
        [Identidad] nvarchar(13) NOT NULL,
        [NombreCompleto] nvarchar(150) NOT NULL,
        [Telefono] nvarchar(20) NULL,
        [Direccion] nvarchar(250) NULL,
        [Bloqueado] bit NOT NULL,
        [MotivoBloqueo] nvarchar(250) NULL,
        [FechaIngreso] datetime2 NOT NULL,
        CONSTRAINT [PK_Socios] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE TABLE [Cuentas] (
        [Id] uniqueidentifier NOT NULL,
        [Numero] nvarchar(20) NOT NULL,
        [Tipo] nvarchar(20) NOT NULL,
        [Saldo] decimal(18,2) NOT NULL,
        [SocioId] uniqueidentifier NOT NULL,
        [AbiertaEn] datetime2 NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Cuentas] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Cuentas_Socios_SocioId] FOREIGN KEY ([SocioId]) REFERENCES [Socios] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE TABLE [SolicitudesPrestamo] (
        [Id] uniqueidentifier NOT NULL,
        [SocioId] uniqueidentifier NOT NULL,
        [Tipo] nvarchar(15) NOT NULL,
        [Monto] decimal(18,2) NOT NULL,
        [PlazoMeses] int NOT NULL,
        [TasaAnual] decimal(5,4) NOT NULL,
        [CuotaMensual] decimal(18,2) NOT NULL,
        [Destino] nvarchar(250) NULL,
        [Estado] nvarchar(15) NOT NULL,
        [Comentario] nvarchar(500) NULL,
        [OficialId] uniqueidentifier NULL,
        [FechaSolicitud] datetime2 NOT NULL,
        [FechaResolucion] datetime2 NULL,
        CONSTRAINT [PK_SolicitudesPrestamo] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SolicitudesPrestamo_Socios_SocioId] FOREIGN KEY ([SocioId]) REFERENCES [Socios] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE TABLE [Usuarios] (
        [Id] uniqueidentifier NOT NULL,
        [Email] nvarchar(150) NOT NULL,
        [PasswordHash] nvarchar(100) NOT NULL,
        [Rol] nvarchar(20) NOT NULL,
        [EmailVerificado] bit NOT NULL,
        [IntentosFallidos] int NOT NULL,
        [BloqueadoHasta] datetime2 NULL,
        [FcmToken] nvarchar(300) NULL,
        [CreadoEn] datetime2 NOT NULL,
        [SocioId] uniqueidentifier NULL,
        CONSTRAINT [PK_Usuarios] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Usuarios_Socios_SocioId] FOREIGN KEY ([SocioId]) REFERENCES [Socios] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE TABLE [Movimientos] (
        [Id] uniqueidentifier NOT NULL,
        [CuentaId] uniqueidentifier NOT NULL,
        [Tipo] nvarchar(10) NOT NULL,
        [Monto] decimal(18,2) NOT NULL,
        [SaldoResultante] decimal(18,2) NOT NULL,
        [Descripcion] nvarchar(200) NOT NULL,
        [Fecha] datetime2 NOT NULL,
        [TransferenciaId] uniqueidentifier NULL,
        CONSTRAINT [PK_Movimientos] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Movimientos_Cuentas_CuentaId] FOREIGN KEY ([CuentaId]) REFERENCES [Cuentas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE TABLE [Transferencias] (
        [Id] uniqueidentifier NOT NULL,
        [Referencia] nvarchar(30) NOT NULL,
        [CuentaOrigenId] uniqueidentifier NOT NULL,
        [CuentaDestinoId] uniqueidentifier NOT NULL,
        [Monto] decimal(18,2) NOT NULL,
        [Descripcion] nvarchar(140) NULL,
        [Fecha] datetime2 NOT NULL,
        [UsuarioId] uniqueidentifier NOT NULL,
        [IdempotencyKey] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Transferencias] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Transferencias_Cuentas_CuentaDestinoId] FOREIGN KEY ([CuentaDestinoId]) REFERENCES [Cuentas] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Transferencias_Cuentas_CuentaOrigenId] FOREIGN KEY ([CuentaOrigenId]) REFERENCES [Cuentas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [Id] uniqueidentifier NOT NULL,
        [UsuarioId] uniqueidentifier NOT NULL,
        [TokenHash] nvarchar(64) NOT NULL,
        [CreadoEn] datetime2 NOT NULL,
        [ExpiraEn] datetime2 NOT NULL,
        [RevocadoEn] datetime2 NULL,
        [ReemplazadoPorHash] nvarchar(64) NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RefreshTokens_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CodigosOtp_UsuarioId_Proposito] ON [CodigosOtp] ([UsuarioId], [Proposito]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Cuentas_Numero] ON [Cuentas] ([Numero]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Cuentas_SocioId] ON [Cuentas] ([SocioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Movimientos_CuentaId_Fecha] ON [Movimientos] ([CuentaId], [Fecha]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UsuarioId] ON [RefreshTokens] ([UsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Socios_Identidad] ON [Socios] ([Identidad]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Socios_NumeroSocio] ON [Socios] ([NumeroSocio]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SolicitudesPrestamo_Estado] ON [SolicitudesPrestamo] ([Estado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SolicitudesPrestamo_SocioId] ON [SolicitudesPrestamo] ([SocioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Transferencias_CuentaDestinoId] ON [Transferencias] ([CuentaDestinoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Transferencias_CuentaOrigenId] ON [Transferencias] ([CuentaOrigenId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Transferencias_Fecha] ON [Transferencias] ([Fecha]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Transferencias_Referencia] ON [Transferencias] ([Referencia]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Transferencias_UsuarioId_IdempotencyKey] ON [Transferencias] ([UsuarioId], [IdempotencyKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Usuarios_Email] ON [Usuarios] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Usuarios_SocioId] ON [Usuarios] ([SocioId]) WHERE [SocioId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128174349_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261128174349_InitialCreate', N'10.0.15');
END;

COMMIT;
GO

