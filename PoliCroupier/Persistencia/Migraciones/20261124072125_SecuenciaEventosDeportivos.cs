using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PoliCroupier.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class SecuenciaEventosDeportivos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence<int>(
                name: "SecuenciaEventoDeportivo",
                schema: "dbo");

            migrationBuilder.AlterColumn<int>(
                name: "EventoDeportivoId",
                schema: "dbo",
                table: "EventoDeportivoSimulado",
                type: "int",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR dbo.SecuenciaEventoDeportivo",
                oldClrType: typeof(int),
                oldType: "int");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "EventoDeportivoId",
                schema: "dbo",
                table: "EventoDeportivoSimulado",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValueSql: "NEXT VALUE FOR dbo.SecuenciaEventoDeportivo");

            migrationBuilder.DropSequence(
                name: "SecuenciaEventoDeportivo",
                schema: "dbo");
        }
    }
}
