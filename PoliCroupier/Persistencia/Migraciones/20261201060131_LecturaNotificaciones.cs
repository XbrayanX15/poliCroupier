using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PoliCroupier.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class LecturaNotificaciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FechaLectura",
                schema: "dbo",
                table: "NotificacionInterna",
                type: "datetime2(3)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FechaLectura",
                schema: "dbo",
                table: "NotificacionInterna");
        }
    }
}
