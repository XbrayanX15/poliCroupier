using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PoliCroupier.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class ExtensionComercialDeportiva : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_EventoAuditoria_ReferenciasPorAccion",
                schema: "dbo",
                table: "EventoAuditoria");

            migrationBuilder.CreateTable(
                name: "CategoriaArticulo",
                schema: "dbo",
                columns: table => new
                {
                    CategoriaArticuloId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoriaArticulo", x => x.CategoriaArticuloId);
                });

            migrationBuilder.CreateTable(
                name: "ArticuloSimulado",
                schema: "dbo",
                columns: table => new
                {
                    ArticuloId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PublicacionId = table.Column<int>(type: "int", nullable: false),
                    CategoriaArticuloId = table.Column<int>(type: "int", nullable: false),
                    Modalidad = table.Column<byte>(type: "tinyint", nullable: false),
                    Imagen = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Precio = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArticuloSimulado", x => x.ArticuloId);
                    table.CheckConstraint("CK_ArticuloSimulado_Modalidad", "([Modalidad]=1 AND [Precio] IS NOT NULL AND [Precio]>0) OR ([Modalidad]=2 AND [Precio] IS NULL)");
                    table.ForeignKey(
                        name: "FK_ArticuloSimulado_CategoriaArticulo_CategoriaArticuloId",
                        column: x => x.CategoriaArticuloId,
                        principalSchema: "dbo",
                        principalTable: "CategoriaArticulo",
                        principalColumn: "CategoriaArticuloId");
                    table.ForeignKey(
                        name: "FK_ArticuloSimulado_PublicacionSimulada_PublicacionId",
                        column: x => x.PublicacionId,
                        principalSchema: "dbo",
                        principalTable: "PublicacionSimulada",
                        principalColumn: "PublicacionId");
                });

            migrationBuilder.CreateTable(
                name: "CompraSimulada",
                schema: "dbo",
                columns: table => new
                {
                    OperacionId = table.Column<int>(type: "int", nullable: false),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    ImporteAcordado = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompraSimulada", x => x.OperacionId);
                    table.CheckConstraint("CK_CompraSimulada_Importe", "[ImporteAcordado]>0");
                    table.ForeignKey(
                        name: "FK_CompraSimulada_ArticuloSimulado_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "ArticuloSimulado",
                        principalColumn: "ArticuloId");
                    table.ForeignKey(
                        name: "FK_CompraSimulada_OperacionSimulada_OperacionId",
                        column: x => x.OperacionId,
                        principalSchema: "dbo",
                        principalTable: "OperacionSimulada",
                        principalColumn: "OperacionId");
                });

            migrationBuilder.CreateTable(
                name: "SubastaSimulada",
                schema: "dbo",
                columns: table => new
                {
                    SubastaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    AbreEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CierraEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    PrecioInicial = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    IncrementoMinimo = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    OperacionId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubastaSimulada", x => x.SubastaId);
                    table.CheckConstraint("CK_SubastaSimulada_Adjudicacion", "([Estado]=2 AND [OperacionId] IS NOT NULL) OR ([Estado] IN (1,3,4) AND [OperacionId] IS NULL)");
                    table.CheckConstraint("CK_SubastaSimulada_Plazo", "[CierraEn]>[AbreEn] AND [PrecioInicial]>0 AND [IncrementoMinimo]>0");
                    table.ForeignKey(
                        name: "FK_SubastaSimulada_ArticuloSimulado_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "ArticuloSimulado",
                        principalColumn: "ArticuloId");
                    table.ForeignKey(
                        name: "FK_SubastaSimulada_OperacionSimulada_OperacionId",
                        column: x => x.OperacionId,
                        principalSchema: "dbo",
                        principalTable: "OperacionSimulada",
                        principalColumn: "OperacionId");
                });

            migrationBuilder.CreateTable(
                name: "PujaSimulada",
                schema: "dbo",
                columns: table => new
                {
                    PujaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SubastaId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<string>(type: "nvarchar(128)", nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    PresentadaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PujaSimulada", x => x.PujaId);
                    table.CheckConstraint("CK_PujaSimulada_Importe", "[Importe]>0");
                    table.ForeignKey(
                        name: "FK_PujaSimulada_SubastaSimulada_SubastaId",
                        column: x => x.SubastaId,
                        principalSchema: "dbo",
                        principalTable: "SubastaSimulada",
                        principalColumn: "SubastaId");
                    table.ForeignKey(
                        name: "FK_PujaSimulada_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "EventoDeportivoSimulado",
                schema: "dbo",
                columns: table => new
                {
                    EventoDeportivoId = table.Column<int>(type: "int", nullable: false),
                    Deporte = table.Column<byte>(type: "tinyint", nullable: false),
                    Local = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Visitante = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Imagen = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ComienzaEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CierraEn = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    Resultado = table.Column<byte>(type: "tinyint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventoDeportivoSimulado", x => x.EventoDeportivoId);
                    table.CheckConstraint("CK_EventoDeportivoSimulado_Programacion", "[Deporte] IN (1,2,3) AND [CierraEn]<=[ComienzaEn] AND [Local]<>[Visitante]");
                });

            migrationBuilder.CreateTable(
                name: "OpcionPronostico",
                schema: "dbo",
                columns: table => new
                {
                    EventoDeportivoId = table.Column<int>(type: "int", nullable: false),
                    NumeroOpcion = table.Column<byte>(type: "tinyint", nullable: false),
                    Etiqueta = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Cuota = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpcionPronostico", x => new { x.EventoDeportivoId, x.NumeroOpcion });
                    table.CheckConstraint("CK_OpcionPronostico_Cuota", "[NumeroOpcion]>0 AND [Cuota]>=1");
                    table.ForeignKey(
                        name: "FK_OpcionPronostico_EventoDeportivoSimulado_EventoDeportivoId",
                        column: x => x.EventoDeportivoId,
                        principalSchema: "dbo",
                        principalTable: "EventoDeportivoSimulado",
                        principalColumn: "EventoDeportivoId");
                });

            migrationBuilder.CreateTable(
                name: "PronosticoSimulado",
                schema: "dbo",
                columns: table => new
                {
                    OperacionId = table.Column<int>(type: "int", nullable: false),
                    EventoDeportivoId = table.Column<int>(type: "int", nullable: false),
                    NumeroOpcion = table.Column<byte>(type: "tinyint", nullable: false),
                    UsuarioId = table.Column<string>(type: "nvarchar(128)", nullable: false),
                    ImporteFicticio = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    CuotaAcordada = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronosticoSimulado", x => x.OperacionId);
                    table.CheckConstraint("CK_PronosticoSimulado_Valores", "[ImporteFicticio]>0 AND [CuotaAcordada]>=1");
                    table.ForeignKey(
                        name: "FK_PronosticoSimulado_OpcionPronostico_EventoDeportivoId_NumeroOpcion",
                        columns: x => new { x.EventoDeportivoId, x.NumeroOpcion },
                        principalSchema: "dbo",
                        principalTable: "OpcionPronostico",
                        principalColumns: new[] { "EventoDeportivoId", "NumeroOpcion" });
                    table.ForeignKey(
                        name: "FK_PronosticoSimulado_ParticipacionOperacion_OperacionId_UsuarioId",
                        columns: x => new { x.OperacionId, x.UsuarioId },
                        principalSchema: "dbo",
                        principalTable: "ParticipacionOperacion",
                        principalColumns: new[] { "OperacionId", "UsuarioId" });
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_EventoAuditoria_ReferenciasPorAccion",
                schema: "dbo",
                table: "EventoAuditoria",
                sql: "([AccionCodigo] IN (101, 102) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (103, 104) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (105, 106) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (107, 108) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NOT NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (201) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (202) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (203) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (204, 206) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (205) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (207) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (208) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (209, 210) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (211) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (212) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NOT NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (301, 302, 307, 308) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NOT NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (303, 304) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NOT NULL AND [NumeroIntercambioContexto] IS NOT NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (305) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NOT NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (306) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NOT NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (401, 402) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NOT NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (403) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NOT NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (404) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NOT NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (405) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NOT NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (406, 407, 408) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NOT NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (409, 410, 411, 412) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NOT NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (413) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NOT NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (501) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (502) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NOT NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (503) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NOT NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (504, 505) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NOT NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (506) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (506) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NOT NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (507) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NOT NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (601) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NOT NULL) OR\n([AccionCodigo] IN (602) AND [ActorUsuarioId] IS NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_ArticuloSimulado_Modalidad_CategoriaArticuloId",
                schema: "dbo",
                table: "ArticuloSimulado",
                columns: new[] { "Modalidad", "CategoriaArticuloId" });

            migrationBuilder.CreateIndex(
                name: "IX_ArticuloSimulado_PublicacionId",
                schema: "dbo",
                table: "ArticuloSimulado",
                column: "PublicacionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CategoriaArticulo_Nombre",
                schema: "dbo",
                table: "CategoriaArticulo",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompraSimulada_ArticuloId",
                schema: "dbo",
                table: "CompraSimulada",
                column: "ArticuloId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EventoDeportivoSimulado_Deporte_ComienzaEn",
                schema: "dbo",
                table: "EventoDeportivoSimulado",
                columns: new[] { "Deporte", "ComienzaEn" });

            migrationBuilder.CreateIndex(
                name: "IX_PronosticoSimulado_EventoDeportivoId_UsuarioId",
                schema: "dbo",
                table: "PronosticoSimulado",
                columns: new[] { "EventoDeportivoId", "UsuarioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PujaSimulada_SubastaId_Importe",
                schema: "dbo",
                table: "PujaSimulada",
                columns: new[] { "SubastaId", "Importe" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PujaSimulada_UsuarioId_PujaId",
                schema: "dbo",
                table: "PujaSimulada",
                columns: new[] { "UsuarioId", "PujaId" });

            migrationBuilder.CreateIndex(
                name: "IX_SubastaSimulada_ArticuloId",
                schema: "dbo",
                table: "SubastaSimulada",
                column: "ArticuloId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubastaSimulada_Estado_CierraEn",
                schema: "dbo",
                table: "SubastaSimulada",
                columns: new[] { "Estado", "CierraEn" });

            migrationBuilder.CreateIndex(
                name: "IX_SubastaSimulada_OperacionId",
                schema: "dbo",
                table: "SubastaSimulada",
                column: "OperacionId",
                unique: true,
                filter: "[OperacionId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_EventoDeportivoSimulado_OpcionPronostico_EventoDeportivoId_Resultado",
                schema: "dbo",
                table: "EventoDeportivoSimulado",
                columns: new[] { "EventoDeportivoId", "Resultado" },
                principalSchema: "dbo",
                principalTable: "OpcionPronostico",
                principalColumns: new[] { "EventoDeportivoId", "NumeroOpcion" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EventoDeportivoSimulado_OpcionPronostico_EventoDeportivoId_Resultado",
                schema: "dbo",
                table: "EventoDeportivoSimulado");

            migrationBuilder.DropTable(
                name: "CompraSimulada",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PronosticoSimulado",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PujaSimulada",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "SubastaSimulada",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ArticuloSimulado",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CategoriaArticulo",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "OpcionPronostico",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "EventoDeportivoSimulado",
                schema: "dbo");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EventoAuditoria_ReferenciasPorAccion",
                schema: "dbo",
                table: "EventoAuditoria");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EventoAuditoria_ReferenciasPorAccion",
                schema: "dbo",
                table: "EventoAuditoria",
                sql: "([AccionCodigo] IN (101, 102) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (103, 104) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (105, 106) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (107, 108) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NOT NULL AND [RolContextoId] IS NOT NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (201) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NOT NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (202) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (203) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NOT NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (301, 302, 307, 308) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NOT NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (303, 304) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NOT NULL AND [NumeroIntercambioContexto] IS NOT NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (305) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NOT NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (306) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NOT NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (401, 402) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NOT NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (403) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NOT NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (404) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NOT NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (405) AND [ActorUsuarioId] IS NOT NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NOT NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (406, 407, 408) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NOT NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (409, 410, 411, 412) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NOT NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (413) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NOT NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (501) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (502) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NOT NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (503) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NOT NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (504, 505) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NOT NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (506) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (506) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NOT NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NOT NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (507) AND [ActorUsuarioId] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NOT NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NOT NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NULL) OR\n([AccionCodigo] IN (601) AND [ActorUsuarioId] IS NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NOT NULL) OR\n([AccionCodigo] IN (602) AND [ActorUsuarioId] IS NULL AND [JustificacionHistorica] IS NOT NULL AND [UsuarioAfectadoId] IS NULL AND [RolContextoId] IS NULL AND [OperacionAfectadaId] IS NULL AND [PublicacionAfectadaId] IS NULL AND [ReporteAfectadoId] IS NULL AND [NumeroIntercambioContexto] IS NULL AND [ObservacionAfectadaId] IS NULL AND [AvisoAfectadoId] IS NULL AND [NivelGravedadAfectadoId] IS NULL AND [ReglaPoliticaAfectadaId] IS NULL AND [PropuestaAfectadaId] IS NULL AND [SancionAfectadaId] IS NULL AND [CalificacionAfectadaId] IS NULL AND [ResenaAfectadaId] IS NULL AND [RespuestaResenaAfectadaId] IS NULL AND [ControversiaAfectadaId] IS NULL AND [ReporteOrigenId] IS NULL AND [ControversiaOrigenId] IS NULL AND [EntregaCorreoAfectadaId] IS NOT NULL)");
        }
    }
}
