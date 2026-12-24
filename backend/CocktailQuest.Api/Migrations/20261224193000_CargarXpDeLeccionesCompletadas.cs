using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CocktailQuest.Api.Migrations
{
    /// <summary>
    /// Migración de datos: no cambia tablas. Hasta el Sprint 4 completar una lección no daba XP;
    /// esto se la carga a quienes ya tenían lecciones completadas.
    /// </summary>
    public partial class CargarXpDeLeccionesCompletadas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // El nivel sale de despejar n en la curva: XpBase * n * (n - 1) / 2 <= xp.
            // El 20 es el XpBase de este sprint, escrito a mano a propósito: una migración es
            // una foto del momento y no tiene que cambiar si mañana cambia appsettings.
            migrationBuilder.Sql("""
                UPDATE "Usuarios" AS u
                SET "Xp" = s.xp,
                    "Nivel" = FLOOR((1 + SQRT(1 + 8.0 * s.xp / 20)) / 2)::int
                FROM (
                    SELECT p."UsuarioId", SUM(l."XpRecompensa")::int AS xp
                    FROM "ProgresosLeccion" AS p
                    JOIN "Lecciones" AS l ON l."Id" = p."LeccionId"
                    WHERE p."Completada"
                    GROUP BY p."UsuarioId"
                ) AS s
                WHERE u."Id" = s."UsuarioId" AND u."Xp" = 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Nada que deshacer: no se puede distinguir la XP cargada acá de la ganada después.
        }
    }
}
