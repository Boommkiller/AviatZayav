using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;

namespace AviatZayav.Api.Controllers;

/// <summary>Вложения к заявлению: загрузка скана и просмотр.</summary>
[Route("api/v1")]
public class DocumentsController : PortalController
{
    [HttpPost("applications/{id:int}/documents"), RequestSizeLimit(5500000)]
    public async Task<object> Upload(int id, int version, IFormFile file)
    {
        var r = Own(id, version);
        if (file.Length is < 1 or > 5242880) throw new Fault(413, "Допустим файл до 5 МБ.");

        using var m = new MemoryStream();
        await file.CopyToAsync(m);
        var bytes = m.ToArray();

        var doc = new Attachment
        {
            RequestId = id,
            Mime = ImageCheck.Validate(file.FileName, bytes),
            Digest = Convert.ToHexString(SHA256.HashData(bytes)),
            StorageKey = Guid.NewGuid().ToString("N"),
            Version = ++r.Version
        };

        var path = FilePath(doc.StorageKey);
        try
        {
            await System.IO.File.WriteAllBytesAsync(path, bytes);
            Db.Add(doc);
            await Db.SaveChangesAsync();
        }
        catch
        {
            System.IO.File.Delete(path);
            throw;
        }
        return new { r.Id, r.Version, documentId = doc.Id };
    }

    /// <summary>Бланк заявления (.docx), заполненный данными студента и основанием из черновика.</summary>
    [HttpGet("applications/{id:int}/blank")]
    public IActionResult Blank(int id)
    {
        var u = Me("student", "staff");
        var r = Visible(u).Include(x => x.Student).ThenInclude(x => x.Group).SingleOrDefault(x => x.Id == id)
                ?? throw new Fault(404, "Заявление не найдено.");
        var bytes = ApplicationBlank.Fill(r.ServiceId, r.Student.Name, r.Student.Group?.Code, r.Reason,
                                          DateOnly.FromDateTime(DateTime.Today));
        return File(bytes, ApplicationBlank.MimeType, $"Заявление_{r.Id}.docx");
    }

    [HttpGet("documents/{id:int}")]
    public IActionResult Download(int id)
    {
        var u = Me("student", "staff");
        var file = Db.Files.SingleOrDefault(x => x.Id == id &&
                       (x.Request.StudentId == u.Id || u.Role == "staff" && x.Request.State != "Черновик"))
                   ?? throw new Fault(404, "Вложение не найдено.");
        return PhysicalFile(FilePath(file.StorageKey), file.Mime);
    }
}
