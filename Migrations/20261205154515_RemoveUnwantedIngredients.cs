using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtiDoner.Migrations
{
    /// <inheritdoc />
    public partial class RemoveUnwantedIngredients : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Menüde istenmeyen içerikler: Soğan, Marul, Acı Sos.
            // Bağlı MenuItemIngredients kayıtları cascade ile silinir.
            migrationBuilder.Sql(
                """
                DELETE FROM "Ingredients"
                WHERE "Name" IN ('Soğan', 'Marul', 'Acı Sos');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "Ingredients" ("Name", "IsAvailable")
                VALUES ('Soğan', TRUE), ('Marul', TRUE), ('Acı Sos', TRUE)
                ON CONFLICT ("Name") DO NOTHING;
                """);
        }
    }
}
