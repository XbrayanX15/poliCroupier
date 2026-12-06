using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PoliCroupier.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class CreacionInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "NivelGravedad",
                schema: "dbo",
                columns: table => new
                {
                    NivelGravedadId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodigoNivel = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false, collation: "Latin1_General_100_CI_AS"),
                    NombreNivel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OrdenGravedad = table.Column<byte>(type: "tinyint", nullable: false),
                    RetiradoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NivelGravedad", x => x.NivelGravedadId);
                    table.CheckConstraint("CK_NivelGravedad_OrdenPermitido", "[OrdenGravedad] > 0");
                });

            migrationBuilder.CreateTable(
                name: "OperacionSimulada",
                schema: "dbo",
                columns: table => new
                {
                    OperacionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdentificadorOperacion = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_CI_AS"),
                    TipoOperacion = table.Column<byte>(type: "tinyint", nullable: false),
                    EstadoOperacion = table.Column<byte>(type: "tinyint", nullable: false),
                    DescripcionSimulacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperacionSimulada", x => x.OperacionId);
                    table.CheckConstraint("CK_OperacionSimulada_EstadoPermitido", "[EstadoOperacion] IN (1, 2)");
                    table.CheckConstraint("CK_OperacionSimulada_IdentificadorValido", "DATALENGTH(TRIM([IdentificadorOperacion])) > 0 AND DATALENGTH([IdentificadorOperacion]) = DATALENGTH(TRIM([IdentificadorOperacion]))");
                    table.CheckConstraint("CK_OperacionSimulada_TipoPermitido", "[TipoOperacion] IN (1, 2, 3)");
                });

            migrationBuilder.CreateTable(
                name: "Rol",
                schema: "dbo",
                columns: table => new
                {
                    RolId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    NombreRol = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    NombreRolNormalizado = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SelloConcurrencia = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rol", x => x.RolId);
                });

            migrationBuilder.CreateTable(
                name: "Usuario",
                schema: "dbo",
                columns: table => new
                {
                    UsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    NombreVisible = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    EstadoCuenta = table.Column<byte>(type: "tinyint", nullable: false),
                    EstadoVerificacion = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0)
                        .Annotation("Relational:DefaultConstraintName", "DF_Usuario_EstadoVerificacion"),
                    FechaActualizacionVerificacion = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    NombreUsuario = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    NombreUsuarioNormalizado = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    CorreoElectronico = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    CorreoElectronicoNormalizado = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    CorreoConfirmado = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                        .Annotation("Relational:DefaultConstraintName", "DF_Usuario_CorreoConfirmado"),
                    ResumenCriptograficoContrasena = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SelloSeguridad = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SelloConcurrencia = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NumeroTelefono = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    TelefonoConfirmado = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                        .Annotation("Relational:DefaultConstraintName", "DF_Usuario_TelefonoConfirmado"),
                    AutenticacionDosFactoresHabilitada = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                        .Annotation("Relational:DefaultConstraintName", "DF_Usuario_AutenticacionDosFactoresHabilitada"),
                    FinBloqueo = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: true),
                    BloqueoHabilitado = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_Usuario_BloqueoHabilitado"),
                    CantidadIntentosFallidos = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                        .Annotation("Relational:DefaultConstraintName", "DF_Usuario_CantidadIntentosFallidos")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuario", x => x.UsuarioId);
                    table.CheckConstraint("CK_Usuario_CantidadIntentosFallidosNoNegativa", "[CantidadIntentosFallidos] >= 0");
                    table.CheckConstraint("CK_Usuario_EstadoCuentaPermitido", "[EstadoCuenta] IN (0, 1)");
                    table.CheckConstraint("CK_Usuario_EstadoVerificacionPermitido", "[EstadoVerificacion] IN (0, 1, 2)");
                    table.CheckConstraint("CK_Usuario_FechaActualizacionVerificacionCoherente", "[EstadoVerificacion] = 0 OR [FechaActualizacionVerificacion] IS NOT NULL");
                });

            migrationBuilder.CreateTable(
                name: "ReglaPoliticaSancion",
                schema: "dbo",
                columns: table => new
                {
                    ReglaPoliticaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NivelGravedadId = table.Column<int>(type: "int", nullable: false),
                    TipoMedida = table.Column<byte>(type: "tinyint", nullable: false, computedColumnSql: "CONVERT(tinyint, CASE WHEN [DuracionAutorizada] IS NULL THEN 2 ELSE 1 END)", stored: false),
                    VigenteDesde = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    DuracionAutorizada = table.Column<byte>(type: "tinyint", nullable: true),
                    RetiradaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReglaPoliticaSancion", x => x.ReglaPoliticaId);
                    table.CheckConstraint("CK_ReglaPoliticaSancion_DuracionPermitida", "[DuracionAutorizada] IS NULL OR [DuracionAutorizada] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_ReglaPoliticaSancion_IntervaloCoherente", "[RetiradaEn] IS NULL OR [RetiradaEn] >= [VigenteDesde]");
                    table.ForeignKey(
                        name: "FK_ReglaPoliticaSancion_NivelGravedad_NivelGravedadId",
                        column: x => x.NivelGravedadId,
                        principalSchema: "dbo",
                        principalTable: "NivelGravedad",
                        principalColumn: "NivelGravedadId");
                });

            migrationBuilder.CreateTable(
                name: "DeclaracionRol",
                schema: "dbo",
                columns: table => new
                {
                    DeclaracionRolId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RolId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    TipoDeclaracion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ValorDeclaracion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeclaracionRol", x => x.DeclaracionRolId);
                    table.ForeignKey(
                        name: "FK_DeclaracionRol_Rol_RolId",
                        column: x => x.RolId,
                        principalSchema: "dbo",
                        principalTable: "Rol",
                        principalColumn: "RolId");
                });

            migrationBuilder.CreateTable(
                name: "AccesoExternoUsuario",
                schema: "dbo",
                columns: table => new
                {
                    ProveedorAcceso = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    IdentificadorExterno = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    NombreVisibleProveedor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccesoExternoUsuario", x => new { x.ProveedorAcceso, x.IdentificadorExterno });
                    table.ForeignKey(
                        name: "FK_AccesoExternoUsuario_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "CredencialUsuario",
                schema: "dbo",
                columns: table => new
                {
                    UsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ProveedorCredencial = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    NombreCredencial = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ValorCredencial = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CredencialUsuario", x => new { x.UsuarioId, x.ProveedorCredencial, x.NombreCredencial });
                    table.ForeignKey(
                        name: "FK_CredencialUsuario_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "DeclaracionUsuario",
                schema: "dbo",
                columns: table => new
                {
                    DeclaracionUsuarioId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    TipoDeclaracion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ValorDeclaracion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeclaracionUsuario", x => x.DeclaracionUsuarioId);
                    table.ForeignKey(
                        name: "FK_DeclaracionUsuario_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "DesafioAcceso",
                schema: "dbo",
                columns: table => new
                {
                    UsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    DesafioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmitidoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    VerificadorCodigo = table.Column<byte[]>(type: "binary(32)", nullable: false),
                    VersionClaveVerificador = table.Column<short>(type: "smallint", nullable: false),
                    EstadoEntrega = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0)
                        .Annotation("Relational:DefaultConstraintName", "DF_DesafioAcceso_EstadoEntrega"),
                    CantidadIntentosEntrega = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0)
                        .Annotation("Relational:DefaultConstraintName", "DF_DesafioAcceso_CantidadIntentosEntrega"),
                    ConsumidoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesafioAcceso", x => x.UsuarioId);
                    table.CheckConstraint("CK_DesafioAcceso_ConsumoValido", "[ConsumidoEn] IS NULL OR ([EstadoEntrega] = 1 AND [ConsumidoEn] >= [EmitidoEn] AND [ConsumidoEn] < DATEADD(minute, 5, [EmitidoEn]))");
                    table.CheckConstraint("CK_DesafioAcceso_EntregaValida", "[EstadoEntrega] IN (0, 1, 2) AND [CantidadIntentosEntrega] <= 4 AND ([EstadoEntrega] <> 1 OR [CantidadIntentosEntrega] > 0)");
                    table.CheckConstraint("CK_DesafioAcceso_VersionClavePositiva", "[VersionClaveVerificador] > 0");
                    table.ForeignKey(
                        name: "FK_DesafioAcceso_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "IntentoAccesoFallido",
                schema: "dbo",
                columns: table => new
                {
                    IntentoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    OcurridoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ClaseFallo = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntentoAccesoFallido", x => x.IntentoId);
                    table.CheckConstraint("CK_IntentoAccesoFallido_ClaseValida", "[ClaseFallo] IN (1, 2) AND ([ClaseFallo] <> 2 OR [UsuarioId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_IntentoAccesoFallido_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "ParticipacionOperacion",
                schema: "dbo",
                columns: table => new
                {
                    OperacionId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    FuncionParticipante = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParticipacionOperacion", x => new { x.OperacionId, x.UsuarioId });
                    table.CheckConstraint("CK_ParticipacionOperacion_FuncionPermitida", "[FuncionParticipante] IN (1, 2, 3, 4)");
                    table.ForeignKey(
                        name: "FK_ParticipacionOperacion_OperacionSimulada_OperacionId",
                        column: x => x.OperacionId,
                        principalSchema: "dbo",
                        principalTable: "OperacionSimulada",
                        principalColumn: "OperacionId");
                    table.ForeignKey(
                        name: "FK_ParticipacionOperacion_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "PublicacionSimulada",
                schema: "dbo",
                columns: table => new
                {
                    PublicacionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AutorUsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    EstadoVisibilidad = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1)
                        .Annotation("Relational:DefaultConstraintName", "DF_PublicacionSimulada_EstadoVisibilidad")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublicacionSimulada", x => x.PublicacionId);
                    table.CheckConstraint("CK_PublicacionSimulada_VisibilidadPermitida", "[EstadoVisibilidad] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_PublicacionSimulada_Usuario_AutorUsuarioId",
                        column: x => x.AutorUsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "UsuarioRol",
                schema: "dbo",
                columns: table => new
                {
                    UsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RolId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioRol", x => new { x.UsuarioId, x.RolId });
                    table.ForeignKey(
                        name: "FK_UsuarioRol_Rol_RolId",
                        column: x => x.RolId,
                        principalSchema: "dbo",
                        principalTable: "Rol",
                        principalColumn: "RolId");
                    table.ForeignKey(
                        name: "FK_UsuarioRol_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "Calificacion",
                schema: "dbo",
                columns: table => new
                {
                    CalificacionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OperacionId = table.Column<int>(type: "int", nullable: false),
                    EvaluadorUsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    EvaluadoUsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Estrellas = table.Column<byte>(type: "tinyint", nullable: false),
                    PublicadaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    OcultadaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Calificacion", x => x.CalificacionId);
                    table.CheckConstraint("CK_Calificacion_ContrapartesDistintas", "[EvaluadorUsuarioId] <> [EvaluadoUsuarioId]");
                    table.CheckConstraint("CK_Calificacion_EstrellasPermitidas", "[Estrellas] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_Calificacion_OcultamientoCoherente", "[OcultadaEn] IS NULL OR [OcultadaEn] >= [PublicadaEn]");
                    table.ForeignKey(
                        name: "FK_Calificacion_ParticipacionOperacion_OperacionId_EvaluadoUsuarioId",
                        columns: x => new { x.OperacionId, x.EvaluadoUsuarioId },
                        principalSchema: "dbo",
                        principalTable: "ParticipacionOperacion",
                        principalColumns: new[] { "OperacionId", "UsuarioId" });
                    table.ForeignKey(
                        name: "FK_Calificacion_ParticipacionOperacion_OperacionId_EvaluadorUsuarioId",
                        columns: x => new { x.OperacionId, x.EvaluadorUsuarioId },
                        principalSchema: "dbo",
                        principalTable: "ParticipacionOperacion",
                        principalColumns: new[] { "OperacionId", "UsuarioId" });
                });

            migrationBuilder.CreateTable(
                name: "Controversia",
                schema: "dbo",
                columns: table => new
                {
                    ControversiaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CalificacionId = table.Column<int>(type: "int", nullable: false),
                    MotivoInconformidad = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    PresentadaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    Decision = table.Column<byte>(type: "tinyint", nullable: true),
                    JustificacionResolucion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    GestorResolutorUsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ResueltaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Controversia", x => x.ControversiaId);
                    table.CheckConstraint("CK_Controversia_ResolucionCompleta", "([Decision] IS NULL AND [JustificacionResolucion] IS NULL AND [GestorResolutorUsuarioId] IS NULL AND [ResueltaEn] IS NULL) OR ([Decision] IS NOT NULL AND [Decision] IN (1, 2) AND [JustificacionResolucion] IS NOT NULL AND [GestorResolutorUsuarioId] IS NOT NULL AND [ResueltaEn] IS NOT NULL AND [ResueltaEn] >= [PresentadaEn])");
                    table.ForeignKey(
                        name: "FK_Controversia_Calificacion_CalificacionId",
                        column: x => x.CalificacionId,
                        principalSchema: "dbo",
                        principalTable: "Calificacion",
                        principalColumn: "CalificacionId");
                    table.ForeignKey(
                        name: "FK_Controversia_Usuario_GestorResolutorUsuarioId",
                        column: x => x.GestorResolutorUsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "Resena",
                schema: "dbo",
                columns: table => new
                {
                    ResenaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CalificacionId = table.Column<int>(type: "int", nullable: false),
                    TextoResena = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    OcultadaIndependientementeEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Resena", x => x.ResenaId);
                    table.ForeignKey(
                        name: "FK_Resena_Calificacion_CalificacionId",
                        column: x => x.CalificacionId,
                        principalSchema: "dbo",
                        principalTable: "Calificacion",
                        principalColumn: "CalificacionId");
                });

            migrationBuilder.CreateTable(
                name: "EvidenciaControversia",
                schema: "dbo",
                columns: table => new
                {
                    ControversiaId = table.Column<int>(type: "int", nullable: false),
                    PosicionEvidencia = table.Column<byte>(type: "tinyint", nullable: false),
                    UbicacionProtegida = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    FormatoValidado = table.Column<byte>(type: "tinyint", nullable: false),
                    TamanoArchivo = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvidenciaControversia", x => new { x.ControversiaId, x.PosicionEvidencia });
                    table.CheckConstraint("CK_EvidenciaControversia_FormatoPermitido", "[FormatoValidado] IN (1, 2, 3)");
                    table.CheckConstraint("CK_EvidenciaControversia_PosicionPermitida", "[PosicionEvidencia] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_EvidenciaControversia_TamanoPermitido", "[TamanoArchivo] BETWEEN 1 AND 5000000");
                    table.ForeignKey(
                        name: "FK_EvidenciaControversia_Controversia_ControversiaId",
                        column: x => x.ControversiaId,
                        principalSchema: "dbo",
                        principalTable: "Controversia",
                        principalColumn: "ControversiaId");
                });

            migrationBuilder.CreateTable(
                name: "Reporte",
                schema: "dbo",
                columns: table => new
                {
                    ReporteId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DenuncianteUsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    MotivoCodigo = table.Column<byte>(type: "tinyint", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    RegistradoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1)
                        .Annotation("Relational:DefaultConstraintName", "DF_Reporte_Estado"),
                    UsuarioReportadoId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    PublicacionReportadaId = table.Column<int>(type: "int", nullable: true),
                    OperacionReportadaId = table.Column<int>(type: "int", nullable: true),
                    CalificacionReportadaId = table.Column<int>(type: "int", nullable: true),
                    ResenaReportadaId = table.Column<int>(type: "int", nullable: true),
                    ResponsableUsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    TomadoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CerradoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    JustificacionCierre = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    MedidaAplicada = table.Column<byte>(type: "tinyint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reporte", x => x.ReporteId);
                    table.CheckConstraint("CK_Reporte_CierreCoherente", "([Estado] IN (1, 2, 3) AND [CerradoEn] IS NULL AND [JustificacionCierre] IS NULL AND [MedidaAplicada] IS NULL) OR ([Estado] IN (4, 5) AND [CerradoEn] IS NOT NULL AND [TomadoEn] IS NOT NULL AND [CerradoEn] >= [TomadoEn] AND [JustificacionCierre] IS NOT NULL AND (([Estado] = 4 AND [MedidaAplicada] IS NOT NULL) OR ([Estado] = 5 AND [MedidaAplicada] IS NULL)))");
                    table.CheckConstraint("CK_Reporte_CuentaReportadaDistinta", "[UsuarioReportadoId] IS NULL OR [UsuarioReportadoId] <> [DenuncianteUsuarioId]");
                    table.CheckConstraint("CK_Reporte_DestinoExclusivo", "CASE WHEN [UsuarioReportadoId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [PublicacionReportadaId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [OperacionReportadaId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [CalificacionReportadaId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [ResenaReportadaId] IS NULL THEN 0 ELSE 1 END = 1");
                    table.CheckConstraint("CK_Reporte_MedidaCompatible", "[MedidaAplicada] IS NULL OR ([MedidaAplicada] = 1 AND ([UsuarioReportadoId] IS NOT NULL OR [PublicacionReportadaId] IS NOT NULL OR [OperacionReportadaId] IS NOT NULL)) OR ([MedidaAplicada] = 2 AND [PublicacionReportadaId] IS NOT NULL) OR ([MedidaAplicada] = 3 AND [ResenaReportadaId] IS NOT NULL) OR ([MedidaAplicada] = 4 AND [CalificacionReportadaId] IS NOT NULL)");
                    table.CheckConstraint("CK_Reporte_MotivoCompatible", "([MotivoCodigo] = 1 AND [UsuarioReportadoId] IS NOT NULL) OR ([MotivoCodigo] IN (2, 3) AND ([PublicacionReportadaId] IS NOT NULL OR [ResenaReportadaId] IS NOT NULL)) OR ([MotivoCodigo] = 4 AND [OperacionReportadaId] IS NOT NULL) OR ([MotivoCodigo] = 5 AND [CalificacionReportadaId] IS NOT NULL)");
                    table.CheckConstraint("CK_Reporte_TomaCoherente", "([Estado] = 1 AND [ResponsableUsuarioId] IS NULL AND [TomadoEn] IS NULL) OR ([Estado] IN (2, 3, 4, 5) AND [ResponsableUsuarioId] IS NOT NULL AND [TomadoEn] IS NOT NULL AND [TomadoEn] >= [RegistradoEn])");
                    table.ForeignKey(
                        name: "FK_Reporte_Calificacion_CalificacionReportadaId",
                        column: x => x.CalificacionReportadaId,
                        principalSchema: "dbo",
                        principalTable: "Calificacion",
                        principalColumn: "CalificacionId");
                    table.ForeignKey(
                        name: "FK_Reporte_OperacionSimulada_OperacionReportadaId",
                        column: x => x.OperacionReportadaId,
                        principalSchema: "dbo",
                        principalTable: "OperacionSimulada",
                        principalColumn: "OperacionId");
                    table.ForeignKey(
                        name: "FK_Reporte_PublicacionSimulada_PublicacionReportadaId",
                        column: x => x.PublicacionReportadaId,
                        principalSchema: "dbo",
                        principalTable: "PublicacionSimulada",
                        principalColumn: "PublicacionId");
                    table.ForeignKey(
                        name: "FK_Reporte_Resena_ResenaReportadaId",
                        column: x => x.ResenaReportadaId,
                        principalSchema: "dbo",
                        principalTable: "Resena",
                        principalColumn: "ResenaId");
                    table.ForeignKey(
                        name: "FK_Reporte_Usuario_DenuncianteUsuarioId",
                        column: x => x.DenuncianteUsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                    table.ForeignKey(
                        name: "FK_Reporte_Usuario_ResponsableUsuarioId",
                        column: x => x.ResponsableUsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                    table.ForeignKey(
                        name: "FK_Reporte_Usuario_UsuarioReportadoId",
                        column: x => x.UsuarioReportadoId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "RespuestaResena",
                schema: "dbo",
                columns: table => new
                {
                    ResenaId = table.Column<int>(type: "int", nullable: false),
                    TextoRespuesta = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    PublicadaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RespuestaResena", x => x.ResenaId);
                    table.ForeignKey(
                        name: "FK_RespuestaResena_Resena_ResenaId",
                        column: x => x.ResenaId,
                        principalSchema: "dbo",
                        principalTable: "Resena",
                        principalColumn: "ResenaId");
                });

            migrationBuilder.CreateTable(
                name: "AvisoEntreResponsables",
                schema: "dbo",
                columns: table => new
                {
                    AvisoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReporteId = table.Column<int>(type: "int", nullable: false),
                    RemitenteUsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    DestinatarioUsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    TextoAviso = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    EnviadoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AvisoEntreResponsables", x => x.AvisoId);
                    table.CheckConstraint("CK_AvisoEntreResponsables_CuentasDistintas", "[RemitenteUsuarioId] <> [DestinatarioUsuarioId]");
                    table.ForeignKey(
                        name: "FK_AvisoEntreResponsables_Reporte_ReporteId",
                        column: x => x.ReporteId,
                        principalSchema: "dbo",
                        principalTable: "Reporte",
                        principalColumn: "ReporteId");
                    table.ForeignKey(
                        name: "FK_AvisoEntreResponsables_Usuario_DestinatarioUsuarioId",
                        column: x => x.DestinatarioUsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                    table.ForeignKey(
                        name: "FK_AvisoEntreResponsables_Usuario_RemitenteUsuarioId",
                        column: x => x.RemitenteUsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "IntercambioInformacionReporte",
                schema: "dbo",
                columns: table => new
                {
                    ReporteId = table.Column<int>(type: "int", nullable: false),
                    NumeroIntercambio = table.Column<int>(type: "int", nullable: false),
                    DatosSolicitados = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    JustificacionSolicitud = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SolicitadoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    TextoRespuesta = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RespondidoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntercambioInformacionReporte", x => new { x.ReporteId, x.NumeroIntercambio });
                    table.CheckConstraint("CK_IntercambioInformacionReporte_NumeroPositivo", "[NumeroIntercambio] > 0");
                    table.CheckConstraint("CK_IntercambioInformacionReporte_RespuestaCoherente", "([RespondidoEn] IS NULL AND [TextoRespuesta] IS NULL) OR ([RespondidoEn] IS NOT NULL AND [RespondidoEn] >= [SolicitadoEn])");
                    table.ForeignKey(
                        name: "FK_IntercambioInformacionReporte_Reporte_ReporteId",
                        column: x => x.ReporteId,
                        principalSchema: "dbo",
                        principalTable: "Reporte",
                        principalColumn: "ReporteId");
                });

            migrationBuilder.CreateTable(
                name: "ObservacionReporte",
                schema: "dbo",
                columns: table => new
                {
                    ObservacionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReporteId = table.Column<int>(type: "int", nullable: false),
                    Texto = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    RegistradaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ObservacionReporte", x => x.ObservacionId);
                    table.ForeignKey(
                        name: "FK_ObservacionReporte_Reporte_ReporteId",
                        column: x => x.ReporteId,
                        principalSchema: "dbo",
                        principalTable: "Reporte",
                        principalColumn: "ReporteId");
                });

            migrationBuilder.CreateTable(
                name: "PropuestaSancion",
                schema: "dbo",
                columns: table => new
                {
                    PropuestaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioAfectadoId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ModeradorProponenteId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ReglaPoliticaId = table.Column<int>(type: "int", nullable: false),
                    PresentadaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    JustificacionPropuesta = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ResumenAntecedentes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ReporteOrigenId = table.Column<int>(type: "int", nullable: true),
                    DecisionAdministrativa = table.Column<byte>(type: "tinyint", nullable: true),
                    AdministradorDecisorId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    DecididaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    JustificacionDecision = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PropuestaSancion", x => x.PropuestaId);
                    table.CheckConstraint("CK_PropuestaSancion_DecisionCompleta", "([DecisionAdministrativa] IS NULL AND [AdministradorDecisorId] IS NULL AND [DecididaEn] IS NULL AND [JustificacionDecision] IS NULL) OR ([DecisionAdministrativa] IS NOT NULL AND [DecisionAdministrativa] IN (1, 2) AND [AdministradorDecisorId] IS NOT NULL AND [DecididaEn] IS NOT NULL AND [DecididaEn] >= [PresentadaEn] AND [JustificacionDecision] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_PropuestaSancion_ReglaPoliticaSancion_ReglaPoliticaId",
                        column: x => x.ReglaPoliticaId,
                        principalSchema: "dbo",
                        principalTable: "ReglaPoliticaSancion",
                        principalColumn: "ReglaPoliticaId");
                    table.ForeignKey(
                        name: "FK_PropuestaSancion_Reporte_ReporteOrigenId",
                        column: x => x.ReporteOrigenId,
                        principalSchema: "dbo",
                        principalTable: "Reporte",
                        principalColumn: "ReporteId");
                    table.ForeignKey(
                        name: "FK_PropuestaSancion_Usuario_AdministradorDecisorId",
                        column: x => x.AdministradorDecisorId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                    table.ForeignKey(
                        name: "FK_PropuestaSancion_Usuario_ModeradorProponenteId",
                        column: x => x.ModeradorProponenteId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                    table.ForeignKey(
                        name: "FK_PropuestaSancion_Usuario_UsuarioAfectadoId",
                        column: x => x.UsuarioAfectadoId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "EvidenciaReporte",
                schema: "dbo",
                columns: table => new
                {
                    EvidenciaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReporteId = table.Column<int>(type: "int", nullable: false),
                    NumeroIntercambio = table.Column<int>(type: "int", nullable: true),
                    PosicionEvidencia = table.Column<byte>(type: "tinyint", nullable: false),
                    UbicacionProtegida = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    FormatoValidado = table.Column<byte>(type: "tinyint", nullable: false),
                    TamanoArchivo = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvidenciaReporte", x => x.EvidenciaId);
                    table.CheckConstraint("CK_EvidenciaReporte_FormatoPermitido", "[FormatoValidado] IN (1, 2, 3)");
                    table.CheckConstraint("CK_EvidenciaReporte_PosicionPermitida", "[PosicionEvidencia] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_EvidenciaReporte_TamanoPermitido", "[TamanoArchivo] BETWEEN 1 AND 5000000");
                    table.ForeignKey(
                        name: "FK_EvidenciaReporte_IntercambioInformacionReporte_ReporteId_NumeroIntercambio",
                        columns: x => new { x.ReporteId, x.NumeroIntercambio },
                        principalSchema: "dbo",
                        principalTable: "IntercambioInformacionReporte",
                        principalColumns: new[] { "ReporteId", "NumeroIntercambio" });
                    table.ForeignKey(
                        name: "FK_EvidenciaReporte_Reporte_ReporteId",
                        column: x => x.ReporteId,
                        principalSchema: "dbo",
                        principalTable: "Reporte",
                        principalColumn: "ReporteId");
                });

            migrationBuilder.CreateTable(
                name: "SancionAplicada",
                schema: "dbo",
                columns: table => new
                {
                    SancionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AplicadaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    PropuestaId = table.Column<int>(type: "int", nullable: true),
                    UsuarioAdvertidoId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ReporteAdvertenciaId = table.Column<int>(type: "int", nullable: true),
                    RevocadaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    AdministradorRevocadorId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    MotivoRevocacion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    VencimientoProcesadoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SancionAplicada", x => x.SancionId);
                    table.CheckConstraint("CK_SancionAplicada_OrigenExclusivo", "([PropuestaId] IS NOT NULL AND [UsuarioAdvertidoId] IS NULL AND [ReporteAdvertenciaId] IS NULL) OR ([PropuestaId] IS NULL AND [UsuarioAdvertidoId] IS NOT NULL AND [ReporteAdvertenciaId] IS NOT NULL)");
                    table.CheckConstraint("CK_SancionAplicada_RevocacionCompleta", "([RevocadaEn] IS NULL AND [AdministradorRevocadorId] IS NULL AND [MotivoRevocacion] IS NULL) OR ([RevocadaEn] IS NOT NULL AND [RevocadaEn] >= [AplicadaEn] AND [AdministradorRevocadorId] IS NOT NULL AND [MotivoRevocacion] IS NOT NULL)");
                    table.CheckConstraint("CK_SancionAplicada_VencimientoCoherente", "[VencimientoProcesadoEn] IS NULL OR ([PropuestaId] IS NOT NULL AND [RevocadaEn] IS NULL AND [VencimientoProcesadoEn] >= [AplicadaEn])");
                    table.ForeignKey(
                        name: "FK_SancionAplicada_PropuestaSancion_PropuestaId",
                        column: x => x.PropuestaId,
                        principalSchema: "dbo",
                        principalTable: "PropuestaSancion",
                        principalColumn: "PropuestaId");
                    table.ForeignKey(
                        name: "FK_SancionAplicada_Reporte_ReporteAdvertenciaId",
                        column: x => x.ReporteAdvertenciaId,
                        principalSchema: "dbo",
                        principalTable: "Reporte",
                        principalColumn: "ReporteId");
                    table.ForeignKey(
                        name: "FK_SancionAplicada_Usuario_AdministradorRevocadorId",
                        column: x => x.AdministradorRevocadorId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                    table.ForeignKey(
                        name: "FK_SancionAplicada_Usuario_UsuarioAdvertidoId",
                        column: x => x.UsuarioAdvertidoId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "DetalleCambioAuditoria",
                schema: "dbo",
                columns: table => new
                {
                    EventoAuditoriaId = table.Column<int>(type: "int", nullable: false),
                    CampoCodigo = table.Column<short>(type: "smallint", nullable: false),
                    ValorAnterior = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ValorNuevo = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DetalleCambioAuditoria", x => new { x.EventoAuditoriaId, x.CampoCodigo });
                    table.CheckConstraint("CK_DetalleCambioAuditoria_CampoPermitido", "[CampoCodigo] IN (101, 102, 103, 104, 105, 106, 201, 301, 302, 303, 304, 305, 306, 401, 402, 403, 404, 405, 406, 407, 408, 409, 410, 411, 412, 501, 502, 503, 504, 505)");
                    table.CheckConstraint("CK_DetalleCambioAuditoria_ValorPresente", "[ValorAnterior] IS NOT NULL OR [ValorNuevo] IS NOT NULL");
                });

            migrationBuilder.CreateTable(
                name: "EntregaCorreo",
                schema: "dbo",
                columns: table => new
                {
                    NotificacionId = table.Column<int>(type: "int", nullable: false),
                    CorreoDestino = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ProgramadaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntregaCorreo", x => x.NotificacionId);
                });

            migrationBuilder.CreateTable(
                name: "EventoAuditoria",
                schema: "dbo",
                columns: table => new
                {
                    EventoAuditoriaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccionCodigo = table.Column<short>(type: "smallint", nullable: false),
                    OcurridoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ActorUsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    JustificacionHistorica = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    UsuarioAfectadoId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    RolContextoId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    OperacionAfectadaId = table.Column<int>(type: "int", nullable: true),
                    PublicacionAfectadaId = table.Column<int>(type: "int", nullable: true),
                    ReporteAfectadoId = table.Column<int>(type: "int", nullable: true),
                    NumeroIntercambioContexto = table.Column<int>(type: "int", nullable: true),
                    ObservacionAfectadaId = table.Column<int>(type: "int", nullable: true),
                    AvisoAfectadoId = table.Column<int>(type: "int", nullable: true),
                    NivelGravedadAfectadoId = table.Column<int>(type: "int", nullable: true),
                    ReglaPoliticaAfectadaId = table.Column<int>(type: "int", nullable: true),
                    PropuestaAfectadaId = table.Column<int>(type: "int", nullable: true),
                    SancionAfectadaId = table.Column<int>(type: "int", nullable: true),
                    CalificacionAfectadaId = table.Column<int>(type: "int", nullable: true),
                    ResenaAfectadaId = table.Column<int>(type: "int", nullable: true),
                    RespuestaResenaAfectadaId = table.Column<int>(type: "int", nullable: true),
                    ControversiaAfectadaId = table.Column<int>(type: "int", nullable: true),
                    ReporteOrigenId = table.Column<int>(type: "int", nullable: true),
                    ControversiaOrigenId = table.Column<int>(type: "int", nullable: true),
                    EntregaCorreoAfectadaId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventoAuditoria", x => x.EventoAuditoriaId);
                    table.CheckConstraint("CK_EventoAuditoria_ReferenciasPorAccion", "([AccionCodigo] IN (101, 102) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (103, 104) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (105, 106) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (107, 108) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NOT NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (201) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (202) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (203) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (301, 302, 307, 308) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NOT NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (303, 304) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NOT NULL AND [NumeroIntercambioContexto] IS NOT NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (305) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NOT NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (306) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NOT NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (401, 402) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NOT NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (403) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NOT NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (404) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NOT NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (405) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NOT NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (406, 407, 408) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NOT NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (409, 410, 411, 412) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NOT NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (413) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NOT NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (501) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (502) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NOT NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (503) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NOT NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (504, 505) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NOT NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (506) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (506) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NOT NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (507) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NOT NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (601) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NOT NULL) OR\n([AccionCodigo] IN (602) AND [ActorUsuarioId] IS NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_AvisoEntreResponsables_AvisoAfectadoId",
                        column: x => x.AvisoAfectadoId,
                        principalSchema: "dbo",
                        principalTable: "AvisoEntreResponsables",
                        principalColumn: "AvisoId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_Calificacion_CalificacionAfectadaId",
                        column: x => x.CalificacionAfectadaId,
                        principalSchema: "dbo",
                        principalTable: "Calificacion",
                        principalColumn: "CalificacionId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_Controversia_ControversiaAfectadaId",
                        column: x => x.ControversiaAfectadaId,
                        principalSchema: "dbo",
                        principalTable: "Controversia",
                        principalColumn: "ControversiaId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_Controversia_ControversiaOrigenId",
                        column: x => x.ControversiaOrigenId,
                        principalSchema: "dbo",
                        principalTable: "Controversia",
                        principalColumn: "ControversiaId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_EntregaCorreo_EntregaCorreoAfectadaId",
                        column: x => x.EntregaCorreoAfectadaId,
                        principalSchema: "dbo",
                        principalTable: "EntregaCorreo",
                        principalColumn: "NotificacionId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_IntercambioInformacionReporte_ReporteAfectadoId_NumeroIntercambioContexto",
                        columns: x => new { x.ReporteAfectadoId, x.NumeroIntercambioContexto },
                        principalSchema: "dbo",
                        principalTable: "IntercambioInformacionReporte",
                        principalColumns: new[] { "ReporteId", "NumeroIntercambio" });
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_NivelGravedad_NivelGravedadAfectadoId",
                        column: x => x.NivelGravedadAfectadoId,
                        principalSchema: "dbo",
                        principalTable: "NivelGravedad",
                        principalColumn: "NivelGravedadId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_ObservacionReporte_ObservacionAfectadaId",
                        column: x => x.ObservacionAfectadaId,
                        principalSchema: "dbo",
                        principalTable: "ObservacionReporte",
                        principalColumn: "ObservacionId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_OperacionSimulada_OperacionAfectadaId",
                        column: x => x.OperacionAfectadaId,
                        principalSchema: "dbo",
                        principalTable: "OperacionSimulada",
                        principalColumn: "OperacionId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_PropuestaSancion_PropuestaAfectadaId",
                        column: x => x.PropuestaAfectadaId,
                        principalSchema: "dbo",
                        principalTable: "PropuestaSancion",
                        principalColumn: "PropuestaId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_PublicacionSimulada_PublicacionAfectadaId",
                        column: x => x.PublicacionAfectadaId,
                        principalSchema: "dbo",
                        principalTable: "PublicacionSimulada",
                        principalColumn: "PublicacionId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_ReglaPoliticaSancion_ReglaPoliticaAfectadaId",
                        column: x => x.ReglaPoliticaAfectadaId,
                        principalSchema: "dbo",
                        principalTable: "ReglaPoliticaSancion",
                        principalColumn: "ReglaPoliticaId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_Reporte_ReporteAfectadoId",
                        column: x => x.ReporteAfectadoId,
                        principalSchema: "dbo",
                        principalTable: "Reporte",
                        principalColumn: "ReporteId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_Reporte_ReporteOrigenId",
                        column: x => x.ReporteOrigenId,
                        principalSchema: "dbo",
                        principalTable: "Reporte",
                        principalColumn: "ReporteId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_Resena_ResenaAfectadaId",
                        column: x => x.ResenaAfectadaId,
                        principalSchema: "dbo",
                        principalTable: "Resena",
                        principalColumn: "ResenaId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_RespuestaResena_RespuestaResenaAfectadaId",
                        column: x => x.RespuestaResenaAfectadaId,
                        principalSchema: "dbo",
                        principalTable: "RespuestaResena",
                        principalColumn: "ResenaId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_Rol_RolContextoId",
                        column: x => x.RolContextoId,
                        principalSchema: "dbo",
                        principalTable: "Rol",
                        principalColumn: "RolId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_SancionAplicada_SancionAfectadaId",
                        column: x => x.SancionAfectadaId,
                        principalSchema: "dbo",
                        principalTable: "SancionAplicada",
                        principalColumn: "SancionId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_Usuario_ActorUsuarioId",
                        column: x => x.ActorUsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                    table.ForeignKey(
                        name: "FK_EventoAuditoria_Usuario_UsuarioAfectadoId",
                        column: x => x.UsuarioAfectadoId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "IntentoEntregaCorreo",
                schema: "dbo",
                columns: table => new
                {
                    NotificacionId = table.Column<int>(type: "int", nullable: false),
                    NumeroIntento = table.Column<byte>(type: "tinyint", nullable: false),
                    IniciadoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    FinalizadoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    Resultado = table.Column<byte>(type: "tinyint", nullable: true),
                    MotivoFallo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntentoEntregaCorreo", x => new { x.NotificacionId, x.NumeroIntento });
                    table.CheckConstraint("CK_IntentoEntregaCorreo_NumeroPermitido", "[NumeroIntento] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_IntentoEntregaCorreo_ResultadoCoherente", "([Resultado] IS NULL AND [FinalizadoEn] IS NULL AND [MotivoFallo] IS NULL) OR ([Resultado] IS NOT NULL AND [FinalizadoEn] IS NOT NULL AND [FinalizadoEn] >= [IniciadoEn] AND (([Resultado] = 1 AND [MotivoFallo] IS NULL) OR ([Resultado] IN (2, 3) AND [MotivoFallo] IS NOT NULL)))");
                    table.ForeignKey(
                        name: "FK_IntentoEntregaCorreo_EntregaCorreo_NotificacionId",
                        column: x => x.NotificacionId,
                        principalSchema: "dbo",
                        principalTable: "EntregaCorreo",
                        principalColumn: "NotificacionId");
                });

            migrationBuilder.CreateTable(
                name: "NotificacionInterna",
                schema: "dbo",
                columns: table => new
                {
                    NotificacionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventoAuditoriaId = table.Column<int>(type: "int", nullable: false),
                    DestinatarioUsuarioId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    MensajeConservado = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificacionInterna", x => x.NotificacionId);
                    table.ForeignKey(
                        name: "FK_NotificacionInterna_EventoAuditoria_EventoAuditoriaId",
                        column: x => x.EventoAuditoriaId,
                        principalSchema: "dbo",
                        principalTable: "EventoAuditoria",
                        principalColumn: "EventoAuditoriaId");
                    table.ForeignKey(
                        name: "FK_NotificacionInterna_Usuario_DestinatarioUsuarioId",
                        column: x => x.DestinatarioUsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccesoExternoUsuario_UsuarioId",
                schema: "dbo",
                table: "AccesoExternoUsuario",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_AvisoEntreResponsables_ReporteId_EnviadoEn",
                schema: "dbo",
                table: "AvisoEntreResponsables",
                columns: new[] { "ReporteId", "EnviadoEn" });

            migrationBuilder.CreateIndex(
                name: "IX_Calificacion_Evaluado_Visible",
                schema: "dbo",
                table: "Calificacion",
                column: "EvaluadoUsuarioId",
                filter: "[OcultadaEn] IS NULL")
                .Annotation("SqlServer:Include", new[] { "Estrellas", "OcultadaEn" });

            migrationBuilder.CreateIndex(
                name: "UX_Calificacion_OperacionId_EvaluadorUsuarioId",
                schema: "dbo",
                table: "Calificacion",
                columns: new[] { "OperacionId", "EvaluadorUsuarioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Controversia_Pendiente_PresentadaEn",
                schema: "dbo",
                table: "Controversia",
                column: "PresentadaEn",
                filter: "[Decision] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Controversia_CalificacionId",
                schema: "dbo",
                table: "Controversia",
                column: "CalificacionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeclaracionRol_RolId",
                schema: "dbo",
                table: "DeclaracionRol",
                column: "RolId");

            migrationBuilder.CreateIndex(
                name: "IX_DeclaracionUsuario_UsuarioId",
                schema: "dbo",
                table: "DeclaracionUsuario",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "UX_DesafioAcceso_DesafioId",
                schema: "dbo",
                table: "DesafioAcceso",
                column: "DesafioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntregaCorreo_ProgramadaEn_NotificacionId",
                schema: "dbo",
                table: "EntregaCorreo",
                columns: new[] { "ProgramadaEn", "NotificacionId" });

            migrationBuilder.CreateIndex(
                name: "IX_EventoAuditoria_AccionCodigo_OcurridoEn",
                schema: "dbo",
                table: "EventoAuditoria",
                columns: new[] { "AccionCodigo", "OcurridoEn" });

            migrationBuilder.CreateIndex(
                name: "IX_EventoAuditoria_ActorUsuarioId_OcurridoEn",
                schema: "dbo",
                table: "EventoAuditoria",
                columns: new[] { "ActorUsuarioId", "OcurridoEn" });

            migrationBuilder.CreateIndex(
                name: "IX_EventoAuditoria_ControversiaAfectadaId_OcurridoEn",
                schema: "dbo",
                table: "EventoAuditoria",
                columns: new[] { "ControversiaAfectadaId", "OcurridoEn" },
                filter: "[ControversiaAfectadaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EventoAuditoria_OcurridoEn_EventoAuditoriaId",
                schema: "dbo",
                table: "EventoAuditoria",
                columns: new[] { "OcurridoEn", "EventoAuditoriaId" });

            migrationBuilder.CreateIndex(
                name: "IX_EventoAuditoria_ReporteAfectadoId_OcurridoEn",
                schema: "dbo",
                table: "EventoAuditoria",
                columns: new[] { "ReporteAfectadoId", "OcurridoEn" },
                filter: "[ReporteAfectadoId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EventoAuditoria_ReporteOrigenId_OcurridoEn",
                schema: "dbo",
                table: "EventoAuditoria",
                columns: new[] { "ReporteOrigenId", "OcurridoEn" },
                filter: "[ReporteOrigenId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EventoAuditoria_SancionAfectadaId_OcurridoEn",
                schema: "dbo",
                table: "EventoAuditoria",
                columns: new[] { "SancionAfectadaId", "OcurridoEn" },
                filter: "[SancionAfectadaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EventoAuditoria_UsuarioAfectadoId_OcurridoEn",
                schema: "dbo",
                table: "EventoAuditoria",
                columns: new[] { "UsuarioAfectadoId", "OcurridoEn" });

            migrationBuilder.CreateIndex(
                name: "UX_EventoAuditoria_EmisionAviso",
                schema: "dbo",
                table: "EventoAuditoria",
                column: "AvisoAfectadoId",
                unique: true,
                filter: "[AccionCodigo] = 306");

            migrationBuilder.CreateIndex(
                name: "UX_EventoAuditoria_EntregaTerminal",
                schema: "dbo",
                table: "EventoAuditoria",
                column: "EntregaCorreoAfectadaId",
                unique: true,
                filter: "[AccionCodigo] IN (601, 602)");

            migrationBuilder.CreateIndex(
                name: "UX_EvidenciaControversia_UbicacionProtegida",
                schema: "dbo",
                table: "EvidenciaControversia",
                column: "UbicacionProtegida",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_EvidenciaReporte_EnvioInicial",
                schema: "dbo",
                table: "EvidenciaReporte",
                columns: new[] { "ReporteId", "PosicionEvidencia" },
                unique: true,
                filter: "[NumeroIntercambio] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_EvidenciaReporte_Respuesta",
                schema: "dbo",
                table: "EvidenciaReporte",
                columns: new[] { "ReporteId", "NumeroIntercambio", "PosicionEvidencia" },
                unique: true,
                filter: "[NumeroIntercambio] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_EvidenciaReporte_UbicacionProtegida",
                schema: "dbo",
                table: "EvidenciaReporte",
                column: "UbicacionProtegida",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IntentoAccesoFallido_UsuarioId_OcurridoEn",
                schema: "dbo",
                table: "IntentoAccesoFallido",
                columns: new[] { "UsuarioId", "OcurridoEn" });

            migrationBuilder.CreateIndex(
                name: "IX_IntentoEntregaCorreo_AbiertoIniciadoEn",
                schema: "dbo",
                table: "IntentoEntregaCorreo",
                column: "IniciadoEn",
                filter: "[FinalizadoEn] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_IntentoEntregaCorreo_AbiertoPorEntrega",
                schema: "dbo",
                table: "IntentoEntregaCorreo",
                column: "NotificacionId",
                unique: true,
                filter: "[FinalizadoEn] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_IntercambioInformacionReporte_Pendiente",
                schema: "dbo",
                table: "IntercambioInformacionReporte",
                column: "ReporteId",
                unique: true,
                filter: "[RespondidoEn] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_NivelGravedad_CodigoNivel",
                schema: "dbo",
                table: "NivelGravedad",
                column: "CodigoNivel",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_NivelGravedad_OrdenActivo",
                schema: "dbo",
                table: "NivelGravedad",
                column: "OrdenGravedad",
                unique: true,
                filter: "[RetiradoEn] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_NotificacionInterna_Destinatario_Evento",
                schema: "dbo",
                table: "NotificacionInterna",
                columns: new[] { "DestinatarioUsuarioId", "EventoAuditoriaId" });

            migrationBuilder.CreateIndex(
                name: "UX_NotificacionInterna_Evento_Destinatario",
                schema: "dbo",
                table: "NotificacionInterna",
                columns: new[] { "EventoAuditoriaId", "DestinatarioUsuarioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ObservacionReporte_ReporteId_RegistradaEn",
                schema: "dbo",
                table: "ObservacionReporte",
                columns: new[] { "ReporteId", "RegistradaEn" });

            migrationBuilder.CreateIndex(
                name: "UX_OperacionSimulada_IdentificadorOperacion",
                schema: "dbo",
                table: "OperacionSimulada",
                column: "IdentificadorOperacion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParticipacionOperacion_UsuarioId_OperacionId",
                schema: "dbo",
                table: "ParticipacionOperacion",
                columns: new[] { "UsuarioId", "OperacionId" });

            migrationBuilder.CreateIndex(
                name: "UX_ParticipacionOperacion_OperacionId_FuncionParticipante",
                schema: "dbo",
                table: "ParticipacionOperacion",
                columns: new[] { "OperacionId", "FuncionParticipante" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PropuestaSancion_Afectado_PresentadaEn",
                schema: "dbo",
                table: "PropuestaSancion",
                columns: new[] { "UsuarioAfectadoId", "PresentadaEn" });

            migrationBuilder.CreateIndex(
                name: "IX_PropuestaSancion_Pendientes",
                schema: "dbo",
                table: "PropuestaSancion",
                column: "PresentadaEn",
                filter: "[DecisionAdministrativa] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PropuestaSancion_ReporteOrigenId",
                schema: "dbo",
                table: "PropuestaSancion",
                column: "ReporteOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_PublicacionSimulada_AutorUsuarioId",
                schema: "dbo",
                table: "PublicacionSimulada",
                column: "AutorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ReglaPoliticaSancion_Nivel_VigenteDesde",
                schema: "dbo",
                table: "ReglaPoliticaSancion",
                columns: new[] { "NivelGravedadId", "VigenteDesde" });

            migrationBuilder.CreateIndex(
                name: "UX_ReglaPoliticaSancion_BajaActiva",
                schema: "dbo",
                table: "ReglaPoliticaSancion",
                column: "NivelGravedadId",
                unique: true,
                filter: "[DuracionAutorizada] IS NULL AND [RetiradaEn] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_ReglaPoliticaSancion_SuspensionActiva",
                schema: "dbo",
                table: "ReglaPoliticaSancion",
                columns: new[] { "NivelGravedadId", "DuracionAutorizada" },
                unique: true,
                filter: "[DuracionAutorizada] IS NOT NULL AND [RetiradaEn] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Reporte_Denunciante_RegistradoEn",
                schema: "dbo",
                table: "Reporte",
                columns: new[] { "DenuncianteUsuarioId", "RegistradoEn" });

            migrationBuilder.CreateIndex(
                name: "IX_Reporte_Estado_RegistradoEn",
                schema: "dbo",
                table: "Reporte",
                columns: new[] { "Estado", "RegistradoEn" });

            migrationBuilder.CreateIndex(
                name: "IX_Reporte_Responsable_Estado",
                schema: "dbo",
                table: "Reporte",
                columns: new[] { "ResponsableUsuarioId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "UX_Reporte_AbiertoPorCalificacion",
                schema: "dbo",
                table: "Reporte",
                columns: new[] { "DenuncianteUsuarioId", "CalificacionReportadaId", "MotivoCodigo" },
                unique: true,
                filter: "[CalificacionReportadaId] IS NOT NULL AND [Estado] IN (1, 2, 3)");

            migrationBuilder.CreateIndex(
                name: "UX_Reporte_AbiertoPorOperacion",
                schema: "dbo",
                table: "Reporte",
                columns: new[] { "DenuncianteUsuarioId", "OperacionReportadaId", "MotivoCodigo" },
                unique: true,
                filter: "[OperacionReportadaId] IS NOT NULL AND [Estado] IN (1, 2, 3)");

            migrationBuilder.CreateIndex(
                name: "UX_Reporte_AbiertoPorPublicacion",
                schema: "dbo",
                table: "Reporte",
                columns: new[] { "DenuncianteUsuarioId", "PublicacionReportadaId", "MotivoCodigo" },
                unique: true,
                filter: "[PublicacionReportadaId] IS NOT NULL AND [Estado] IN (1, 2, 3)");

            migrationBuilder.CreateIndex(
                name: "UX_Reporte_AbiertoPorResena",
                schema: "dbo",
                table: "Reporte",
                columns: new[] { "DenuncianteUsuarioId", "ResenaReportadaId", "MotivoCodigo" },
                unique: true,
                filter: "[ResenaReportadaId] IS NOT NULL AND [Estado] IN (1, 2, 3)");

            migrationBuilder.CreateIndex(
                name: "UX_Reporte_AbiertoPorUsuario",
                schema: "dbo",
                table: "Reporte",
                columns: new[] { "DenuncianteUsuarioId", "UsuarioReportadoId", "MotivoCodigo" },
                unique: true,
                filter: "[UsuarioReportadoId] IS NOT NULL AND [Estado] IN (1, 2, 3)");

            migrationBuilder.CreateIndex(
                name: "UX_Resena_CalificacionId",
                schema: "dbo",
                table: "Resena",
                column: "CalificacionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Rol_NombreRolNormalizado",
                schema: "dbo",
                table: "Rol",
                column: "NombreRolNormalizado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SancionAplicada_UsuarioAdvertidoId_AplicadaEn",
                schema: "dbo",
                table: "SancionAplicada",
                columns: new[] { "UsuarioAdvertidoId", "AplicadaEn" });

            migrationBuilder.CreateIndex(
                name: "UX_SancionAplicada_PropuestaId",
                schema: "dbo",
                table: "SancionAplicada",
                column: "PropuestaId",
                unique: true,
                filter: "[PropuestaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_SancionAplicada_ReporteAdvertenciaId",
                schema: "dbo",
                table: "SancionAplicada",
                column: "ReporteAdvertenciaId",
                unique: true,
                filter: "[ReporteAdvertenciaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Usuario_CorreoElectronicoNormalizado",
                schema: "dbo",
                table: "Usuario",
                column: "CorreoElectronicoNormalizado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Usuario_NombreUsuarioNormalizado",
                schema: "dbo",
                table: "Usuario",
                column: "NombreUsuarioNormalizado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioRol_RolId",
                schema: "dbo",
                table: "UsuarioRol",
                column: "RolId");

            migrationBuilder.AddForeignKey(
                name: "FK_DetalleCambioAuditoria_EventoAuditoria_EventoAuditoriaId",
                schema: "dbo",
                table: "DetalleCambioAuditoria",
                column: "EventoAuditoriaId",
                principalSchema: "dbo",
                principalTable: "EventoAuditoria",
                principalColumn: "EventoAuditoriaId");

            migrationBuilder.AddForeignKey(
                name: "FK_EntregaCorreo_NotificacionInterna_NotificacionId",
                schema: "dbo",
                table: "EntregaCorreo",
                column: "NotificacionId",
                principalSchema: "dbo",
                principalTable: "NotificacionInterna",
                principalColumn: "NotificacionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AvisoEntreResponsables_Usuario_DestinatarioUsuarioId",
                schema: "dbo",
                table: "AvisoEntreResponsables");

            migrationBuilder.DropForeignKey(
                name: "FK_AvisoEntreResponsables_Usuario_RemitenteUsuarioId",
                schema: "dbo",
                table: "AvisoEntreResponsables");

            migrationBuilder.DropForeignKey(
                name: "FK_Controversia_Usuario_GestorResolutorUsuarioId",
                schema: "dbo",
                table: "Controversia");

            migrationBuilder.DropForeignKey(
                name: "FK_EventoAuditoria_Usuario_ActorUsuarioId",
                schema: "dbo",
                table: "EventoAuditoria");

            migrationBuilder.DropForeignKey(
                name: "FK_EventoAuditoria_Usuario_UsuarioAfectadoId",
                schema: "dbo",
                table: "EventoAuditoria");

            migrationBuilder.DropForeignKey(
                name: "FK_NotificacionInterna_Usuario_DestinatarioUsuarioId",
                schema: "dbo",
                table: "NotificacionInterna");

            migrationBuilder.DropForeignKey(
                name: "FK_ParticipacionOperacion_Usuario_UsuarioId",
                schema: "dbo",
                table: "ParticipacionOperacion");

            migrationBuilder.DropForeignKey(
                name: "FK_PropuestaSancion_Usuario_AdministradorDecisorId",
                schema: "dbo",
                table: "PropuestaSancion");

            migrationBuilder.DropForeignKey(
                name: "FK_PropuestaSancion_Usuario_ModeradorProponenteId",
                schema: "dbo",
                table: "PropuestaSancion");

            migrationBuilder.DropForeignKey(
                name: "FK_PropuestaSancion_Usuario_UsuarioAfectadoId",
                schema: "dbo",
                table: "PropuestaSancion");

            migrationBuilder.DropForeignKey(
                name: "FK_PublicacionSimulada_Usuario_AutorUsuarioId",
                schema: "dbo",
                table: "PublicacionSimulada");

            migrationBuilder.DropForeignKey(
                name: "FK_Reporte_Usuario_DenuncianteUsuarioId",
                schema: "dbo",
                table: "Reporte");

            migrationBuilder.DropForeignKey(
                name: "FK_Reporte_Usuario_ResponsableUsuarioId",
                schema: "dbo",
                table: "Reporte");

            migrationBuilder.DropForeignKey(
                name: "FK_Reporte_Usuario_UsuarioReportadoId",
                schema: "dbo",
                table: "Reporte");

            migrationBuilder.DropForeignKey(
                name: "FK_SancionAplicada_Usuario_AdministradorRevocadorId",
                schema: "dbo",
                table: "SancionAplicada");

            migrationBuilder.DropForeignKey(
                name: "FK_SancionAplicada_Usuario_UsuarioAdvertidoId",
                schema: "dbo",
                table: "SancionAplicada");

            migrationBuilder.DropForeignKey(
                name: "FK_AvisoEntreResponsables_Reporte_ReporteId",
                schema: "dbo",
                table: "AvisoEntreResponsables");

            migrationBuilder.DropForeignKey(
                name: "FK_EventoAuditoria_Reporte_ReporteAfectadoId",
                schema: "dbo",
                table: "EventoAuditoria");

            migrationBuilder.DropForeignKey(
                name: "FK_EventoAuditoria_Reporte_ReporteOrigenId",
                schema: "dbo",
                table: "EventoAuditoria");

            migrationBuilder.DropForeignKey(
                name: "FK_IntercambioInformacionReporte_Reporte_ReporteId",
                schema: "dbo",
                table: "IntercambioInformacionReporte");

            migrationBuilder.DropForeignKey(
                name: "FK_ObservacionReporte_Reporte_ReporteId",
                schema: "dbo",
                table: "ObservacionReporte");

            migrationBuilder.DropForeignKey(
                name: "FK_PropuestaSancion_Reporte_ReporteOrigenId",
                schema: "dbo",
                table: "PropuestaSancion");

            migrationBuilder.DropForeignKey(
                name: "FK_SancionAplicada_Reporte_ReporteAdvertenciaId",
                schema: "dbo",
                table: "SancionAplicada");

            migrationBuilder.DropForeignKey(
                name: "FK_Calificacion_ParticipacionOperacion_OperacionId_EvaluadoUsuarioId",
                schema: "dbo",
                table: "Calificacion");

            migrationBuilder.DropForeignKey(
                name: "FK_Calificacion_ParticipacionOperacion_OperacionId_EvaluadorUsuarioId",
                schema: "dbo",
                table: "Calificacion");

            migrationBuilder.DropForeignKey(
                name: "FK_Controversia_Calificacion_CalificacionId",
                schema: "dbo",
                table: "Controversia");

            migrationBuilder.DropForeignKey(
                name: "FK_EventoAuditoria_Calificacion_CalificacionAfectadaId",
                schema: "dbo",
                table: "EventoAuditoria");

            migrationBuilder.DropForeignKey(
                name: "FK_Resena_Calificacion_CalificacionId",
                schema: "dbo",
                table: "Resena");

            migrationBuilder.DropForeignKey(
                name: "FK_EventoAuditoria_Rol_RolContextoId",
                schema: "dbo",
                table: "EventoAuditoria");

            migrationBuilder.DropForeignKey(
                name: "FK_NotificacionInterna_EventoAuditoria_EventoAuditoriaId",
                schema: "dbo",
                table: "NotificacionInterna");

            migrationBuilder.DropTable(
                name: "AccesoExternoUsuario",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CredencialUsuario",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "DeclaracionRol",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "DeclaracionUsuario",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "DesafioAcceso",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "DetalleCambioAuditoria",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "EvidenciaControversia",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "EvidenciaReporte",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "IntentoAccesoFallido",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "IntentoEntregaCorreo",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "UsuarioRol",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Usuario",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Reporte",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ParticipacionOperacion",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Calificacion",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Rol",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "EventoAuditoria",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AvisoEntreResponsables",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Controversia",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "EntregaCorreo",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "IntercambioInformacionReporte",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ObservacionReporte",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "OperacionSimulada",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PublicacionSimulada",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "RespuestaResena",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "SancionAplicada",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "NotificacionInterna",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Resena",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PropuestaSancion",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ReglaPoliticaSancion",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "NivelGravedad",
                schema: "dbo");
        }
    }
}
