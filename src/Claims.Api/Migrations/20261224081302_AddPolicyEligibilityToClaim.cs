using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Claims.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPolicyEligibilityToClaim : Migration
    {
        /// <inheritdoc />
        ///
        /// I introduce nullable columns to maintain compatibility
        // with existing claim records and avoid assigning an
        // artificial eligibility result to historical claims.
        //
        // This additive schema change reduces deployment risk
        // because existing application versions can continue
        // operating without requiring the new fields.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPolicyEligible",
                table: "Claims",
                type: "boolean",
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "PolicyEligibilityReason",
                table: "Claims",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true
            );

            migrationBuilder.AddColumn<DateTime>(
                name: "PolicyValidatedAt",
                table: "Claims",
                type: "timestamp with time zone",
                nullable: true
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "IsPolicyEligible", table: "Claims");

            migrationBuilder.DropColumn(name: "PolicyEligibilityReason", table: "Claims");

            migrationBuilder.DropColumn(name: "PolicyValidatedAt", table: "Claims");
        }
    }
}
