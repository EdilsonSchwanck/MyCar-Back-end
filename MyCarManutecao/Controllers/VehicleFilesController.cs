using Microsoft.AspNetCore.Mvc;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.DTOs.Documents;
using MyCarManutecao.DTOs.Vehicles;
using MyCarManutecao.Services.Interfaces;
using MyCarManutecao.Services.Storage;

namespace MyCarManutecao.Controllers;


[Route("api")]
[Tags("Arquivos")]
public sealed class VehiclePhotosController(IVehiclePhotoService service) : ApiControllerBase
{

    [HttpGet("vehicles/{vehicleId:guid}/photos")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<VehiclePhotoResponse>>>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<VehiclePhotoResponse>>>> List(Guid vehicleId, CancellationToken ct) =>
        Sucesso(await service.ListAsync(vehicleId, ct));


    [HttpPost("vehicles/{vehicleId:guid}/photos")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(UploadLimits.MaxPhotoRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadLimits.MaxPhotoRequestBytes)]
    [ProducesResponseType<ApiResponse<VehiclePhotoResponse>>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound, "application/json")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status422UnprocessableEntity, "application/json")]
    public async Task<ActionResult<ApiResponse<VehiclePhotoResponse>>> Upload(Guid vehicleId, [FromForm] VehiclePhotoUploadForm form, CancellationToken ct)
    {
        var created = await service.UploadAsync(vehicleId, form, ct);
        return Criado(nameof(Get), new { id = created.Id }, created, "Foto enviada com sucesso.");
    }

    
    [HttpDelete("vehicles/{vehicleId:guid}/photos")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteAll(Guid vehicleId, CancellationToken ct)
    {
        await service.DeleteAllAsync(vehicleId, ct);
        return SucessoSemObjeto("Todas as fotos do veículo foram excluídas.");
    }

    [HttpGet("vehicle-photos/{id:guid}")]
    [ProducesResponseType<ApiResponse<VehiclePhotoResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound, "application/json")]
    public async Task<ActionResult<ApiResponse<VehiclePhotoResponse>>> Get(Guid id, CancellationToken ct) =>
        Sucesso(await service.GetAsync(id, ct));

    
    [HttpPut("vehicle-photos/{id:guid}")]
    [ProducesResponseType<ApiResponse<VehiclePhotoResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound, "application/json")]
    public async Task<ActionResult<ApiResponse<VehiclePhotoResponse>>> Update(Guid id, VehiclePhotoUpdateRequest request, CancellationToken ct) =>
        Sucesso(await service.UpdateAsync(id, request, ct), "Foto atualizada com sucesso.");

    
    [HttpGet("vehicle-photos/{id:guid}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound, "application/json")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var file = await service.DownloadAsync(id, ct);
        return File(file.Content, file.ContentType);
    }

    [HttpDelete("vehicle-photos/{id:guid}")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound, "application/json")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return SucessoSemObjeto("Foto excluída com sucesso.");
    }
}


[Route("api")]
[Tags("Arquivos")]
public sealed class DocumentsController(IVehicleDocumentService service) : ApiControllerBase
{
 
    [HttpGet("vehicles/{vehicleId:guid}/documents")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<DocumentResponse>>>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DocumentResponse>>>> List(
        Guid vehicleId, [FromQuery(Name = "maintenance_id")] Guid? maintenanceId, CancellationToken ct) =>
        Sucesso(await service.ListAsync(vehicleId, maintenanceId, ct));

  
    [HttpPost("vehicles/{vehicleId:guid}/documents")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(UploadLimits.MaxDocumentRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadLimits.MaxDocumentRequestBytes)]
    [ProducesResponseType<ApiResponse<DocumentResponse>>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound, "application/json")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status422UnprocessableEntity, "application/json")]
    public async Task<ActionResult<ApiResponse<DocumentResponse>>> Upload(Guid vehicleId, [FromForm] DocumentUploadForm form, CancellationToken ct)
    {
        var created = await service.UploadAsync(vehicleId, form, ct);
        return Criado(nameof(Get), new { id = created.Id }, created, "Nota fiscal enviada com sucesso.");
    }

    [HttpGet("documents/{id:guid}")]
    [ProducesResponseType<ApiResponse<DocumentResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound, "application/json")]
    public async Task<ActionResult<ApiResponse<DocumentResponse>>> Get(Guid id, CancellationToken ct) =>
        Sucesso(await service.GetAsync(id, ct));

  
    [HttpPut("documents/{id:guid}")]
    [ProducesResponseType<ApiResponse<DocumentResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound, "application/json")]
    public async Task<ActionResult<ApiResponse<DocumentResponse>>> Update(Guid id, DocumentUpdateRequest request, CancellationToken ct) =>
        Sucesso(await service.UpdateAsync(id, request, ct), "Nota fiscal atualizada com sucesso.");

   
    [HttpGet("documents/{id:guid}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound, "application/json")]
    public async Task<IActionResult> Download(Guid id, [FromQuery] bool inline, CancellationToken ct)
    {
        var (file, fileName) = await service.DownloadAsync(id, ct);
        if (inline)
        {
            var disposition = new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline");
            disposition.SetHttpFileName(fileName); // filename + filename* (acentos)
            Response.Headers.ContentDisposition = disposition.ToString();
            return File(file.Content, file.ContentType);
        }

        return File(file.Content, file.ContentType, fileName);
    }

    [HttpDelete("documents/{id:guid}")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound, "application/json")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return SucessoSemObjeto("Nota fiscal excluída com sucesso.");
    }
}
