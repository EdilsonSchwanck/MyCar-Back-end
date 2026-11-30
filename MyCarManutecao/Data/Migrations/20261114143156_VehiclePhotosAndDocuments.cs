using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyCarManutecao.Data.Migrations
{
    /// <inheritdoc />
    public partial class VehiclePhotosAndDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "cover_photo_id",
                table: "vehicles",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "vehicle_documents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    maintenance_record_id = table.Column<Guid>(type: "uuid", nullable: true),
                    title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    file_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    content_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    object_key = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicle_documents", x => x.id);
                    table.ForeignKey(
                        name: "fk_vehicle_documents_maintenances_maintenance_record_id",
                        column: x => x.maintenance_record_id,
                        principalTable: "maintenances",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_vehicle_documents_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "vehicle_photos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    angle = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    azimuth_degrees = table.Column<double>(type: "double precision", nullable: true),
                    elevation_degrees = table.Column<double>(type: "double precision", nullable: true),
                    sequence = table.Column<int>(type: "integer", nullable: false),
                    content_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    object_key = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicle_photos", x => x.id);
                    table.ForeignKey(
                        name: "fk_vehicle_photos_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_documents_maintenance_record_id",
                table: "vehicle_documents",
                column: "maintenance_record_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_documents_object_key",
                table: "vehicle_documents",
                column: "object_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_documents_vehicle_id_created_at",
                table: "vehicle_documents",
                columns: new[] { "vehicle_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_photos_object_key",
                table: "vehicle_photos",
                column: "object_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_photos_vehicle_id_sequence",
                table: "vehicle_photos",
                columns: new[] { "vehicle_id", "sequence" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "vehicle_documents");

            migrationBuilder.DropTable(
                name: "vehicle_photos");

            migrationBuilder.DropColumn(
                name: "cover_photo_id",
                table: "vehicles");
        }
    }
}
