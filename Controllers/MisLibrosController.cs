using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize]
public class MisLibrosController : Controller
{
    private readonly AppDb db;

    public MisLibrosController(AppDb db)
    {
        this.db = db;
    }

    private int UsuarioId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    // SELECT: solo mis libros
    public async Task<IActionResult> Index()
    {
        var libros = await db.Libros
            .Include(l => l.Prestamos)
            .Where(l => l.UsuarioId == UsuarioId)
            .OrderBy(l => l.Titulo)
            .ToListAsync();
        return View(libros);
    }

    [HttpGet]
    public IActionResult Crear()
    {
        return View(new Libro());
    }

    // INSERT
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear([Bind("Titulo,Autor")] Libro libro)
    {
        if (!ModelState.IsValid)
        {
            return View(libro);
        }

        libro.UsuarioId = UsuarioId;
        libro.Disponible = true;
        db.Libros.Add(libro);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var libro = await db.Libros.FirstOrDefaultAsync(l => l.Id == id && l.UsuarioId == UsuarioId);
        if (libro is null)
        {
            return NotFound();
        }
        return View(libro);
    }

    // UPDATE: título y autor
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(int id, [Bind("Titulo,Autor")] Libro datos)
    {
        var libro = await db.Libros.FirstOrDefaultAsync(l => l.Id == id && l.UsuarioId == UsuarioId);
        if (libro is null)
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            datos.Id = id;
            return View(datos);
        }

        libro.Titulo = datos.Titulo;
        libro.Autor = datos.Autor;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // UPDATE: prestado / disponible (solo si no hay un préstamo registrado)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id)
    {
        var libro = await db.Libros
            .Include(l => l.Prestamos)
            .FirstOrDefaultAsync(l => l.Id == id && l.UsuarioId == UsuarioId);
        if (libro is null)
        {
            return NotFound();
        }

        if (libro.PrestamoActivo is not null)
        {
            TempData["Error"] = "Ese libro está prestado a otro vecino. Márcalo como devuelto en \"Libros prestados\".";
            return RedirectToAction(nameof(Index));
        }

        libro.Disponible = !libro.Disponible;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // DELETE
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        var libro = await db.Libros.FirstOrDefaultAsync(l => l.Id == id && l.UsuarioId == UsuarioId);
        if (libro is null)
        {
            return NotFound();
        }

        db.Libros.Remove(libro);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}