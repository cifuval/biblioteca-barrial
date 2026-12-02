using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class LibrosController : Controller
{
    private readonly AppDb db;

    public LibrosController(AppDb db)
    {
        this.db = db;
    }

    public async Task<IActionResult> Index(string? buscar)
    {
        IQueryable<Libro> consulta = db.Libros.Include(l => l.Usuario);

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var texto = buscar.Trim().ToLower();
            consulta = consulta.Where(l => l.Titulo.ToLower().Contains(texto) || l.Autor.ToLower().Contains(texto));
        }

        ViewData["Buscar"] = buscar;
        return View(await consulta.OrderBy(l => l.Titulo).ToListAsync());
    }
}