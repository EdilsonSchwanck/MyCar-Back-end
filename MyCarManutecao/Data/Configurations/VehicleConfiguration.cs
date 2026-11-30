using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyCarManutecao.Models.Entities;

namespace MyCarManutecao.Data.Configurations;

public class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> b)
    {
        b.ToTable("vehicles");
        b.HasKey(x => x.Id);
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Brand).HasMaxLength(60).IsRequired();
        b.Property(x => x.Model).HasMaxLength(80).IsRequired();
        b.Property(x => x.Plate).HasMaxLength(10).IsRequired();
        b.Property(x => x.Color).HasMaxLength(40);
        b.HasIndex(x => new { x.UserId, x.Plate }).IsUnique();
        b.HasOne(x => x.User)
            .WithMany(u => u.Vehicles)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class MaintenanceRecordConfiguration : IEntityTypeConfiguration<MaintenanceRecord>
{
    public void Configure(EntityTypeBuilder<MaintenanceRecord> b)
    {
        b.ToTable("maintenances");
        b.HasKey(x => x.Id);
        b.Property(x => x.Category).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Title).HasMaxLength(120).IsRequired();
       
        b.Property(x => x.Date).HasColumnType("timestamp without time zone");
        b.Property(x => x.LaborCost).HasPrecision(12, 2);
        b.Property(x => x.Workshop).HasMaxLength(120);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Ignore(x => x.PartsCost);
        b.Ignore(x => x.TotalCost);
        b.HasIndex(x => new { x.VehicleId, x.Date });
        b.HasOne(x => x.Vehicle)
            .WithMany(v => v.Maintenances)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Parts)
            .WithOne()
            .HasForeignKey(p => p.MaintenanceRecordId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class MaintenancePartConfiguration : IEntityTypeConfiguration<MaintenancePart>
{
    public void Configure(EntityTypeBuilder<MaintenancePart> b)
    {
        b.ToTable("maintenance_parts");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(120).IsRequired();
        b.Property(x => x.Brand).HasMaxLength(60);
        b.Property(x => x.UnitPrice).HasPrecision(12, 2);
        b.Ignore(x => x.Total);
    }
}

public class FuelRecordConfiguration : IEntityTypeConfiguration<FuelRecord>
{
    public void Configure(EntityTypeBuilder<FuelRecord> b)
    {
        b.ToTable("fuel_records");
        b.HasKey(x => x.Id);
        b.Property(x => x.Date).HasColumnType("timestamp without time zone");
        b.Property(x => x.Liters).HasPrecision(10, 3);
        b.Property(x => x.PricePerLiter).HasPrecision(10, 3);
        b.Property(x => x.FuelType).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Station).HasMaxLength(120);
        b.Ignore(x => x.TotalCost);
        b.HasIndex(x => new { x.VehicleId, x.Date });
        b.HasOne(x => x.Vehicle)
            .WithMany(v => v.FuelRecords)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class VehiclePhotoConfiguration : IEntityTypeConfiguration<VehiclePhoto>
{
    public void Configure(EntityTypeBuilder<VehiclePhoto> b)
    {
        b.ToTable("vehicle_photos");
        b.HasKey(x => x.Id);
        b.Property(x => x.Angle).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.ContentType).HasMaxLength(50).IsRequired();
        b.Property(x => x.ObjectKey).HasMaxLength(300).IsRequired();
        b.HasIndex(x => x.ObjectKey).IsUnique();
        b.HasIndex(x => new { x.VehicleId, x.Sequence });
        b.HasOne(x => x.Vehicle)
            .WithMany(v => v.Photos)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class VehicleDocumentConfiguration : IEntityTypeConfiguration<VehicleDocument>
{
    public void Configure(EntityTypeBuilder<VehicleDocument> b)
    {
        b.ToTable("vehicle_documents");
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(120).IsRequired();
        b.Property(x => x.FileName).HasMaxLength(200).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(50).IsRequired();
        b.Property(x => x.ObjectKey).HasMaxLength(300).IsRequired();
        b.HasIndex(x => x.ObjectKey).IsUnique();
        b.HasIndex(x => new { x.VehicleId, x.CreatedAt });
        b.HasIndex(x => x.MaintenanceRecordId);
        b.HasOne(x => x.Vehicle)
            .WithMany(v => v.Documents)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.MaintenanceRecord)
            .WithMany()
            .HasForeignKey(x => x.MaintenanceRecordId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class ReminderConfiguration : IEntityTypeConfiguration<Reminder>
{
    public void Configure(EntityTypeBuilder<Reminder> b)
    {
        b.ToTable("reminders");
        b.HasKey(x => x.Id);
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Title).HasMaxLength(120).IsRequired();
        b.Property(x => x.DueDate).HasColumnType("timestamp without time zone");
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.LastDoneDate).HasColumnType("timestamp without time zone");
        b.Property(x => x.LastNotifiedStatus).HasConversion<string>().HasMaxLength(20);
        b.Ignore(x => x.IsRecurring);
        b.HasIndex(x => new { x.VehicleId, x.IsDone });
        b.HasIndex(x => x.IsDone);
        b.HasOne(x => x.Vehicle)
            .WithMany(v => v.Reminders)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
