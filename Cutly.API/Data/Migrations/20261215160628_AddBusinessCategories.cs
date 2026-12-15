using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cutly.API.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessCategories : Migration
    {
        /// <inheritdoc />

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Добавяме CategoryId временно като nullable.
            migrationBuilder.AddColumn<int>(
                name: "CategoryId",
                table: "Businesses",
                type: "integer",
                nullable: true);

            // Подкатегорията остава незадължителна.
            migrationBuilder.AddColumn<int>(
                name: "SubcategoryId",
                table: "Businesses",
                type: "integer",
                nullable: true);

            // Проверяваме дали съществува началната категория.
            migrationBuilder.Sql("""
        DO $$
        BEGIN
            IF NOT EXISTS (
                SELECT 1
                FROM "ServiceCategories"
                WHERE "Name" = 'Други услуги'
            ) THEN
                RAISE EXCEPTION
                    'Category "Други услуги" was not found.';
            END IF;
        END $$;
        """);

            // Присвояваме категория на всички съществуващи бизнеси.
            migrationBuilder.Sql("""
        UPDATE "Businesses"
        SET "CategoryId" = (
            SELECT "Id"
            FROM "ServiceCategories"
            WHERE "Name" = 'Други услуги'
            LIMIT 1
        )
        WHERE "CategoryId" IS NULL;
        """);

            // Правим CategoryId задължително поле.
            migrationBuilder.AlterColumn<int>(
                name: "CategoryId",
                table: "Businesses",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Businesses_CategoryId",
                table: "Businesses",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Businesses_SubcategoryId",
                table: "Businesses",
                column: "SubcategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Businesses_ServiceCategories_CategoryId",
                table: "Businesses",
                column: "CategoryId",
                principalTable: "ServiceCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Businesses_ServiceSubcategories_SubcategoryId",
                table: "Businesses",
                column: "SubcategoryId",
                principalTable: "ServiceSubcategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }


        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Businesses_ServiceCategories_CategoryId",
                table: "Businesses");

            migrationBuilder.DropForeignKey(
                name: "FK_Businesses_ServiceSubcategories_SubcategoryId",
                table: "Businesses");

            migrationBuilder.DropIndex(
                name: "IX_Businesses_CategoryId",
                table: "Businesses");

            migrationBuilder.DropIndex(
                name: "IX_Businesses_SubcategoryId",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "SubcategoryId",
                table: "Businesses");
        }
    }
}
