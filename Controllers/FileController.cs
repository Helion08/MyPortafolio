using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.StaticFiles;
using MyPortafolio.Models;
using MyPortafolio.Utilities.Atributes;
using MyPortafolio.Utilities.Attributes;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyPortafolio.Controllers
{
    public class FileController : Controller
    {
      


        private readonly IWebHostEnvironment _env;
        private static readonly string[] PermittedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".pdf", ".txt", ".zip", ".docx", ".xlsx" };
        private const long MaxFileSize = 20 * 1024 * 1024; // 20 MB

        public FileController(IWebHostEnvironment env)
        {
            _env = env;
        }
        //[RequireLogin]
        [HttpGet]
        public IActionResult FileIndex()
        {
            ViewBag.PermittedExtensions = string.Join(", ", PermittedExtensions);
            var uploads = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(uploads);

            var model = Directory.EnumerateFiles(uploads)
                .Select(p =>
                {
                    var stored = Path.GetFileName(p);
                    var original = stored.Contains('_') ? stored.Substring(stored.IndexOf('_') + 1) : stored;
                    var fi = new FileInfo(p);
                    return new FileViewModel
                    {
                        StoredName = stored,
                        OriginalName = original,
                        Size = fi.Length,
                        Created = fi.CreationTimeUtc
                    };
                })
                .OrderByDescending(f => f.Created)
                .ToList();

            return View(model);
        }
        [RequireLogin]
        [LogInAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(IFormFile file)
        {

           

            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Selecciona un archivo.";
                return RedirectToAction(nameof(FileIndex));
            }

            if (file.Length > MaxFileSize)
            {
                TempData["Error"] = $"Archivo demasiado grande. Máx {MaxFileSize / (1024 * 1024)} MB.";
                return RedirectToAction(nameof(FileIndex));
            }

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!PermittedExtensions.Contains(ext))
            {
                TempData["Error"] = "Tipo de archivo no permitido.";
                return RedirectToAction(nameof(FileIndex));
            }

            var uploads = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(uploads);

            var trustedFileName = $"{Guid.NewGuid():N}_{Path.GetFileName(file.FileName)}";
            var filePath = Path.Combine(uploads, trustedFileName);

            await using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            TempData["Success"] = "Archivo subido correctamente.";
            return RedirectToAction(nameof(FileIndex));
        }
        
        [HttpGet]
        public IActionResult Download(string fileName)
        {
            try
            {
                if (string.IsNullOrEmpty(fileName))
                {
                    return NotFound("Debe especificar el nombre del archivo");
                }

                var uploadPath = Path.Combine(_env.WebRootPath, "uploads");
                var filePath = Path.Combine(uploadPath, fileName);

                if (!System.IO.File.Exists(filePath))
                {
                    return NotFound($"No se encuentra el archivo {fileName} en la ruta de cargas");
                }
                var original = fileName.Contains('_') ? fileName.Substring(fileName.IndexOf('_') + 1) : fileName;

                var provider = new FileExtensionContentTypeProvider();
                if (!provider.TryGetContentType(original, out var contentType))
                    contentType = "application/octet-stream";

                return PhysicalFile(filePath, contentType, original);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al descargar el archivo: {ex.Message}");
            }
        }
        
        [LogInAuthorize]
        [RequireLogin]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || fileName != Path.GetFileName(fileName))
                return BadRequest();

            var uploads = Path.Combine(_env.WebRootPath, "uploads");
            var path = Path.Combine(uploads, fileName);
            if (System.IO.File.Exists(path))
                System.IO.File.Delete(path);

            TempData["Success"] = "Archivo eliminado.";
            return RedirectToAction(nameof(FileIndex));
        }

        [HttpGet]
        public IActionResult Preview(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || fileName != Path.GetFileName(fileName))
                return BadRequest();

            var path = Path.Combine(_env.WebRootPath, "uploads", fileName);

            if (System.IO.File.Exists(path))
            {
                var original = fileName.Contains('_') ? fileName.Substring(fileName.IndexOf('_') + 1) : fileName;

                // Obtener MIME real a partir del nombre original (incluye extensión correcta)
                var provider = new FileExtensionContentTypeProvider();
                if (!provider.TryGetContentType(original, out var contentType))
                {
                    contentType = "application/octet-stream";
                }

                // Forzar inline cuando sea renderizable por el navegador
                if (contentType != "application/octet-stream")
                {
                    // Construir encabezado Content-Disposition seguro para Kestrel:
                    // - fallback ASCII en filename (sin diacríticos)
                    // - filename* con percent-encoding UTF-8 para clientes que lo soporten
                    var asciiFallback = MakeAsciiFallback(original);
                    var encoded = Uri.EscapeDataString(original);
                    var headerValue = $"inline; filename=\"{asciiFallback}\"; filename*=UTF-8''{encoded}";
                    Response.Headers["Content-Disposition"] = headerValue;
                }

                // Devolver el archivo físico con el content-type determinado
                return PhysicalFile(path, contentType);
            }

            return NotFound();
        }

        private static string MakeAsciiFallback(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            // Normalizar y remover marcas diacríticas
            var normalized = input.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var c in normalized)
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(c);
                if (cat != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            var cleaned = sb.ToString().Normalize(NormalizationForm.FormC);

            // Reemplazar caracteres no ASCII, comillas y caracteres de control
            var result = new StringBuilder();
            foreach (var c in cleaned)
            {
                if (c == '"' || c == '\\')
                    result.Append('_');
                else if (c < 32 || c > 126)
                    result.Append('_');
                else
                    result.Append(c);
            }
            return result.ToString();
        }
    }
}