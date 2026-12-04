using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize]
public class PrestamosController : Controller
{
    private const int DiasPrestamo = 14;
    private const int MaxPrestamos = 3;

    private readonly AppDb db;

    public PrestamosController(AppDb db)
    {
        this.db = db;
    }

    private int UsuarioId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    // SELECT
    public async Task<IActionResult> Index()
    {
        IQueryable<Prestamo> activos = db.Prestamos
            .Include(p => p.Libro).ThenInclude(l => l!.Usuario)
            .Include(p => p.Usuario)
            .Where(p => p.FechaDevolucion == null);

        var vista = new PrestamosVista { EsAdmin = User.IsInRole("Admin") };

        if (vista.EsAdmin)
        {
            vista.Todos = await activos.OrderBy(p => p.FechaVencimiento).ToListAsync();
        }
        else
        {
            var yo = UsuarioId;
            vista.Mios = await activos
                .Where(p => p.UsuarioId == yo)
                .OrderBy(p => p.FechaVencimiento)
                .ToListAsync();
            vista.DeMisLibros = await activos
                .Where(p => p.Libro!.UsuarioId == yo)
                .OrderBy(p => p.FechaVencimiento)
                .ToListAsync();
        }

        return View(vista);
    }

    // INSERT: pedir un libro prestado
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pedir(int id)
    {
        var yo = UsuarioId;
        var libro = await db.Libros.FirstOrDefaultAsync(l => l.Id == id);
        if (libro is null)
        {
            return NotFound();
        }

        if (libro.UsuarioId == yo)
        {
            TempData["Error"] = "No puedes pedir prestado tu propio libro.";
            return RedirectToAction("Disponibles", "Libros");
        }
        if (!libro.Disponible)
        {
            TempData["Error"] = "Ese libro ya no está disponible.";
            return RedirectToAction("Disponibles", "Libros");
        }

        var activos = await db.Prestamos.CountAsync(p => p.UsuarioId == yo && p.FechaDevolucion == null);
        if (activos >= MaxPrestamos)
        {
            TempData["Error"] = $"Ya tienes {MaxPrestamos} libros prestados. Devuelve uno para pedir otro.";
            return RedirectToAction(nameof(Index));
        }

        var ahora = DateTime.UtcNow;
        db.Prestamos.Add(new Prestamo
        {
            LibroId = libro.Id,
            UsuarioId = yo,
            FechaPrestamo = ahora,
            FechaVencimiento = Tiempo.VencimientoDesde(ahora, DiasPrestamo)
        });
        libro.Disponible = false;

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Alguien más acaba de pedir ese libro.";
            return RedirectToAction("Disponibles", "Libros");
        }

        TempData["Mensaje"] = "Pediste prestado: " + libro.Titulo + ". Devuélvelo antes de la fecha de vencimiento.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE: marcar devuelto (el dueño del libro o el administrador)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Devolver(int id)
    {
        var prestamo = await db.Prestamos
            .Include(p => p.Libro)
            .FirstOrDefaultAsync(p => p.Id == id && p.FechaDevolucion == null);
        if (prestamo is null)
        {
            return NotFound();
        }

        if (!User.IsInRole("Admin") && prestamo.Libro!.UsuarioId != UsuarioId)
        {
            return Forbid();
        }

        prestamo.FechaDevolucion = DateTime.UtcNow;
        prestamo.Libro!.Disponible = true;
        await db.SaveChangesAsync();

        TempData["Mensaje"] = "Libro devuelto: " + prestamo.Libro.Titulo + ". Ya aparece en Disponibles.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE: el administrador cambia la fecha de devolución
    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarFecha(int id, DateTime? fecha)
    {
        var prestamo = await db.Prestamos.FirstOrDefaultAsync(p => p.Id == id && p.FechaDevolucion == null);
        if (prestamo is null)
        {
            return NotFound();
        }

        if (fecha is null)
        {
            TempData["Error"] = "Elige una fecha.";
            return RedirectToAction(nameof(Index));
        }
        if (fecha.Value.Date < Tiempo.ALocal(DateTime.UtcNow).Date)
        {
            TempData["Error"] = "La fecha no puede ser anterior a hoy.";
            return RedirectToAction(nameof(Index));
        }

        prestamo.FechaVencimiento = Tiempo.FinDelDiaUtc(fecha.Value);
        await db.SaveChangesAsync();

        TempData["Mensaje"] = "Fecha de devolución actualizada.";
        return RedirectToAction(nameof(Index));
    }
}