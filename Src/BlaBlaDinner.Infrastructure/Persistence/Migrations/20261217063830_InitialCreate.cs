using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlaBlaDinner.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Bookings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DinnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    HostId = table.Column<Guid>(type: "uuid", nullable: false),
                    GuestId = table.Column<Guid>(type: "uuid", nullable: false),
                    MenuId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Slots = table.Column<int>(type: "integer", nullable: false),
                    GuestNote = table.Column<string>(type: "text", nullable: true),
                    DinnerTimingStartAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DinnerTimingTimeZone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CancellationPolicyType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FreeCancellationHoursBeforeStart = table.Column<int>(type: "integer", nullable: false),
                    BookingMode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ApprovalDeadline = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DecisionAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DecisionBy = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    DecisionReason = table.Column<string>(type: "text", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledBy = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    CancellationReason = table.Column<string>(type: "text", nullable: true),
                    CancellationLate = table.Column<bool>(type: "boolean", nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bookings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Dinners",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HostId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    MenuRefMenuId = table.Column<Guid>(type: "uuid", nullable: false),
                    MenuRefMenuVersion = table.Column<int>(type: "integer", nullable: false),
                    MenuSnapshot = table.Column<string>(type: "jsonb", nullable: true),
                    ScheduleStartAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ScheduleEndAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ScheduleTimeZone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ScheduleBookingClosesAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CapacityTotalSlots = table.Column<int>(type: "integer", nullable: true),
                    CapacityMinSlotsPerBooking = table.Column<int>(type: "integer", nullable: true),
                    CapacityMaxSlotsPerBooking = table.Column<int>(type: "integer", nullable: true),
                    PricingAmount = table.Column<long>(type: "bigint", nullable: true),
                    PricingCurrency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    PricingPricingVersion = table.Column<int>(type: "integer", nullable: true),
                    BookingPolicyMode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    BookingPolicyApprovalTimeoutHours = table.Column<int>(type: "integer", nullable: true),
                    CancellationPolicyType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    CancellationPolicyFreeCancellationHoursBeforeStart = table.Column<int>(type: "integer", nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    HouseRules = table.Column<string[]>(type: "text[]", nullable: false),
                    DietaryTags = table.Column<string[]>(type: "text[]", nullable: false),
                    CuisineTags = table.Column<string[]>(type: "text[]", nullable: false),
                    VenueAccessNotes = table.Column<string>(type: "text", nullable: true),
                    Venue_Discriminator = table.Column<string>(type: "text", nullable: true),
                    VenueAddressCity = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    VenueAddressCountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    VenueAddressLine1 = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    VenueAddressLine2 = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    VenueAddressLocality = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    VenueAddressPostalCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    VenueAddressRegion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    VenueLocationLatitude = table.Column<double>(type: "double precision", nullable: true),
                    VenueLocationLongitude = table.Column<double>(type: "double precision", nullable: true),
                    VenuePublicAreaLocality = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    VenuePublicAreaRadiusMeters = table.Column<int>(type: "integer", nullable: true),
                    VenuePublicAreaApproximateLatitude = table.Column<double>(type: "double precision", nullable: true),
                    VenuePublicAreaApproximateLongitude = table.Column<double>(type: "double precision", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dinners", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GuestProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Bio = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    PhotoUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    HomeBaseCity = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    HomeBaseRegion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    HomeBaseCountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    CompletedBookings = table.Column<int>(type: "integer", nullable: false),
                    LateCancellations = table.Column<int>(type: "integer", nullable: false),
                    NoShows = table.Column<int>(type: "integer", nullable: false),
                    RatingAverage = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false),
                    RatingCount = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DietaryPreferences = table.Column<string[]>(type: "text[]", nullable: false),
                    Allergies = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuestProfiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HostProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Bio = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    PhotoUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    HomeBaseCity = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    HomeBaseRegion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    HomeBaseCountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    VerificationStatus = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    VerifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    VerifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    RatingAverage = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false),
                    RatingCount = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Languages = table.Column<string[]>(type: "text[]", nullable: false),
                    CuisineSpecialties = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostProfiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Menus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HostId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Cuisine = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ClonedFrom = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Menus", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserAccounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PasswordHash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FailedLoginAttempts = table.Column<int>(type: "integer", nullable: false),
                    LockedUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PasswordChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Roles = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserAccounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BookingAttendees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DietaryNote = table.Column<string>(type: "text", nullable: true),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingAttendees", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookingAttendees_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BookingBills",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    PricePerSlotAmount = table.Column<long>(type: "bigint", nullable: false),
                    PricingVersion = table.Column<int>(type: "integer", nullable: false),
                    PlatformFeeRate = table.Column<decimal>(type: "numeric(6,5)", precision: 6, scale: 5, nullable: false),
                    TaxRate = table.Column<decimal>(type: "numeric(6,5)", precision: 6, scale: 5, nullable: false),
                    Subtotal = table.Column<long>(type: "bigint", nullable: false),
                    PlatformFee = table.Column<long>(type: "bigint", nullable: false),
                    Tax = table.Column<long>(type: "bigint", nullable: false),
                    Total = table.Column<long>(type: "bigint", nullable: false),
                    PaymentMode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CalculatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingBills", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookingBills_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DinnerSeatAllocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    GuestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Slots = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ReservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReleasedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DinnerId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DinnerSeatAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DinnerSeatAllocations_Dinners_DinnerId",
                        column: x => x.DinnerId,
                        principalTable: "Dinners",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GuestProfileReliabilityInbox",
                columns: table => new
                {
                    GuestId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProcessedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuestProfileReliabilityInbox", x => new { x.GuestId, x.BookingId });
                    table.ForeignKey(
                        name: "FK_GuestProfileReliabilityInbox_GuestProfiles_GuestId",
                        column: x => x.GuestId,
                        principalTable: "GuestProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MenuSections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CourseType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    MenuId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuSections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MenuSections_Menus_MenuId",
                        column: x => x.MenuId,
                        principalTable: "Menus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserAccountSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RefreshTokenHash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Device = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UserAccountId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserAccountSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserAccountSessions_UserAccounts_UserAccountId",
                        column: x => x.UserAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BookingBillLines",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    BillId = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    UnitAmount = table.Column<long>(type: "bigint", nullable: true),
                    Rate = table.Column<decimal>(type: "numeric(6,5)", precision: 6, scale: 5, nullable: true),
                    Amount = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingBillLines", x => new { x.BillId, x.Code });
                    table.ForeignKey(
                        name: "FK_BookingBillLines_BookingBills_BillId",
                        column: x => x.BillId,
                        principalTable: "BookingBills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MenuItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    DietaryTags = table.Column<string[]>(type: "text[]", nullable: false),
                    Allergens = table.Column<string[]>(type: "text[]", nullable: false),
                    SpiceLevel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MenuSectionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MenuItems_MenuSections_MenuSectionId",
                        column: x => x.MenuSectionId,
                        principalTable: "MenuSections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BookingAttendees_BookingId",
                table: "BookingAttendees",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "UX_BookingBills_BookingId",
                table: "BookingBills",
                column: "BookingId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_DinnerId_Status",
                table: "Bookings",
                columns: new[] { "DinnerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_GuestId",
                table: "Bookings",
                column: "GuestId");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_Status_ApprovalDeadline",
                table: "Bookings",
                columns: new[] { "Status", "ApprovalDeadline" });

            migrationBuilder.CreateIndex(
                name: "UX_Bookings_GuestId_DinnerId_Active",
                table: "Bookings",
                columns: new[] { "GuestId", "DinnerId" },
                unique: true,
                filter: "\"Status\" IN ('REQUESTED', 'PENDING_HOST_APPROVAL', 'CONFIRMED')");

            migrationBuilder.CreateIndex(
                name: "IX_Dinners_ScheduleBookingClosesAtUtc",
                table: "Dinners",
                column: "ScheduleBookingClosesAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Dinners_ScheduleStartAtUtc",
                table: "Dinners",
                column: "ScheduleStartAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Dinners_Status",
                table: "Dinners",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_DinnerSeatAllocations_DinnerId",
                table: "DinnerSeatAllocations",
                column: "DinnerId");

            migrationBuilder.CreateIndex(
                name: "UX_DinnerSeatAllocations_DinnerId_BookingId",
                table: "DinnerSeatAllocations",
                columns: new[] { "DinnerId", "BookingId" },
                unique: true,
                filter: "\"Status\" = 'RESERVED'");

            migrationBuilder.CreateIndex(
                name: "UX_DinnerSeatAllocations_DinnerId_GuestId",
                table: "DinnerSeatAllocations",
                columns: new[] { "DinnerId", "GuestId" },
                unique: true,
                filter: "\"Status\" = 'RESERVED'");

            migrationBuilder.CreateIndex(
                name: "IX_GuestProfiles_Status",
                table: "GuestProfiles",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_GuestProfiles_UserId",
                table: "GuestProfiles",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HostProfiles_Status",
                table: "HostProfiles",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_HostProfiles_UserId",
                table: "HostProfiles",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_MenuSectionId",
                table: "MenuItems",
                column: "MenuSectionId");

            migrationBuilder.CreateIndex(
                name: "UX_MenuItems_MenuSectionId_DisplayOrder",
                table: "MenuItems",
                columns: new[] { "MenuSectionId", "DisplayOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Menus_HostId_Status",
                table: "Menus",
                columns: new[] { "HostId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_MenuSections_MenuId",
                table: "MenuSections",
                column: "MenuId");

            migrationBuilder.CreateIndex(
                name: "UX_MenuSections_MenuId_DisplayOrder",
                table: "MenuSections",
                columns: new[] { "MenuId", "DisplayOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_UserAccounts_Email",
                table: "UserAccounts",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserAccountSessions_UserAccountId",
                table: "UserAccountSessions",
                column: "UserAccountId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BookingAttendees");

            migrationBuilder.DropTable(
                name: "BookingBillLines");

            migrationBuilder.DropTable(
                name: "DinnerSeatAllocations");

            migrationBuilder.DropTable(
                name: "GuestProfileReliabilityInbox");

            migrationBuilder.DropTable(
                name: "HostProfiles");

            migrationBuilder.DropTable(
                name: "MenuItems");

            migrationBuilder.DropTable(
                name: "UserAccountSessions");

            migrationBuilder.DropTable(
                name: "BookingBills");

            migrationBuilder.DropTable(
                name: "Dinners");

            migrationBuilder.DropTable(
                name: "GuestProfiles");

            migrationBuilder.DropTable(
                name: "MenuSections");

            migrationBuilder.DropTable(
                name: "UserAccounts");

            migrationBuilder.DropTable(
                name: "Bookings");

            migrationBuilder.DropTable(
                name: "Menus");
        }
    }
}
