using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PoliCroupier.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class AlcanceAcademico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Reporte_MotivoCompatible",
                schema: "dbo",
                table: "Reporte");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EventoAuditoria_ReferenciasPorAccion",
                schema: "dbo",
                table: "EventoAuditoria");

            migrationBuilder.AddColumn<byte>(
                name: "ModalidadSubasta",
                schema: "dbo",
                table: "SubastaSimulada",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)1);

            migrationBuilder.AddColumn<byte>(
                name: "TipoCasoIncumplimiento",
                schema: "dbo",
                table: "Reporte",
                type: "tinyint",
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "Anio",
                schema: "dbo",
                table: "ArticuloSimulado",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RevisionRequerida",
                schema: "dbo",
                table: "ArticuloSimulado",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "CumplimientoOperacionSimulada",
                schema: "dbo",
                columns: table => new
                {
                    OperacionId = table.Column<int>(type: "int", nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    AcordadaEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PagoVenceEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PagadaEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConfirmadorPagoId = table.Column<string>(type: "nvarchar(128)", nullable: true),
                    EnvioVenceEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EnviadaEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConfirmadorEnvioId = table.Column<string>(type: "nvarchar(128)", nullable: true),
                    ReferenciaEnvio = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    EntregaVenceEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EntregadaEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConfirmadorEntregaId = table.Column<string>(type: "nvarchar(128)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CumplimientoOperacionSimulada", x => x.OperacionId);
                    table.CheckConstraint("CK_Cumplimiento_Hitos", "([PagadaEn] IS NULL AND [ConfirmadorPagoId] IS NULL AND [EnvioVenceEn] IS NULL OR [PagadaEn] IS NOT NULL AND [ConfirmadorPagoId] IS NOT NULL AND [EnvioVenceEn] IS NOT NULL AND [PagadaEn]>=[AcordadaEn]) AND ([EnviadaEn] IS NULL AND [ConfirmadorEnvioId] IS NULL AND [EntregaVenceEn] IS NULL AND [ReferenciaEnvio] IS NULL OR [EnviadaEn] IS NOT NULL AND [PagadaEn] IS NOT NULL AND [EnviadaEn]>=[PagadaEn] AND [ConfirmadorEnvioId] IS NOT NULL AND [EntregaVenceEn] IS NOT NULL AND [ReferenciaEnvio] IS NOT NULL) AND ([EntregadaEn] IS NULL AND [ConfirmadorEntregaId] IS NULL OR [EntregadaEn] IS NOT NULL AND [EnviadaEn] IS NOT NULL AND [EntregadaEn]>=[EnviadaEn] AND [ConfirmadorEntregaId] IS NOT NULL)");
                    table.CheckConstraint("CK_Cumplimiento_Importe", "[Importe] > 0");
                    table.ForeignKey(
                        name: "FK_CumplimientoOperacionSimulada_OperacionSimulada_OperacionId",
                        column: x => x.OperacionId,
                        principalSchema: "dbo",
                        principalTable: "OperacionSimulada",
                        principalColumn: "OperacionId");
                    table.ForeignKey(
                        name: "FK_CumplimientoOperacionSimulada_Usuario_ConfirmadorEntregaId",
                        column: x => x.ConfirmadorEntregaId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                    table.ForeignKey(
                        name: "FK_CumplimientoOperacionSimulada_Usuario_ConfirmadorEnvioId",
                        column: x => x.ConfirmadorEnvioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                    table.ForeignKey(
                        name: "FK_CumplimientoOperacionSimulada_Usuario_ConfirmadorPagoId",
                        column: x => x.ConfirmadorPagoId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "DispositivoConfiable",
                schema: "dbo",
                columns: table => new
                {
                    DispositivoConfiableId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<string>(type: "nvarchar(128)", nullable: false),
                    Verificador = table.Column<byte[]>(type: "binary(32)", nullable: false),
                    EmitidoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiraEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevocadoEn = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DispositivoConfiable", x => x.DispositivoConfiableId);
                    table.CheckConstraint("CK_DispositivoConfiable_Vigencia", "[ExpiraEn]=DATEADD(day,60,[EmitidoEn]) AND ([RevocadoEn] IS NULL OR [RevocadoEn]>=[EmitidoEn])");
                    table.ForeignKey(
                        name: "FK_DispositivoConfiable_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "ExpedienteIdentidad",
                schema: "dbo",
                columns: table => new
                {
                    ExpedienteIdentidadId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<string>(type: "nvarchar(128)", nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    ApellidoPaterno = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: false),
                    ApellidoMaterno = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    Nacimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    CurpFicticia = table.Column<string>(type: "nvarchar(37)", maxLength: 37, nullable: false),
                    TarjetaDemo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    PresentadoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    RevisorId = table.Column<string>(type: "nvarchar(128)", nullable: true),
                    RevisadoEn = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    Justificacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpedienteIdentidad", x => x.ExpedienteIdentidadId);
                    table.CheckConstraint("CK_ExpedienteIdentidad_Decision", "([Estado]=0 AND [RevisorId] IS NULL AND [RevisadoEn] IS NULL AND [Justificacion] IS NULL) OR ([Estado] IN (1,2) AND [RevisorId] IS NOT NULL AND [RevisorId]<>[UsuarioId] AND [RevisadoEn] IS NOT NULL AND [RevisadoEn]>=[PresentadoEn] AND [Justificacion] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ExpedienteIdentidad_Usuario_RevisorId",
                        column: x => x.RevisorId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                    table.ForeignKey(
                        name: "FK_ExpedienteIdentidad_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "PerfilIdentidad",
                schema: "dbo",
                columns: table => new
                {
                    UsuarioId = table.Column<string>(type: "nvarchar(128)", nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    ApellidoPaterno = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: false),
                    ApellidoMaterno = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    Nacimiento = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerfilIdentidad", x => x.UsuarioId);
                    table.ForeignKey(
                        name: "FK_PerfilIdentidad_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "RevisionComercial",
                schema: "dbo",
                columns: table => new
                {
                    RevisionComercialId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    PresentadaEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValorPropuesto = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    ValorEstimado = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    Autenticado = table.Column<bool>(type: "bit", nullable: true),
                    ValuacionAceptada = table.Column<bool>(type: "bit", nullable: true),
                    SubastaValidada = table.Column<bool>(type: "bit", nullable: true),
                    RevisorId = table.Column<string>(type: "nvarchar(128)", nullable: true),
                    RevisadaEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Justificacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RevisionComercial", x => x.RevisionComercialId);
                    table.CheckConstraint("CK_RevisionComercial_Decision", "[ValorPropuesto]>0 AND (([RevisadaEn] IS NULL AND [RevisorId] IS NULL AND [ValorEstimado] IS NULL AND [Autenticado] IS NULL AND [ValuacionAceptada] IS NULL AND [SubastaValidada] IS NULL AND [Justificacion] IS NULL) OR ([RevisadaEn]>=[PresentadaEn] AND [RevisorId] IS NOT NULL AND [ValorEstimado]>0 AND [Autenticado] IS NOT NULL AND [ValuacionAceptada] IS NOT NULL AND [Justificacion] IS NOT NULL))");
                    table.ForeignKey(
                        name: "FK_RevisionComercial_ArticuloSimulado_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "ArticuloSimulado",
                        principalColumn: "ArticuloId");
                    table.ForeignKey(
                        name: "FK_RevisionComercial_Usuario_RevisorId",
                        column: x => x.RevisorId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "CasoIncumplimiento",
                schema: "dbo",
                columns: table => new
                {
                    OperacionId = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<byte>(type: "tinyint", nullable: false),
                    DetectadoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConfirmadoAutomaticamenteEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResponsableId = table.Column<string>(type: "nvarchar(128)", nullable: true),
                    CerradoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Decision = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CasoIncumplimiento", x => new { x.OperacionId, x.Tipo });
                    table.CheckConstraint("CK_CasoIncumplimiento_Estado", "[Tipo] IN (1,2,3) AND (([CerradoEn] IS NULL AND [Decision] IS NULL) OR ([CerradoEn] IS NOT NULL AND [Decision] IS NOT NULL AND [ResponsableId] IS NOT NULL))");
                    table.ForeignKey(
                        name: "FK_CasoIncumplimiento_CumplimientoOperacionSimulada_OperacionId",
                        column: x => x.OperacionId,
                        principalSchema: "dbo",
                        principalTable: "CumplimientoOperacionSimulada",
                        principalColumn: "OperacionId");
                    table.ForeignKey(
                        name: "FK_CasoIncumplimiento_Usuario_ResponsableId",
                        column: x => x.ResponsableId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "DocumentoIdentidad",
                schema: "dbo",
                columns: table => new
                {
                    ExpedienteIdentidadId = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<byte>(type: "tinyint", nullable: false),
                    ClavePrivada = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentoIdentidad", x => new { x.ExpedienteIdentidadId, x.Tipo });
                    table.CheckConstraint("CK_DocumentoIdentidad_Tipo", "[Tipo] IN (1,2)");
                    table.ForeignKey(
                        name: "FK_DocumentoIdentidad_ExpedienteIdentidad_ExpedienteIdentidadId",
                        column: x => x.ExpedienteIdentidadId,
                        principalSchema: "dbo",
                        principalTable: "ExpedienteIdentidad",
                        principalColumn: "ExpedienteIdentidadId");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Reporte_CasoIncumplimiento",
                schema: "dbo",
                table: "Reporte",
                sql: "([MotivoCodigo] IN (6,7,8) AND [TipoCasoIncumplimiento] IS NOT NULL AND [TipoCasoIncumplimiento]=[MotivoCodigo]-5) OR ([MotivoCodigo] NOT IN (6,7,8) AND [TipoCasoIncumplimiento] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Reporte_MotivoCompatible",
                schema: "dbo",
                table: "Reporte",
                sql: "([MotivoCodigo] IN (1,9) AND [UsuarioReportadoId] IS NOT NULL) OR ([MotivoCodigo] IN (2,3) AND ([PublicacionReportadaId] IS NOT NULL OR [ResenaReportadaId] IS NOT NULL)) OR ([MotivoCodigo] IN (10,11) AND [PublicacionReportadaId] IS NOT NULL) OR ([MotivoCodigo] IN (4,6,7,8,12,13) AND [OperacionReportadaId] IS NOT NULL) OR ([MotivoCodigo] = 5 AND [CalificacionReportadaId] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EventoAuditoria_ReferenciasPorAccion",
                schema: "dbo",
                table: "EventoAuditoria",
                sql: "([AccionCodigo] IN (101, 102) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (103, 104) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (105, 106) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (107, 108) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NOT NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (201) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (202) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (203) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (204, 206) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (205) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (207) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (208) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (209, 210) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (211) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (212) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NOT NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (213, 214, 215) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (216) AND [ActorUsuarioId] IS NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (217, 218) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (219, 220) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (109, 110, 111) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (112, 113, 114) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (301, 302, 307, 308) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NOT NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (303, 304) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NOT NULL AND [NumeroIntercambioContexto] IS NOT NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (305) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NOT NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (306) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NOT NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (401, 402) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NOT NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (403) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NOT NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (404) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NOT NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (405) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NOT NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (406, 407, 408) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NOT NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (409, 410, 411, 412) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NOT NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (413) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NOT NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (501) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (502) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NOT NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (503) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NOT NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (504, 505) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NOT NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (506) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (506) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NOT NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (507) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NOT NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (601) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NOT NULL) OR\n([AccionCodigo] IN (602) AND [ActorUsuarioId] IS NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_DispositivoConfiable_UsuarioId_ExpiraEn",
                schema: "dbo",
                table: "DispositivoConfiable",
                columns: new[] { "UsuarioId", "ExpiraEn" });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentoIdentidad_ClavePrivada",
                schema: "dbo",
                table: "DocumentoIdentidad",
                column: "ClavePrivada",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExpedienteIdentidad_UsuarioId",
                schema: "dbo",
                table: "ExpedienteIdentidad",
                column: "UsuarioId",
                unique: true,
                filter: "[Estado]=0");

            migrationBuilder.CreateIndex(
                name: "IX_RevisionComercial_ArticuloId",
                schema: "dbo",
                table: "RevisionComercial",
                column: "ArticuloId",
                unique: true,
                filter: "[RevisadaEn] IS NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Reporte_CasoIncumplimiento_OperacionReportadaId_TipoCasoIncumplimiento",
                schema: "dbo",
                table: "Reporte",
                columns: new[] { "OperacionReportadaId", "TipoCasoIncumplimiento" },
                principalSchema: "dbo",
                principalTable: "CasoIncumplimiento",
                principalColumns: new[] { "OperacionId", "Tipo" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Reporte_CasoIncumplimiento_OperacionReportadaId_TipoCasoIncumplimiento",
                schema: "dbo",
                table: "Reporte");

            migrationBuilder.DropTable(
                name: "CasoIncumplimiento",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "DispositivoConfiable",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "DocumentoIdentidad",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PerfilIdentidad",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "RevisionComercial",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CumplimientoOperacionSimulada",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ExpedienteIdentidad",
                schema: "dbo");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Reporte_CasoIncumplimiento",
                schema: "dbo",
                table: "Reporte");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Reporte_MotivoCompatible",
                schema: "dbo",
                table: "Reporte");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EventoAuditoria_ReferenciasPorAccion",
                schema: "dbo",
                table: "EventoAuditoria");

            migrationBuilder.DropColumn(
                name: "ModalidadSubasta",
                schema: "dbo",
                table: "SubastaSimulada");

            migrationBuilder.DropColumn(
                name: "TipoCasoIncumplimiento",
                schema: "dbo",
                table: "Reporte");

            migrationBuilder.DropColumn(
                name: "Anio",
                schema: "dbo",
                table: "ArticuloSimulado");

            migrationBuilder.DropColumn(
                name: "RevisionRequerida",
                schema: "dbo",
                table: "ArticuloSimulado");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Reporte_MotivoCompatible",
                schema: "dbo",
                table: "Reporte",
                sql: "([MotivoCodigo] = 1 AND [UsuarioReportadoId] IS NOT NULL) OR ([MotivoCodigo] IN (2, 3) AND ([PublicacionReportadaId] IS NOT NULL OR [ResenaReportadaId] IS NOT NULL)) OR ([MotivoCodigo] = 4 AND [OperacionReportadaId] IS NOT NULL) OR ([MotivoCodigo] = 5 AND [CalificacionReportadaId] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EventoAuditoria_ReferenciasPorAccion",
                schema: "dbo",
                table: "EventoAuditoria",
                sql: "([AccionCodigo] IN (101, 102) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (103, 104) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (105, 106) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (107, 108) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NOT NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (201) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (202) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (203) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (204, 206) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (205) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (207) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (208) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (209, 210) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (211) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (212) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NOT NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (301, 302, 307, 308) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NOT NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (303, 304) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NOT NULL AND [NumeroIntercambioContexto] IS NOT NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (305) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NOT NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (306) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NOT NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (401, 402) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NOT NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (403) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NOT NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (404) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NOT NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (405) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NOT NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (406, 407, 408) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NOT NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (409, 410, 411, 412) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NOT NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (413) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NOT NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (501) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (502) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NOT NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (503) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NOT NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (504, 505) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NOT NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (506) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (506) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NOT NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (507) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NOT NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (601) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NOT NULL) OR\n([AccionCodigo] IN (602) AND [ActorUsuarioId] IS NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NOT NULL)");
        }
    }
}
