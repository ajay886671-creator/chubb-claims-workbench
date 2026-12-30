using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Controllers;

[ApiController]
[Route("api")]
public class DocumentsController : ControllerBase
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".pdf", ".jpg", ".jpeg", ".png", ".docx", ".xlsx", ".txt", ".csv" };

    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    private readonly ClaimsDbContext _db;
    private readonly IWebHostEnvironment _env;

    public DocumentsController(ClaimsDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    [HttpGet("claims/{claimId:int}/documents")]
    public async Task<ActionResult<IReadOnlyList<ClaimDocumentDto>>> GetDocuments(int claimId, CancellationToken ct)
    {
        var docs = await _db.ClaimDocuments
            .Where(d => d.ClaimId == claimId)
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync(ct);
        return Ok(docs.Select(ToDto).ToList());
    }

    [HttpPost("claims/{claimId:int}/documents")]
    public async Task<ActionResult<ClaimDocumentDto>> UploadDocument(
        int claimId, IFormFile file, [FromForm] string? uploadedBy, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "No file provided." });

        if (file.Length > MaxFileSizeBytes)
            return BadRequest(new { error = "File exceeds the 10 MB limit." });

        var ext = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(ext))
            return BadRequest(new { error = $"File type '{ext}' is not allowed." });

        var claimExists = await _db.Claims.AnyAsync(c => c.Id == claimId, ct);
        if (!claimExists)
            return NotFound();

        var uploadDir = Path.Combine(_env.ContentRootPath, "uploads", claimId.ToString());
        Directory.CreateDirectory(uploadDir);

        var storedName = $"{Guid.NewGuid():N}{ext}";
        var storedPath = Path.Combine(uploadDir, storedName);
        await using (var stream = System.IO.File.Create(storedPath))
        {
            await file.CopyToAsync(stream, ct);
        }

        var doc = new ClaimDocument
        {
            ClaimId = claimId,
            FileName = Path.GetFileName(file.FileName),
            StoredFileName = Path.Combine(claimId.ToString(), storedName),
            ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
            SizeBytes = file.Length,
            UploadedBy = string.IsNullOrWhiteSpace(uploadedBy) ? "Claims Adjuster" : uploadedBy
        };

        _db.ClaimDocuments.Add(doc);
        await _db.SaveChangesAsync(ct);
        return Ok(ToDto(doc));
    }

    [HttpGet("documents/{id:int}/download")]
    public async Task<IActionResult> DownloadDocument(int id, CancellationToken ct)
    {
        var doc = await _db.ClaimDocuments.FindAsync([id], ct);
        if (doc is null)
            return NotFound();

        var path = Path.Combine(_env.ContentRootPath, "uploads", doc.StoredFileName);
        if (!System.IO.File.Exists(path))
            return NotFound(new { error = "File content is missing from storage." });

        var stream = System.IO.File.OpenRead(path);
        return File(stream, doc.ContentType, doc.FileName);
    }

    private static ClaimDocumentDto ToDto(ClaimDocument d) => new(
        d.Id, d.FileName, d.ContentType, d.SizeBytes, d.UploadedBy, d.UploadedAt,
        $"/api/documents/{d.Id}/download");
}
