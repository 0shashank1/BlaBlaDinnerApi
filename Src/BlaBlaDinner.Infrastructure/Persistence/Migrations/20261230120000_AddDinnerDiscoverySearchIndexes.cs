using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlaBlaDinner.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDinnerDiscoverySearchIndexes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE INDEX IF NOT EXISTS "IX_Dinners_Discovery_Status_StartAtUtc"
                ON "Dinners" ("Status", "ScheduleStartAtUtc")
                WHERE "Status" IN ('Published', 'BookingClosed');
                """);

            migrationBuilder.Sql(
                """
                CREATE INDEX IF NOT EXISTS "IX_Dinners_Discovery_BookingClosesAtUtc"
                ON "Dinners" ("ScheduleBookingClosesAtUtc")
                WHERE "Status" IN ('Published', 'BookingClosed');
                """);

            migrationBuilder.Sql(
                """
                CREATE INDEX IF NOT EXISTS "IX_Dinners_Discovery_Price"
                ON "Dinners" ("PricingAmount")
                WHERE "Status" IN ('Published', 'BookingClosed');
                """);

            migrationBuilder.Sql(
                """
                CREATE INDEX IF NOT EXISTS "IX_Dinners_Discovery_CuisineTags"
                ON "Dinners" USING GIN ("CuisineTags");
                """);

            migrationBuilder.Sql(
                """
                CREATE INDEX IF NOT EXISTS "IX_Dinners_Discovery_DietaryTags"
                ON "Dinners" USING GIN ("DietaryTags");
                """);

            migrationBuilder.Sql(
                """
                CREATE INDEX IF NOT EXISTS "IX_Dinners_Discovery_PublicAreaApproximatePoint"
                ON "Dinners" ("VenuePublicAreaApproximateLatitude", "VenuePublicAreaApproximateLongitude")
                WHERE "Status" IN ('Published', 'BookingClosed')
                  AND "VenuePublicAreaApproximateLatitude" IS NOT NULL
                  AND "VenuePublicAreaApproximateLongitude" IS NOT NULL;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Dinners_Discovery_PublicAreaApproximatePoint\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Dinners_Discovery_DietaryTags\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Dinners_Discovery_CuisineTags\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Dinners_Discovery_Price\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Dinners_Discovery_BookingClosesAtUtc\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Dinners_Discovery_Status_StartAtUtc\";");
        }
    }
}
