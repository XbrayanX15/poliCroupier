using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PoliCroupier.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class AntecedenteIncumplimiento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CasoOperacionId",
                schema: "dbo",
                table: "PropuestaSancion",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "CasoTipo",
                schema: "dbo",
                table: "PropuestaSancion",
                type: "tinyint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PropuestaSancion_CasoOperacionId_CasoTipo",
                schema: "dbo",
                table: "PropuestaSancion",
                columns: new[] { "CasoOperacionId", "CasoTipo" },
                unique: true,
                filter: "[CasoOperacionId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PropuestaSancion_CasoExclusivo",
                schema: "dbo",
                table: "PropuestaSancion",
                sql: "([CasoOperacionId] IS NULL AND [CasoTipo] IS NULL) OR ([CasoOperacionId] IS NOT NULL AND [CasoTipo] IS NOT NULL AND [ReporteOrigenId] IS NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_PropuestaSancion_CasoIncumplimiento_CasoOperacionId_CasoTipo",
                schema: "dbo",
                table: "PropuestaSancion",
                columns: new[] { "CasoOperacionId", "CasoTipo" },
                principalSchema: "dbo",
                principalTable: "CasoIncumplimiento",
                principalColumns: new[] { "OperacionId", "Tipo" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PropuestaSancion_CasoIncumplimiento_CasoOperacionId_CasoTipo",
                schema: "dbo",
                table: "PropuestaSancion");

            migrationBuilder.DropIndex(
                name: "IX_PropuestaSancion_CasoOperacionId_CasoTipo",
                schema: "dbo",
                table: "PropuestaSancion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PropuestaSancion_CasoExclusivo",
                schema: "dbo",
                table: "PropuestaSancion");

            migrationBuilder.DropColumn(
                name: "CasoOperacionId",
                schema: "dbo",
                table: "PropuestaSancion");

            migrationBuilder.DropColumn(
                name: "CasoTipo",
                schema: "dbo",
                table: "PropuestaSancion");
        }
    }
}
