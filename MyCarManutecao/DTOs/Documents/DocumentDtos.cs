using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.DTOs.Documents;


public sealed class VehiclePhotoUploadForm
{
   
    [FromForm(Name = "file")] public IFormFile? File { get; init; }

  
    [FromForm(Name = "angle"), Required] public VehiclePhotoAngle? Angle { get; init; }

   
    [FromForm(Name = "azimuth_degrees"), Range(0.0, 359.999)] public double? AzimuthDegrees { get; init; }

   
    [FromForm(Name = "elevation_degrees"), Range(-90.0, 90.0)] public double? ElevationDegrees { get; init; }

  
    [FromForm(Name = "sequence"), Range(0, 10_000)] public int? Sequence { get; init; }


    [FromForm(Name = "is_cover")] public bool? IsCover { get; init; }
}

public sealed record VehiclePhotoUpdateRequest(
    [Required] VehiclePhotoAngle? Angle,
    [Range(0.0, 359.999)] double? AzimuthDegrees,
    [Range(-90.0, 90.0)] double? ElevationDegrees,
    [Required, Range(0, 10_000)] int? Sequence,
    bool? IsCover);

public sealed record VehiclePhotoResponse(
    Guid Id,
    Guid VehicleId,
    VehiclePhotoAngle Angle,
    double? AzimuthDegrees,
    double? ElevationDegrees,
    int Sequence,
    bool IsCover,
    string ContentType,
    long SizeBytes,
    string Url,
    DateTime CreatedAt);


public sealed class DocumentUploadForm
{
 
    [FromForm(Name = "file")] public IFormFile? File { get; init; }


    [FromForm(Name = "title"), StringLength(120)] public string? Title { get; init; }


    [FromForm(Name = "maintenance_id")] public Guid? MaintenanceId { get; init; }
}

public sealed record DocumentUpdateRequest(
    [Required, StringLength(120, MinimumLength = 1)] string Title,
    Guid? MaintenanceId);

public sealed record DocumentResponse(
    Guid Id,
    Guid VehicleId,
    Guid? MaintenanceId,
    string Title,
    string FileName,
    string ContentType,
    long SizeBytes,
    string DownloadUrl,
    DateTime CreatedAt);
