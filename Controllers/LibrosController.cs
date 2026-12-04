using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class LibrosController : Controller
{
    private readonly AppDb db;

    public LibrosController(AppDb db)
    {
        this.db = db;
    }

    // Catálogo completo
    public async Task<IActionResult> Index(string? buscar)
    {
        IQueryable<Libro> consulta = db.Libros.Include(l => l.Usuario).Include(l => l.Prestamos);
        consulta = Filtrar(consulta, buscar);

        ViewData["Buscar"] = buscar;
        return View(await consulta.OrderBy(l => l.Titulo).ToListAsync());
    }

    // Solo los libros que se pueden pedir
    public async Task<IActionResult> Disponibles(string? buscar)
    {
        IQueryable<Libro> consulta = db.Libros.Include(l => l.Usuario).Where(l => l.Disponible);
        consulta = Filtrar(consulta, buscar);

        ViewData["Buscar"] = buscar;
        return View(await consulta.OrderBy(l => l.Titulo).ToListAsync());
    }

    private static IQueryable<Libro> Filtrar(IQueryable<Libro> consulta, string? buscar)
    {
        if (string.IsNullOrWhiteSpace(buscar))
        {
            return consulta;
        }

        var texto = buscar.Trim().ToLower();
        return consulta.Where(l => l.Titulo.ToLower().Contains(texto) || l.Autor.ToLower().Contains(texto));
    }
}