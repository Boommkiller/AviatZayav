using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;

namespace AviatZayav.Api.Controllers;

/// <summary>Бланки заявлений техникума (.docx) и сканы, приложенные к заявлению.</summary>
[Tags("Документы и бланки")]
[Route("api/v1")]
public class DocumentsController : PortalController
{
    /// <summary>Приложить скан к черновику или заявлению на доработке.</summary>
    /// <remarks>Только JPG или PNG до 5 МБ; формат проверяется по содержимому файла. Каждая загрузка — новая версия, при проверке используется последняя.</remarks>
    /// <param name="id">Номер заявления.</param>
    /// <param name="version">Текущая version заявления.</param>
    /// <param name="file">Скан подписанного заявления.</param>
    /// <response code="200">Файл сохранён: новая version и documentId.</response>
    /// <response code="400">Файл не JPG/PNG или повреждён.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    /// <response code="404">Заявление не найдено.</response>
    /// <response code="409">Version устарела.</response>
    /// <response code="413">Файл больше 5 МБ.</response>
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

    /// <summary>Скачать бланк заявления (.docx), заполненный данными студента.</summary>
    /// <remarks>Подставляются ФИО, группа, сегодняшняя дата, выбранная категория (социальная стипендия) или причина (материальная помощь). Студент печатает бланк, подписывает и прикладывает скан. Для академической стипендии бланк не нужен.</remarks>
    /// <param name="id">Номер заявления.</param>
    /// <response code="200">Файл .docx.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    /// <response code="404">Заявление не найдено или бланк для этой услуги не нужен.</response>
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

    /// <summary>Открыть приложенный скан.</summary>
    /// <remarks>Студент — свои файлы, сотрудник — файлы отправленных заявлений.</remarks>
    /// <param name="id">documentId из ответа загрузки или карточки заявления.</param>
    /// <response code="200">Изображение.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    /// <response code="403">Недостаточно прав (доступно: student, staff).</response>
    /// <response code="404">Вложение не найдено.</response>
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
