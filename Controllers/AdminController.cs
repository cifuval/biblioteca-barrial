using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private const string Alfabeto = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly AppDb db;
    private readonly PasswordHasher<Usuario> hasher = new();

    public AdminController(AppDb db)
    {
        this.db = db;
    }

    private int IdUsuario => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    // SELECT
    public async Task<IActionResult> Usuarios()
    {
        var usuarios = await db.Usuarios
            .Include(u => u.Libros)
            .OrderBy(u => u.Id)
            .ToListAsync();
        return View(usuarios);
    }

    // UPDATE: contraseña temporal para quien perdió la contraseña y el código
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestablecerClave(int id)
    {
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
        if (usuario is null)
        {
            return NotFound();
        }
        if (usuario.EsAdmin)
        {
            TempData["Error"] = "No se puede restablecer la clave de un administrador.";
            return RedirectToAction(nameof(Usuarios));
        }

        var clave = GenerarClaveTemporal();
        usuario.ClaveHash = hasher.HashPassword(usuario, clave);
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        await db.SaveChangesAsync();

        return View("ClaveTemporal", new ClaveTemporalVista
        {
            NombreUsuario = usuario.NombreUsuario,
            Clave = clave
        });
    }

    // DELETE (también borra sus libros, por la llave foránea en cascada)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        if (id == IdUsuario)
        {
            TempData["Error"] = "No puedes eliminar tu propia cuenta.";
            return RedirectToAction(nameof(Usuarios));
        }

        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
        if (usuario is null)
        {
            return NotFound();
        }
        if (usuario.EsAdmin)
        {
            TempData["Error"] = "No se puede eliminar a otro administrador.";
            return RedirectToAction(nameof(Usuarios));
        }

        // Los libros que tenía prestados vuelven a quedar disponibles.
        var prestamosActivos = await db.Prestamos
            .Include(p => p.Libro)
            .Where(p => p.UsuarioId == id && p.FechaDevolucion == null)
            .ToListAsync();
        foreach (var prestamo in prestamosActivos)
        {
            prestamo.Libro!.Disponible = true;
        }

        db.Usuarios.Remove(usuario);
        await db.SaveChangesAsync();

        TempData["Mensaje"] = "Usuario eliminado: " + usuario.NombreUsuario;
        return RedirectToAction(nameof(Usuarios));
    }

    private static string GenerarClaveTemporal()
    {
        var letras = new char[10];
        for (var i = 0; i < letras.Length; i++)
        {
            letras[i] = Alfabeto[RandomNumberGenerator.GetInt32(Alfabeto.Length)];
        }
        return new string(letras);
    }
}